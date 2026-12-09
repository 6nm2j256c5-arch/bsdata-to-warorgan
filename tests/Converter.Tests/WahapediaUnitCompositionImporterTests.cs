using WarOrgan.Model.Faction;
using WarOrgan.Model.Unit;
using WarOrgan.Model.Unit.Wargear;
using WarOrganConverter.Import;

namespace Converter.Tests;

public class WahapediaUnitCompositionImporterTests
{
    [Fact]
    public void Updates_stale_BSData_model_limits_from_current_Wahapedia_composition()
    {
        using var directory = new TempDirectory();
        WriteCsv(directory.Path,
            """
            id|name|link|
            custodes|Adeptus Custodes|/factions/custodes/|
            """,
            """
            id|name|link|faction_id|
            ds-allarus|Allarus Custodians|/datasheets/allarus/|custodes|
            """,
            """
            datasheet_id|line|description|
            ds-allarus|1|2-3 Allarus Custodian models|
            """);

        var unit = new Unit { DisplayName = "Allarus Custodians" };
        unit.UnitComposition = new UnitComposition();
        unit.UnitComposition.ModelCompositions.Add(new ModelComposition
        {
            ModelName = "Allarus Custodian",
            Limit = new ModelCountLimits { Min = 2, Max = 6 }
        });
        var roster = new FactionRoster { Name = "Adeptus Custodes" };
        roster.Units.Add(unit);

        var warnings = new List<string>();
        var updated = WahapediaUnitCompositionImporter.ImportDirectory(directory.Path, [roster], warnings);

        Assert.Equal(1, updated);
        Assert.Equal(2, unit.UnitComposition.ModelCompositions.Single().Limit!.Min);
        Assert.Equal(3, unit.UnitComposition.ModelCompositions.Single().Limit!.Max);
        Assert.Empty(warnings);
    }

    [Fact]
    public void Updates_multiple_model_types_from_one_composition_sentence()
    {
        using var directory = new TempDirectory();
        WriteCsv(directory.Path,
            """
            id|name|link|
            custodes|Adeptus Custodes|/factions/custodes/|
            """,
            """
            id|name|link|faction_id|
            ds-wardens|Custodian Wardens|/datasheets/wardens/|custodes|
            """,
            """
            datasheet_id|line|description|
            ds-wardens|1|1 Shield-Captain model and 4-5 Custodian Warden models|
            """);

        var unit = new Unit { DisplayName = "Custodian Wardens" };
        unit.UnitComposition = new UnitComposition();
        unit.UnitComposition.ModelCompositions.Add(new ModelComposition
        {
            ModelName = "Shield-Captain",
            Limit = new ModelCountLimits { Min = 1, Max = 1 }
        });
        unit.UnitComposition.ModelCompositions.Add(new ModelComposition
        {
            ModelName = "Custodian Warden",
            Limit = new ModelCountLimits { Min = 4, Max = 5 }
        });
        var roster = new FactionRoster { Name = "Adeptus Custodes" };
        roster.Units.Add(unit);

        var warnings = new List<string>();
        var updated = WahapediaUnitCompositionImporter.ImportDirectory(directory.Path, [roster], warnings);

        Assert.Equal(2, updated);
        Assert.Equal([1, 4], unit.UnitComposition.ModelCompositions.Select(model => model.Limit!.Min));
        Assert.Equal([1, 5], unit.UnitComposition.ModelCompositions.Select(model => model.Limit!.Max));
        Assert.Empty(warnings);
    }

    [Fact]
    public void Parses_short_single_model_description_and_ignores_epic_hero_markup()
    {
        using var directory = new TempDirectory();
        WriteCsv(directory.Path,
            """
            id|name|link|
            deathguard|Death Guard|/factions/death-guard/|
            """,
            """
            id|name|link|faction_id|
            ds-typhus|Typhus|/datasheets/typhus/|deathguard|
            """,
            """
            datasheet_id|line|description|
            ds-typhus|1|1 Typhus – <span class="kwb">EPIC</span> <span class="kwb">HERO</span>|
            """);

        var unit = new Unit { DisplayName = "Typhus" };
        unit.UnitComposition = new UnitComposition();
        unit.UnitComposition.ModelCompositions.Add(new ModelComposition
        {
            ModelName = "Typhus",
            Limit = new ModelCountLimits { Min = 0, Max = 3 }
        });
        var roster = new FactionRoster { Name = "Death Guard" };
        roster.Units.Add(unit);

        var warnings = new List<string>();
        var updated = WahapediaUnitCompositionImporter.ImportDirectory(directory.Path, [roster], warnings);

        Assert.Equal(1, updated);
        Assert.Equal(1, unit.UnitComposition.ModelCompositions.Single().Limit!.Min);
        Assert.Equal(1, unit.UnitComposition.ModelCompositions.Single().Limit!.Max);
        Assert.Empty(warnings);
    }

