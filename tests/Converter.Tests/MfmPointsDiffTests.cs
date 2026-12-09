using WarOrganConverter.Import;

namespace Converter.Tests;

public class MfmPointsDiffTests
{
    [Fact]
    public void Reports_changed_added_removed_and_unchanged_unit_tiers()
    {
        var previous = new MfmPointsReport
        {
            SourceFile = "mfm-v1.5.pdf",
            UnitTiers =
            [
                new MfmUnitPointCandidate { Name = "PLAGUE MARINES", Models = 5, Points = 90, PageNumber = 4 },
                new MfmUnitPointCandidate { Name = "PLAGUE MARINES", Models = 7, Points = 125, PageNumber = 4 },
                new MfmUnitPointCandidate { Name = "POXWALKERS", Models = 10, Points = 65, PageNumber = 5 }
            ],
            Detachments =
            [
                new MfmDetachmentPointCandidate { Name = "CONTAGION ENGINES", DetachmentPoints = 1, PageNumber = 8 }
            ]
        };
        var current = new MfmPointsReport
        {
            SourceFile = "mfm-v1.6.pdf",
            UnitTiers =
            [
                new MfmUnitPointCandidate { Name = "Plague Marines", Models = 5, Points = 90, PageNumber = 4 },
                new MfmUnitPointCandidate { Name = "Plague Marines", Models = 7, Points = 130, PageNumber = 4 },
                new MfmUnitPointCandidate { Name = "Typhus", Models = 1, Points = 90, PageNumber = 6 }
            ],
            Detachments =
            [
                new MfmDetachmentPointCandidate { Name = "CONTAGION ENGINES", DetachmentPoints = 2, PageNumber = 8 }
            ]
        };

        var result = MfmPointsDiff.Compare(previous, current);

        Assert.Equal("mfm-v1.5.pdf", result.PreviousSource);
        Assert.Equal("mfm-v1.6.pdf", result.CurrentSource);
        Assert.Contains(result.Rows, x => x.Name == "Plague Marines" && x.Models == 5 && x.Status == "unchanged");
        Assert.Contains(result.Rows, x => x.Name == "Plague Marines" && x.Models == 7 &&
            x.Status == "changed" && x.PreviousPoints == 125 && x.Points == 130);
        Assert.Contains(result.Rows, x => x.Name == "POXWALKERS" && x.Status == "removed");
        Assert.Contains(result.Rows, x => x.Name == "Typhus" && x.Status == "added");
        Assert.Contains(result.Rows, x => x.Name == "CONTAGION ENGINES" && x.Kind == "detachment" &&
            x.Status == "changed" && x.PreviousPoints == 1 && x.Points == 2);
    }

    [Fact]
    public void Treats_a_changed_requisition_threshold_as_a_removed_and_added_tier()
    {
        var previous = new MfmPointsReport
        {
            UnitTiers =
            [
                new MfmUnitPointCandidate
                {
                    Name = "FOETID BLOAT-DRONE", Models = 1, Points = 100,
                    CostCondition = "first-second", UnitCount = 2
                }
            ]
        };
        var current = new MfmPointsReport
        {
            UnitTiers =
            [
                new MfmUnitPointCandidate
                {
                    Name = "FOETID BLOAT-DRONE", Models = 1, Points = 110,
                    CostCondition = "third-plus", UnitCount = 3
                }
            ]
        };

        var result = MfmPointsDiff.Compare(previous, current);

        Assert.Contains(result.Rows, x => x.Status == "removed" && x.UnitCount == 2 && x.PreviousPoints == 100);
        Assert.Contains(result.Rows, x => x.Status == "added" && x.UnitCount == 3 && x.Points == 110);
    }

    [Fact]
    public void Marks_duplicate_normalized_keys_as_ambiguous()
    {
        var previous = new MfmPointsReport
        {
            UnitTiers =
            [
                new MfmUnitPointCandidate { Name = "Plague Marines", Models = 7, Points = 125 },
                new MfmUnitPointCandidate { Name = "PLAGUE-MARINES", Models = 7, Points = 125 }
            ]
        };
        var current = new MfmPointsReport
        {
            UnitTiers =
            [
                new MfmUnitPointCandidate { Name = "Plague Marines", Models = 7, Points = 130 }
            ]
        };

        var result = MfmPointsDiff.Compare(previous, current);

        Assert.Equal("ambiguous", Assert.Single(result.Rows).Status);
    }

    [Fact]
    public void Reports_detachment_force_disposition_changes_even_when_dp_cost_is_unchanged()
    {
        var previous = new MfmPointsReport
        {
            Detachments =
            [
                new MfmDetachmentPointCandidate
                {
                    Name = "CONTAGION ENGINES",
                    DetachmentPoints = 1,
                    ForceDispositions = ["Take and Hold"],
                    PageNumber = 1
                }
            ]
        };
        var current = new MfmPointsReport
        {
            Detachments =
            [
                new MfmDetachmentPointCandidate
                {
                    Name = "CONTAGION ENGINES",
                    DetachmentPoints = 1,
                    ForceDispositions = ["Reconnaissance"],
                    PageNumber = 1
                }
            ]
        };

        var row = Assert.Single(MfmPointsDiff.Compare(previous, current).Rows);

        Assert.Equal("changed", row.Status);
        Assert.Equal(1, row.PreviousPoints);
        Assert.Equal(1, row.Points);
        Assert.Equal(["Reconnaissance"], row.ForceDispositions);
        Assert.Contains("Force disposition changed", row.Note);
    }

}
