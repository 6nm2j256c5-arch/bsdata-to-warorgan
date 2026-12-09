using WarOrgan.Model.Faction;

namespace WarOrganConverter.Import;

/// <summary>Read-only comparison of official MFM detachment DP costs and disposition labels with the BSData catalogue.</summary>
public static class MfmDetachmentReconciler
{
    public static MfmDetachmentReconciliationReport Reconcile(
        MfmPointsReport mfm,
        IEnumerable<(string Faction, Detachment Detachment)> catalogue)
    {
        var entries = catalogue.ToList();
        var report = new MfmDetachmentReconciliationReport
        {
            SourceFile = mfm.SourceFile,
            SourceUrl = mfm.SourceUrl,
            SourceVersion = mfm.SourceVersion,
            SourceLanguage = mfm.SourceLanguage,
            SourceSha256 = mfm.SourceSha256,
            Faction = mfm.Faction
        };

        foreach (var candidate in mfm.Detachments)
        {
            var matches = entries
                .Where(x => Normalize(x.Detachment.Name) == Normalize(candidate.Name))
                .ToList();
            var row = new MfmDetachmentReconciliationRow
            {
                MfmName = candidate.Name,
                MfmDetachmentPoints = candidate.DetachmentPoints,
                MfmForceDispositions = (candidate.ForceDispositions ?? []).ToList(),
                PageNumber = candidate.PageNumber,
                RawMatch = candidate.RawMatch
            };

            if (matches.Count == 0)
            {
                row.Status = "unmatched";
                row.Note = "No exact normalized detachment-name match in the selected BSData catalogue(s).";
            }
            else if (matches.Count > 1)
            {
                row.Status = "ambiguous";
                row.Matches = matches.Select(x => x.Faction + ": " + x.Detachment.Name).ToList();
                row.Note = "More than one catalogue entry has this name; manual selection required.";
            }
            else
            {
                var match = matches[0];
                var detachment = match.Detachment;
                var bsDispositions = detachment.ForceDispositions ?? [];
                var mfmDispositions = candidate.ForceDispositions ?? [];
                var costsEqual = candidate.DetachmentPoints == detachment.Cost;
                var dispositionsEqual = NormalizeSet(mfmDispositions).SequenceEqual(NormalizeSet(bsDispositions));

                row.BsDataFaction = match.Faction;
                row.BsDataName = detachment.Name;
                row.BsDataDetachmentPoints = detachment.Cost;
                row.BsDataForceDispositions = bsDispositions.ToList();
                row.Status = costsEqual && dispositionsEqual ? "matched-equal" : "matched-different";
                row.Note = costsEqual && dispositionsEqual
                    ? "MFM detachment point cost and force dispositions agree with BSData."
                    : !costsEqual && !dispositionsEqual
                        ? "Both detachment point cost and force dispositions differ; manual review required."
                        : !costsEqual
                            ? "Detachment point cost differs; verify the official MFM before changing the dataset."
                            : "Force disposition labels differ; verify the official MFM before changing the dataset.";
            }

            report.Rows.Add(row);
        }

        return report;
    }

    private static string[] NormalizeSet(IEnumerable<string> values) =>
        values.Select(Normalize).Order(StringComparer.Ordinal).ToArray();

    private static string Normalize(string value) =>
        new(value.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
}

public sealed class MfmDetachmentReconciliationReport
{
    public string SourceFile { get; set; } = "";
    public string? SourceUrl { get; set; }
    public string? SourceVersion { get; set; }
    public string? SourceLanguage { get; set; }
    public string? SourceSha256 { get; set; }
    public string? Faction { get; set; }
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public List<MfmDetachmentReconciliationRow> Rows { get; set; } = [];
}

public sealed class MfmDetachmentReconciliationRow
{
    public string MfmName { get; set; } = "";
    public int MfmDetachmentPoints { get; set; }
    public List<string> MfmForceDispositions { get; set; } = [];
    public int PageNumber { get; set; }
    public string RawMatch { get; set; } = "";
    public string Status { get; set; } = "";
    public string? BsDataFaction { get; set; }
    public string? BsDataName { get; set; }
    public int? BsDataDetachmentPoints { get; set; }
    public List<string> BsDataForceDispositions { get; set; } = [];
    public List<string> Matches { get; set; } = [];
    public string Note { get; set; } = "";
}
