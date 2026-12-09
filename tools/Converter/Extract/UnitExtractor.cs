using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using WarOrgan.Model.Unit;
using WarOrganConverter.Load;
using WarOrganConverter.Resolve;

namespace WarOrganConverter.Extract;

/// <summary>Builds the statlines and weapons of a unit from its BSData profiles (docs/03-mapping.md).</summary>
public sealed class UnitExtractor(BsdDatabase db)
{
    private readonly EntryWalker _walker = new(db);

    /// <summary>Rules linked by more than this share of a faction's units are army rules, not unit abilities (docs/08 section 4).</summary>
    public const double ArmyRuleShare = 0.4;

    /// <summary>Game-system rules that are modelled elsewhere (leader attachment) and so are not core abilities.</summary>
    private static readonly HashSet<string> NotCoreAbilities = new(StringComparer.Ordinal) { "Leader", "Support", "Crucible" };

    public Unit Extract(ResolvedUnit resolved, ISet<string> armyRuleIds, List<string> warnings)
    {
        var entry = resolved.Entry;
        var name = BsdDatabase.Str(entry, "name") ?? "UNKNOWN";
        var unit = new Unit { Id = name.ToUpperInvariant(), DisplayName = name };
        unit.StatLines.AddRange(StatLines(entry));
        unit.Weapons.AddRange(Weapons(entry));
        Keywords(entry, unit);
        Abilities(entry, unit, armyRuleIds);
        ApplyDefensiveStatValues(unit);
        var comp = new CompositionExtractor(db).Extract(entry, warnings);
        unit.UnitComposition.ModelCompositions.AddRange(comp.Models);
        new WargearExtractor(db).Apply(unit, entry, comp, warnings);
        VariantMerger.Merge(unit, comp, warnings);
        var pts = new PointsExtractor().Extract(entry, name, comp.MinModels, comp.MaxModels, PointsContext(entry, comp, name, warnings));
        unit.Points.AddRange(pts.Points);
        foreach (var u in pts.Unsupported) warnings.Add($"{name}: points: unsupported {u}");
        // A statline no model refers to would be rejected by the builder; show it on the datasheet anyway.
        foreach (var line in unit.StatLines.Where(l => !unit.UnitComposition.ModelCompositions.Any(m => m.StatlineRef == l.StatName)))
            line.Features |= StatFeature.AlwaysShow;
        if (unit.StatLines.Count == 0) warnings.Add($"{name}: no unit profile found");
        return unit;
    }

    /// <summary>Per-model cost (when the unit entry has none) and the names that stand for "all models" of a one-model-type unit.</summary>
    private PointsExtractor.Context PointsContext(JsonObject unitEntry, CompositionExtractor.Result comp, string unitName, List<string> warnings)
    {
        var modelCosts = comp.Sources.Values.Select(m => BsdDatabase.Arr(m, "costs").Where(c => BsdDatabase.Str(c, "typeId") == PointsExtractor.PtsTypeId)
                .Select(c => c["value"] is JsonValue v && v.TryGetValue<double>(out var d) ? (int)d : 0).FirstOrDefault())
            .Where(c => c > 0).Distinct().Order().ToList();
        var unitCost = BsdDatabase.Arr(unitEntry, "costs").Where(c => BsdDatabase.Str(c, "typeId") == PointsExtractor.PtsTypeId)
            .Select(c => c["value"] is JsonValue v && v.TryGetValue<double>(out var d) ? (int)d : 0).FirstOrDefault();
        int? perModel = unitCost > 0 || modelCosts.Count == 0 ? null : modelCosts[0];
        if (perModel is not null && modelCosts.Count > 1)
            warnings.Add($"{unitName}: models cost different amounts ({string.Join(", ", modelCosts)}); every model priced at {modelCosts[0]}");
        var whole = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (comp.Models.Count == 1)
        {
            whole.Add(unitName);
            foreach (var m in comp.Sources.Values) if (BsdDatabase.Str(m, "name") is { } n) whole.Add(n.Trim());
        }
        // A group directly under the unit that holds every model of it ("Crusaders") counts all the unit's models.
        var modelIds = comp.Sources.Values.Select(m => BsdDatabase.Str(m, "id")).OfType<string>().ToHashSet();
        foreach (var group in BsdDatabase.Arr(unitEntry, "selectionEntryGroups"))
            if (modelIds.Count > 0 && BsdDatabase.Str(group, "name") is { } gn && modelIds.IsSubsetOf(ReachableIds(group))) whole.Add(gn.Trim());
        return new PointsExtractor.Context(db.Name, whole, perModel);
    }

