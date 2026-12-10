using System.Text.Json;
using WarOrgan.Model.Faction;
using WarOrgan.Model.Unit;
using WarOrgan.Model.Unit.Wargear;
using WarOrganConverter.Import;

namespace Converter.Tests;

public class MfmPointsApplierTests
{
    [Fact]
    public void Applies_official_MFM_costs_only_after_all_tiers_validate()
    {
        var directory = Path.Combine(Path.GetTempPath(), "mfm-applier-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var unit = new Unit { DisplayName = "Plague Marines" };
            unit.Points.Add(new PointsDefinition { ModelCount = 5, Cost = 90 });
            unit.Points.Add(new PointsDefinition { ModelCount = 7, Cost = 125 });
            AddComposition(unit, 5, 7, "Plague Marine");
            var roster = new FactionRoster { Name = "Death Guard" };
            roster.Units.Add(unit);
            var report = Report(
                new MfmUnitPointCandidate { Name = "PLAGUE MARINES", Models = 5, Points = 95 },
                new MfmUnitPointCandidate { Name = "PLAGUE MARINES", Models = 7, Points = 130 },
                new MfmUnitPointCandidate { Name = "NURGLINGS", Models = 3, Points = 40 });
            File.WriteAllText(Path.Combine(directory, "death-guard.json"), JsonSerializer.Serialize(report));

            var warnings = new List<string>();
            var applied = MfmPointsApplier.ApplyDirectory(directory, [roster], warnings);

            Assert.Equal(2, applied);
            Assert.Equal([95, 130], unit.Points.Select(x => x.Cost));
            Assert.Equal([6, 7], unit.Points.Select(x => x.ModelCount));
            Assert.Contains(warnings, x => x.Contains("NURGLINGS", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Applies_changed_copy_count_bands_by_order_after_all_model_tiers_validate()
    {
        var directory = Path.Combine(Path.GetTempPath(), "mfm-applier-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var unit = new Unit { DisplayName = "Knight Tyrant" };
            unit.Points.Add(new PointsDefinition { ModelCount = 1, Cost = 390, UnitCount = 1 });
            unit.Points.Add(new PointsDefinition { ModelCount = 1, Cost = 410, UnitCount = 2 });
            AddComposition(unit, 1, 1, "Knight Tyrant");
            var roster = new FactionRoster { Name = "Death Guard" };
            roster.Units.Add(unit);
            var report = Report(
                new MfmUnitPointCandidate { Name = "KNIGHT TYRANT", Models = 1, Points = 400, CostCondition = "first-second", UnitCount = 2 },
                new MfmUnitPointCandidate { Name = "KNIGHT TYRANT", Models = 1, Points = 420, CostCondition = "third-plus", UnitCount = 3 });
            File.WriteAllText(Path.Combine(directory, "death-guard.json"), JsonSerializer.Serialize(report));

            var applied = MfmPointsApplier.ApplyDirectory(directory, [roster], []);

            Assert.Equal(2, applied);
            Assert.Equal([400, 420], unit.Points.Select(x => x.Cost));
            Assert.Equal([2, 3], unit.Points.Select(x => x.UnitCount));
            Assert.Equal([1, 1], unit.Points.Select(x => x.ModelCount));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Rebuilds_new_MFM_copy_bands_from_current_Wahapedia_composition()
    {
        var directory = Path.Combine(Path.GetTempPath(), "mfm-applier-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var unit = new Unit { DisplayName = "Blightlord Terminators" };
            unit.Points.Add(new PointsDefinition { ModelCount = 3, Cost = 185 });
            unit.Points.Add(new PointsDefinition { ModelCount = 5, Cost = 300 });
            unit.Points.Add(new PointsDefinition { ModelCount = 10, Cost = 370 });
            AddComposition(unit, 3, 10, "Blightlord Terminator");
            var roster = new FactionRoster { Name = "Death Guard" };
            roster.Units.Add(unit);
            var report = Report(
                new MfmUnitPointCandidate { Name = "BLIGHTLORD TERMINATORS", Models = 3, Points = 195, CostCondition = "first-second", UnitCount = 2 },
                new MfmUnitPointCandidate { Name = "BLIGHTLORD TERMINATORS", Models = 5, Points = 320, CostCondition = "first-second", UnitCount = 2 },
                new MfmUnitPointCandidate { Name = "BLIGHTLORD TERMINATORS", Models = 10, Points = 390, CostCondition = "first-second", UnitCount = 2 },
                new MfmUnitPointCandidate { Name = "BLIGHTLORD TERMINATORS", Models = 3, Points = 215, CostCondition = "third-plus", UnitCount = 3 },
                new MfmUnitPointCandidate { Name = "BLIGHTLORD TERMINATORS", Models = 5, Points = 340, CostCondition = "third-plus", UnitCount = 3 },
                new MfmUnitPointCandidate { Name = "BLIGHTLORD TERMINATORS", Models = 10, Points = 420, CostCondition = "third-plus", UnitCount = 3 });
            File.WriteAllText(Path.Combine(directory, "death-guard.json"), JsonSerializer.Serialize(report));

            var applied = MfmPointsApplier.ApplyDirectory(directory, [roster], []);

            Assert.Equal(6, applied);
            Assert.Equal(
                [(2, 4, 195), (2, 9, 320), (2, 10, 390), (3, 4, 215), (3, 9, 340), (3, 10, 420)],
                unit.Points.Select(x => (x.UnitCount, x.ModelCount, x.Cost)));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Applies_official_points_to_a_new_unit_when_current_composition_is_available()
    {
        var directory = Path.Combine(Path.GetTempPath(), "mfm-applier-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var unit = new Unit { DisplayName = "New MFM Unit" };
            AddComposition(unit, 2, 3, "New MFM Model");
            var roster = new FactionRoster { Name = "Death Guard" };
            roster.Units.Add(unit);
            var report = Report(
                new MfmUnitPointCandidate { Name = "NEW MFM UNIT", Models = 2, Points = 100 },
                new MfmUnitPointCandidate { Name = "NEW MFM UNIT", Models = 3, Points = 150 });
            File.WriteAllText(Path.Combine(directory, "death-guard.json"), JsonSerializer.Serialize(report));

            var applied = MfmPointsApplier.ApplyDirectory(directory, [roster], []);

            Assert.Equal(2, applied);
            Assert.Equal([(2, 100), (3, 150)], unit.Points.Select(x => (x.ModelCount, x.Cost)));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Rejects_tier_mismatch_without_partially_changing_any_cost()
    {
        var directory = Path.Combine(Path.GetTempPath(), "mfm-applier-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var unit = new Unit { DisplayName = "Plague Marines" };
            unit.Points.Add(new PointsDefinition { ModelCount = 5, Cost = 90 });
            unit.Points.Add(new PointsDefinition { ModelCount = 7, Cost = 125 });
            AddComposition(unit, 5, 7, "Plague Marine");
            var roster = new FactionRoster { Name = "Death Guard" };
            roster.Units.Add(unit);
            var report = Report(
                new MfmUnitPointCandidate { Name = "PLAGUE MARINES", Models = 6, Points = 95 });
            File.WriteAllText(Path.Combine(directory, "death-guard.json"), JsonSerializer.Serialize(report));

            Assert.Throws<InvalidDataException>(() =>
                MfmPointsApplier.ApplyDirectory(directory, [roster], []));

            Assert.Equal([90, 125], unit.Points.Select(x => x.Cost));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Rejects_overlapping_model_tier_boundaries_without_mutating_points()
    {
        var directory = Path.Combine(Path.GetTempPath(), "mfm-applier-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var unit = new Unit { DisplayName = "Custodian Wardens" };
            unit.Points.Add(new PointsDefinition { ModelCount = 4, Cost = 190 });
            unit.Points.Add(new PointsDefinition { ModelCount = 5, Cost = 285 });
            AddComposition(unit, 4, 5, "Custodian Warden");
            var roster = new FactionRoster { Name = "Death Guard" };
            roster.Units.Add(unit);
            var report = Report(
                new MfmUnitPointCandidate { Name = "CUSTODIAN WARDENS", Models = 2, Points = 190 },
                new MfmUnitPointCandidate { Name = "CUSTODIAN WARDENS", Models = 3, Points = 285 });
            File.WriteAllText(Path.Combine(directory, "death-guard.json"), JsonSerializer.Serialize(report));

            Assert.Throws<InvalidDataException>(() =>
                MfmPointsApplier.ApplyDirectory(directory, [roster], []));
            Assert.Equal([190, 285], unit.Points.Select(x => x.Cost));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Accepts_current_official_rules_host_for_MFM_capture()
    {
        var directory = Path.Combine(Path.GetTempPath(), "mfm-applier-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var unit = new Unit { DisplayName = "Typhus" };
            unit.Points.Add(new PointsDefinition { ModelCount = 1, Cost = 90 });
            AddComposition(unit, 1, 1, "Typhus");
            var roster = new FactionRoster { Name = "Death Guard" };
            roster.Units.Add(unit);
            var report = Report(new MfmUnitPointCandidate { Name = "TYPHUS", Models = 1, Points = 105 });
            report.SourceUrl = "https://40k-rules.warhammer-community.com/en/death-guard";
            File.WriteAllText(Path.Combine(directory, "death-guard.json"), JsonSerializer.Serialize(report));

            var applied = MfmPointsApplier.ApplyDirectory(directory, [roster], []);

            Assert.Equal(1, applied);
            Assert.Equal(105, unit.Points.Single().Cost);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Rejects_non_official_source_provenance()
    {
        var directory = Path.Combine(Path.GetTempPath(), "mfm-applier-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var unit = new Unit { DisplayName = "Typhus" };
            unit.Points.Add(new PointsDefinition { ModelCount = 1, Cost = 80 });
            AddComposition(unit, 1, 1, "Typhus");
            var roster = new FactionRoster { Name = "Death Guard" };
            roster.Units.Add(unit);
            var report = Report(new MfmUnitPointCandidate { Name = "TYPHUS", Models = 1, Points = 90 });
            report.SourceUrl = "https://example.com/fake-mfm";
            File.WriteAllText(Path.Combine(directory, "death-guard.json"), JsonSerializer.Serialize(report));

            Assert.Throws<InvalidDataException>(() =>
                MfmPointsApplier.ApplyDirectory(directory, [roster], []));
            Assert.Equal(80, unit.Points.Single().Cost);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Rejects_mixed_MFM_versions_before_mutating_any_roster()
    {
        var directory = Path.Combine(Path.GetTempPath(), "mfm-applier-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var deathGuardUnit = new Unit { DisplayName = "Typhus" };
            deathGuardUnit.Points.Add(new PointsDefinition { ModelCount = 1, Cost = 90 });
            AddComposition(deathGuardUnit, 1, 1, "Typhus");
            var deathGuard = new FactionRoster { Name = "Death Guard" };
            deathGuard.Units.Add(deathGuardUnit);

            var orkUnit = new Unit { DisplayName = "Gretchin" };
            orkUnit.Points.Add(new PointsDefinition { ModelCount = 20, Cost = 80 });
            AddComposition(orkUnit, 20, 30, "Gretchin");
            var orks = new FactionRoster { Name = "Orks" };
            orks.Units.Add(orkUnit);

            var deathGuardReport = Report(new MfmUnitPointCandidate { Name = "TYPHUS", Models = 1, Points = 105 });
            var orkReport = Report(new MfmUnitPointCandidate { Name = "GRETCHIN", Models = 20, Points = 90 });
            orkReport.Faction = "Orks";
            orkReport.SourceVersion = "v1.7";
            File.WriteAllText(Path.Combine(directory, "death-guard.json"), JsonSerializer.Serialize(deathGuardReport));
            File.WriteAllText(Path.Combine(directory, "orks.json"), JsonSerializer.Serialize(orkReport));

            Assert.Throws<InvalidDataException>(() =>
                MfmPointsApplier.ApplyDirectory(directory, [deathGuard, orks], []));

            Assert.Equal(90, deathGuardUnit.Points.Single().Cost);
            Assert.Equal(80, orkUnit.Points.Single().Cost);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Rejects_MFM_priced_unit_without_current_model_composition()
    {
        var directory = Path.Combine(Path.GetTempPath(), "mfm-applier-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var pricedUnit = new Unit { DisplayName = "Typhus" };
            pricedUnit.Points.Add(new PointsDefinition { ModelCount = 1, Cost = 90 });
            AddComposition(pricedUnit, 1, 1, "Typhus");
            var unpricedUnit = new Unit { DisplayName = "New MFM Unit" };
            var roster = new FactionRoster { Name = "Death Guard" };
            roster.Units.Add(pricedUnit);
            roster.Units.Add(unpricedUnit);
            var report = Report(
                new MfmUnitPointCandidate { Name = "TYPHUS", Models = 1, Points = 105 },
                new MfmUnitPointCandidate { Name = "NEW MFM UNIT", Models = 1, Points = 75 });
            File.WriteAllText(Path.Combine(directory, "death-guard.json"), JsonSerializer.Serialize(report));

            Assert.Throws<InvalidDataException>(() =>
                MfmPointsApplier.ApplyDirectory(directory, [roster], []));

            Assert.Equal(90, pricedUnit.Points.Single().Cost);
            Assert.Empty(unpricedUnit.Points);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Rejects_incomplete_browser_capture_even_when_some_rows_were_parsed()
    {
        var directory = Path.Combine(Path.GetTempPath(), "mfm-applier-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var unit = new Unit { DisplayName = "Typhus" };
            unit.Points.Add(new PointsDefinition { ModelCount = 1, Cost = 90 });
            AddComposition(unit, 1, 1, "Typhus");
            var roster = new FactionRoster { Name = "Death Guard" };
            roster.Units.Add(unit);
            var report = Report(new MfmUnitPointCandidate { Name = "TYPHUS", Models = 1, Points = 105 });
            report.PointRowCount = 2;
            report.UnparsedPointRows.Add(JsonDocument.Parse("""{"rowText":"▼ (-10) 95 pts"}""").RootElement.Clone());
            File.WriteAllText(Path.Combine(directory, "death-guard.json"), JsonSerializer.Serialize(report));

            Assert.Throws<InvalidDataException>(() =>
                MfmPointsApplier.ApplyDirectory(directory, [roster], []));
            Assert.Equal(90, unit.Points.Single().Cost);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }


    [Fact]
    public void Applies_official_MFM_detachment_DP_and_force_dispositions()
    {
        var directory = Path.Combine(Path.GetTempPath(), "mfm-applier-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var unit = new Unit { DisplayName = "Typhus" };
            unit.Points.Add(new PointsDefinition { ModelCount = 1, Cost = 90 });
            AddComposition(unit, 1, 1, "Typhus");
            var detachment = new Detachment
            {
                Name = "Mortarion's Hammer",
                Cost = 1,
                ForceDispositions = ["Priority Assets"]
            };
            var roster = new FactionRoster { Name = "Death Guard" };
            roster.Units.Add(unit);
            roster.Detachments.Add(detachment);
            roster.Detachments.Add(new Detachment { Name = "Legacy Detachment", Cost = 1 });
            var report = Report(new MfmUnitPointCandidate { Name = "TYPHUS", Models = 1, Points = 105 });
            report.Detachments.Add(new MfmDetachmentPointCandidate
            {
                Name = "MORTARION’S HAMMER",
                DetachmentPoints = 2,
                ForceDispositions = ["Purge the Foe"]
            });
            report.PointRowCount = 1;
            report.ParsedUnitTierCount = 1;
            File.WriteAllText(Path.Combine(directory, "death-guard.json"), JsonSerializer.Serialize(report));

            var applied = MfmPointsApplier.ApplyDirectory(directory, [roster], []);

            Assert.Equal(2, applied);
            Assert.Equal(2, detachment.Cost);
            Assert.Equal(["Purge the Foe"], detachment.ForceDispositions);
            Assert.Single(roster.Detachments);
            Assert.DoesNotContain(roster.Detachments, x => x.Name == "Legacy Detachment");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static void AddComposition(Unit unit, int min, int max, string modelName)
    {
        unit.UnitComposition ??= new UnitComposition();
        unit.UnitComposition.ModelCompositions.Add(new ModelComposition
        {
            ModelName = modelName,
            Limit = new ModelCountLimits { Min = min, Max = max }
        });
    }

    private static MfmPointsReport Report(params MfmUnitPointCandidate[] rows) => new()
    {
        Faction = "Death Guard",
        SourceFile = "Official MFM v1.6 — Death Guard",
        SourceUrl = "https://mfm.warhammer-community.com/en/death-guard",
        SourceVersion = "v1.6",
        SourceSha256 = new string('a', 64),
        UnitTiers = rows.ToList(),
        PointRowCount = rows.Length,
        ParsedUnitTierCount = rows.Length
    };
}
