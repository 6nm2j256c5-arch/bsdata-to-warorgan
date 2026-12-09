using WarOrgan.Model.Faction;
using WarOrganConverter.Import;

namespace Converter.Tests;

public class WahapediaDetachmentImporterTests
{
    [Fact]
    public void Adds_missing_detachments_and_imports_rule_text_and_enhancements_by_source_id()
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(Path.Combine(directory.Path, "Factions.csv"), """
            id|name|link|
            custodes|Adeptus Custodes|/wh40k11ed/factions/adeptus-custodes/|
            """);
        File.WriteAllText(Path.Combine(directory.Path, "Datasheets.csv"), """
            id|name|link|faction_id|
            ds-shield-captain|Shield-Captain|/datasheets/shield-captain/|custodes|
            """);
        File.WriteAllText(Path.Combine(directory.Path, "Datasheets_enhancements.csv"), """
            datasheet_id|enhancement_id|
            ds-shield-captain|enhancement-1|
            """);
        File.WriteAllText(Path.Combine(directory.Path, "Detachments.csv"), """
            id|faction_id|name|legend|type|dp|force_disposition|
            det-1|custodes|Shield Host|Lore|Detachment|2|Reconnaissance; Disruption|
            """);
        File.WriteAllText(Path.Combine(directory.Path, "Detachment_abilities.csv"), """
            id|faction_id|name|legend|description|detachment|detachment_id|
            ability-1|custodes|Martial Ka'tah|Lore|Each time this unit fights, improve its skill.|Shield Host|det-1|
            """);
        File.WriteAllText(Path.Combine(directory.Path, "Enhancements.csv"), """
            id|faction_id|name|legend|description|cost|detachment|detachment_id|upgrade|support_leader|
            enhancement-1|custodes|Auric Mantle|Lore|Character model only.|15|Shield Host|det-1|false||
            """);
        File.WriteAllText(Path.Combine(directory.Path, "Detachments_chapter_dp.csv"), """
            detachment_id|keyword|dp|
            det-1|ADEPTUS CUSTODES|3|
            missing-det|UNKNOWN CHAPTER|2|
            """);

        var roster = new FactionRoster { Name = "Adeptus Custodes" };
        var warnings = new List<string>();

        var added = WahapediaDetachmentImporter.ImportDirectory(directory.Path, [roster], warnings);

