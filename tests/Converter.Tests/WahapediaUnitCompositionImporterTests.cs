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
