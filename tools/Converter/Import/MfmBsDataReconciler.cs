using WarOrgan.Model.Unit;
using WarOrganConverter.Extract;

namespace WarOrganConverter.Import;

/// <summary>
/// Compares MFM review candidates with BSData-derived roster entries without changing dataset values.
/// MFM displays the first model count at which a price tier applies; WarOrgan stores the last model
/// count in that same tier. Therefore tiers are paired by ordered position within each unit/copy-count group,
/// not by exact ModelCount equality.
/// </summary>
public static class MfmBsDataReconciler
{
    public static MfmReconciliationReport Reconcile(MfmPointsReport mfm, IEnumerable<(string Faction, Unit Unit)> catalogue)
    {
        var units = catalogue.ToList();
        var report = new MfmReconciliationReport
        {
            SourceFile = mfm.SourceFile,
            SourceUrl = mfm.SourceUrl,
            SourceVersion = mfm.SourceVersion,
            SourceLanguage = mfm.SourceLanguage,
            SourceSha256 = mfm.SourceSha256,
            Faction = mfm.Faction,
            CatalogueUnitNames = units.Select(x => $"{x.Faction}: {x.Unit.DisplayName}")
                .Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToList()
        };

        foreach (var candidate in mfm.UnitTiers)
        {
            var matches = units.Where(x => Normalize(x.Unit.DisplayName ?? string.Empty) == Normalize(candidate.Name)).ToList();
            var row = new MfmReconciliationRow
            {
                MfmName = candidate.Name,
                Models = candidate.Models,
                MfmPoints = candidate.Points,
                CostCondition = candidate.CostCondition,
                UnitCount = candidate.UnitCount,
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

                // The numeric UnitCount is the end of a copy-count band. MFM may merge or split
                // those bands between releases (for example 1st-only + 2nd-plus becoming 1st-to-2nd + 3rd-plus).
                // Compare the ordered band sequence, not the literal end number; the applier still requires
                // the same number of bands and the same model-tier count inside each band.
                var mfmGroups = mfm.UnitTiers
                    .Where(x => Normalize(x.Name) == Normalize(candidate.Name))
                    .GroupBy(x => x.UnitCount)
                    .OrderBy(g => g.Key ?? 0)
                    .Select(g => (UnitCount: g.Key, Rows: g.OrderBy(x => x.Models).ToList()))
                    .ToList();
                var bsDataGroups = match.Unit.Points
                    .GroupBy(x => x.UnitCount)
                    .OrderBy(g => g.Key ?? 0)
                    .Select(g => (UnitCount: g.Key, Rows: g.OrderBy(x => x.ModelCount).ToList()))
                    .ToList();
                var mfmGroupIndex = mfmGroups.FindIndex(g => g.Rows.Any(x => ReferenceEquals(x, candidate)));
                var mfmGroup = mfmGroupIndex >= 0 ? mfmGroups[mfmGroupIndex] : default;
                var candidateIndex = mfmGroupIndex >= 0
                    ? mfmGroup.Rows.FindIndex(x => ReferenceEquals(x, candidate))
                    : -1;
                row.MfmCopyBandCount = mfmGroups.Count;
                row.BsDataCopyBandCount = bsDataGroups.Count;
                row.MfmModelCountsByCopyBand = mfmGroups.Select(g => g.Rows.Select(x => x.Models).ToList()).ToList();
                row.BsDataModelCountsByCopyBand = bsDataGroups.Select(g => g.Rows.Select(x => x.ModelCount).ToList()).ToList();
                row.MfmModelTierCount = mfmGroupIndex >= 0 ? mfmGroup.Rows.Count : null;
                row.BsDataModelTierCount = mfmGroupIndex >= 0 && mfmGroupIndex < bsDataGroups.Count
                    ? bsDataGroups[mfmGroupIndex].Rows.Count
                    : null;
                if (mfmGroupIndex >= 0 && mfmGroupIndex < bsDataGroups.Count)
                    row.BsDataUnitCount = bsDataGroups[mfmGroupIndex].UnitCount;

                var bsDataGroupIndex = bsDataGroups.Count == 1
                    ? 0
                    : bsDataGroups.Count == mfmGroups.Count
                        ? mfmGroupIndex
                        : bsDataGroups.FindIndex(g => g.UnitCount == candidate.UnitCount);
                if (bsDataGroupIndex < 0 && bsDataGroups.Count > 0 &&
                    bsDataGroups.Select(g => g.Rows.Select(x => x.ModelCount).ToArray())
                        .All(models => models.SequenceEqual(bsDataGroups[0].Rows.Select(x => x.ModelCount))))
                    bsDataGroupIndex = 0;
                var hasBsDataGroup = bsDataGroupIndex >= 0 && bsDataGroupIndex < bsDataGroups.Count;
                if (candidateIndex < 0 ||
                    mfmGroup.Rows.Select(x => x.Models).Distinct().Count() != mfmGroup.Rows.Count ||
                    !hasBsDataGroup ||
                    mfmGroup.Rows.Count != bsDataGroups[bsDataGroupIndex].Rows.Count ||
                    !ModelTierBoundariesAlign(mfmGroup.Rows, bsDataGroups[bsDataGroupIndex].Rows))
                {
                    row.Status = "matched-no-tier";
                    row.Note = $"Unit name matched, but the MFM model tiers do not align with a BSData tier template (MFM model tiers={(mfmGroupIndex >= 0 ? mfmGroup.Rows.Count : 0)}, BSData model tiers={(hasBsDataGroup ? bsDataGroups[bsDataGroupIndex].Rows.Count : 0)}); manual review required.";
                }
                else
                {
                    var bsDataGroup = bsDataGroups[bsDataGroupIndex];
                    var point = bsDataGroup.Rows[candidateIndex];
                    row.BsDataUnitCount = bsDataGroup.UnitCount;
                    row.BsDataModelCount = point.ModelCount;
                    row.BsDataPoints = point.Cost;
                    row.Status = point.Cost == candidate.Points ? "matched-equal" : "matched-different";
                    var copyBandNote = candidate.UnitCount == bsDataGroup.UnitCount
                        ? ""
                        : bsDataGroups.Count == 1
                            ? $" MFM copy band ends at {candidate.UnitCount?.ToString() ?? "standard"}; BSData had one base band (end {bsDataGroup.UnitCount?.ToString() ?? "standard"}) used as the model-tier template."
                            : $" MFM copy band ends at {candidate.UnitCount?.ToString() ?? "standard"}; BSData comparison band ends at {bsDataGroup.UnitCount?.ToString() ?? "standard"}.";
                    row.Note = (point.Cost == candidate.Points
                        ? point.ModelCount == candidate.Models
                            ? "MFM and BSData model-count boundary and point value agree."
                            : $"Point values agree. MFM starts this tier at {candidate.Models} models; WarOrgan stores its upper boundary at {point.ModelCount} models."
                        : $"Point values differ for the corresponding ordered tier (MFM starts at {candidate.Models} models; WarOrgan tier ends at {point.ModelCount}). Review source versions and modifiers before changing anything.")
                        + copyBandNote;
                }
            }

            report.Rows.Add(row);
        }
        return report;
    }

