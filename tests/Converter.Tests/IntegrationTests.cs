using WarOrgan.Model.Unit;
using WarOrganConverter.Extract;
using WarOrganConverter.Load;
using WarOrganConverter.Resolve;

namespace Converter.Tests;

/// <summary>
/// Runs only when BSDATA_SRC points at a local checkout of a BSData repository; otherwise the tests are skipped.
/// They hold the checks that were first done by hand on the real data: structural invariants that should keep
/// holding when the BSData repository is updated. They do not pin exact counts, which drift with the data.
/// </summary>
public class IntegrationFactAttribute : FactAttribute
{
    public IntegrationFactAttribute()
    {
        if (string.IsNullOrEmpty(IntegrationTests.Source))
            Skip = "Set BSDATA_SRC to a BSData checkout to run the integration tests.";
    }
}

public class IntegrationTests
{
    public static string? Source => Environment.GetEnvironmentVariable("BSDATA_SRC");

    private static readonly Lazy<BsdDatabase> Database = new(() => BsdDatabase.Load(Source!));

    /// <summary>Catalogues checked by hand in the app.</summary>
    public static IEnumerable<object[]> Factions =>
        [["Orks.json"], ["Necrons.json"]];

    /// <summary>Every catalogue that converts and passes the builder's validation: all invariants below hold for each of them.</summary>
    public static IEnumerable<object[]> AllFactions =>
        Factions.Concat([["T'au Empire.json"], ["Leagues of Votann.json"], ["Imperium - Grey Knights.json"],
         ["Imperium - Adepta Sororitas.json"], ["Aeldari - Craftworlds.json"], ["Aeldari - Drukhari.json"], ["Tyranids.json"],
         ["Imperium - Adeptus Custodes.json"], ["Imperium - Adeptus Mechanicus.json"],
         ["Imperium - Imperial Knights.json"], ["Imperium - Agents of the Imperium.json"], ["Chaos - Chaos Space Marines.json"], ["Chaos - Death Guard.json"],
         ["Chaos - Emperor's Children.json"], ["Chaos - Thousand Sons.json"], ["Chaos - World Eaters.json"], ["Chaos - Chaos Daemons.json"], ["Chaos - Chaos Knights.json"], ["Imperium - Astra Militarum.json"], ["Genestealer Cults.json"],
         ["Imperium - Space Marines.json"], ["Imperium - Ultramarines.json"], ["Imperium - Blood Angels.json"], ["Imperium - Dark Angels.json"], ["Imperium - Space Wolves.json"], ["Imperium - Deathwatch.json"], ["Imperium - Black Templars.json"], ["Imperium - Imperial Fists.json"], ["Imperium - Iron Hands.json"], ["Imperium - Raven Guard.json"], ["Imperium - Salamanders.json"], ["Imperium - White Scars.json"]]);