    /// <summary>Ids of everything below a node, following entry links to their targets.</summary>
    private HashSet<string> ReachableIds(JsonObject node)
    {
        var ids = new HashSet<string>();
        void Visit(JsonObject n)
        {
            if (BsdDatabase.Str(n, "id") is { } id && !ids.Add(id)) return;
            foreach (var key in new[] { "selectionEntries", "selectionEntryGroups" })
                foreach (var c in BsdDatabase.Arr(n, key)) Visit(c);
            foreach (var l in BsdDatabase.Arr(n, "entryLinks"))
                if (BsdDatabase.Str(l, "targetId") is { } t && db.ById.TryGetValue(t, out var target)) Visit(target.Node);
        }
        Visit(node);
        return ids;
    }

    /// <summary>Rule ids linked by the roster's units, with the number of units linking each.</summary>
    public static HashSet<string> FindArmyRules(IReadOnlyList<ResolvedUnit> units)
    {
        var counts = new Dictionary<string, int>();
        foreach (var u in units)
            foreach (var id in BsdDatabase.Arr(u.Entry, "infoLinks").Where(l => BsdDatabase.Str(l, "type") == "rule").Select(l => BsdDatabase.Str(l, "targetId")).OfType<string>().Distinct())
                counts[id] = counts.GetValueOrDefault(id) + 1;
        return counts.Where(kv => kv.Value > units.Count * ArmyRuleShare).Select(kv => kv.Key).ToHashSet();
    }

    /// <summary>Category links: "Faction: X" becomes a faction keyword, every other category a unit keyword.</summary>
    private void Keywords(JsonObject entry, Unit unit)
    {
        foreach (var l in BsdDatabase.Arr(entry, "categoryLinks"))
        {
            var name = db.Name(BsdDatabase.Str(l, "targetId"))?.Trim();
            if (string.IsNullOrEmpty(name)) continue;
            if (name.StartsWith("Faction: ", StringComparison.Ordinal))
            {
                var f = name["Faction: ".Length..].Trim();
                if (!unit.FactionKeywords.Contains(f)) unit.FactionKeywords.Add(f);
            }
            else if (!unit.Keywords.Contains(name)) unit.Keywords.Add(name);
        }
    }