    private static bool ModelTierBoundariesAlign(
        IReadOnlyList<MfmUnitPointCandidate> mfmRows,
        IReadOnlyList<PointsDefinition> bsDataRows)
    {
        var previousBoundary = 0;
        for (var i = 0; i < mfmRows.Count; i++)
        {
            // MFM lists the first model count at which a tier applies; WarOrgan stores that tier's inclusive upper boundary.
            if (mfmRows[i].Models <= previousBoundary || mfmRows[i].Models > bsDataRows[i].ModelCount)
                return false;
            previousBoundary = bsDataRows[i].ModelCount;
        }
        return true;
    }

    private static string Normalize(string value)
    {
        var normalized = new string(value.Where(char.IsLetterOrDigit)
            .Select(char.ToUpperInvariant).ToArray());
        // The MFM prints these datasheets in plural form; the BSData catalogue uses singular/display-name aliases.
        return normalized switch
        {
            "MYPHITICBLIGHTHAULERS" => "MYPHITICBLIGHTHAULER",
            "RUKKATRUKKSQUIGBUGGIES" => "RUKKATRUKKSQUIGBUGGY",
            "PROSECUTORSQUAD" => "PROSECUTORS",
            _ => normalized
        };
    }
}

public sealed class MfmReconciliationReport
{
    public string SourceFile { get; set; } = "";
    public string? SourceUrl { get; set; }
    public string? SourceVersion { get; set; }
    public string? SourceLanguage { get; set; }
    public string? SourceSha256 { get; set; }
    public string? Faction { get; set; }
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public List<string> CatalogueUnitNames { get; set; } = [];
    public List<MfmReconciliationRow> Rows { get; set; } = [];
    public List<MfmDetachmentReconciliationRow> Detachments { get; set; } = [];
}

public sealed class MfmReconciliationRow
{
    public string MfmName { get; set; } = "";
    public int Models { get; set; }
    public int MfmPoints { get; set; }
    public string CostCondition { get; set; } = "standard";
    public int? UnitCount { get; set; }
    public int PageNumber { get; set; }
    public string RawMatch { get; set; } = "";
    public string Status { get; set; } = "";
    public string? BsDataFaction { get; set; }
    public string? BsDataName { get; set; }
    public int? MfmCopyBandCount { get; set; }
    public int? BsDataCopyBandCount { get; set; }
    public int? MfmModelTierCount { get; set; }
    public int? BsDataModelTierCount { get; set; }
    public List<List<int>> MfmModelCountsByCopyBand { get; set; } = [];
    public List<List<int>> BsDataModelCountsByCopyBand { get; set; } = [];
    public int? BsDataUnitCount { get; set; }
    public int? BsDataModelCount { get; set; }
    public int? BsDataPoints { get; set; }
    public List<string> Matches { get; set; } = [];
    public string Note { get; set; } = "";
}
