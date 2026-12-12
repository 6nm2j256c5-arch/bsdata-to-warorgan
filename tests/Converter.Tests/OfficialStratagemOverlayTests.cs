using System.Text.Json;
using System.Text.Json.Nodes;
using WarOrgan.Model.DataSet;
using WarOrgan.Model.Faction;
using WarOrganConverter.Emit;

namespace Converter.Tests;

public class OfficialStratagemOverlayTests
{
    private static string WriteOverlay(string faction = "Death Guard", string status = "official-verified", string detachment = "Contagion Engines")
    {
        var path = Path.Combine(Path.GetTempPath(), $"dg-overlay-{Guid.NewGuid():N}.json");
        var overlay = new
        {
            schemaVersion = "1.0",
            faction,
            rulesetVersion = "Faction Pack v1.4",
            effectiveDate = "2026-12-09",
            sources = new[]
            {
                new { id = "dg-pack", title = "Death Guard Faction Pack", url = "https://www.warhammer-community.com/example.pdf", version = "v1.4", publicationDate = "2026-12-09" }
            },
            coreStratagems = new[]
            {
                new
                {
                    sourceId = "dg-pack", sourceVersion = "v1.4", effectiveDate = "2026-12-09", verificationStatus = status,
                    data = new { Name = "Core Test", CPCost = 1, Phase = "Shooting", When = "When a unit is selected.", Target = "One unit.", Effect = "Resolve the effect.", Restrictions = "" }
                }
            },
            detachments = new[]
            {
                new
                {
                    name = detachment,
                    stratagems = new[]
                    {
                        new
                        {
                            sourceId = "dg-pack", sourceVersion = "v1.4", effectiveDate = "2026-12-09", verificationStatus = "official-verified",
                            data = new { Name = "Detachment Test", CPCost = 2, Phase = "Fight", When = "When a unit fights.", Target = "One unit.", Effect = "Resolve the effect.", Restrictions = "" }
                        }
                    }
                }
            }
        };
        File.WriteAllText(path, JsonSerializer.Serialize(overlay));
        return path;
    }

    private static (DataSetDefinition Definition, List<FactionRoster> Rosters, BuildReport Report) Model()
    {
        var definition = new DataSetDefinition();
        var roster = new FactionRoster { Name = "Death Guard" };
        roster.Detachments.Add(new Detachment { Name = "Contagion Engines" });
        var legacy = new Detachment { Name = "Virulent Vectorium" };
        legacy.Stratagems.Add(new WarOrgan.Model.Faction.Stratagem { Name = "Unverified legacy entry", Category = "Virulent Vectorium", CPCost = 1, When = "Old trigger", Effect = "Old effect" });
        roster.Detachments.Add(legacy);
        definition.CoreStratagems.Add(new WarOrgan.Model.Faction.Stratagem { Name = "Legacy core", Category = "Core", CPCost = 1, When = "Old trigger", Effect = "Old effect" });
        return (definition, [roster], new BuildReport());
    }

    [Fact]
    public void Applies_core_and_detachment_stratagems_with_model_supported_category_identity()
    {
        var path = WriteOverlay();
        try
        {
            var (definition, rosters, report) = Model();
            OfficialStratagemOverlay.Apply(path, definition, rosters, report);

            var core = Assert.Single(definition.CoreStratagems);
            Assert.Equal("Core", core.Category);
            Assert.Equal("Core Test", core.Name);
            var detachment = Assert.Single(rosters[0].Detachments[0].Stratagems);
            Assert.Equal("Contagion Engines", detachment.Category);
            Assert.Equal("Detachment Test", detachment.Name);
            Assert.Empty(rosters[0].Detachments.Single(d => d.Name == "Virulent Vectorium").Stratagems);
            Assert.DoesNotContain(definition.CoreStratagems, x => x.Name == "Legacy core");
            Assert.Contains(report.Notes, n => n.Contains("Source-verified stratagem overlay applied", StringComparison.Ordinal));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Rejects_non_death_guard_overlay()
    {
        var path = WriteOverlay(faction: "Chaos Knights");
        try
        {
            var (definition, rosters, report) = Model();
            Assert.Throws<InvalidDataException>(() => OfficialStratagemOverlay.Apply(path, definition, rosters, report));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Rejects_records_without_official_verification()
    {
        var path = WriteOverlay(status: "official-partial");
        try
        {
            var (definition, rosters, report) = Model();
            Assert.Throws<InvalidDataException>(() => OfficialStratagemOverlay.Apply(path, definition, rosters, report));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Rejects_unknown_detachment_names()
    {
        var path = WriteOverlay(detachment: "Not a real detachment");
        try
        {
            var (definition, rosters, report) = Model();
            Assert.Throws<InvalidDataException>(() => OfficialStratagemOverlay.Apply(path, definition, rosters, report));
        }
        finally { File.Delete(path); }
    }
    [Fact]
    public void Rejects_unknown_source_ids()
    {
        var path = WriteOverlay();
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(path))!;
            root["coreStratagems"]![0]!["sourceId"] = "missing-source";
            File.WriteAllText(path, root.ToJsonString());
            var (definition, rosters, report) = Model();
            Assert.Throws<InvalidDataException>(() => OfficialStratagemOverlay.Apply(path, definition, rosters, report));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Rejects_negative_cp_costs()
    {
        var path = WriteOverlay();
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(path))!;
            root["coreStratagems"]![0]!["data"]!["CPCost"] = -1;
            File.WriteAllText(path, root.ToJsonString());
            var (definition, rosters, report) = Model();
            Assert.Throws<InvalidDataException>(() => OfficialStratagemOverlay.Apply(path, definition, rosters, report));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Rejects_records_missing_target_text()
    {
        var path = WriteOverlay();
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(path))!;
            root["coreStratagems"]![0]!["data"]!["Target"] = "";
            File.WriteAllText(path, root.ToJsonString());
            var (definition, rosters, report) = Model();
            Assert.Throws<InvalidDataException>(() => OfficialStratagemOverlay.Apply(path, definition, rosters, report));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Accepts_secondary_verified_records_and_reports_their_provenance_status()
    {
        var path = WriteOverlay(status: "secondary-verified");
        try
        {
            var (definition, rosters, report) = Model();
            OfficialStratagemOverlay.Apply(path, definition, rosters, report);

            Assert.Single(definition.CoreStratagems);
            Assert.Contains(report.Notes, n => n.Contains("1 secondary-verified record(s)", StringComparison.Ordinal));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Rejects_summary_only_records()
    {
        var path = WriteOverlay(status: "summary-only");
        try
        {
            var (definition, rosters, report) = Model();
            Assert.Throws<InvalidDataException>(() => OfficialStratagemOverlay.Apply(path, definition, rosters, report));
        }
        finally { File.Delete(path); }
    }

}
