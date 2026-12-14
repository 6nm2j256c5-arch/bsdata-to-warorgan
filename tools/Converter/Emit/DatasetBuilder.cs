using System.Text;
using System.Text.Json.Nodes;
using WarOrgan.Data.BuildDataset.Utils;
using WarOrgan.Data.BuildDataset.Validation;
using WarOrgan.Model.DataSet;
using WarOrgan.Model.Faction;
using WarOrgan.Model.Unit;
using WarOrganConverter.Extract;
using WarOrganConverter.Load;
using WarOrganConverter.Resolve;

namespace WarOrganConverter.Emit;

public sealed record BuildSettings(
    string DataSetId,
    Version Version,
    string OutputPath,
    IReadOnlyList<string> Catalogues,
    string? OfficialStratagemOverlayPath = null, string? MfmOverridesPath = null, string? MfmAllyOverridesPath = null, string? SecondaryMissionsPath = null, bool IncludeArmyRulesFeature = true, bool IncludeExtendedFeatureFlags = false);

public sealed class BuildReport
{
    public List<string> Warnings { get; } = [];
    public List<string> Notes { get; } = [];
    public int Units { get; set; }
    public int Rosters { get; set; }
    public string? ZipPath { get; set; }
}

/// <summary>Stage 8: turns extracted rosters into a DataSetDefinition and rosters, validates them and writes the zip.</summary>
public static class DatasetBuilder
{
    /// <summary>Top-level roster sections; only keywords present in the selected data are emitted.</summary>
    // Epic Hero is a distinct roster section and must precede Character. The client must
    // route Epic Hero units (e.g. Mortarion and Typhus) exclusively to that section while
    // preserving their source Character keyword for rules. Ally-roster provenance takes
    // precedence over these ordinary unit categories in the client.
    private static readonly string[] CategoryOrder =
        ["Epic Hero", "Character", "Battleline", "Infantry", "Swarm", "Beast", "Vehicle", "Dedicated Transport", "Fortification", "Allied Chaos Knights"];

