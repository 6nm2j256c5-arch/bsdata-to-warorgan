using WarOrgan.Model.Unit;
using WarOrganConverter.Import;

namespace Converter.Tests;

public class MfmBsDataReconcilerTests
{
    [Fact]
    public void Reconciles_exact_name_and_model_count_without_mutating_points()
    {
        var unit = new Unit { DisplayName = "Plague Marines" };
        unit.Points.Add(new PointsDefinition { ModelCount = 5, Cost = 90 });
        unit.Points.Add(new PointsDefinition { ModelCount = 7, Cost = 125 });
        unit.Points.Add(new PointsDefinition { ModelCount = 5, Cost = 100, UnitCount = 3 });
        var mfm = new MfmPointsReport
        {
            SourceFile = "death-guard-mfm.pdf",
            UnitTiers =
            [
                new MfmUnitPointCandidate { Name = "PLAGUE MARINES", Models = 5, Points = 90, PageNumber = 4 },
                new MfmUnitPointCandidate { Name = "PLAGUE MARINES", Models = 7, Points = 130, PageNumber = 4 },
                new MfmUnitPointCandidate { Name = "Poxwalkers", Models = 10, Points = 65, PageNumber = 4 },
                new MfmUnitPointCandidate { Name = "PLAGUE MARINES", Models = 5, Points = 100, CostCondition = "third-plus", UnitCount = 3, PageNumber = 4 }
            ]
        };

        var result = MfmBsDataReconciler.Reconcile(mfm, [("Death Guard", unit)]);

        Assert.Equal(["matched-equal", "matched-different", "unmatched", "matched-equal"], result.Rows.Select(x => x.Status));
        Assert.Equal(3, result.Rows[3].UnitCount);
        Assert.Equal(125, result.Rows[1].BsDataPoints);
        Assert.Equal(125, unit.Points[1].Cost);
    }
    [Fact]
    public void Reconciles_reviewed_plural_and_display_name_aliases()
    {
        var hauler = new Unit { DisplayName = "Myphitic Blight-hauler" };
        hauler.Points.Add(new PointsDefinition { ModelCount = 1, Cost = 95 });
        var squigbuggy = new Unit { DisplayName = "Rukkatrukk Squigbuggy" };
        squigbuggy.Points.Add(new PointsDefinition { ModelCount = 1, Cost = 85 });
        var prosecutors = new Unit { DisplayName = "Prosecutors" };
        prosecutors.Points.Add(new PointsDefinition { ModelCount = 4, Cost = 45 });
        var mfm = new MfmPointsReport
        {
            UnitTiers =
            [
                new MfmUnitPointCandidate { Name = "Myphitic Blight-Haulers", Models = 1, Points = 95 },
                new MfmUnitPointCandidate { Name = "Rukkatrukk Squigbuggies", Models = 1, Points = 85 },
                new MfmUnitPointCandidate { Name = "Prosecutor Squad", Models = 4, Points = 45 }
            ]
        };

        var result = MfmBsDataReconciler.Reconcile(mfm,
            [("Death Guard", hauler), ("Orks", squigbuggy), ("Adeptus Custodes", prosecutors)]);

        Assert.All(result.Rows, row => Assert.Equal("matched-equal", row.Status));
        Assert.Equal(["Myphitic Blight-hauler", "Rukkatrukk Squigbuggy", "Prosecutors"],
            result.Rows.Select(row => row.BsDataName));
    }

    [Fact]
    public void Reconciles_first_two_and_third_plus_copy_cost_tiers()
    {
        var unit = new Unit { DisplayName = "Knight Tyrant" };
        unit.Points.Add(new PointsDefinition { ModelCount = 1, Cost = 390, UnitCount = 2 });
        unit.Points.Add(new PointsDefinition { ModelCount = 1, Cost = 410, UnitCount = 3 });
        var mfm = new MfmPointsReport
        {
            UnitTiers =
            [
                new MfmUnitPointCandidate
                {
                    Name = "KNIGHT TYRANT", Models = 1, Points = 390,
                    CostCondition = "first-only", UnitCount = 2
                },
                new MfmUnitPointCandidate
                {
                    Name = "KNIGHT TYRANT", Models = 1, Points = 410,
                    CostCondition = "second-plus", UnitCount = 3
                }
            ]
        };

        var result = MfmBsDataReconciler.Reconcile(mfm, [("Chaos Knights", unit)]);

        Assert.Equal(["matched-equal", "matched-equal"], result.Rows.Select(x => x.Status));
        Assert.Equal([2, 3], result.Rows.Select(x => x.UnitCount));
        Assert.Equal([390, 410], result.Rows.Select(x => x.BsDataPoints));
    }


