using WarOrganConverter.Import;
using WarOrganConverter.Load;
using WarOrganConverter.Extract;

namespace Converter.Tests;

/// <summary>Focused live-catalogue check for the supplied Death Guard MFM v1.6 source.</summary>
public class MfmDeathGuardIntegrationTests
{
    [IntegrationFact]
    public void Death_guard_mfm_candidates_reconcile_without_mutating_the_live_bsdata_catalogue()
    {
        var db = BsdDatabase.Load(IntegrationTests.Source!);
        var warnings = new List<string>();
        var roster = RosterExtractor.Extract(db, "Chaos - Death Guard.json", warnings);
        var mfm = new MfmPointsReport
        {
            SourceFile = "Death Guard Munitorum Field Manual v1.6 (user-supplied source)",
            UnitTiers =
            [
                new() { Name = "MORTARION", Models = 1, Points = 375, PageNumber = 1 },
                new() { Name = "MYPHITIC BLIGHT-HAULERS", Models = 1, Points = 95, PageNumber = 1 },
                new() { Name = "MYPHITIC BLIGHT-HAULERS", Models = 2, Points = 190, PageNumber = 1 },
                new() { Name = "PLAGUE MARINES", Models = 5, Points = 90, PageNumber = 1 },
                new() { Name = "PLAGUE MARINES", Models = 7, Points = 125, PageNumber = 1 },
                new() { Name = "PLAGUE MARINES", Models = 10, Points = 175, PageNumber = 1 },
                new() { Name = "PLAGUE SURGEON", Models = 1, Points = 50, PageNumber = 1 },
                new() { Name = "POXWALKERS", Models = 10, Points = 65, PageNumber = 1 },
                new() { Name = "POXWALKERS", Models = 20, Points = 130, PageNumber = 1 },
                new() { Name = "TALLYMAN", Models = 1, Points = 60, PageNumber = 1 },
                new() { Name = "TYPHUS", Models = 1, Points = 90, PageNumber = 1 }
            ]
        };

        var pointsBefore = roster.Units
            .SelectMany(unit => unit.Points.Select(point => $"{unit.DisplayName}:{point.ModelCount}:{point.Cost}:{point.UnitCount}"))
            .Order(StringComparer.Ordinal).ToArray();

        var report = MfmBsDataReconciler.Reconcile(
            mfm,
            roster.Units.Select(unit => ("Chaos - Death Guard", unit)));

        var pointsAfter = roster.Units
            .SelectMany(unit => unit.Points.Select(point => $"{unit.DisplayName}:{point.ModelCount}:{point.Cost}:{point.UnitCount}"))
            .Order(StringComparer.Ordinal).ToArray();

        Assert.Equal(mfm.UnitTiers.Count, report.Rows.Count);
        var allowedStatuses = new[] { "matched-equal", "matched-different", "matched-no-tier" };
        Assert.All(report.Rows, row => Assert.Contains(row.Status, allowedStatuses));
        var hauler = Assert.Single(report.Rows, row =>
            row.MfmName == "MYPHITIC BLIGHT-HAULERS" && row.Models == 1);
        Assert.Contains("hauler", hauler.BsDataName ?? "", StringComparison.OrdinalIgnoreCase);
        Assert.Equal(pointsBefore, pointsAfter);
    }
}