    [Fact]
    public void Matches_singular_Wahapedia_model_name_to_plural_BSData_template_name()
    {
        using var directory = new TempDirectory();
        WriteCsv(directory.Path,
            """
            id|name|link|
            custodes|Adeptus Custodes|/factions/custodes/|
            """,
            """
            id|name|link|faction_id|
            ds-vertus|Vertus Praetors|/datasheets/vertus/|custodes|
            """,
            """
            datasheet_id|line|description|
            ds-vertus|1|2-3 Vertus Praetor models|
            """);

        var unit = new Unit { DisplayName = "Vertus Praetors" };
        unit.UnitComposition = new UnitComposition();
        unit.UnitComposition.ModelCompositions.Add(new ModelComposition
        {
            ModelName = "Vertus Praetors",
            Limit = new ModelCountLimits { Min = 1, Max = 6 }
        });
        var roster = new FactionRoster { Name = "Adeptus Custodes" };
        roster.Units.Add(unit);

        var warnings = new List<string>();
        var updated = WahapediaUnitCompositionImporter.ImportDirectory(directory.Path, [roster], warnings);

        Assert.Equal(1, updated);
        Assert.Equal(2, unit.UnitComposition.ModelCompositions.Single().Limit!.Min);
        Assert.Equal(3, unit.UnitComposition.ModelCompositions.Single().Limit!.Max);
        Assert.Empty(warnings);
    }

    [Fact]
    public void Maps_deathshroud_champion_and_ork_nob_variants_to_BSData_names()
    {
        using var directory = new TempDirectory();
        WriteCsv(directory.Path,
            """
            id|name|link|
            deathguard|Death Guard|/factions/death-guard/|
            orks|Orks|/factions/orks/|
            """,
            """
            id|name|link|faction_id|
            ds-deathshroud|Deathshroud Terminators|/datasheets/deathshroud/|deathguard|
            ds-boyz|Boyz|/datasheets/boyz/|orks|
            ds-snagga|Beast Snagga Boyz|/datasheets/snagga/|orks|
            ds-bikers|Warbikers|/datasheets/bikers/|orks|
            ds-flash|Flash Gitz|/datasheets/flash/|orks|
            """,
            """
            datasheet_id|line|description|
            ds-deathshroud|1|1 Deathshroud Champion|
            ds-deathshroud|2|2-5 Deathshroud Terminators|
            ds-boyz|1|1 Nob model|
            ds-boyz|2|9 Boy models|
            ds-snagga|1|1 Nob model|
            ds-snagga|2|9 Beast Snagga Boy models|
            ds-bikers|1|1 Biker Nob model|
            ds-bikers|2|2-5 Warbiker models|
            ds-flash|1|1 Kaptin model|
            ds-flash|2|4-9 Flash Git models|
            """);

        var deathshroud = UnitWithModels("Deathshroud Terminators",
            ("Deathshroud Terminator Champion", 1, 1),
            ("Deathshroud Terminator", 2, 5));
        var boyz = UnitWithModels("Boyz", ("Boss Nob", 1, 1), ("Boy", 9, 9));
        var snaggas = UnitWithModels("Beast Snagga Boyz", ("Beast Snagga Nob", 1, 1), ("Beast Snagga Boy", 9, 9));
        var bikers = UnitWithModels("Warbikers", ("Boss Nob on Warbike", 1, 1), ("Warbiker", 2, 5));
        var flash = UnitWithModels("Flash Gitz", ("Kaptin", 1, 1), ("Flash Gitz", 4, 9));
        var rosters = new[]
        {
            RosterWith("Death Guard", deathshroud),
            RosterWith("Orks", boyz, snaggas, bikers, flash)
        };

        var warnings = new List<string>();
        var updated = WahapediaUnitCompositionImporter.ImportDirectory(directory.Path, rosters, warnings);

        Assert.Equal(10, updated);
        Assert.Empty(warnings);
        Assert.Equal([1, 2, 1, 9, 1, 9, 1, 2, 1, 4],
            rosters.SelectMany(roster => roster.Units).SelectMany(unit => unit.UnitComposition!.ModelCompositions).Select(model => model.Limit!.Min));
    }

