using System.Text.Json.Nodes;
using WarOrgan.Model.Unit;
using WarOrganConverter.Emit;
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

    public Unit Extract(ResolvedUnit resolved, ISet<string> armyRuleIds, List<string> warnings, string? primaryCatalogueId = null)
    {
        var entry = resolved.Entry;
        var name = BsdDatabase.Str(entry, "name") ?? "UNKNOWN";
        var unit = new Unit { Id = name.ToUpperInvariant(), DisplayName = name };
        unit.StatLines.AddRange(StatLines(entry));
        unit.Weapons.AddRange(Weapons(entry));
        Keywords(entry, unit);
        Abilities(entry, unit, armyRuleIds);
        var comp = new CompositionExtractor(db).Extract(entry, warnings);
        unit.UnitComposition.ModelCompositions.AddRange(comp.Models);
        new WargearExtractor(db).Apply(unit, entry, comp, warnings);
        VariantMerger.Merge(unit, comp, warnings);
        var pts = new PointsExtractor().Extract(entry, name, comp.MinModels, comp.MaxModels, PointsContext(entry, comp, name, warnings, primaryCatalogueId));
        unit.Points.AddRange(pts.Points);
        foreach (var u in pts.Unsupported) warnings.Add($"{name}: points: unsupported {u}");
        // A statline no model refers to would be rejected by the builder; show it on the datasheet anyway.
        foreach (var line in unit.StatLines.Where(l => !unit.UnitComposition.ModelCompositions.Any(m => m.StatlineRef == l.StatName)))
            line.Features |= StatFeature.AlwaysShow;
        if (unit.StatLines.Count == 0) warnings.Add($"{name}: no unit profile found");
        return unit;
    }

    /// <summary>Per-model cost (when the unit entry has none) and the names that stand for "all models" of a one-model-type unit.</summary>
    private PointsExtractor.Context PointsContext(JsonObject unitEntry, CompositionExtractor.Result comp, string unitName, List<string> warnings, string? primaryCatalogueId)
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
        return new PointsExtractor.Context(id => db.Name(id, db.OwnerOf(unitEntry)), whole, perModel, primaryCatalogueId);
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
                if (BsdDatabase.Str(l, "targetId") is { } t && db.Resolve(t, node) is { } target) Visit(target.Node);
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
            var name = db.Name(BsdDatabase.Str(l, "targetId"), db.OwnerOf(entry))?.Trim();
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
        // WarOrgan stores baseline game-system rules as CoreAbilities. BSData may
        // attach these links either to the datasheet or directly to a model/group.
        // Include model and group holders so model-level rules such as Feel No Pain
        // are not lost when the datasheet is flattened into one WarOrgan unit card.
        var ruleHolders = _walker.Entries(entry)
            .Where(holder => ReferenceEquals(holder, entry)
                || BsdDatabase.Str(holder, "type") is "model" or "selectionEntryGroup");

        foreach (var holder in ruleHolders)
        foreach (var l in BsdDatabase.Arr(holder, "infoLinks"))
        {
            var tid = BsdDatabase.Str(l, "targetId");
            if (tid is null || db.Resolve(tid, holder) is not { } t) continue;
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
        }

        // Ability profiles can likewise belong to an individual model or model group.
        foreach (var found in _walker.Profiles(entry, "Abilities"))
            if (!IsHiddenByDefault(found.Profile))
                AddInfo(unit.UnitAbilities, BsdDatabase.Str(found.Profile, "name"), ProfileText(found.Profile));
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

    private static void AddInfo(List<UnitInfoSection> list, string? title, string? text)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(text)) return;
        if (list.Any(a => a.Title == title.Trim())) return;
        list.Add(new UnitInfoSection { Title = title.Trim(), Text = text.Trim() });
    }

    private IEnumerable<StatLine> StatLines(JsonObject entry)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var f in _walker.Profiles(entry, "Unit"))
        {
            var profileName = BsdDatabase.Str(f.Profile, "name") ?? "";
            // Blank-named Unit profiles are not usable WarOrgan statlines. In the previous
            // build they were retained and later filled with synthetic Inv/FNP placeholders,
            // producing an extra empty row on every unit card.
            if (string.IsNullOrWhiteSpace(profileName) || !seen.Add(profileName))
                continue;

            var characteristics = Characteristics(f.Profile)
                .Where(c => !string.Equals(c.Id, "Base", StringComparison.OrdinalIgnoreCase))
                .ToList();

            // BSData calls the source field "InSv"; standard WarOrgan JSON calls it "Inv".
            // Keep the invulnerable save in the model's actual statline, immediately after Sv.
            var sourceInvulnerable = characteristics.FirstOrDefault(c =>
                string.Equals(c.Id, "InSv", StringComparison.OrdinalIgnoreCase));
            characteristics.RemoveAll(c =>
                string.Equals(c.Id, "InSv", StringComparison.OrdinalIgnoreCase));

            if (sourceInvulnerable is not null && IsUsableInvulnerableValue(sourceInvulnerable.Value)
                && !characteristics.Any(c => string.Equals(c.Id, "Inv", StringComparison.OrdinalIgnoreCase)))
            {
                characteristics.Add(new Characteristic { Id = "Inv", Value = sourceInvulnerable.Value });
            }

            var statOrder = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["M"] = 0, ["T"] = 1, ["Sv"] = 2, ["Inv"] = 3,
                ["W"] = 4, ["LD"] = 5, ["OC"] = 6,
            };
            var ordered = characteristics
                .Select((stat, index) => (stat, index))
                .OrderBy(item => statOrder.TryGetValue(item.stat.Id ?? string.Empty, out var order)
                    ? order
                    : int.MaxValue)
                .ThenBy(item => item.index)
                .Select(item => item.stat);

            var line = new StatLine { StatName = profileName };
            line.Stats.AddRange(ordered);
            yield return line;
        }
    }

    private static bool IsUsableInvulnerableValue(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value != "-" && value != "—";

    private IEnumerable<WeaponSet> Weapons(JsonObject entry)
    {
        // A separate WeaponSet for every option creates an empty heading for every
        // unselected option in the saved-roster viewer. Keep profiles in two stable
        // presentation groups instead; WarOrgan filters the profiles within each
        // group using the selected wargear IDs.
        var ranged = new WeaponSet { Id = "RANGED WEAPONS", DisplayName = "Ranged Weapons" };
        var melee = new WeaponSet { Id = "MELEE WEAPONS", DisplayName = "Melee Weapons" };
        var seenProfiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var f in _walker.Profiles(entry, "Ranged Weapons", "Melee Weapons"))
        {
            var ownerName = (BsdDatabase.Str(f.Owner, "name") ?? BsdDatabase.Str(f.Profile, "name") ?? "UNKNOWN").Trim();
            var profileName = BsdDatabase.Str(f.Profile, "name") ?? ownerName;
            var chars = Characteristics(f.Profile).ToList();
            var keywords = chars.FirstOrDefault(c => c.Id == "Keywords")?.Value;
            chars.RemoveAll(c => c.Id == "Keywords");
            if (chars.Count == 0) continue;

            var normalisedKeywords = AbilityDefinitions.NormaliseKeywords(keywords);
            var range = chars.FirstOrDefault(c => c.Id == "Range")?.Value;
            // Exactly two presentation groups. Range is authoritative when present;
            // BSData's profile type is the explicit fallback for malformed/incomplete profiles.
            var isMelee = string.Equals(range, "Melee", StringComparison.OrdinalIgnoreCase)
                || (string.IsNullOrWhiteSpace(range)
                    && string.Equals(BsdDatabase.Str(f.Profile, "typeName"), "Melee Weapons", StringComparison.OrdinalIgnoreCase));
            var set = isMelee ? melee : ranged;
            var profileKey = ownerName.ToLowerInvariant() + "|" + profileName;
            if (!seenProfiles.Add(profileKey)) continue; // same profile can be linked under both ranged and melee entry groups

            set.Weapons.Add(new Weapon
            {
                // Keep the option/profile key stable: WargearDefinition.GrantsWeapons
                // and ModelWargear.InitialWargear/Options resolve against this ID.
                Id = ownerName.ToLowerInvariant(),
                DisplayName = profileName,
                Keywords = normalisedKeywords.Length == 0 ? null : normalisedKeywords,
                Stats = chars,
            });
        }

        if (ranged.Weapons.Count > 0) yield return ranged;
        if (melee.Weapons.Count > 0) yield return melee;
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