    /// <summary>
    /// Rules owned by the game system become core abilities (name plus an unconditional appended value, e.g. "Deadly Demise D6");
    /// "Abilities" profiles and unit-specific rules become UnitAbilities. Army rules are skipped here.
    /// </summary>
    private void Abilities(JsonObject entry, Unit unit, ISet<string> armyRuleIds)
    {
        foreach (var l in BsdDatabase.Arr(entry, "infoLinks"))
        {
            var tid = BsdDatabase.Str(l, "targetId");
            if (tid is null || !db.ById.TryGetValue(tid, out var t)) continue;
            var type = BsdDatabase.Str(l, "type");
            if (IsHiddenByDefault(l) || IsHiddenByDefault(t.Node)) continue;
            if (type == "rule")
            {
                if (armyRuleIds.Contains(tid)) continue;
                var name = BsdDatabase.Str(t.Node, "name") ?? "";
                if (db.Roots.TryGetValue(t.File, out var owner) && BsdDatabase.Str(owner, "type") == "gameSystem")
                {
                    if (NotCoreAbilities.Contains(name)) continue;
                    foreach (var m in BsdDatabase.Arr(l, "modifiers"))
                        if (BsdDatabase.Str(m, "field") == "name" && BsdDatabase.Str(m, "type") == "append"
                            && m["conditions"] is null && m["conditionGroups"] is null && m["value"] is { } v)
                            name += " " + v.ToString();
                    if (!unit.CoreAbilities.Contains(name)) unit.CoreAbilities.Add(name);
                }
                else AddInfo(unit.UnitAbilities, BsdDatabase.Str(l, "name") ?? name, BsdDatabase.Str(t.Node, "description"));
            }
            else if (type == "profile" && BsdDatabase.Str(t.Node, "typeName") == "Abilities")
                AddInfo(unit.UnitAbilities, BsdDatabase.Str(t.Node, "name"), ProfileText(t.Node));
            else if (type == "profile" && BsdDatabase.Str(t.Node, "typeName") != "Unit")
                AddInfo(unit.UnitAbilities, BsdDatabase.Str(l, "name") ?? BsdDatabase.Str(t.Node, "name"), ProfileCharacteristicsText(t.Node));
        }
        foreach (var p in BsdDatabase.Arr(entry, "profiles").Where(p => BsdDatabase.Str(p, "typeName") == "Abilities" && !IsHiddenByDefault(p)))
            AddInfo(unit.UnitAbilities, BsdDatabase.Str(p, "name"), ProfileText(p));

        // Transport profiles are not linked through infoLinks in BSData. Preserve
        // their capacity and restrictions as datasheet info rather than dropping them.
        foreach (var p in BsdDatabase.Arr(entry, "profiles").Where(p => BsdDatabase.Str(p, "typeName") == "Transport" && !IsHiddenByDefault(p)))
            AddInfo(unit.Infos, BsdDatabase.Str(p, "name"), ProfileCharacteristicsText(p));
    }

    /// <summary>
    /// An ability link that a modifier hides unless something is present (a leader attached, an option taken) is not part of the unit
    /// as listed: with nothing selected, "fewer than 1" holds and the link is hidden.
    /// </summary>
    private static bool IsHiddenByDefault(JsonObject node) =>
        BsdDatabase.Arr(node, "modifiers").Any(m => BsdDatabase.Str(m, "field") == "hidden" && m["value"]?.ToString() == "true"
            && (m["conditions"] is not null || m["conditionGroups"] is not null) && Visibility.HoldsWithNothingSelected(m, null, rosterSelections: true) == true);

    private static string? ProfileText(JsonObject profile) =>
        BsdDatabase.Arr(profile, "characteristics").Select(c => BsdDatabase.Str(c, "$text")).FirstOrDefault(t => !string.IsNullOrWhiteSpace(t));

    private static string? ProfileCharacteristicsText(JsonObject profile)
    {
        var values = BsdDatabase.Arr(profile, "characteristics")
            .Select(c => (Name: BsdDatabase.Str(c, "name"), Value: BsdDatabase.Str(c, "$text")))
            .Where(x => !string.IsNullOrWhiteSpace(x.Value))
            .Select(x => string.IsNullOrWhiteSpace(x.Name) ? x.Value! : $"{x.Name}: {x.Value}").ToList();
        return values.Count == 0 ? null : string.Join("; ", values);
    }