        Assert.Equal(1, added);
        var detachment = Assert.Single(roster.Detachments);
        Assert.Equal("Shield Host", detachment.Name);
        Assert.Equal(2, detachment.Cost);
        Assert.Equal(["Reconnaissance", "Disruption"], detachment.ForceDispositions);
        Assert.Equal("Martial Ka'tah", detachment.Rule!.Title);
        Assert.Contains("improve its skill", detachment.Rule.Text);
        var enhancement = Assert.Single(detachment.Enhancements);
        Assert.Equal("Auric Mantle", enhancement.Name);
        Assert.Equal(15, enhancement.Cost);
        Assert.Equal("Character model only.", enhancement.Description);
        Assert.Equal(["Shield-Captain"], enhancement.RequiredUnitNames);
        Assert.Contains(warnings, warning => warning.Contains("chapter-specific DP 3"));
        Assert.Contains(warnings, warning => warning.Contains("orphan chapter DP row") && warning.Contains("missing-det"));
    }

    [Fact]
    public void Updates_existing_enhancement_price_and_description_from_new_export()
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(Path.Combine(directory.Path, "Factions.csv"), "id|name|link|\ncustodes|Adeptus Custodes|/factions/custodes/|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Datasheets.csv"), "id|name|link|faction_id|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Datasheets_enhancements.csv"), "datasheet_id|enhancement_id|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Detachments.csv"), "id|faction_id|name|legend|type|dp|force_disposition|\ndet-1|custodes|Shield Host||Detachment|2|Reconnaissance|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Detachment_abilities.csv"), "id|faction_id|name|legend|description|detachment|detachment_id|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Enhancements.csv"), """
            id|faction_id|name|legend|description|cost|detachment|detachment_id|upgrade|support_leader|
            enhancement-1|custodes|Auric Mantle|Lore|Updated wording.|20|Shield Host|det-1|true||
            """);

        var existingEnhancement = new Enhancement
        {
            Name = "Auric Mantle",
            Description = "Old wording.",
            Cost = 15,
            Features = EnhancementFeature.None
        };
        var roster = new FactionRoster
        {
            Name = "Adeptus Custodes",
            Detachments = [new Detachment
            {
                Name = "Shield Host",
                Enhancements = [existingEnhancement]
            }]
        };

        WahapediaDetachmentImporter.ImportDirectory(directory.Path, [roster], []);

        var updated = Assert.Single(roster.Detachments.Single().Enhancements);
        Assert.Same(existingEnhancement, updated);
        Assert.Equal(20, updated.Cost);
        Assert.Equal("Updated wording.", updated.Description);
        Assert.Equal(EnhancementFeature.Upgrade, updated.Features);
    }

    [Fact]
    public void Does_not_add_a_duplicate_detachment_when_bsdata_already_contains_it()
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(Path.Combine(directory.Path, "Factions.csv"), "id|name|link|\ncustodes|Adeptus Custodes|/factions/custodes/|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Datasheets.csv"), "id|name|link|faction_id|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Datasheets_enhancements.csv"), "datasheet_id|enhancement_id|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Detachments.csv"), "id|faction_id|name|legend|type|dp|force_disposition|\ndet-1|custodes|Shield Host||Detachment|2|Reconnaissance|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Detachment_abilities.csv"), "id|faction_id|name|legend|description|detachment|detachment_id|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Enhancements.csv"), "id|faction_id|name|legend|description|cost|detachment|detachment_id|upgrade|supportLeader|\n");

        var existing = new Detachment { Name = "Shield Host", Cost = 1 };
        var roster = new FactionRoster { Name = "Adeptus Custodes", Detachments = [existing] };
        var added = WahapediaDetachmentImporter.ImportDirectory(directory.Path, [roster], []);

        Assert.Equal(0, added);
        Assert.Same(existing, Assert.Single(roster.Detachments));
        Assert.Equal(2, existing.Cost);
        Assert.Equal(["Reconnaissance"], existing.ForceDispositions);
    }


    [Fact]
    public void Does_not_invent_missing_detachment_DP_or_overwrite_existing_cost()
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(Path.Combine(directory.Path, "Factions.csv"), "id|name|link|\ncustodes|Adeptus Custodes|/factions/custodes/|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Datasheets.csv"), "id|name|link|faction_id|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Datasheets_enhancements.csv"), "datasheet_id|enhancement_id|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Detachments.csv"), "id|faction_id|name|legend|type|dp|force_disposition|\ndet-1|custodes|Shield Host||Detachment||Reconnaissance|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Detachment_abilities.csv"), "id|faction_id|name|legend|description|detachment|detachment_id|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Enhancements.csv"), "id|faction_id|name|legend|description|cost|detachment|detachment_id|upgrade|support_leader|\n");

        var existing = new Detachment { Name = "Shield Host", Cost = 3, ForceDispositions = ["Priority Assets"] };
        var roster = new FactionRoster { Name = "Adeptus Custodes", Detachments = [existing] };
        var warnings = new List<string>();

        WahapediaDetachmentImporter.ImportDirectory(directory.Path, [roster], warnings);

        Assert.Same(existing, Assert.Single(roster.Detachments));
        Assert.Equal(3, existing.Cost);
        Assert.Equal(["Reconnaissance"], existing.ForceDispositions);
        Assert.Contains(warnings, warning => warning.Contains("will not invent or overwrite its cost"));
    }

    [Fact]
    public void Does_not_create_a_detachment_when_its_DP_is_missing()
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(Path.Combine(directory.Path, "Factions.csv"), "id|name|link|\ncustodes|Adeptus Custodes|/factions/custodes/|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Datasheets.csv"), "id|name|link|faction_id|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Datasheets_enhancements.csv"), "datasheet_id|enhancement_id|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Detachments.csv"), "id|faction_id|name|legend|type|dp|force_disposition|\ndet-1|custodes|Shield Host||Detachment||Reconnaissance|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Detachment_abilities.csv"), "id|faction_id|name|legend|description|detachment|detachment_id|\n");
        File.WriteAllText(Path.Combine(directory.Path, "Enhancements.csv"), "id|faction_id|name|legend|description|cost|detachment|detachment_id|upgrade|support_leader|\n");

        var roster = new FactionRoster { Name = "Adeptus Custodes" };
        var warnings = new List<string>();

        WahapediaDetachmentImporter.ImportDirectory(directory.Path, [roster], warnings);

        Assert.Empty(roster.Detachments);
        Assert.Contains(warnings, warning => warning.Contains("will not invent or overwrite its cost"));
    }

    [Fact]
    [Fact]\n    public void Adds_missing_DP_detachment_as_placeholder_when_official_MFM_will_supply_cost()
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(Path.Combine(directory.Path, "Factions.csv"), """
            id|name|link|
            custodes|Adeptus Custodes|/factions/custodes/|
            """);
        File.WriteAllText(Path.Combine(directory.Path, "Datasheets.csv"), "id|name|link|faction_id|\\n");
        File.WriteAllText(Path.Combine(directory.Path, "Datasheets_enhancements.csv"), "datasheet_id|enhancement_id|\\n");
        File.WriteAllText(Path.Combine(directory.Path, "Detachments.csv"), """
            id|faction_id|name|legend|type|dp|force_disposition|
            det-1|custodes|Shield Host||Detachment||Reconnaissance|
            """);
        File.WriteAllText(Path.Combine(directory.Path, "Detachment_abilities.csv"), "id|faction_id|name|legend|description|detachment|detachment_id|\\n");
        File.WriteAllText(Path.Combine(directory.Path, "Enhancements.csv"), "id|faction_id|name|legend|description|cost|detachment|detachment_id|upgrade|support_leader|\\n");

        var roster = new FactionRoster { Name = "Adeptus Custodes" };
        var warnings = new List<string>();

        var added = WahapediaDetachmentImporter.ImportDirectory(directory.Path, [roster], warnings, allowMissingDpForOfficialMfm: true);

        Assert.Equal(1, added);
        var detachment = Assert.Single(roster.Detachments);
        Assert.Equal("Shield Host", detachment.Name);
        Assert.Equal(0, detachment.Cost);
        Assert.Equal(["Reconnaissance"], detachment.ForceDispositions);
        Assert.Contains(warnings, warning => warning.Contains("will not invent or overwrite its cost"));
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        public TemporaryDirectory() => Directory.CreateDirectory(Path);
        public void Dispose() => Directory.Delete(Path, recursive: true);
    }
}