    [Fact]
    public void Rejects_overlapping_model_tier_boundaries()
    {
        var unit = new Unit { DisplayName = "Custodian Wardens" };
        unit.Points.Add(new PointsDefinition { ModelCount = 4, Cost = 190 });
        unit.Points.Add(new PointsDefinition { ModelCount = 5, Cost = 285 });
        var mfm = new MfmPointsReport
        {
            UnitTiers =
            [
                new MfmUnitPointCandidate { Name = "CUSTODIAN WARDENS", Models = 2, Points = 190, UnitCount = 2 },
                new MfmUnitPointCandidate { Name = "CUSTODIAN WARDENS", Models = 3, Points = 285, UnitCount = 2 },
                new MfmUnitPointCandidate { Name = "CUSTODIAN WARDENS", Models = 2, Points = 220, UnitCount = 3 },
                new MfmUnitPointCandidate { Name = "CUSTODIAN WARDENS", Models = 3, Points = 315, UnitCount = 3 }
            ]
        };

        var result = MfmBsDataReconciler.Reconcile(mfm, [("Adeptus Custodes", unit)]);

        Assert.All(result.Rows, row => Assert.Equal("matched-no-tier", row.Status));
        Assert.Contains("model tiers do not align", result.Rows[0].Note);
        Assert.Equal([190, 285], unit.Points.Select(x => x.Cost));
    }

    [Fact]
    public void Reconciles_multiple_MFM_copy_bands_against_one_BSData_model_tier_template()
    {
        var unit = new Unit { DisplayName = "Blightlord Terminators" };
        unit.Points.Add(new PointsDefinition { ModelCount = 3, Cost = 185 });
        unit.Points.Add(new PointsDefinition { ModelCount = 5, Cost = 300 });
        unit.Points.Add(new PointsDefinition { ModelCount = 10, Cost = 370 });
        var mfm = new MfmPointsReport
        {
            UnitTiers =
            [
                new MfmUnitPointCandidate { Name = "BLIGHTLORD TERMINATORS", Models = 3, Points = 195, CostCondition = "first-second", UnitCount = 2 },
                new MfmUnitPointCandidate { Name = "BLIGHTLORD TERMINATORS", Models = 5, Points = 320, CostCondition = "first-second", UnitCount = 2 },
                new MfmUnitPointCandidate { Name = "BLIGHTLORD TERMINATORS", Models = 10, Points = 390, CostCondition = "first-second", UnitCount = 2 },
                new MfmUnitPointCandidate { Name = "BLIGHTLORD TERMINATORS", Models = 3, Points = 215, CostCondition = "third-plus", UnitCount = 3 },
                new MfmUnitPointCandidate { Name = "BLIGHTLORD TERMINATORS", Models = 5, Points = 340, CostCondition = "third-plus", UnitCount = 3 },
                new MfmUnitPointCandidate { Name = "BLIGHTLORD TERMINATORS", Models = 10, Points = 420, CostCondition = "third-plus", UnitCount = 3 }
            ]
        };

        var result = MfmBsDataReconciler.Reconcile(mfm, [("Death Guard", unit)]);

        Assert.All(result.Rows, row => Assert.Equal("matched-different", row.Status));
        Assert.All(result.Rows, row => Assert.Contains("one base band", row.Note));
        Assert.Equal([185, 300, 370], unit.Points.Select(x => x.Cost));
    }

    [Fact]
    public void Reconciles_copy_count_bands_by_order_when_the_band_boundaries_change()
    {
        var unit = new Unit { DisplayName = "Knight Tyrant" };
        unit.Points.Add(new PointsDefinition { ModelCount = 1, Cost = 390, UnitCount = 1 });
        unit.Points.Add(new PointsDefinition { ModelCount = 1, Cost = 410, UnitCount = 2 });
        var mfm = new MfmPointsReport
        {
            UnitTiers =
            [
                new MfmUnitPointCandidate { Name = "KNIGHT TYRANT", Models = 1, Points = 400, CostCondition = "first-second", UnitCount = 2 },
                new MfmUnitPointCandidate { Name = "KNIGHT TYRANT", Models = 1, Points = 420, CostCondition = "third-plus", UnitCount = 3 }
            ]
        };

        var result = MfmBsDataReconciler.Reconcile(mfm, [("Chaos Knights", unit)]);

        Assert.Equal(["matched-different", "matched-different"], result.Rows.Select(x => x.Status));
        Assert.Equal([1, 2], result.Rows.Select(x => x.BsDataUnitCount));
        Assert.All(result.Rows, row => Assert.Contains("copy band ends", row.Note));
    }

    [Fact]
    public void Reconciles_MFM_tier_start_to_WarOrgan_tier_ceiling()
    {
        var unit = new Unit { DisplayName = "Boyz" };
        unit.Points.Add(new PointsDefinition { ModelCount = 19, Cost = 85, UnitCount = 3 });
        unit.Points.Add(new PointsDefinition { ModelCount = 20, Cost = 170, UnitCount = 3 });
        var mfm = new MfmPointsReport
        {
            UnitTiers =
            [
                new MfmUnitPointCandidate { Name = "BOYZ", Models = 10, Points = 85, CostCondition = "third-plus", UnitCount = 3 },
                new MfmUnitPointCandidate { Name = "BOYZ", Models = 20, Points = 170, CostCondition = "third-plus", UnitCount = 3 }
            ]
        };

        var result = MfmBsDataReconciler.Reconcile(mfm, [("Orks", unit)]);

        Assert.Equal(["matched-equal", "matched-equal"], result.Rows.Select(x => x.Status));
        Assert.Equal([19, 20], result.Rows.Select(x => x.BsDataModelCount));
        Assert.Equal([85, 170], result.Rows.Select(x => x.BsDataPoints));
        Assert.Contains("starts this tier at 10 models", result.Rows[0].Note);
    }


}