    private static void AddInfo(List<UnitInfoSection> list, string? title, string? text)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(text)) return;
        if (list.Any(a => a.Title == title.Trim())) return;
        list.Add(new UnitInfoSection { Title = title.Trim(), Text = text.Trim() });
    }

    private IEnumerable<StatLine> StatLines(JsonObject entry)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var invulnerableSaves = _walker.Profiles(entry, "Invulnerable Save")
            .Select(f => (f.Owner, Value: Characteristics(f.Profile)
                .FirstOrDefault(c => c.Id.Equals("Save", StringComparison.OrdinalIgnoreCase) || c.Id.Equals("Invulnerable Save", StringComparison.OrdinalIgnoreCase))?.Value
                ?? Characteristics(f.Profile).FirstOrDefault()?.Value))
            .Where(x => !string.IsNullOrWhiteSpace(x.Value))
            .ToList();

        foreach (var f in _walker.Profiles(entry, "Unit"))
        {
            var profileName = BsdDatabase.Str(f.Profile, "name") ?? "";
            if (!seen.Add(profileName)) continue;
            var line = new StatLine { StatName = profileName };
            foreach (var c in Characteristics(f.Profile))
            {
                if (c.Id == "Base") continue; // base size: BaseInfo is handled separately
                // The WarOrgan app's datasheet convention is "Sv" (case-sensitive), not BSData's occasional "SV".
                if (c.Id.Equals("SV", StringComparison.OrdinalIgnoreCase)) c.Id = "Sv";
                line.Stats.Add(c);
            }

            // Invulnerable saves are separate BSData profiles, not part of the Unit profile.
            // Attach the value to the statline belonging to the entry that owns the profile link.
            var invul = invulnerableSaves.FirstOrDefault(x => ReferenceEquals(x.Owner, f.Owner)).Value
                ?? InvulnerableSaveValue(f.Owner) ?? InvulnerableSaveValue(entry);
            if (!string.IsNullOrWhiteSpace(invul) && !line.Stats.Any(c => c.Id == "InSv"))
                line.Stats.Add(new Characteristic { Id = "InSv", Value = invul });

            // Feel No Pain is commonly a game-system rule link with its value appended to the displayed name.
            // Keep it in the model's statline as FNP as well as retaining the full rule in CoreAbilities.
            var fnp = FeelNoPainValue(f.Owner) ?? FeelNoPainValue(entry);
            if (!string.IsNullOrWhiteSpace(fnp) && !line.Stats.Any(c => c.Id.Equals("FNP", StringComparison.OrdinalIgnoreCase)))
                line.Stats.Add(new Characteristic { Id = "FNP", Value = fnp });

            yield return line;
        }
    }

    /// <summary>Promote explicit defensive-save abilities to the model statline fields used by datasheet cards.</summary>
    private static void ApplyDefensiveStatValues(Unit unit)
    {
        foreach (var ability in unit.UnitAbilities)
        {
            var title = ability.Title ?? "";
            var text = ability.Text ?? "";
            if (title.Contains("Invulnerable Save", StringComparison.OrdinalIgnoreCase)
                || text.Contains("invulnerable save", StringComparison.OrdinalIgnoreCase))
            {
                var match = Regex.Match(title + " " + text, @"(?<!\d)(\d+\+)");
                if (match.Success)
                    foreach (var line in unit.StatLines.Where(l => !l.Stats.Any(s => s.Id == "InSv")))
                        line.Stats.Add(new Characteristic { Id = "InSv", Value = match.Groups[1].Value });
            }

            if (title.Contains("Feel No Pain", StringComparison.OrdinalIgnoreCase)
                || text.Contains("Feel No Pain", StringComparison.OrdinalIgnoreCase))
            {
                var match = Regex.Match(title + " " + text, @"(?<!\d)(\d+\+)");
                if (match.Success)
                    foreach (var line in unit.StatLines.Where(l => !l.Stats.Any(s => s.Id == "FNP")))
                        line.Stats.Add(new Characteristic { Id = "FNP", Value = match.Groups[1].Value });
            }
        }
    }

    private string? InvulnerableSaveValue(JsonObject owner)
    {
        foreach (var link in BsdDatabase.Arr(owner, "infoLinks"))
        {
            var targetId = BsdDatabase.Str(link, "targetId");
            JsonObject? target = targetId is not null && db.ById.TryGetValue(targetId, out var found) ? found.Node : null;
            var typeName = target is null ? "" : BsdDatabase.Str(target, "typeName") ?? "";
            var name = (BsdDatabase.Str(link, "name") ?? "") + " " + (target is null ? "" : BsdDatabase.Str(target, "name") ?? "");
            if (!name.Contains("Invulnerable Save", StringComparison.OrdinalIgnoreCase)
                && !typeName.Contains("Invulnerable Save", StringComparison.OrdinalIgnoreCase)) continue;

            if (target is not null)
            {
                var profileValue = Characteristics(target)
                    .FirstOrDefault(x => x.Id.Equals("Save", StringComparison.OrdinalIgnoreCase)
                        || x.Id.Equals("Invulnerable Save", StringComparison.OrdinalIgnoreCase))?.Value;
                if (!string.IsNullOrWhiteSpace(profileValue)) return profileValue;
            }

            var description = target is null ? "" : BsdDatabase.Str(target, "description") ?? "";
            var match = Regex.Match(name + " " + description, @"(?<!\d)(\d+\+)");
            if (match.Success) return match.Groups[1].Value;
        }
        return null;
    }

    private string? FeelNoPainValue(JsonObject owner)
    {
        foreach (var link in BsdDatabase.Arr(owner, "infoLinks").Where(l => BsdDatabase.Str(l, "type") == "rule"))
        {
            var targetId = BsdDatabase.Str(link, "targetId");
            if (targetId is null || !db.ById.TryGetValue(targetId, out var target)) continue;
            var ruleName = BsdDatabase.Str(target.Node, "name") ?? BsdDatabase.Str(link, "name") ?? "";
            if (!ruleName.Contains("Feel No Pain", StringComparison.OrdinalIgnoreCase)) continue;

            foreach (var modifier in BsdDatabase.Arr(link, "modifiers"))
                if (BsdDatabase.Str(modifier, "field") == "name"
                    && BsdDatabase.Str(modifier, "type") == "append"
                    && modifier["conditions"] is null && modifier["conditionGroups"] is null
                    && modifier["value"] is { } value)
                {
                    var text = value.ToString().Trim();
                    if (text.Length > 0) return text;
                }

            var displayName = BsdDatabase.Str(link, "name") ?? "";
            if (displayName.StartsWith(ruleName, StringComparison.OrdinalIgnoreCase))
            {
                var suffix = displayName[ruleName.Length..].Trim();
                if (suffix.Length > 0) return suffix;
            }
        }
        return null;
    }

    private IEnumerable<WeaponSet> Weapons(JsonObject entry)
    {
        var sets = new Dictionary<string, WeaponSet>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in _walker.Profiles(entry, "Ranged Weapons", "Melee Weapons"))
        {
            var ownerName = (BsdDatabase.Str(f.Owner, "name") ?? BsdDatabase.Str(f.Profile, "name") ?? "UNKNOWN").Trim();
            var profileName = BsdDatabase.Str(f.Profile, "name") ?? ownerName;
            var chars = Characteristics(f.Profile).ToList();
            var keywords = chars.FirstOrDefault(c => c.Id == "Keywords")?.Value;
            chars.RemoveAll(c => c.Id == "Keywords");
            if (!sets.TryGetValue(ownerName, out var set))
                sets[ownerName] = set = new WeaponSet { Id = ownerName.ToUpperInvariant(), DisplayName = ownerName };
            if (set.Weapons.Any(w => w.DisplayName == profileName)) continue; // same weapon on several models
            set.Weapons.Add(new Weapon
            {
                Id = ownerName.ToLowerInvariant(),
                DisplayName = profileName,
                Keywords = string.IsNullOrWhiteSpace(keywords) ? null : keywords,
                Stats = chars,
            });
        }
        return sets.Values;
    }

    private static IEnumerable<Characteristic> Characteristics(JsonObject profile)
    {
        foreach (var c in BsdDatabase.Arr(profile, "characteristics"))
        {
            var id = BsdDatabase.Str(c, "name");
            var value = BsdDatabase.Str(c, "$text")?.Trim();
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(value)) continue;
            yield return new Characteristic { Id = id, Value = value };
        }
    }
}