    [Fact]
    public void Preserves_BSData_fixed_leader_when_Wahapedia_range_is_total_squad_size()
    {
        using var directory = new TempDirectory();
        WriteCsv(directory.Path,
            """
            id|name|link|
            custodes|Adeptus Custodes|/factions/custodes/|
            """,
            """
            id|name|link|faction_id|
            ds-prosecutors|Prosecutors|/datasheets/prosecutors/|custodes|
            """,
            """
            datasheet_id|line|description|
            ds-prosecutors|1|4-10 Prosecutor models|
            """);

        var unit = UnitWithModels("Prosecutors",
            ("Prosecutor", 3, 9),
            ("Prosecutor Sister Superior", 1, 1));
        var roster = RosterWith("Adeptus Custodes", unit);
        var warnings = new List<string>();

        var updated = WahapediaUnitCompositionImporter.ImportDirectory(directory.Path, [roster], warnings);

        Assert.Equal(1, updated);
        Assert.Equal([3, 1], unit.UnitComposition!.ModelCompositions.Select(model => model.Limit!.Min));
        Assert.Equal([9, 1], unit.UnitComposition.ModelCompositions.Select(model => model.Limit!.Max));
        Assert.Empty(warnings);
    }

    [Fact]
    public void Aggregates_multiple_Wahapedia_model_parts_when_BSData_has_one_generic_model_type()
    {
        using var directory = new TempDirectory();
        WriteCsv(directory.Path,
            """
            id|name|link|
            chaosknights|Chaos Knights|/factions/chaos-knights/|
            """,
            """
            id|name|link|faction_id|
            ds-cultists|Cultist Mob|/datasheets/cultists/|chaosknights|
            ds-guardsmen|Traitor Guardsmen Squad|/datasheets/guardsmen/|chaosknights|
            """,
            """
            datasheet_id|line|description|
            ds-cultists|1|1 Cultist Champion|
            ds-cultists|2|9-19 Chaos Cultists|
            ds-guardsmen|1|1 Traitor Sergeant|
            ds-guardsmen|2|9 Traitor Guardsmen|
            """);

        var cultists = UnitWithModels("Cultist Mob", ("Cultist w/ autopistol and brutal assault weapon", 10, 20));
        var guardsmen = UnitWithModels("Traitor Guardsmen Squad", ("Traitor Guardsmen Squad", 10, 10));
        var roster = RosterWith("Chaos Knights", cultists, guardsmen);
        var warnings = new List<string>();

        var updated = WahapediaUnitCompositionImporter.ImportDirectory(directory.Path, [roster], warnings);

        Assert.Equal(2, updated);
        Assert.Equal((10, 20), (cultists.UnitComposition!.ModelCompositions.Single().Limit!.Min, cultists.UnitComposition.ModelCompositions.Single().Limit!.Max));
        Assert.Equal((10, 10), (guardsmen.UnitComposition!.ModelCompositions.Single().Limit!.Min, guardsmen.UnitComposition.ModelCompositions.Single().Limit!.Max));
        Assert.Empty(warnings);
    }

    [Fact]
    public void Preserves_a_fixed_Boss_Nob_when_Wahapedia_Nob_range_includes_the_leader()
    {
        using var directory = new TempDirectory();
        WriteCsv(directory.Path,
            """
            id|name|link|
            orks|Orks|/factions/orks/|
            """,
            """
            id|name|link|faction_id|
            ds-nobz|Nobz|/datasheets/nobz/|orks|
            """,
            """
            datasheet_id|line|description|
            ds-nobz|1|5-10 Nob models|
            """);

        var unit = UnitWithModels("Nobz", ("Nobz", 4, 9), ("Boss Nob", 1, 1));
        var roster = RosterWith("Orks", unit);
        var warnings = new List<string>();

        var updated = WahapediaUnitCompositionImporter.ImportDirectory(directory.Path, [roster], warnings);

        Assert.Equal(1, updated);
        Assert.Equal([4, 1], unit.UnitComposition!.ModelCompositions.Select(model => model.Limit!.Min));
        Assert.Equal([9, 1], unit.UnitComposition.ModelCompositions.Select(model => model.Limit!.Max));
        Assert.Empty(warnings);
    }

