using WarOrgan.Model.Faction;
using WarOrganConverter.Import;

namespace Converter.Tests;

public class MfmDetachmentReconcilerTests
{
    [Fact]
    public void Reconciles_unicode_hyphen_names_dp_cost_and_force_dispositions()
    {
        var detachment = new Detachment
        {
            Name = "Grav-Assault Force",
            Cost = 1,
            ForceDispositions = ["Reconnaissance"]
        };
        var mfm = new MfmPointsReport
        {
            SourceVersion = "v1.6",
            Detachments =
            [
                new MfmDetachmentPointCandidate
                {
                    Name = "GRAV‑ASSAULT FORCE",
                    DetachmentPoints = 1,
                    ForceDispositions = ["RECONNAISSANCE"],
                    PageNumber = 1
                }
            ]
        };

        var result = MfmDetachmentReconciler.Reconcile(mfm, [("Adeptus Custodes", detachment)]);

        var row = Assert.Single(result.Rows);
        Assert.Equal("matched-equal", row.Status);
        Assert.Equal("Grav-Assault Force", row.BsDataName);
        Assert.Equal(1, row.BsDataDetachmentPoints);
        Assert.Equal(["Reconnaissance"], row.BsDataForceDispositions);
    }

    [Fact]
    public void Reports_a_disposition_difference_even_when_detachment_points_match()
    {
        var detachment = new Detachment
        {
            Name = "Mortarion's Hammer",
            Cost = 2,
            ForceDispositions = ["Purge the Foe"]
        };
        var mfm = new MfmPointsReport
        {
            Detachments =
            [
                new MfmDetachmentPointCandidate
                {
                    Name = "MORTARION’S HAMMER",
                    DetachmentPoints = 2,
                    ForceDispositions = ["Priority Assets"]
                }
            ]
        };

        var row = Assert.Single(MfmDetachmentReconciler.Reconcile(mfm, [("Death Guard", detachment)]).Rows);

        Assert.Equal("matched-different", row.Status);
        Assert.Equal(2, row.BsDataDetachmentPoints);
        Assert.Contains("Force disposition labels differ", row.Note);
    }
}