    private static (List<Unit> Units, List<string> Warnings) ExtractAll(string file)
    {
        var warnings = new List<string>();
        return (RosterExtractor.Extract(Database.Value, file, warnings).Units, warnings);
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "bsdata-to-warorgan.slnx")))
                return directory.FullName;
        throw new DirectoryNotFoundException("Could not locate bsdata-to-warorgan.slnx from the integration-test assembly directory.");
    }

    [IntegrationFact]
    public void Every_catalogue_loads_and_resolves_a_roster()
    {
        var db = Database.Value;
        var resolver = new RosterResolver(db);
        foreach (var (file, root) in db.Roots.Where(kv => BsdDatabase.Str(kv.Value, "type") != "gameSystem" && !Scope.IsExcludedFile(kv.Key)))
            Assert.NotNull(resolver.Resolve(file));
    }

    [IntegrationFact]
    public void Extended_Death_Guard_dataset_emits_all_category_routes_and_the_feature_flag()
    {
        var root = FindRepositoryRoot();
        var primaryOverrides = Path.Combine(root, "tools/Converter/Overrides/MFM-2026-12-09-v1.7.json");
        var allyOverrides = Path.Combine(root, "tools/Converter/Overrides/MFM-Chaos-Knights-Allies-2026-12-09-v1.7.json");
        var missionDeck = Path.Combine(root, "data/secondary/mission-deck-2026-27.json");
        Assert.True(File.Exists(primaryOverrides));
        Assert.True(File.Exists(allyOverrides));
        Assert.True(File.Exists(missionDeck));

        var settings = new WarOrganConverter.Emit.BuildSettings(
            "Death Guard extended-category integration",
            new Version(1, 7, 2, 0),
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")),
            ["Death Guard"],
            MfmOverridesPath: primaryOverrides,
            MfmAllyOverridesPath: allyOverrides,
            SecondaryMissionsPath: missionDeck,
            IncludeArmyRulesFeature: false,
            IncludeExtendedFeatureFlags: true);
        var model = WarOrganConverter.Emit.DatasetBuilder.Build(Database.Value, settings, new WarOrganConverter.Emit.BuildReport());
        WarOrganConverter.Emit.DatasetBuilder.Validate(model);

        Assert.True(model.Definition.Features.HasFlag(WarOrgan.Model.DataSet.DataSetFeatures.UnitCategoryOverrides));
        Assert.True(model.Definition.Features.HasFlag(WarOrgan.Model.DataSet.DataSetFeatures.SecondaryMissions));
        Assert.Equal(18, model.Definition.SecondaryMissions.Count);
        Assert.Equal("Allied Chaos Knights", model.Definition.CategoryKeywords.Last().Keyword);

        var primary = model.Rosters.Single(entry =>
            (entry.NameOverride?.Invoke(entry.Roster) ?? $"{entry.Roster.Name}.json") == "Death Guard.json").Roster;
        var knights = model.Rosters.Single(entry =>
            (entry.NameOverride?.Invoke(entry.Roster) ?? $"{entry.Roster.Name}.json") == "Chaos Knights.json").Roster;
        Assert.Equal(20, knights.Units.Count);
        Assert.All(knights.Units, unit => Assert.Equal("Allied Chaos Knights", unit.CategoryOverride));
        Assert.Equal("Epic Hero", primary.Units.Single(unit => unit.DisplayName == "Mortarion").CategoryOverride);
        Assert.Equal("Epic Hero", primary.Units.Single(unit => unit.DisplayName == "Typhus").CategoryOverride);
        Assert.Equal("Beast", primary.Units.Single(unit => unit.DisplayName == "Chaos Spawn").CategoryOverride);
        Assert.Equal("Dedicated Transport", primary.Units.Single(unit => unit.DisplayName == "Chaos Rhino").CategoryOverride);

        // Validate the actual extended ZIP serialization as well as the in-memory model.
        var publishedZip = WarOrganConverter.Emit.DatasetBuilder.Publish(
            model, settings, "Pinned BSData extended category integration");
        using var archive = System.IO.Compression.ZipFile.OpenRead(publishedZip);
        using var definitionStream = archive.GetEntry("DataSetDefinition.json")!.Open();
        using var definitionJson = System.Text.Json.JsonDocument.Parse(definitionStream);
        var definition = definitionJson.RootElement;
        var features = definition.GetProperty("Features").GetString()!;
        Assert.Contains("UnitCategoryOverrides", features);
        Assert.Contains("SecondaryMissions", features);
        Assert.Equal(18, definition.GetProperty("SecondaryMissions").GetArrayLength());
        Assert.Contains(
            "Allied Chaos Knights",
            definition.GetProperty("CategoryKeywords").EnumerateArray()
                .Select(category => category.GetProperty("Keyword").GetString()));

        using var serializedKnightsStream = archive.GetEntry("Chaos Knights.json")!.Open();
        using var serializedKnights = System.Text.Json.JsonDocument.Parse(serializedKnightsStream);
        var serializedKnightUnits = serializedKnights.RootElement.GetProperty("Units").EnumerateArray().ToList();
        Assert.Equal(20, serializedKnightUnits.Count);
        Assert.All(serializedKnightUnits, unit =>
            Assert.Equal("Allied Chaos Knights", unit.GetProperty("CategoryOverride").GetString()));

        using var serializedPrimaryStream = archive.GetEntry("Death Guard.json")!.Open();
        using var serializedPrimary = System.Text.Json.JsonDocument.Parse(serializedPrimaryStream);
        var serializedPrimaryUnits = serializedPrimary.RootElement.GetProperty("Units").EnumerateArray().ToList();
        string? Route(string unitName) => serializedPrimaryUnits
            .Single(unit => unit.GetProperty("DisplayName").GetString() == unitName)
            .GetProperty("CategoryOverride").GetString();
        Assert.Equal("Epic Hero", Route("Mortarion"));
        Assert.Equal("Epic Hero", Route("Typhus"));
        Assert.Equal("Beast", Route("Chaos Spawn"));
        Assert.Equal("Dedicated Transport", Route("Chaos Rhino"));
    }

    [IntegrationFact]
    public void Extended_Death_Guard_category_overrides_route_all_19_allies_without_mutating_rules_keywords()
    {
        var deathGuardSource = RosterExtractor.Extract(Database.Value, "Chaos - Death Guard.json", []);
        Assert.NotNull(deathGuardSource.ImportedByFaction);
        Assert.True(deathGuardSource.ImportedByFaction!.TryGetValue("Chaos Knights", out var ids));
        Assert.Equal(19, ids!.Count);

        var knightsSource = RosterExtractor.Extract(Database.Value, "Chaos - Chaos Knights.json", []);
        var knightUnits = knightsSource.Units.Where(unit => ids.Contains(unit.Id)).ToList();
        Assert.Equal(19, knightUnits.Count);

        var originalKeywords = knightUnits.ToDictionary(
            unit => unit.Id,
            unit => (Keywords: unit.Keywords.ToArray(), FactionKeywords: unit.FactionKeywords.ToArray()),
            StringComparer.Ordinal);
        var primary = new WarOrgan.Model.Faction.FactionRoster
        {
            Name = "Death Guard",
            Units = deathGuardSource.Units.ToList()
        };
        var allyRoster = new WarOrgan.Model.Faction.FactionRoster
        {
            Name = "Death Guard",
            Units = knightUnits
        };
        var allyEntry = new WarOrgan.Data.BuildDataset.Utils.FactionRosterEntry(
            allyRoster,
            _ => "Chaos Knights.json");

        WarOrganConverter.Emit.DatasetBuilder.ApplyDeathGuardCategoryOverrides(
            [primary],
            [allyEntry]);

        Assert.All(knightUnits, unit =>
        {
            Assert.Equal("Allied Chaos Knights", unit.CategoryOverride);
            Assert.Equal(originalKeywords[unit.Id].Keywords, unit.Keywords);
            Assert.Equal(originalKeywords[unit.Id].FactionKeywords, unit.FactionKeywords);
            Assert.Contains("Chaos Knights", unit.FactionKeywords);
        });

        Assert.Equal("Epic Hero", primary.Units.Single(unit => unit.DisplayName == "Mortarion").CategoryOverride);
        Assert.Equal("Epic Hero", primary.Units.Single(unit => unit.DisplayName == "Typhus").CategoryOverride);
        Assert.Equal("Beast", primary.Units.Single(unit => unit.DisplayName == "Chaos Spawn").CategoryOverride);
        Assert.Equal("Dedicated Transport", primary.Units.Single(unit => unit.DisplayName == "Chaos Rhino").CategoryOverride);
    }

    [IntegrationFact]
    public void Death_Guard_Chaos_Knights_ally_candidates_match_WarOrgan_unit_ids()
    {
        var db = Database.Value;
        var deathGuard = RosterExtractor.Extract(db, "Chaos - Death Guard.json", []);
        Assert.NotNull(deathGuard.ImportedByFaction);
        Assert.True(deathGuard.ImportedByFaction!.TryGetValue("Chaos Knights", out var ids));
        Assert.Equal(19, ids!.Count);
        Assert.Equal(ids.Count, ids.Distinct(StringComparer.Ordinal).Count());

        var chaosKnights = RosterExtractor.Extract(db, "Chaos - Chaos Knights.json", []);
        var chaosKnightUnitIds = chaosKnights.Units.Select(unit => unit.Id).ToHashSet(StringComparer.Ordinal);
        Assert.All(ids, id => Assert.Contains(id, chaosKnightUnitIds));

        var candidateNames = ids.Select(id => chaosKnights.Units.Single(unit => unit.Id == id).DisplayName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        // Magaera has no "Faction: Chaos Knights" category link in this BSData revision;
        // Knight Ruinator does and is one of the 19 candidates exposed to Death Guard.
        Assert.Contains("Knight Ruinator", candidateNames);
        Assert.DoesNotContain("Chaos Questoris Knight Magaera", candidateNames);
    }

    [IntegrationFact]
    public void Death_Guard_Legends_datasheets_are_excluded_from_the_playable_roster()
    {
        var db = Database.Value;
        const string catalogue = "Chaos - Death Guard.json";
        var sourceLegends = BsdDatabase.Arr(db.Roots[catalogue], "sharedSelectionEntries")
            .Select(entry => BsdDatabase.Str(entry, "name"))
            .Where(name => name is not null && name.EndsWith("[Legends]", StringComparison.OrdinalIgnoreCase))
            .Select(name => name!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var expectedLegends = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Death Guard Chaos Lord [Legends]",
            "Death Guard Chaos Lord in Terminator Armour [Legends]",
            "Death Guard Sorcerer in Terminator Armour [Legends]",
            "Death Guard Cultists [Legends]",
            "Chaos Lord on Palanquin of Nurgle [Legends]",
            "Gellerpox Infected [Legends]",
            "Hellblade [Legends]",
            "Hell Talon [Legends]",
            "Mutoid Vermin [Legends]",
            "Sorcerer on Palanquin of Nurgle [Legends]",
            "Death Guard Possessed [Legends]"
        };
        Assert.True(expectedLegends.SetEquals(sourceLegends));

        var extracted = RosterExtractor.Extract(db, catalogue, []);
        Assert.DoesNotContain(extracted.Units, unit => sourceLegends.Contains(unit.DisplayName ?? string.Empty));

        var report = new WarOrganConverter.Emit.BuildReport();
        var settings = new WarOrganConverter.Emit.BuildSettings(
            "Death Guard Legends Exclusion",
            new Version(1, 0, 0, 0),
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")),
            ["Death Guard"]);
        var model = WarOrganConverter.Emit.DatasetBuilder.Build(db, settings, report);
        Assert.DoesNotContain(model.Rosters, entry =>
            (entry.NameOverride?.Invoke(entry.Roster) ?? string.Empty).Contains("Legends", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(model.Rosters.SelectMany(entry => entry.Roster.Units),
            unit => sourceLegends.Contains(unit.DisplayName ?? string.Empty));
        Assert.Equal(model.Rosters.Sum(entry => entry.Roster.Units.Count), report.Units);
    }

    [IntegrationTheory]
    [MemberData(nameof(AllFactions))]
    public void Roster_has_a_plausible_size_and_no_out_of_scope_entries(string file)
    {
        var db = Database.Value;
        var roster = new RosterResolver(db).Resolve(file);
        Assert.InRange(roster.Count, 20, 200);
        Assert.DoesNotContain(roster, u => Scope.IsExcludedUnitName(BsdDatabase.Str(u.Entry, "name")));
    }

    [IntegrationTheory]
    [MemberData(nameof(AllFactions))]
    public void Every_unit_has_statlines_models_and_points(string file)
    {
        var (units, _) = ExtractAll(file);
        foreach (var u in units)
        {
            Assert.True(u.StatLines.Count > 0, $"{u.Id}: no statline");
            Assert.True(u.UnitComposition.ModelCompositions.Count > 0, $"{u.Id}: no model composition");
            Assert.True(u.Points.Count > 0, $"{u.Id}: no points");
            Assert.All(u.Points, p => Assert.True(p.Cost >= 0 && p.ModelCount > 0, $"{u.Id}: bad tier"));
            Assert.Equal(u.StatLines.Count, u.StatLines.Select(s => s.StatName).Distinct().Count());
        }
    }

    [IntegrationTheory]
    [MemberData(nameof(AllFactions))]
    public void Every_model_refers_to_an_existing_statline_and_unique_name(string file)
    {
        var (units, _) = ExtractAll(file);
        foreach (var u in units)
        {
            var models = u.UnitComposition.ModelCompositions;
            var dupes = models.GroupBy(m => m.ModelName).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Assert.True(dupes.Count == 0, $"{u.Id}: duplicate model names: {string.Join(", ", dupes)}");
            foreach (var m in models)
                Assert.Contains(u.StatLines, s => s.StatName == m.StatlineRef);
        }
    }

    [IntegrationTheory]
    [MemberData(nameof(AllFactions))]
    public void The_model_limits_together_never_allow_more_models_than_the_points_table_prices(string file)
    {
        // Regression: variant models used to carry 0-N limits each, so a unit could field a multiple of its real maximum.
        var (units, _) = ExtractAll(file);
        foreach (var u in units)
        {
            // Known gap: several differently-statlined model types that share one cap cannot be capped together in WarOrgan.
            var typesWithRoom = u.UnitComposition.ModelCompositions.Where(m => m.Limit!.Max > 1).Select(m => m.StatlineRef).Distinct().Count();
            if (typesWithRoom > 1) continue;
            var allowed = u.UnitComposition.ModelCompositions.Where(m => m.UpgradeCost == null).Sum(m => m.Limit!.Max);
            var priced = u.Points.Max(p => p.ModelCount);
            Assert.True(allowed <= priced, $"{u.Id}: models may total {allowed} but points only price up to {priced}");
        }
    }

    [IntegrationTheory]
    [MemberData(nameof(AllFactions))]
    public void Leader_attachments_name_real_units_and_every_character_leads_something(string file)
    {
        var (units, _) = ExtractAll(file);
        var ids = units.Select(u => u.Id).ToHashSet();
        foreach (var u in units.Where(u => u.LeaderInfo is not null))
        {
            Assert.All(u.LeaderInfo!.UnitNames, n => Assert.Contains(n, ids));
            Assert.True(u.LeaderInfo.UnitNames.Count > 0 || u.LeaderInfo.AttachableByKeyword is { Count: > 0 }, $"{u.Id}: empty leader info");
        }
        Assert.Contains(units, u => u.LeaderInfo is not null);
    }

    [IntegrationTheory]
    [MemberData(nameof(AllFactions))]
    public void Detachments_have_costs_rules_and_well_formed_enhancements(string file)
    {
        var warnings = new List<string>();
        var roster = RosterExtractor.Extract(Database.Value, file, warnings);
        Assert.InRange(roster.Detachments.Count, 3, 40);
        Assert.Equal(roster.Detachments.Count, roster.Detachments.Select(d => d.Name).Distinct().Count());
        foreach (var d in roster.Detachments)
        {
            Assert.True(d.Cost >= 1, $"{d.Name}: cost");
            Assert.NotNull(d.Rule);
            Assert.All(d.Enhancements, e =>
            {
                Assert.False(string.IsNullOrWhiteSpace(e.Description), $"{d.Name}/{e.Name}: no description");
                Assert.True(e.Cost >= 0, $"{d.Name}/{e.Name}: cost");
                if (e.Features.HasFlag(WarOrgan.Model.Faction.EnhancementFeature.Upgrade))
                    Assert.True(e.RequiredUnitNames.Count + e.RequiredKeywords.Count + e.RequiredOneOfKeywords.Count + e.ExcludedKeywords.Count > 0,
                        $"{d.Name}/{e.Name}: upgrade without a unit restriction");
            });
        }
        Assert.Contains(roster.Detachments, d => d.Enhancements.Count > 0);
        // Required unit names must be real units, or the enhancement could never be taken.
        var ids = roster.Units.Select(u => u.Id).ToHashSet();
        Assert.All(roster.Detachments.SelectMany(d => d.Enhancements).SelectMany(e => e.RequiredUnitNames), n => Assert.Contains(n, ids));
    }

    [IntegrationTheory]
    [MemberData(nameof(AllFactions))]
    public void Detachment_effects_name_real_units_and_weapons_and_their_keywords_have_rule_text(string file)
    {
        var db = Database.Value;
        var settings = new WarOrganConverter.Emit.BuildSettings("Effect Test", new Version(1, 0, 0, 0),
            Path.Combine(Path.GetTempPath(), "bsdata-to-warorgan-tests", Guid.NewGuid().ToString("N")), [Path.GetFileNameWithoutExtension(file)]);
        var model = WarOrganConverter.Emit.DatasetBuilder.Build(db, settings, new WarOrganConverter.Emit.BuildReport());
        var roster = model.Rosters.Single().Roster;
        var units = roster.Units.ToDictionary(u => u.Id);
        var regexes = model.Definition.WeaponAbilities.Select(a => new System.Text.RegularExpressions.Regex(a.Regex, System.Text.RegularExpressions.RegexOptions.IgnoreCase)).ToList();
        var effects = roster.Detachments.SelectMany(d => d.Effects).ToList();
        if (file is "Orks.json" or "Necrons.json") Assert.NotEmpty(effects);        // other catalogues may have none
        foreach (var e in effects)
            foreach (var id in e.AffectedUnits)
            {
                Assert.True(units.ContainsKey(id), $"effect names unknown unit {id}");
                var weapons = units[id].Weapons.SelectMany(w => w.Weapons).Select(w => w.Id!).ToHashSet();
                foreach (var adj in e.WeaponStatAdjustments ?? [])
                {
                    Assert.All(adj.NameFilter!, n => Assert.Contains(n, weapons));
                    if (adj.TargetStatId == "Keywords")
                        Assert.All(WarOrganConverter.Emit.AbilityDefinitions.SplitKeywords(adj.Value), k => Assert.Contains(regexes, r => r.IsMatch(k)));
                }
            }
    }

    [IntegrationTheory]
    [MemberData(nameof(AllFactions))]
    public void Wargear_ids_resolve_and_every_weapon_is_selectable(string file)
    {
        var (units, warnings) = ExtractAll(file);
        Assert.DoesNotContain(warnings, w => w.Contains("not part of any model"));
        foreach (var u in units)
        {
            var known = u.Weapons.SelectMany(w => w.Weapons).Select(w => w.Id!)
                .Concat(u.UnitComposition.WargearDefinitions.Select(d => d.Key)).ToHashSet();
            foreach (var m in u.UnitComposition.ModelCompositions)
                foreach (var g in m.Wargear)
                {
                    var used = g.InitialWargear.Concat(g.Options.SelectMany(o => (o.Replaces ?? []).Concat(o.Options.SelectMany(c => c.Items))));
                    foreach (var id in used) Assert.True(known.Contains(id), $"{u.Id}.{m.ModelName}: unknown wargear id '{id}'");
                }
        }
    }

    [IntegrationTheory]
    [MemberData(nameof(AllFactions))]
    public void Points_conditions_in_scope_are_all_understood(string file)
    {
        var (_, warnings) = ExtractAll(file);
        // Known gap: a unit whose price depends on how many of one optional model type it has (two overlapping size ranges) cannot be
        // priced by total model count alone; the evaluator reports it. Anything else here is a regression.
        // Also known (gap G1): a price that rises when the unit is taken outside its own army ("primary catalogue" conditions) is reported;
        // the roster's own price is the one written.
        Assert.DoesNotContain(warnings, w => w.Contains("points: unsupported") && !w.StartsWith("Windriders:", StringComparison.Ordinal) && !w.StartsWith("Wolf Guard Headtakers:", StringComparison.Ordinal)
                                             && !(w.Contains("unsupported notInstanceOf") && w.Contains("primary-catalogue")));
    }

    [IntegrationFact]
    public void The_orks_and_necrons_dataset_passes_the_builders_validation_and_is_written()
    {
        var db = Database.Value;
        var settings = new WarOrganConverter.Emit.BuildSettings("Integration Test", new Version(1, 0, 0, 0),
            Path.Combine(Path.GetTempPath(), "bsdata-to-warorgan-tests", Guid.NewGuid().ToString("N")), ["Orks", "Necrons"]);
        var report = new WarOrganConverter.Emit.BuildReport();
        var model = WarOrganConverter.Emit.DatasetBuilder.Build(db, settings, report);
        WarOrganConverter.Emit.DatasetBuilder.Validate(model);            // throws on any validation error
        var zip = WarOrganConverter.Emit.DatasetBuilder.Publish(model, settings, "the integration test");
        Assert.True(new FileInfo(zip).Length > 10_000);
        Assert.Equal(2, report.Rosters);
        Assert.DoesNotContain(report.Warnings, w => w.Contains("no rule text found"));
    }

    [IntegrationTheory]
    [MemberData(nameof(AllFactions))]
    public void Ids_and_names_are_trimmed_as_the_builder_requires(string file)
    {
        var (units, _) = ExtractAll(file);
        foreach (var u in units)
        {
            Assert.Equal(u.Id.Trim(), u.Id);
            foreach (var w in u.Weapons.SelectMany(s => s.Weapons)) Assert.Equal(w.Id!.Trim(), w.Id);
            foreach (var s in u.StatLines) Assert.Equal(s.StatName!.Trim(), s.StatName);
        }
    }

    [IntegrationFact]
    public void Converting_every_catalogue_at_once_validates_and_skips_the_unsupported_ones()
    {
        // What a user gets without --faction: every army together, so allies, sub-factions and shared keywords must all agree.
        var settings = new WarOrganConverter.Emit.BuildSettings("All Test", new Version(1, 0, 0, 0), Path.GetTempPath(), []);
        var report = new WarOrganConverter.Emit.BuildReport();
        var model = WarOrganConverter.Emit.DatasetBuilder.Build(Database.Value, settings, report);
        WarOrganConverter.Emit.DatasetBuilder.Validate(model);
        Assert.True(model.Rosters.Count >= 30);
        Assert.DoesNotContain(model.Rosters, r => r.Roster.Name.Contains("Titanicus"));
        Assert.Contains(report.Notes, n => n.Contains("Titanicus"));
    }

    [IntegrationFact]
    public void A_chapter_includes_its_parent_army_in_its_primary_roster()
    {
        var settings = new WarOrganConverter.Emit.BuildSettings("Chapter Test", new Version(1, 0, 0, 0), Path.GetTempPath(),
            ["Imperium - Space Marines.json", "Imperium - Ultramarines.json", "Imperium - Black Templars.json"]);
        var model = WarOrganConverter.Emit.DatasetBuilder.Build(Database.Value, settings, new WarOrganConverter.Emit.BuildReport());
        WarOrganConverter.Emit.DatasetBuilder.Validate(model);
        foreach (var name in new[] { "Ultramarines", "Black Templars" })
        {
            var chapter = model.Definition.Factions.Single(f => f.Name == name);
            Assert.Contains(chapter.Allies!, a => a.FactionKeyword == "Adeptus Astartes" && a.IsIncludedInPrimaryRoster);
        }
        // A chapter has its own version of some datasheets; the parent's copy of the same name is not offered twice.
        var ultra = model.Rosters.Single(r => r.Roster.Name == "Ultramarines").Roster.Units.Select(u => u.Id).ToHashSet();
        var allowed = model.Definition.Factions.Single(f => f.Name == "Ultramarines").Allies!.Single(a => a.IsIncludedInPrimaryRoster).UnitIncludeRules!.Single().AffectedUnitsFilter!;
        Assert.Empty(allowed.Where(ultra.Contains));
    }

    [IntegrationFact]
    public void An_ability_hidden_until_a_detachment_is_selected_belongs_to_the_detachment_only()
    {
        var settings = new WarOrganConverter.Emit.BuildSettings("Ability Test", new Version(1, 0, 0, 0), Path.GetTempPath(), ["Necrons"]);
        var model = WarOrganConverter.Emit.DatasetBuilder.Build(Database.Value, settings, new WarOrganConverter.Emit.BuildReport());
        var roster = model.Rosters.Single().Roster;
        var dragon = roster.Units.Single(u => u.Id == "C'TAN SHARD OF THE VOID DRAGON");
        Assert.DoesNotContain(dragon.UnitAbilities, a => a.Title!.StartsWith("Distortion Fields"));
        var granted = roster.Detachments.SelectMany(d => d.Effects.Where(e => e.AffectedUnits!.Contains(dragon.Id)).SelectMany(e => e.AddedAbilities ?? []).Select(a => (d.Name, a.Title)));
        Assert.Contains(granted, g => g.Title!.StartsWith("Distortion Fields"));
    }

    [IntegrationFact]
    public void Daemon_units_keep_their_unit_wide_options_and_detachment_abilities_are_merged_across_units()
    {
        var settings = new WarOrganConverter.Emit.BuildSettings("Daemon Test", new Version(1, 0, 0, 0), Path.GetTempPath(), ["Chaos Daemons"]);
        var model = WarOrganConverter.Emit.DatasetBuilder.Build(Database.Value, settings, new WarOrganConverter.Emit.BuildReport());
        var roster = model.Rosters.Single().Roster;
        var bloodletters = roster.Units.Single(u => u.Id == "BLOODLETTERS");
        // Unit-wide options (an instrument, an icon) go to the model kind that has most models, not to the leader.
        var options = bloodletters.UnitComposition.ModelCompositions.SelectMany(m => m.Wargear).SelectMany(w => w.Options).SelectMany(o => o.Options).SelectMany(c => c.Items);
        Assert.Contains("instrument of chaos", options);
        Assert.Contains("daemonic icon", options);
        // An ability a detachment gives is not part of the unit, and one effect lists every unit that gets it.
        Assert.DoesNotContain(bloodletters.UnitAbilities, a => a.Title!.Contains("Murderer"));
        var cowl = roster.Detachments.SelectMany(d => d.Effects).Where(e => e.AddedAbilities?.Any(a => a.Title!.Contains("Murderer")) == true).ToList();
        Assert.NotEmpty(cowl);
        Assert.Contains(cowl, e => e.AffectedUnits!.Count > 1 && e.AffectedUnits.Contains("BLOODLETTERS"));
    }

    [IntegrationFact]
    public void Imported_units_of_other_factions_become_allies_and_validate()
    {
        var settings = new WarOrganConverter.Emit.BuildSettings("Ally Test", new Version(1, 0, 0, 0), Path.GetTempPath(),
            ["Imperium - Adeptus Custodes.json", "Imperium - Imperial Knights.json", "Imperium - Agents of the Imperium.json"]);
        var model = WarOrganConverter.Emit.DatasetBuilder.Build(Database.Value, settings, new WarOrganConverter.Emit.BuildReport());
        WarOrganConverter.Emit.DatasetBuilder.Validate(model);
        var custodes = model.Definition.Factions.Single(f => f.Name == "Adeptus Custodes");
        Assert.Contains(custodes.Allies!, a => a.FactionKeyword == "Imperial Knights");
        Assert.Contains(custodes.Allies!, a => a.FactionKeyword == "Agents of the Imperium");
        // The ally roster is not restricted when the faction imports all of it; the Knights roster has more units than Custodes may take? both cases must name only existing units.
        var rosterIds = model.Rosters.SelectMany(r => r.Roster.Units).Select(u => u.Id).ToHashSet();
        foreach (var rule in custodes.Allies!.SelectMany(a => a.UnitIncludeRules ?? []))
            Assert.All(rule.AffectedUnitsFilter!, id => Assert.Contains(id, rosterIds));
    }

    [IntegrationFact]
    public void Death_Guard_ally_provenance_detachment_colors_and_army_limits_survive_json_round_trip()
    {
        var settings = new WarOrganConverter.Emit.BuildSettings(
            "Death Guard Model Contract Test",
            new Version(1, 0, 0, 0),
            Path.Combine(Path.GetTempPath(), "bsdata-to-warorgan-tests", Guid.NewGuid().ToString("N")),
            ["Chaos - Death Guard.json"]);
        var model = WarOrganConverter.Emit.DatasetBuilder.Build(Database.Value, settings, new WarOrganConverter.Emit.BuildReport());
        var faction = Assert.Single(model.Definition.Factions, f => f.Name == "Death Guard");

        var daemonAlly = Assert.Single(faction.Allies!, a => a.FactionKeyword == "Legiones Daemonica");
        Assert.False(daemonAlly.IsIncludedInPrimaryRoster);
        Assert.Equal(["Tallyband Summoners"], daemonAlly.AllowedDetachments);

        var knightAlly = Assert.Single(faction.Allies!, a => a.FactionKeyword == "Chaos Knights");
        Assert.False(knightAlly.IsIncludedInPrimaryRoster);
        Assert.Equal(19, Assert.Single(knightAlly.UnitIncludeRules!).AffectedUnitsFilter!.Count);

        var roster = model.Rosters.Single(r => r.Roster.Name == "Death Guard").Roster;
        Assert.Contains(roster.ArmyListLimits, limit => limit.UnitId == "POXWALKERS" && limit.MaxUnits == 3);
        var shamblerot = Assert.Single(roster.Detachments, d => d.Name == "Shamblerot Vectorium");
        Assert.Matches("^#[0-9a-fA-F]{6}$", shamblerot.Color!);
        Assert.Contains(shamblerot.ArmyListLimits, limit => limit.UnitId == "POXWALKERS" && limit.MaxUnits == 6);

        var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var definitionJson = System.Text.Json.JsonSerializer.Serialize(model.Definition);
        var rosterJson = System.Text.Json.JsonSerializer.Serialize(roster);
        var reloadedDefinition = System.Text.Json.JsonSerializer.Deserialize<WarOrgan.Model.DataSet.DataSetDefinition>(definitionJson, options)!;
        var reloadedRoster = System.Text.Json.JsonSerializer.Deserialize<WarOrgan.Model.Faction.FactionRoster>(rosterJson, options)!;

        var reloadedDaemon = Assert.Single(reloadedDefinition.Factions.Single().Allies!, a => a.FactionKeyword == "Legiones Daemonica");
        Assert.False(reloadedDaemon.IsIncludedInPrimaryRoster);
        Assert.Equal(["Tallyband Summoners"], reloadedDaemon.AllowedDetachments);
        var reloadedKnights = Assert.Single(reloadedDefinition.Factions.Single().Allies!, a => a.FactionKeyword == "Chaos Knights");
        Assert.Equal(19, Assert.Single(reloadedKnights.UnitIncludeRules!).AffectedUnitsFilter!.Count);

        Assert.Contains(reloadedRoster.ArmyListLimits, limit => limit.UnitId == "POXWALKERS" && limit.MaxUnits == 3);
        var reloadedShamblerot = Assert.Single(reloadedRoster.Detachments, d => d.Name == "Shamblerot Vectorium");
        Assert.Equal("#9A7138", reloadedShamblerot.Color);
        Assert.Contains(reloadedShamblerot.ArmyListLimits, limit => limit.UnitId == "POXWALKERS" && limit.MaxUnits == 6);
    }

    [IntegrationFact]
    public void Death_Guard_dataset_exposes_Epic_Hero_before_Character_without_mutating_source_keywords()
    {
        var settings = new WarOrganConverter.Emit.BuildSettings(
            "Death Guard Category Test",
            new Version(1, 0, 0, 0),
            Path.Combine(Path.GetTempPath(), "bsdata-to-warorgan-tests", Guid.NewGuid().ToString("N")),
            ["Chaos - Death Guard.json"]);
        var model = WarOrganConverter.Emit.DatasetBuilder.Build(Database.Value, settings, new WarOrganConverter.Emit.BuildReport());

        var categories = model.Definition.CategoryKeywords.Select(c => c.Keyword).ToList();
        var epicHeroIndex = categories.IndexOf("Epic Hero");
        var characterIndex = categories.IndexOf("Character");
        Assert.True(epicHeroIndex >= 0, "Epic Hero must be emitted as a top-level roster category.");
        Assert.True(characterIndex >= 0, "Character must remain a top-level roster category.");
        Assert.True(epicHeroIndex < characterIndex, "Epic Hero must precede Character in the category order.");

        var units = model.Rosters.Single(r => r.Roster.Name == "Death Guard").Roster.Units;
        foreach (var name in new[] { "Mortarion", "Typhus" })
        {
            var unit = Assert.Single(units, u => string.Equals(u.DisplayName, name, StringComparison.OrdinalIgnoreCase));
            Assert.Contains("Epic Hero", unit.Keywords);
            Assert.Contains("Character", unit.Keywords);
        }
    }


    [IntegrationFact]
    public void Chaos_Knight_Atrapos_lascutter_preserves_each_mixed_range_profile()
    {
        var (units, _) = ExtractAll("Chaos - Chaos Knights.json");
        var atrapos = Assert.Single(units, unit =>
            string.Equals(unit.DisplayName, "Chaos Cerastus Knight Atrapos", StringComparison.OrdinalIgnoreCase));
        var profiles = atrapos.Weapons.SelectMany(set => set.Weapons)
            .Where(profile => string.Equals(profile.Id, "atrapos lascutter", StringComparison.OrdinalIgnoreCase))
            .ToList();
        Assert.Equal(2, profiles.Count);
        var ranged = Assert.Single(atrapos.Weapons, set => set.Id == "RANGED WEAPONS");
        var melee = Assert.Single(atrapos.Weapons, set => set.Id == "MELEE WEAPONS");
        Assert.Contains(ranged.Weapons, profile => profile.Id == "atrapos lascutter"
            && profile.Stats.Any(stat => stat.Id == "Range" && stat.Value == "24\"" ));
        Assert.Contains(melee.Weapons, profile => profile.Id == "atrapos lascutter"
            && profile.Stats.Any(stat => stat.Id == "Range" && stat.Value == "Melee"));
        Assert.All(profiles, profile => Assert.False(string.IsNullOrWhiteSpace(profile.DisplayName)));
    }

    [IntegrationFact]
    public void Chaos_Knight_Despoiler_preserves_all_weapon_options_and_profile_references()
    {
        var (units, _) = ExtractAll("Chaos - Chaos Knights.json");
        var despoiler = Assert.Single(units, unit =>
            string.Equals(unit.DisplayName, "Knight Despoiler", StringComparison.OrdinalIgnoreCase));
        var profiles = despoiler.Weapons.SelectMany(set => set.Weapons).ToList();
        Assert.NotEmpty(profiles);
        Assert.All(despoiler.Weapons, set => Assert.NotEmpty(set.Weapons));
        Assert.All(profiles, profile =>
        {
            Assert.False(string.IsNullOrWhiteSpace(profile.DisplayName));
            Assert.Contains(profile.Stats, stat => stat.Id == "Range" && !string.IsNullOrWhiteSpace(stat.Value));
        });
        var profileIds = profiles.Select(profile => profile.Id).ToHashSet(StringComparer.Ordinal);
        var definitions = despoiler.UnitComposition.WargearDefinitions;
        Assert.True(definitions.Count >= 8, $"Expected the Despoiler's multiple loadout options; found {definitions.Count}.");
        foreach (var grantedWeapon in definitions.SelectMany(definition => definition.GrantsWeapons ?? []))
            Assert.Contains(grantedWeapon, profileIds);
    }

    [IntegrationFact]
    public void Death_Guard_Defiler_wargear_options_resolve_to_real_weapon_profiles()
    {
        var (units, _) = ExtractAll("Chaos - Death Guard.json");
        var defiler = Assert.Single(units, unit =>
            string.Equals(unit.DisplayName, "Defiler", StringComparison.OrdinalIgnoreCase));

        var profiles = defiler.Weapons.SelectMany(set => set.Weapons).ToList();
        Assert.NotEmpty(profiles);
        Assert.All(defiler.Weapons, set =>
        {
            Assert.False(string.IsNullOrWhiteSpace(set.DisplayName));
            Assert.NotEmpty(set.Weapons);
        });
        Assert.All(profiles, profile =>
        {
            Assert.False(string.IsNullOrWhiteSpace(profile.DisplayName));
            Assert.Contains(profile.Stats, stat => stat.Id == "Range" && !string.IsNullOrWhiteSpace(stat.Value));
        });

        var weaponIds = profiles.Select(profile => profile.Id).ToHashSet(StringComparer.Ordinal);
        Assert.NotEmpty(defiler.UnitComposition.WargearDefinitions);
        foreach (var grantedWeapon in defiler.UnitComposition.WargearDefinitions
                     .SelectMany(definition => definition.GrantsWeapons ?? []))
            Assert.Contains(grantedWeapon, weaponIds);
    }

}

public class IntegrationTheoryAttribute : TheoryAttribute
{
    public IntegrationTheoryAttribute()
    {
        if (string.IsNullOrEmpty(IntegrationTests.Source))
            Skip = "Set BSDATA_SRC to a BSData checkout to run the integration tests.";
    }
}
