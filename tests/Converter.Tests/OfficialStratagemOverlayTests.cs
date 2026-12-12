using System.Text.Json;
using System.Text.Json.Nodes;
using WarOrgan.Model.DataSet;
using WarOrgan.Model.Faction;
using WarOrganConverter.Emit;

namespace Converter.Tests;

public class OfficialStratagemOverlayTests
{
    private static object Record(string name, string category, string status = "official-verified")
    {
        if (!DeathGuardStratagemCatalog.TryGetExpectedCPCost(category, name, out var cpCost))
            throw new InvalidOperationException($"Missing test CP cost for {category}/{name}.");
        return new
        {
            sourceId = "dg-pack",
            sourceVersion = "v1.4",
            effectiveDate = "2026-12-09",
            verificationStatus = status,
            data = new
            {
                Name = name,
                CPCost = cpCost,
                Phase = "Shooting",
                When = "When a unit is selected.",
                Target = "One unit.",
                Effect = "Resolve the effect.",
                Restrictions = ""
            }
        };
    }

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
                new { id = "dg-pack", title = "Death Guard Faction Pack", url = "https://example.com/death-guard-faction-pack.pdf", version = "v1.4", publicationDate = "2026-12-09" }
            },
            coreStratagems = DeathGuardStratagemCatalog.CoreNames
                .Select((name, i) => Record(name, "Core", i == 0 ? status : "official-verified"))
                .ToArray(),
            detachments = DeathGuardStratagemCatalog.DetachmentNames.Select(pair =>
            {
                var name = pair.Key == "Contagion Engines" ? detachment : pair.Key;
                var stratagems = pair.Value.Select(stratagemName => Record(stratagemName, pair.Key)).ToArray();
                return new { name, stratagems };
            }).ToArray()
        };
        File.WriteAllText(path, JsonSerializer.Serialize(overlay));
        return path;
    }

    private static (DataSetDefinition Definition, List<FactionRoster> Rosters, BuildReport Report) Model()
    {
        var definition = new DataSetDefinition();
        var roster = new FactionRoster { Name = "Death Guard" };
        foreach (var name in DeathGuardStratagemCatalog.DetachmentNames.Keys)
            roster.Detachments.Add(new Detachment { Name = name });

        roster.Detachments.Single(d => d.Name == "Virulent Vectorium").Stratagems.Add(
            new WarOrgan.Model.Faction.Stratagem { Name = "Unverified legacy entry", Category = "Virulent Vectorium", CPCost = 1, When = "Old trigger", Effect = "Old effect" });
        definition.CoreStratagems.Add(
            new WarOrgan.Model.Faction.Stratagem { Name = "Legacy core", Category = "Core", CPCost = 1, When = "Old trigger", Effect = "Old effect" });
        return (definition, [roster], new BuildReport());
    }

    private static void AssertLegacyEntriesRemain((DataSetDefinition Definition, List<FactionRoster> Rosters, BuildReport Report) model)
    {
        Assert.Contains(model.Definition.CoreStratagems, x => x.Name == "Legacy core");
        Assert.Contains(model.Rosters[0].Detachments.Single(d => d.Name == "Virulent Vectorium").Stratagems, x => x.Name == "Unverified legacy entry");
    }

    [Fact]
    public void Applies_complete_core_and_detachment_stratagems_with_detachment_identity()
    {
        var path = WriteOverlay();
        try
        {
            var model = Model();
            OfficialStratagemOverlay.Apply(path, model.Definition, model.Rosters, model.Report);

            Assert.Equal(10, model.Definition.CoreStratagems.Count);
            var core = model.Definition.CoreStratagems[0];
            Assert.Equal("Core", core.Category);
            Assert.Equal("Command Re-roll", core.Name);

            var contagion = model.Rosters[0].Detachments.Single(d => d.Name == "Contagion Engines");
            Assert.Equal(3, contagion.Stratagems.Count);
            Assert.Equal("Contagion Engines", contagion.Stratagems[0].Category);
            Assert.Equal("Fresh Vectors", contagion.Stratagems[0].Name);

            var virulent = model.Rosters[0].Detachments.Single(d => d.Name == "Virulent Vectorium");
            Assert.Equal(6, virulent.Stratagems.Count);
            Assert.DoesNotContain(virulent.Stratagems, x => x.Name == "Unverified legacy entry");
            Assert.DoesNotContain(model.Definition.CoreStratagems, x => x.Name == "Legacy core");
            Assert.Contains(model.Report.Notes, n => n.Contains("10 Core Stratagem(s)", StringComparison.Ordinal)
                && n.Contains("45 detachment Stratagem(s)", StringComparison.Ordinal));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Rejects_non_death_guard_overlay()
    {
        var path = WriteOverlay(faction: "Chaos Knights");
        try
        {
            var model = Model();
            Assert.Throws<InvalidDataException>(() => OfficialStratagemOverlay.Apply(path, model.Definition, model.Rosters, model.Report));
            AssertLegacyEntriesRemain(model);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Rejects_records_without_official_verification()
    {
        var path = WriteOverlay(status: "official-partial");
        try
        {
            var model = Model();
            Assert.Throws<InvalidDataException>(() => OfficialStratagemOverlay.Apply(path, model.Definition, model.Rosters, model.Report));
            AssertLegacyEntriesRemain(model);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Rejects_unknown_detachment_names()
    {
        var path = WriteOverlay(detachment: "Not a real detachment");
        try
        {
            var model = Model();
            Assert.Throws<InvalidDataException>(() => OfficialStratagemOverlay.Apply(path, model.Definition, model.Rosters, model.Report));
            AssertLegacyEntriesRemain(model);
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
            var model = Model();
            Assert.Throws<InvalidDataException>(() => OfficialStratagemOverlay.Apply(path, model.Definition, model.Rosters, model.Report));
            AssertLegacyEntriesRemain(model);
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
            var model = Model();
            Assert.Throws<InvalidDataException>(() => OfficialStratagemOverlay.Apply(path, model.Definition, model.Rosters, model.Report));
            AssertLegacyEntriesRemain(model);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Rejects_wrong_cp_cost_even_when_it_is_non_negative()
    {
        var path = WriteOverlay();
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(path))!;
            root["coreStratagems"]![9]!["data"]!["CPCost"] = 1;
            File.WriteAllText(path, root.ToJsonString());
            var model = Model();
            Assert.Throws<InvalidDataException>(() => OfficialStratagemOverlay.Apply(path, model.Definition, model.Rosters, model.Report));
            AssertLegacyEntriesRemain(model);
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
            var model = Model();
            Assert.Throws<InvalidDataException>(() => OfficialStratagemOverlay.Apply(path, model.Definition, model.Rosters, model.Report));
            AssertLegacyEntriesRemain(model);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Accepts_secondary_verified_records_and_reports_their_provenance_status()
    {
        var path = WriteOverlay(status: "secondary-verified");
        try
        {
            var model = Model();
            OfficialStratagemOverlay.Apply(path, model.Definition, model.Rosters, model.Report);

            Assert.Equal(10, model.Definition.CoreStratagems.Count);
            Assert.Contains(model.Report.Notes, n => n.Contains("1 secondary-verified record(s)", StringComparison.Ordinal));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Rejects_summary_only_records()
    {
        var path = WriteOverlay(status: "summary-only");
        try
        {
            var model = Model();
            Assert.Throws<InvalidDataException>(() => OfficialStratagemOverlay.Apply(path, model.Definition, model.Rosters, model.Report));
            AssertLegacyEntriesRemain(model);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Rejects_wrong_stratagem_name_even_when_record_count_is_complete()
    {
        var path = WriteOverlay();
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(path))!;
            root["coreStratagems"]![0]!["data"]!["Name"] = "Not a Core Stratagem";
            File.WriteAllText(path, root.ToJsonString());
            var model = Model();
            Assert.Throws<InvalidDataException>(() => OfficialStratagemOverlay.Apply(path, model.Definition, model.Rosters, model.Report));
            AssertLegacyEntriesRemain(model);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Rejects_incomplete_core_stratagem_list_without_clearing_existing_data()
    {
        var path = WriteOverlay();
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(path))!;
            root["coreStratagems"]!.AsArray().RemoveAt(9);
            File.WriteAllText(path, root.ToJsonString());
            var model = Model();
            Assert.Throws<InvalidDataException>(() => OfficialStratagemOverlay.Apply(path, model.Definition, model.Rosters, model.Report));
            AssertLegacyEntriesRemain(model);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Rejects_incomplete_detachment_stratagem_list_without_clearing_existing_data()
    {
        var path = WriteOverlay();
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(path))!;
            root["detachments"]!.AsArray()[0]!["stratagems"]!.AsArray().RemoveAt(5);
            File.WriteAllText(path, root.ToJsonString());
            var model = Model();
            Assert.Throws<InvalidDataException>(() => OfficialStratagemOverlay.Apply(path, model.Definition, model.Rosters, model.Report));
            AssertLegacyEntriesRemain(model);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Rejects_missing_detachment_entry_without_clearing_existing_data()
    {
        var path = WriteOverlay();
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(path))!;
            root["detachments"]!.AsArray().RemoveAt(8);
            File.WriteAllText(path, root.ToJsonString());
            var model = Model();
            Assert.Throws<InvalidDataException>(() => OfficialStratagemOverlay.Apply(path, model.Definition, model.Rosters, model.Report));
            AssertLegacyEntriesRemain(model);
        }
        finally { File.Delete(path); }
    }
}
