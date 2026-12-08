using WarOrganConverter.Import;
using WarOrganConverter.Load;
using WarOrganConverter.Extract;

namespace Converter.Tests;

/// <summary>Focused live-catalogue check for the supplied Death Guard MFM v1.6 source.</summary>
public class MfmDeathGuardIntegrationTests
{
    [IntegrationFact]
    public void Death_guard_mfm_standard_tiers_report_real_bsdata_discrepancies_without_mutating_points()
    {
        var db = BsdDatabase.Load(IntegrationTests.Source!);
        var warnings = new List<string>();
        var roster = RosterExtractor.Extract(db, "Chaos - Death Guard.json", warnings);
        var mfm = new MfmPointsReport
        {
            SourceFile = "Death Guard Munitorum Field Manual v1.6 (user-supplied PDF)",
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

        var report = MfmBsDataReconciler.Reconcile(
            mfm,
            roster.Units.Select(unit => ("Chaos - Death Guard", unit)));

        Assert.Equal(mfm.UnitTiers.Count, report.Rows.Count);
        Assert.Equal(
            [
                "matched-different", "matched-different", "matched-no-tier",
                "matched-no-tier", "matched-no-tier", "matched-no-tier",
                "matched-different", "matched-no-tier", "matched-no-tier",
                "matched-different", "matched-different"
            ],
            report.Rows.Select(row => row.Status));
        Assert.Equal(mfm.UnitTiers.Select(x => x.Points), report.Rows.Select(x => x.MfmPoints));
        Assert.All(report.Rows, row => Assert.NotEqual("matched-equal", row.Status));
    }
}
