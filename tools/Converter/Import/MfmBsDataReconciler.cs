using WarOrgan.Model.Unit;
using WarOrganConverter.Extract;

namespace WarOrganConverter.Import;

/// <summary>Compares MFM review candidates with BSData-derived roster entries without changing dataset values.</summary>
public static class MfmBsDataReconciler
{
    public static MfmReconciliationReport Reconcile(MfmPointsReport mfm, IEnumerable<(string Faction, Unit Unit)> catalogue)
    {
        var units = catalogue.ToList();
        var report = new MfmReconciliationReport { SourceFile = mfm.SourceFile };
        foreach (var candidate in mfm.UnitTiers)
        {
            var matches = units.Where(x => Normalize(x.Unit.DisplayName ?? string.Empty) == Normalize(candidate.Name)).ToList();
            var row = new MfmReconciliationRow
            {
                MfmName = candidate.Name,
                Models = candidate.Models,
                MfmPoints = candidate.Points,
                CostCondition = candidate.CostCondition,
                PageNumber = candidate.PageNumber,
                RawMatch = candidate.RawMatch
            };
            if (matches.Count == 0)
            {
                row.Status = "unmatched";
                row.Note = "No exact normalized unit-name match in the selected BSData catalogue(s).";
            }
            else if (matches.Count > 1)
            {
                row.Status = "ambiguous";
                row.Matches = matches.Select(x => x.Faction + ": " + x.Unit.DisplayName).ToList();
                row.Note = "More than one catalogue entry has this name; manual selection required.";
            }
            else
            {
                var match = matches[0];
                row.BsDataFaction = match.Faction;
                row.BsDataName = match.Unit.DisplayName;
                if (candidate.CostCondition != "standard")
                {
                    row.Status = "manual-review-requisition";
                    row.Note = "MFM applies a requisition threshold; BSData comparison is not sufficient to validate this conditional cost.";
                    report.Rows.Add(row);
                    continue;
                }
                var point = match.Unit.Points.FirstOrDefault(x => x.ModelCount == candidate.Models);
                if (point is null)
                {
                    row.Status = "matched-no-tier";
                    row.Note = "Unit name matched, but BSData has no point tier for this model count.";
                }
                else
                {
                    row.BsDataPoints = point.Cost;
                    row.Status = point.Cost == candidate.Points ? "matched-equal" : "matched-different";
                    row.Note = point.Cost == candidate.Points
                        ? "MFM and BSData point values agree for this model count."
                        : "Point values differ; review source versions and modifiers before changing anything.";
                }
            }
            report.Rows.Add(row);
        }
        return report;
    }

    private static string Normalize(string value)
    {
        var normalized = new string(value.Where(char.IsLetterOrDigit)
            .Select(char.ToUpperInvariant).ToArray());
        // The MFM prints this datasheet in plural form; the BSData catalogue uses singular.
        return normalized == "MYPHITICBLIGHTHAULERS"
            ? "MYPHITICBLIGHTHAULER"
            : normalized;
    }
}

public sealed class MfmReconciliationReport
{
    public string SourceFile { get; set; } = "";
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public List<MfmReconciliationRow> Rows { get; set; } = [];
}

public sealed class MfmReconciliationRow
{
    public string MfmName { get; set; } = "";
    public int Models { get; set; }
    public int MfmPoints { get; set; }
    public string CostCondition { get; set; } = "standard";
    public int PageNumber { get; set; }
    public string RawMatch { get; set; } = "";
    public string Status { get; set; } = "";
    public string? BsDataFaction { get; set; }
    public string? BsDataName { get; set; }
    public int? BsDataPoints { get; set; }
    public List<string> Matches { get; set; } = [];
    public string Note { get; set; } = "";
}