    private static readonly Dictionary<string, (string Main, string Dark)> FactionColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Orks"] = ("#4C7A34", "#2B4A1E"),
        ["Necrons"] = ("#3FA773", "#1E5238"),
    };

    private static readonly (string Main, string Dark)[] FallbackColors =
    [
        ("#5B7DB1", "#2F4568"), ("#B15B5B", "#682F2F"), ("#B1A05B", "#686030"), ("#8A5BB1", "#512F68"),
        ("#5BB1A8", "#2F6862"), ("#B1795B", "#684630"),
    ];

    public static List<BattleSizeDefinition> BattleSizes() =>
    [
        new("Incursion", 1000, 2, 2, 3),
        new("Strike Force", 2000, 3, 4, 3),
        new("Onslaught", 3000, 4, 4, 3),
    ];

    /// <summary>Converts the selected catalogues and returns the validated dataset (before it is written).</summary>
    public static DatasetBuildModel Build(BsdDatabase db, BuildSettings settings, BuildReport report)
    {
        var rules = SourceRules(db);
        var rosters = new List<FactionRoster>();
        var allyUnits = new List<(string Roster, Dictionary<string, List<string>> ByFaction, string? Parent)>();
        var factions = new List<FactionInfo>();
        var primaryCatalogueIds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var (file, root) in SelectCatalogues(db, settings.Catalogues, report))
        {
            var catalogueName = BsdDatabase.Str(root, "name") ?? file;
            var warnings = new List<string>();
            var extracted = RosterExtractor.Extract(db, file, warnings);
            if (extracted.ImportedByFaction is { Count: > 0 } importedAllies)
                foreach (var (keyword, ids) in importedAllies.OrderBy(x => x.Key, StringComparer.Ordinal))
                {
                    var names = ids.Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(id => id, StringComparer.OrdinalIgnoreCase);
                    report.Notes.Add($"{DisplayName(catalogueName)}: {keyword} ally candidates ({ids.Count}): {string.Join(", ", names)}");
                }
            var army = extracted.ArmyRules;
            var roster = new FactionRoster { Name = DisplayName(catalogueName) };
            if (BsdDatabase.Str(root, "id") is { } primaryCatalogueId)
                primaryCatalogueIds[roster.Name] = primaryCatalogueId;
            foreach (var unit in extracted.Units)
            {
                foreach (var set in unit.Weapons)
                    foreach (var w in set.Weapons)
                        w.Keywords = NullIfEmpty(AbilityDefinitions.NormaliseKeywords(w.Keywords));
                roster.Units.Add(unit);
            }
            roster.Detachments.AddRange(extracted.Detachments);
            ApplyDeathGuardArmyListLimits(roster);
            foreach (var id in army.Order())
                if (db.Resolve(id, file) is { } r && BsdDatabase.Str(r.Node, "description") is { } text && !string.IsNullOrWhiteSpace(text))
                    roster.ArmyRules.Add(new UnitInfoSection { Title = BsdDatabase.Str(r.Node, "name")!.Trim(), Text = text.Trim() });
            foreach (var w in warnings) report.Warnings.Add($"{roster.Name}: {w}");
            rosters.Add(roster);
            allyUnits.Add((roster.Name, extracted.ImportedByFaction ?? [], extracted.ParentKeyword));

            var factionInfo = FactionFor(catalogueName, roster);
            // A datasheet with no faction category (some characters) belongs to the roster it is listed in; the builder needs a keyword.
            foreach (var unit in roster.Units.Where(u => u.FactionKeywords.Count == 0))
                unit.FactionKeywords.Add(factionInfo.FactionKeyword);
            factions.Add(factionInfo);
            report.Units += roster.Units.Count;
        }
        if (rosters.Count == 0) throw new InvalidOperationException("No catalogues matched; nothing to convert.");
        var explicitAllyRosterEntries = new List<FactionRosterEntry>();
        if (!string.IsNullOrWhiteSpace(settings.MfmOverridesPath))
        {
            MfmRosterImportApplier.Apply(db, factions, rosters, settings.MfmOverridesPath, report, primaryCatalogueIds);
            if (!string.IsNullOrWhiteSpace(settings.MfmAllyOverridesPath))
                MfmRosterImportApplier.Apply(db, factions, rosters, settings.MfmAllyOverridesPath, report, primaryCatalogueIds);

            MfmOverrideApplier.Apply(rosters, settings.MfmOverridesPath, report);
            if (!string.IsNullOrWhiteSpace(settings.MfmAllyOverridesPath))
                MfmOverrideApplier.Apply(rosters, settings.MfmAllyOverridesPath, report);

            explicitAllyRosterEntries = MaterializeExplicitAlliedRosters(factions, rosters, report);
        }
        else if (!string.IsNullOrWhiteSpace(settings.MfmAllyOverridesPath))
            throw new InvalidOperationException("Ally MFM overrides require the primary faction MFM manifest.");
        AddAllies(factions, rosters, allyUnits, report);
        report.Units = rosters.Sum(r => r.Units.Count);
        report.Rosters = rosters.Count + explicitAllyRosterEntries.Count;
        // Non-primary allies are emitted only in their own roster JSON. Keeping them in
        // the primary Death Guard roster makes clients that group by unit keywords expose
        // allied Character/Vehicle datasheets as ordinary Death Guard choices.
        var allRosters = rosters
            .Concat(explicitAllyRosterEntries.Select(entry => entry.Roster))
            .ToList();
        report.Units = allRosters.Sum(r => r.Units.Count);

        // Keep the accepted card order: M, T, Sv, W, LD, OC, then InSv and FNP.
        StatlineNormalizer.Normalize(allRosters.SelectMany(r => r.Units));

        // These are display-only routes for clients that support the extended shared
        // model. Game keywords remain untouched so rules targeting Character/Vehicle
        // continue to work. Legacy packages omit the new fields at Publish time.
        if (settings.IncludeExtendedFeatureFlags)
            ApplyDeathGuardCategoryOverrides(rosters, explicitAllyRosterEntries);

        var hasUnitCategoryOverrides = allRosters.SelectMany(r => r.Units)
            .Any(unit => !string.IsNullOrWhiteSpace(unit.CategoryOverride));

        var unmatched = new List<string>();
        var definition = new DataSetDefinition
        {
            Features = (settings.IncludeArmyRulesFeature ? DataSetFeatures.ArmyRules : 0)
                       | (rosters.Any(r => r.Detachments.Count > 0) ? DataSetFeatures.Detachments | DataSetFeatures.Dispositions : 0)
                       | (rosters.Any(r => r.Detachments.Any(d => d.Enhancements.Count > 0)) ? DataSetFeatures.Enhancements : 0)
                       | (settings.IncludeExtendedFeatureFlags && rosters.Any(r => r.ArmyListLimits.Count > 0 || r.Detachments.Any(d => d.ArmyListLimits.Count > 0)) ? DataSetFeatures.ArmyListLimits : 0)
                       | (settings.IncludeExtendedFeatureFlags && !string.IsNullOrWhiteSpace(settings.SecondaryMissionsPath) ? DataSetFeatures.SecondaryMissions : 0)
                       | (settings.IncludeExtendedFeatureFlags && hasUnitCategoryOverrides ? DataSetFeatures.UnitCategoryOverrides : 0),
            Factions = factions,
            SecondaryMissions = string.IsNullOrWhiteSpace(settings.SecondaryMissionsPath)
                ? [] : SecondaryMissionDeckLoader.Load(settings.SecondaryMissionsPath),
            BattleSizeDefinitions = BattleSizes(),
            CoreAbilities = AbilityDefinitions.Build(allRosters.SelectMany(r => r.Units).SelectMany(u => u.CoreAbilities), rules, unmatched),
            WeaponAbilities = AbilityDefinitions.Build(
                allRosters.SelectMany(r => r.Units).SelectMany(u => u.Weapons).SelectMany(s => s.Weapons).SelectMany(w => AbilityDefinitions.SplitKeywords(w.Keywords))
                    .Concat(allRosters.SelectMany(r => r.Detachments).SelectMany(d => d.Effects).SelectMany(e => e.WeaponStatAdjustments ?? [])
                        .Where(a => a.TargetStatId == "Keywords").SelectMany(a => AbilityDefinitions.SplitKeywords(a.Value))),
                rules, unmatched),
        };
        if (!settings.IncludeArmyRulesFeature && allRosters.Any(r => r.ArmyRules.Count > 0))
            report.Notes.Add("Army Rule records and full text are preserved in roster JSON; the optional ArmyRules dataset feature flag is disabled for viewer presentation.");
        if (!settings.IncludeExtendedFeatureFlags
            && (allRosters.Any(r => r.ArmyListLimits.Count > 0 || r.Detachments.Any(d => d.ArmyListLimits.Count > 0))
                || !string.IsNullOrWhiteSpace(settings.SecondaryMissionsPath)
                || rosters.Any(r => r.Detachments.Any(d => !string.IsNullOrWhiteSpace(d.Color)))
                || allRosters.SelectMany(r => r.Units).Any(unit => !string.IsNullOrWhiteSpace(unit.CategoryOverride))))
            report.Notes.Add("Legacy WarOrgan package mode is active: extended SecondaryMissions, ArmyListLimits, Detachment.Color and Unit.CategoryOverride fields are omitted from the ZIP because the released client schema may reject unknown JSON members. Use --enable-extended-feature-flags only with a client build that supports the extended schema.");
        foreach (var roster in rosters.Where(r => string.Equals(r.Name, "Death Guard", StringComparison.OrdinalIgnoreCase)))
            DetachmentAccentPalette.Apply(roster.Detachments);
        if (!string.IsNullOrWhiteSpace(settings.OfficialStratagemOverlayPath))
        {
            OfficialStratagemOverlay.Apply(settings.OfficialStratagemOverlayPath, definition, rosters, report);
            if (definition.CoreStratagems.Count > 0 || rosters.Any(r => r.Detachments.Any(d => d.Stratagems.Count > 0)))
                definition.Features |= DataSetFeatures.Stratagems;
        }
        var present = allRosters.SelectMany(r => r.Units)
            .SelectMany(unit => unit.Keywords
                .Append(unit.CategoryOverride)
                .Where(keyword => !string.IsNullOrWhiteSpace(keyword))
                .Select(keyword => keyword!))
            .ToHashSet(StringComparer.Ordinal);
        definition.CategoryKeywords = CategoryOrder.Where(present.Contains).Select(k => new CategoryKeyword(k)).ToList();
        foreach (var t in unmatched.Distinct()) report.Warnings.Add($"no rule text found for ability or keyword '{t}'");

        var info = new DataSetInfo(settings.DataSetId, settings.Version, DataSetInfo.CurrentDataSetFormatVersion, DateTime.UtcNow);
        var rosterEntries = rosters.Select(r => new FactionRosterEntry(r))
            .Concat(explicitAllyRosterEntries)
            .ToList();
        var model = new DatasetBuildModel(info, definition, rosterEntries, []);
        TextCleaner.CleanAll(model);
        return model;
    }

    /// <summary>
    /// Moves explicitly imported allied datasheets into the separate roster required by
    /// WarOrgan's FactionAlly lookup. Prices are applied first while the units are still
    /// in the source faction roster, so the official MFM preflight remains atomic.
    /// </summary>
    public static List<FactionRosterEntry> MaterializeExplicitAlliedRosters(List<FactionInfo> factions, List<FactionRoster> rosters, BuildReport report)
    {
        var plans = new List<(FactionInfo Faction, FactionAlly Ally, FactionRoster Source, List<Unit> Units, string RosterName)>();
        var plannedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Validate every alias before creating any output entry. Non-primary allies
        // must not remain in the main faction roster: clients may otherwise expose them
        // under ordinary categories such as Character or Vehicle.
        foreach (var faction in factions.ToList())
        foreach (var ally in faction.Allies ?? [])
        {
            if (ally.IsIncludedInPrimaryRoster)
                continue;

            var unitIds = (ally.UnitIncludeRules ?? [])
                .SelectMany(rule => rule.AffectedUnitsFilter ?? [])
                .Distinct(StringComparer.Ordinal)
                .ToHashSet(StringComparer.Ordinal);
            if (unitIds.Count == 0)
                continue;

            var sourceRosters = rosters.Where(r => r.Name == faction.Name).ToList();
            if (sourceRosters.Count != 1)
                throw new InvalidDataException($"Explicit ally '{ally.FactionKeyword}' requires exactly one source roster '{faction.Name}', found {sourceRosters.Count}.");

            var sourceRoster = sourceRosters[0];
            var selected = sourceRoster.Units.Where(u => unitIds.Contains(u.Id)).ToList();
            if (selected.Count != unitIds.Count)
            {
                var found = selected.Select(u => u.Id).ToHashSet(StringComparer.Ordinal);
                var missing = unitIds.Where(id => !found.Contains(id));
                throw new InvalidDataException($"Explicit ally '{ally.FactionKeyword}' has missing imported unit IDs: {string.Join(", ", missing)}.");
            }

            var wrongFaction = selected.Where(u => !u.FactionKeywords.Contains(ally.FactionKeyword, StringComparer.Ordinal)).ToList();
            if (wrongFaction.Count > 0)
                throw new InvalidDataException($"Explicit ally '{ally.FactionKeyword}' contains units without the matching faction keyword: {string.Join(", ", wrongFaction.Select(u => u.DisplayName ?? u.Id))}.");

            var existingFaction = factions.SingleOrDefault(f => string.Equals(f.FactionKeyword, ally.FactionKeyword, StringComparison.Ordinal));
            var rosterName = existingFaction?.Name ?? ally.FactionKeyword;
            if (existingFaction is not null && rosters.Any(r => r.Name == rosterName))
                continue; // A real faction roster already supplies the required filename.

            if (rosters.Any(r => string.Equals(r.Name, rosterName, StringComparison.OrdinalIgnoreCase))
                || !plannedNames.Add(rosterName))
                throw new InvalidDataException($"Explicit ally roster alias '{rosterName}.json' conflicts with an existing or planned roster name.");

            plans.Add((faction, ally, sourceRoster, selected, rosterName));
        }

        var entries = new List<FactionRosterEntry>();
        foreach (var plan in plans)
        {
            // The imported keyword was temporarily added to the primary faction so the
            // pre-materialization dataset could validate. Keep it restricted to the allowed
            // detachment, then remove the ally datasheets from the primary roster. The
            // separate FactionAlly JSON alias is their sole selectable roster source.
            if (plan.Ally.AllowedDetachments is { Count: > 0 }
                && !plan.Source.Units.Any(u => !plan.Units.Contains(u)
                    && u.FactionKeywords.Contains(plan.Ally.FactionKeyword, StringComparer.Ordinal))
                && plan.Faction.AdditionalFactionKeywords is { } extraKeywords)
            {
                extraKeywords.RemoveAll(k => string.Equals(k, plan.Ally.FactionKeyword, StringComparison.Ordinal));
                if (extraKeywords.Count == 0)
                    plan.Faction.AdditionalFactionKeywords = null;
            }

            var allyRoster = new FactionRoster
            {
                Name = plan.Faction.Name,
                Units = plan.Units.ToList()
            };
            entries.Add(new FactionRosterEntry(allyRoster, _ => $"{plan.RosterName}.json"));
            var removed = plan.Source.Units.RemoveAll(unit => plan.Units.Contains(unit));
            if (removed != plan.Units.Count)
                throw new InvalidDataException($"Explicit ally '{plan.Ally.FactionKeyword}' changed during materialization; expected to move {plan.Units.Count} units, removed {removed}.");
            report.Notes.Add($"Created allied roster '{plan.RosterName}.json' with {allyRoster.Units.Count} explicitly permitted unit(s) for '{plan.Faction.Name}'; removed these units from the primary roster to prevent category leakage.");
        }

        return entries;
    }

    /// <summary>
    /// A faction that imports units of another faction gets that faction as an ally, when the ally's roster is part of the dataset.
    /// The units it may take are listed in an include rule when they are not the whole roster of the ally.
    /// </summary>
    private static void AddAllies(List<FactionInfo> factions, List<FactionRoster> rosters, List<(string Roster, Dictionary<string, List<string>> ByFaction, string? Parent)> imports, BuildReport report)
    {
        foreach (var (rosterName, byFaction, parentKeyword) in imports)
        {
            var faction = factions.First(f => f.Name == rosterName);
            // A unit the catalogue links itself but that belongs to another faction of the dataset (only that faction's keyword) is an allied unit too.
            var own = rosters.First(r => r.Name == rosterName);
            var otherKeywords = factions.Where(f => f != faction).Select(f => f.FactionKeyword).ToHashSet(StringComparer.Ordinal);
            var foreign = own.Units.Where(u => u.FactionKeywords.Count > 0 && !u.FactionKeywords.Contains(faction.FactionKeyword) && u.FactionKeywords.All(otherKeywords.Contains)).ToList();
            foreach (var u in foreign)
            {
                own.Units.Remove(u);
                var key = u.FactionKeywords[0];
                if (!byFaction.TryGetValue(key, out var list)) byFaction[key] = list = [];
                list.Add(u.Id);
            }
            if (foreign.Count > 0) faction.AdditionalFactionKeywords = faction.AdditionalFactionKeywords?.Where(k => !otherKeywords.Contains(k)).ToList() is { Count: > 0 } kept ? kept : null;
            foreach (var (keyword, ids) in byFaction.OrderBy(kv => kv.Key, StringComparer.Ordinal))
            {
                // Explicit ally imports (for example Plague Legions) already carry their own
                // allowed-detachment and unit-include rules. Do not try to resolve them as a
                // separate catalogue faction or emit a misleading "unknown allied faction" error.
                if (faction.Allies?.Any(a => string.Equals(a.FactionKeyword, keyword, StringComparison.Ordinal)) == true)
                    continue;

                var allyFaction = factions.FirstOrDefault(f => f.FactionKeyword == keyword && f != faction);
                if (allyFaction is null)
                {
                    report.Warnings.Add($"{rosterName}: {ids.Count} units of '{keyword}' are imported; that faction is not part of this dataset, so they are left out (add its catalogue to include them)");
                    continue;
                }
                var allyRoster = rosters.First(r => r.Name == allyFaction.Name);
                var allowed = ids.Where(id => allyRoster.Units.Any(u => u.Id == id)).Distinct().ToList();
                if (allowed.Count == 0) continue;
                // The parent faction of a sub-faction (a chapter of the parent army) is part of its own roster.
                var ally = new FactionAlly { FactionKeyword = keyword, IsIncludedInPrimaryRoster = keyword == parentKeyword };
                if (allowed.Count < allyRoster.Units.Count)
                    ally.UnitIncludeRules = [new UnitIncludeRule { AffectedUnitsFilter = allowed }];
                (faction.Allies ??= []).Add(ally);
            }
        }
    }


    /// <summary>
    /// Applies presentation-only category routes for the Death Guard roster and its
    /// separate Chaos Knights ally roster. This never changes the underlying game keywords.
    /// </summary>
    public static void ApplyDeathGuardCategoryOverrides(
        List<FactionRoster> rosters,
        List<FactionRosterEntry> explicitAllyRosterEntries)
    {
        var deathGuard = rosters.SingleOrDefault(roster =>
            string.Equals(roster.Name, "Death Guard", StringComparison.OrdinalIgnoreCase));
        if (deathGuard is not null)
        {
            SetCategoryOverride(deathGuard, "Mortarion", "Epic Hero");
            SetCategoryOverride(deathGuard, "Typhus", "Epic Hero");
            SetCategoryOverride(deathGuard, "Chaos Spawn", "Beast");
            SetCategoryOverride(deathGuard, "Chaos Rhino", "Dedicated Transport");
        }

        // Route Chaos Knights by the output roster's identity, not by Character or
        // Vehicle keywords. Depending on the import manifest, the ally can be represented
        // as a registered source roster or as a separately materialised alias file.
        foreach (var roster in rosters.Where(roster =>
                     string.Equals(roster.Name, "Chaos Knights", StringComparison.OrdinalIgnoreCase)))
            SetAlliedChaosKnightCategories(roster.Units);

        // Retain support for a separately materialised alias roster if the source
        // configuration changes in the future.
        foreach (var entry in explicitAllyRosterEntries.Where(entry =>
                     string.Equals(
                         entry.NameOverride?.Invoke(entry.Roster) ?? $"{entry.Roster.Name}.json",
                         "Chaos Knights.json",
                         StringComparison.OrdinalIgnoreCase)))
            SetAlliedChaosKnightCategories(entry.Roster.Units);
    }

    private static void SetAlliedChaosKnightCategories(IEnumerable<Unit> units)
    {
        foreach (var unit in units)
        {
            if (!unit.FactionKeywords.Contains("Chaos Knights", StringComparer.Ordinal))
                throw new InvalidDataException(
                    $"Chaos Knights ally roster unit '{unit.DisplayName ?? unit.Id}' is missing the Chaos Knights faction keyword.");
            unit.CategoryOverride = "Allied Chaos Knights";
        }
    }

    private static void SetCategoryOverride(FactionRoster roster, string displayName, string category)
    {
        var matches = roster.Units.Where(unit =>
            string.Equals(unit.DisplayName ?? unit.Id, displayName, StringComparison.OrdinalIgnoreCase)).ToList();
        if (matches.Count != 1)
            throw new InvalidDataException(
                $"Death Guard category override expects exactly one '{displayName}' datasheet, found {matches.Count}.");
        matches[0].CategoryOverride = category;
    }

    /// <summary>
    /// Encodes the Death Guard Poxwalkers unit-count rule in the shared dataset model.
    /// The app must still enforce these limits when editing an army list.
    /// </summary>
    public static void ApplyDeathGuardArmyListLimits(FactionRoster roster)
    {
        if (!string.Equals(roster.Name, "Death Guard", StringComparison.OrdinalIgnoreCase)) return;
        const string poxwalkersId = "POXWALKERS";
        if (!roster.Units.Any(u => string.Equals(u.Id, poxwalkersId, StringComparison.Ordinal)))
            throw new InvalidDataException("Death Guard roster is missing the POXWALKERS unit required by the army-list limit.");

        roster.ArmyListLimits.RemoveAll(x => x.UnitId == poxwalkersId);
        roster.ArmyListLimits.Add(new ArmyListLimit
        {
            UnitId = poxwalkersId,
            MaxUnits = 3,
            Description = "Death Guard armies may include no more than three Poxwalkers units."
        });

        var shamblerot = roster.Detachments.SingleOrDefault(d =>
            string.Equals(d.Name, "Shamblerot Vectorium", StringComparison.OrdinalIgnoreCase));
        if (shamblerot is null)
            throw new InvalidDataException("Death Guard roster is missing the Shamblerot Vectorium detachment required for the Poxwalkers limit override.");

        shamblerot.ArmyListLimits.RemoveAll(x => x.UnitId == poxwalkersId);
        shamblerot.ArmyListLimits.Add(new ArmyListLimit
        {
            UnitId = poxwalkersId,
            MaxUnits = 6,
            Description = "Shamblerot Vectorium increases the Poxwalkers limit to six units."
        });
    }

    /// <summary>Runs the builder's validation; throws when the dataset is not valid.</summary>
    public static void Validate(DatasetBuildModel model) => model.Validate();

    /// <summary>Writes the zip (and a README with the provenance notice) into the output folder.</summary>
    public static string Publish(DatasetBuildModel model, BuildSettings settings, string sourceDescription)
    {
        if (!settings.IncludeExtendedFeatureFlags)
            RemoveExtendedFieldsForLegacyClient(model);

        var output = settings.OutputPath.EnsureDirectoryExists();
        var readme = Path.Combine(output, "README.md");
        File.WriteAllText(readme, ReadmeText(model, sourceDescription), new UTF8Encoding(false));
        model.WithAdditionalFiles(readme).PublishToZipArchive(output);
        return Path.Combine(output, $"{model.Info.Id}.zip");
    }

    /// <summary>
    /// The released WarOrgan client may use strict JSON member validation and the original
    /// DataSetFeatures enum. Remove fields introduced only by the extended shared-model PR
    /// unless the caller explicitly targets a client that has adopted that schema.
    /// </summary>
    private static void RemoveExtendedFieldsForLegacyClient(DatasetBuildModel model)
    {
        // The records were validated before Publish; nulls are omitted by the shared serializer.
        model.Definition.Features &= ~(
            DataSetFeatures.SecondaryMissions
            | DataSetFeatures.ArmyListLimits
            | DataSetFeatures.UnitCategoryOverrides);
        model.Definition.SecondaryMissions = null!;
        foreach (var entry in model.Rosters)
        {
            var roster = entry.Roster;
            roster.ArmyListLimits = null!;
            foreach (var unit in roster.Units)
                unit.CategoryOverride = null;
            foreach (var detachment in roster.Detachments)
            {
                detachment.Color = null;
                detachment.ArmyListLimits = null!;
            }
        }

        // CategoryKeywords is an existing legacy property. Remove display-only keys
        // that are no longer backed by ordinary game keywords after stripping overrides.
        var rulesKeywords = model.Rosters
            .SelectMany(entry => entry.Roster.Units)
            .SelectMany(unit => unit.Keywords.Concat(
                unit.UnitComposition.ModelCompositions.SelectMany(modelComposition => modelComposition.Keywords)))
            .ToHashSet(StringComparer.Ordinal);
        model.Definition.CategoryKeywords.RemoveAll(category => !rulesKeywords.Contains(category.Keyword));
    }

    private static string ReadmeText(DatasetBuildModel model, string source)
    {
        return $"""
            # {model.Info.Id}

            Generated by bsdata-to-warorgan on {DateTime.UtcNow:yyyy-MM-dd} from {source}.

            This dataset contains game content converted from community BattleScribe (BSData) catalogues.
            It was generated for personal use on the machine of whoever ran the converter. The game content belongs to
            its rights holders and the catalogues to their authors; do not publish or redistribute this file.
            Not affiliated with or endorsed by WarOrgan, BSData or any games publisher.
            """;
    }

    /// <summary>Catalogues that are another game's armies (titans); converting all catalogues skips them, naming one converts it anyway.</summary>
    private static bool NotSupportedByDefault(string name) => name.Contains("Titanicus", StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<(string File, JsonObject Root)> SelectCatalogues(BsdDatabase db, IReadOnlyList<string> wanted, BuildReport report)
    {
        foreach (var (file, root) in db.Roots)
        {
            if (BsdDatabase.Str(root, "type") == "gameSystem" || Scope.IsExcludedFile(file)) continue;
            if (root["library"] is JsonValue v && v.TryGetValue<bool>(out var lib) && lib) continue;
            var name = BsdDatabase.Str(root, "name") ?? file;
            if (wanted.Count == 0 && NotSupportedByDefault(name))
            {
                report.Notes.Add($"{name} is not converted unless you name it with --faction (a separate game's army; its datasheets are not validated).");
                continue;
            }
            if (wanted.Count > 0 && !wanted.Any(w => w.Equals(name, StringComparison.OrdinalIgnoreCase) || w.Equals(DisplayName(name), StringComparison.OrdinalIgnoreCase)
                                                    || w.Equals(Path.GetFileNameWithoutExtension(file), StringComparison.OrdinalIgnoreCase)
                                                    || w.Equals(Path.GetFileName(file), StringComparison.OrdinalIgnoreCase)))
                continue;
            yield return (file, root);
        }
    }

    /// <summary>Shared rules of the game system(s): name to description.</summary>
    private static Dictionary<string, string> SourceRules(BsdDatabase db)
    {
        var rules = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var root in db.Roots.Values.Where(r => BsdDatabase.Str(r, "type") == "gameSystem"))
            foreach (var r in BsdDatabase.Arr(root, "sharedRules"))
                if (BsdDatabase.Str(r, "name")?.Trim() is { Length: > 0 } name)
                    rules.TryAdd(name, BsdDatabase.Str(r, "description") ?? "");

        // BSData also stores weapon-specific and datasheet-local rules on selection entries,
        // not only in the game-system sharedRules table (e.g. the Plaguebearers' Doomsday bell).
        foreach (var root in db.Roots.Values)
            foreach (var owner in DescendantObjects(root))
                foreach (var rule in BsdDatabase.Arr(owner, "rules"))
                    if (BsdDatabase.Str(rule, "name")?.Trim() is { Length: > 0 } name
                        && BsdDatabase.Str(rule, "description") is { Length: > 0 } description)
                        rules.TryAdd(name, description.Trim());

        // Invulnerable Save is a standard WarOrgan CoreAbility generated from the
        // Inv characteristic; BSData does not publish it as a separate shared rule.
        rules.TryAdd("Invulnerable Save",
            "This unit has an invulnerable save; see its datasheet for the value.");

        return rules;
    }

    private static IEnumerable<JsonObject> DescendantObjects(JsonNode? node)
    {
        if (node is JsonObject obj)
        {
            yield return obj;
            foreach (var child in obj.Select(pair => pair.Value))
                foreach (var descendant in DescendantObjects(child))
                    yield return descendant;
        }
        else if (node is JsonArray array)
        {
            foreach (var child in array)
                foreach (var descendant in DescendantObjects(child))
                    yield return descendant;
        }
    }

    /// <summary>"Xenos - Orks" becomes "Orks".</summary>
    public static string DisplayName(string catalogueName)
    {
        var i = catalogueName.LastIndexOf(" - ", StringComparison.Ordinal);
        return (i >= 0 ? catalogueName[(i + 3)..] : catalogueName).Trim();
    }

    private static FactionInfo FactionFor(string catalogueName, FactionRoster roster)
    {
        var i = catalogueName.LastIndexOf(" - ", StringComparison.Ordinal);
        var keyword = roster.Units.SelectMany(u => u.FactionKeywords).Contains(roster.Name)
            ? roster.Name
            : roster.Units.SelectMany(u => u.FactionKeywords).GroupBy(k => k).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault() ?? roster.Name;
        var (main, dark) = FactionColors.TryGetValue(roster.Name, out var c) ? c : FallbackColors[roster.Name.Sum(ch => (int)ch) % FallbackColors.Length];
        // Units that carry only another faction keyword (for example an allied army's units a catalogue lists itself) need that keyword
        // listed, or the builder reports them as unobtainable.
        var extra = roster.Units.Where(u => !u.FactionKeywords.Contains(keyword)).SelectMany(u => u.FactionKeywords).Distinct().ToList();
        return new FactionInfo
        {
            Name = roster.Name,
            FactionKeyword = keyword,
            AdditionalFactionKeywords = extra.Count > 0 ? extra : null,
            Category = i >= 0 ? catalogueName[..i].Trim() : "Other",
            MainColor = main,
            DarkColor = dark,
        };
    }

    private static string? NullIfEmpty(string s) => s.Length == 0 ? null : s;
}