    [Fact]
    public void Maps_Chaos_Knights_shared_Cultist_and_Traitor_Guardsmen_model_names()
    {
        using var directory = new TempDirectory();
        WriteCsv(directory.Path,
            """
            id|name|link|
            chaosknights|Chaos Knights|/factions/chaos-knights/|
            """,
            """
            id|name|link|faction_id|
            ds-cultists|Cultist Mob|/datasheets/cultists/|chaosknights|
            ds-guardsmen|Traitor Guardsmen Squad|/datasheets/guardsmen/|chaosknights|
            """,
            """
            datasheet_id|line|description|
            ds-cultists|1|1 Cultist Champion|
            ds-cultists|2|9-19 Chaos Cultists|
            ds-guardsmen|1|1 Traitor Sergeant|
            ds-guardsmen|2|9 Traitor Guardsmen|
            """);

        var cultists = UnitWithModels("Cultist Mob",
            ("Cultist Champion", 1, 1),
            ("Cultist w/ autopistol and brutal assault weapon", 9, 19));
        var guardsmen = UnitWithModels("Traitor Guardsmen Squad",
            ("Traitor Sergeant", 1, 1),
            ("Traitor Guardsmen Squad", 9, 9));
        var roster = RosterWith("Chaos - Chaos Knights", cultists, guardsmen);
        var warnings = new List<string>();

        var updated = WahapediaUnitCompositionImporter.ImportDirectory(directory.Path, [roster], warnings);

        Assert.True(updated == 4, $"Updated {updated}; warnings: {string.Join(" || ", warnings)}");
        Assert.Empty(warnings);
        Assert.Equal([1, 9], cultists.UnitComposition!.ModelCompositions.Select(model => model.Limit!.Min));
        Assert.Equal([1, 19], cultists.UnitComposition.ModelCompositions.Select(model => model.Limit!.Max));
        Assert.Equal([1, 9], guardsmen.UnitComposition!.ModelCompositions.Select(model => model.Limit!.Min));
        Assert.Equal([1, 9], guardsmen.UnitComposition.ModelCompositions.Select(model => model.Limit!.Max));
    }

    [Fact]
    public void Keeps_source_omitted_Runtherd_and_Makari_limits_from_the_BSData_template()
    {
        using var directory = new TempDirectory();
        WriteCsv(directory.Path,
            """
            id|name|link|
            orks|Orks|/factions/orks/|
            """,
            """
            id|name|link|faction_id|
            ds-gretchin|Gretchin|/datasheets/gretchin/|orks|
            ds-ghaz|Ghazghkull Thraka|/datasheets/ghaz/|orks|
            """,
            """
            datasheet_id|line|description|
            ds-gretchin|1|10-20 Gretchin models|
            ds-ghaz|1|1 Ghazghkull Thraka model|
            """);

        var gretchin = UnitWithModels("Gretchin", ("Gretchin", 10, 20), ("Runtherd", 1, 2));
        var ghaz = UnitWithModels("Ghazghkull Thraka", ("Ghazghkull Thraka", 1, 1), ("Makari", 1, 1));
        var roster = RosterWith("Orks", gretchin, ghaz);
        var warnings = new List<string>();

        var updated = WahapediaUnitCompositionImporter.ImportDirectory(directory.Path, [roster], warnings);

        Assert.Equal(2, updated);
        Assert.Equal([1, 1], new[] { gretchin.UnitComposition!.ModelCompositions[1].Limit!.Min, ghaz.UnitComposition!.ModelCompositions[1].Limit!.Min });
        Assert.Equal(2, gretchin.UnitComposition.ModelCompositions[1].Limit!.Max);
        Assert.Equal(1, ghaz.UnitComposition.ModelCompositions[1].Limit!.Max);
        Assert.Equal(2, warnings.Count);
        Assert.All(warnings, warning => Assert.StartsWith("Wahapedia unit composition (BSData template retained):", warning));
    }

    private static Unit UnitWithModels(string name, params (string Name, int Min, int Max)[] models)
    {
        var unit = new Unit { DisplayName = name };
        unit.UnitComposition = new UnitComposition();
        foreach (var (modelName, min, max) in models)
            unit.UnitComposition.ModelCompositions.Add(new ModelComposition
            {
                ModelName = modelName,
                Limit = new ModelCountLimits { Min = min, Max = max }
            });
        return unit;
    }

    private static FactionRoster RosterWith(string name, params Unit[] units)
    {
        var roster = new FactionRoster { Name = name };
        roster.Units.AddRange(units);
        return roster;
    }

    private static void WriteCsv(string directory, string factions, string datasheets, string composition)
    {
        File.WriteAllText(Path.Combine(directory, "Factions.csv"), factions);
        File.WriteAllText(Path.Combine(directory, "Datasheets.csv"), datasheets);
        File.WriteAllText(Path.Combine(directory, "Datasheets_unit_composition.csv"), composition);
    }

    private sealed class TempDirectory : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        public TempDirectory() => Directory.CreateDirectory(Path);

        public void Dispose()
        {
            if (Directory.Exists(Path)) Directory.Delete(Path, recursive: true);
        }
    }
}
