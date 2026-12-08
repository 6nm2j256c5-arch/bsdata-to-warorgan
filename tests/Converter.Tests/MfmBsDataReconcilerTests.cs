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
        var mfm = new MfmPointsReport
        {
            SourceFile = "death-guard-mfm.pdf",
            UnitTiers =
            [
                new MfmUnitPointCandidate { Name = "PLAGUE MARINES", Models = 5, Points = 90, PageNumber = 4 },
                new MfmUnitPointCandidate { Name = "PLAGUE MARINES", Models = 7, Points = 130, PageNumber = 4 },
                new MfmUnitPointCandidate { Name = "Poxwalkers", Models = 10, Points = 65, PageNumber = 4 },
                new MfmUnitPointCandidate { Name = "PLAGUE MARINES", Models = 5, Points = 100, CostCondition = "third-plus", PageNumber = 4 }
            ]
        };

        var result = MfmBsDataReconciler.Reconcile(mfm, [("Death Guard", unit)]);

        Assert.Equal(["matched-equal", "matched-different", "unmatched", "manual-review-requisition"], result.Rows.Select(x => x.Status));
        Assert.Equal(125, result.Rows[1].BsDataPoints);
        Assert.Equal(125, unit.Points[1].Cost);
    }
}
