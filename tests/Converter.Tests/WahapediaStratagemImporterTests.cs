using WarOrgan.Model.DataSet;
using WarOrgan.Model.Faction;
using WarOrganConverter.Import;

namespace Converter.Tests;

public class WahapediaStratagemImporterTests
{
    [Fact]
    public void Pipe_csv_parser_keeps_embedded_line_breaks_inside_description_fields()
    {
        const string csv = """
            faction_id|name|id|type|cp_cost|legend|turn|phase|detachment|detachment_id|description|
            faction-1|Test Stratagem|000000001|Epic Deed Stratagem|1|Flavour|Your turn|Shooting phase|War Horde|det-1|"<b>WHEN:</b> Shooting phase.<br>
            <b>EFFECT:</b> Do the thing."|
            """;

        var row = Assert.Single(WahapediaStratagemImporter.ParsePipeCsv(csv));
        Assert.Equal("Test Stratagem", row["name"]);
        Assert.Contains("EFFECT", row["description"]);
    }

    [Fact]
    public void Import_maps_core_and_detachment_stratagems_and_enables_the_feature()
    {
        var dir = Path.Combine(Path.GetTempPath(), "wahapedia-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            File.WriteAllText(Path.Combine(dir, "Factions.csv"), """
                id|name|link|
                faction-1|Orks|/wh40k11ed/factions/orks/|
                """);
            File.WriteAllText(Path.Combine(dir, "Stratagems.csv"), """
                faction_id|name|id|type|cp_cost|legend|turn|phase|detachment|detachment_id|description|
                |Command Re-roll|000000001|Core Stratagem|1|Flavour|Either player's turn|Any phase|||<b>WHEN:</b> Any phase.<br><b>TARGET:</b> One unit.<br><b>EFFECT:</b> Re-roll the roll.|
                faction-1|Green Tide|000000002|Epic Deed Stratagem|1|Flavour|Your turn|Shooting phase|War Horde|det-1|<b>WHEN:</b> Shooting phase.<br><b>TARGET:</b> One unit.<br><b>EFFECT:</b> Improve the attack.<div class="str11Text2"><span class="str11CP2">+1CP</span><span class="redPad">Into the Fray:</span> Extra attack.</div>|
                faction-1|Da Biggest and da Best|000000003|Epic Deed Stratagem|1|Flavour|Your turn|Fight phase|Bully Boyz|det-2|<b>WHEN:</b> Fight phase.<br><b>EFFECT:</b> Another effect.|
                """);

            var roster = new FactionRoster
            {
                Name = "Orks",
                Detachments = [new Detachment { Name = "War Horde" }, new Detachment { Name = "Bully Boyz" }]
            };
            var definition = new DataSetDefinition();
            var warnings = new List<string>();

            var count = WahapediaStratagemImporter.ImportDirectory(dir, definition, [roster], warnings);

            Assert.Equal(3, count);
            Assert.Equal(DataSetFeatures.Stratagems, definition.Features);
            var core = Assert.Single(definition.CoreStratagems);
            Assert.Equal("Command Re-roll", core.Name);
            Assert.Equal("#667085", core.DisplayColor);
            Assert.Equal("Any phase.", core.When);
            Assert.Equal("One unit.", core.Target);
            Assert.Equal("Re-roll the roll.", core.Effect);
            var faction = Assert.Single(roster.Detachments.Single(d => d.Name == "War Horde").Stratagems);
            Assert.Equal("Green Tide", faction.Name);
            Assert.Equal("Shooting phase.", faction.When);
            Assert.Equal("Improve the attack.", faction.Effect);
            Assert.Equal("#C45A35", faction.DisplayColor);
            Assert.Equal("War Horde", faction.DetachmentName);
            var secondFactionStratagem = Assert.Single(roster.Detachments.Single(d => d.Name == "Bully Boyz").Stratagems);
            Assert.Equal("#2878B5", secondFactionStratagem.DisplayColor);
            Assert.Equal("Bully Boyz", secondFactionStratagem.DetachmentName);
            Assert.NotEqual(faction.DisplayColor, secondFactionStratagem.DisplayColor);
            var option = Assert.Single(faction.Options!);
            Assert.Equal(("Into the Fray", "Extra attack.", 1), (option.Title, option.Text, option.CPCost));
            Assert.Empty(warnings.Where(w => w.Contains("skipped", StringComparison.OrdinalIgnoreCase)));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Updates_existing_detachment_stratagem_instead_of_leaving_stale_values()
    {
        var dir = Path.Combine(Path.GetTempPath(), "wahapedia-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            File.WriteAllText(Path.Combine(dir, "Factions.csv"), "id|name|link|\nfaction-1|Orks|/wh40k11ed/factions/orks/|\n");
            File.WriteAllText(Path.Combine(dir, "Stratagems.csv"), """
                faction_id|name|id|type|cp_cost|legend|turn|phase|detachment|detachment_id|description|
                faction-1|Green Tide|000000009|Battle Tactic Stratagem|2|New lore|Your turn|Fight phase|War Horde|det-1|<b>WHEN:</b> Fight phase.<br><b>EFFECT:</b> Updated effect.|
                """);
            var existing = new Stratagem
            {
                Name = "Green Tide",
                CPCost = 1,
                Effect = "Old effect.",
                Phase = "Shooting phase"
            };
            var roster = new FactionRoster
            {
                Name = "Orks",
                Detachments = [new Detachment { Name = "War Horde", Stratagems = [existing] }]
            };
            var definition = new DataSetDefinition();

            var imported = WahapediaStratagemImporter.ImportDirectory(dir, definition, [roster], []);

            Assert.Equal(1, imported);
            var updated = Assert.Single(roster.Detachments.Single().Stratagems);
            Assert.NotSame(existing, updated);
            Assert.Equal(2, updated.CPCost);
            Assert.Equal("Fight phase.", updated.When);
            Assert.Equal("Updated effect.", updated.Effect);
            Assert.Equal("War Horde", updated.DetachmentName);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Older_core_categories_and_out_of_scope_modes_are_not_imported()
    {
        var dir = Path.Combine(Path.GetTempPath(), "wahapedia-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            File.WriteAllText(Path.Combine(dir, "Factions.csv"), "id|name|link|\n");
            File.WriteAllText(Path.Combine(dir, "Stratagems.csv"), """
                faction_id|name|id|type|cp_cost|legend|turn|phase|detachment|detachment_id|description|
                |Old Core|000000001|Core – Battle Tactic Stratagem|1|Flavour|Your turn|Shooting phase|||<b>WHEN:</b> Any phase.<br><b>EFFECT:</b> Old.|
                |Boarding Only|000000002|Boarding Actions – Battle Tactic Stratagem|1|Flavour|Your turn|Shooting phase|||<b>WHEN:</b> Any phase.<br><b>EFFECT:</b> Out of scope.|
                """);
            var definition = new DataSetDefinition();
            var warnings = new List<string>();
            var count = WahapediaStratagemImporter.ImportDirectory(dir, definition, [], warnings);
            Assert.Equal(0, count);
            Assert.Empty(definition.CoreStratagems);
            Assert.Equal(DataSetFeatures.None, definition.Features);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
