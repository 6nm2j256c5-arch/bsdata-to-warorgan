namespace WarOrganConverter.Import;

/// <summary>
/// Compares two reviewed MFM extraction reports. This is a read-only change report:
/// it never changes BSData or WarOrgan point values.
/// </summary>
public static class MfmPointsDiff
{
    public static MfmPointsDiffReport Compare(MfmPointsReport previous, MfmPointsReport current)
    {
        var report = new MfmPointsDiffReport
        {
            PreviousSource = previous.SourceFile,
            CurrentSource = current.SourceFile
        };

        CompareRows(
            previous.UnitTiers.Select(x => new MfmPointsDiffRow
            {
                Kind = "unit",
                Name = x.Name,
                Models = x.Models,
                Points = x.Points,
                CostCondition = x.CostCondition,
                UnitCount = x.UnitCount,
                PageNumber = x.PageNumber,
                RawMatch = x.RawMatch
            }),
            current.UnitTiers.Select(x => new MfmPointsDiffRow
            {
                Kind = "unit",
                Name = x.Name,
                Models = x.Models,
                Points = x.Points,
                CostCondition = x.CostCondition,
                UnitCount = x.UnitCount,
                PageNumber = x.PageNumber,
                RawMatch = x.RawMatch
            }),
            report.Rows);

        CompareRows(
            previous.Detachments.Select(x => new MfmPointsDiffRow
            {
                Kind = "detachment",
                Name = x.Name,
                Points = x.DetachmentPoints,
                ForceDispositions = x.ForceDispositions.ToList(),
                PageNumber = x.PageNumber,
                RawMatch = x.RawMatch
            }),
            current.Detachments.Select(x => new MfmPointsDiffRow
            {
                Kind = "detachment",
                Name = x.Name,
                Points = x.DetachmentPoints,
                ForceDispositions = x.ForceDispositions.ToList(),
                PageNumber = x.PageNumber,
                RawMatch = x.RawMatch
            }),
            report.Rows);

        return report;
    }

    private static void CompareRows(
        IEnumerable<MfmPointsDiffRow> previousRows,
        IEnumerable<MfmPointsDiffRow> currentRows,
        List<MfmPointsDiffRow> output)
    {
        static string Key(MfmPointsDiffRow row) =>
            $"{row.Kind}|{Normalize(row.Name)}|{row.Models?.ToString() ?? "-"}|{row.CostCondition}|{row.UnitCount?.ToString() ?? "-"}";

        var oldGroups = previousRows.GroupBy(Key).ToDictionary(x => x.Key, x => x.ToList());
        var newGroups = currentRows.GroupBy(Key).ToDictionary(x => x.Key, x => x.ToList());

        foreach (var key in oldGroups.Keys.Union(newGroups.Keys).Order(StringComparer.Ordinal))
        {
            oldGroups.TryGetValue(key, out var oldItems);
            newGroups.TryGetValue(key, out var newItems);
            oldItems ??= [];
            newItems ??= [];

            if (oldItems.Count > 1 || newItems.Count > 1)
            {
                var sample = newItems.FirstOrDefault() ?? oldItems[0];
                output.Add(new MfmPointsDiffRow
                {
                    Kind = sample.Kind,
                    Name = sample.Name,
                    Models = sample.Models,
                    PreviousPoints = oldItems.Count == 1 ? oldItems[0].Points : null,
                    Points = newItems.Count == 1 ? newItems[0].Points : null,
                    PreviousPageNumber = oldItems.Count == 1 ? oldItems[0].PageNumber : null,
                    PageNumber = newItems.Count == 1 ? newItems[0].PageNumber : null,
                    ForceDispositions = (newItems.FirstOrDefault() ?? oldItems.FirstOrDefault())?.ForceDispositions.ToList() ?? [],
                    Status = "ambiguous",
                    Note = "Duplicate normalized key in at least one source report; manual review required."
                });
                continue;
            }

            var oldRow = oldItems.SingleOrDefault();
            var newRow = newItems.SingleOrDefault();
            var currentRow = newRow ?? oldRow!;
            var oldDispositions = oldRow?.ForceDispositions ?? [];
            var newDispositions = newRow?.ForceDispositions ?? [];
            var dispositionsEqual = oldDispositions.Order(StringComparer.OrdinalIgnoreCase)
                .SequenceEqual(newDispositions.Order(StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);
            var pointsEqual = oldRow?.Points == newRow?.Points;
            var unchanged = oldRow is not null && newRow is not null && pointsEqual && dispositionsEqual;

            output.Add(new MfmPointsDiffRow
            {
                Kind = currentRow.Kind,
                Name = currentRow.Name,
                Models = currentRow.Models,
                CostCondition = currentRow.CostCondition,
                UnitCount = currentRow.UnitCount,
                PreviousPoints = oldRow?.Points,
                Points = newRow?.Points,
                PreviousPageNumber = oldRow?.PageNumber,
                PageNumber = newRow?.PageNumber,
                ForceDispositions = newDispositions.ToList(),
                RawMatch = newRow?.RawMatch ?? oldRow?.RawMatch ?? "",
                Status = oldRow is null ? "added"
                    : newRow is null ? "removed"
                    : unchanged ? "unchanged" : "changed",
                Note = oldRow is null ? "Entry appears only in the current MFM extraction."
                    : newRow is null ? "Entry appears only in the previous MFM extraction."
                    : !pointsEqual ? "Point value changed; verify source versions and page evidence before import."
                    : !dispositionsEqual ? "Force disposition changed; verify the official faction card before import."
                    : "Point value and force dispositions are unchanged."
            });
        }
    }

    private static string Normalize(string value) =>
        new(value.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
}

public sealed class MfmPointsDiffReport
{
    public string PreviousSource { get; set; } = "";
    public string CurrentSource { get; set; } = "";
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public List<MfmPointsDiffRow> Rows { get; set; } = [];
}

public sealed class MfmPointsDiffRow
{
    public string Kind { get; set; } = "";
    public string Name { get; set; } = "";
    public int? Models { get; set; }
    public string CostCondition { get; set; } = "standard";
    public int? UnitCount { get; set; }
    public int? PreviousPoints { get; set; }
    public int? Points { get; set; }
    public int? PreviousPageNumber { get; set; }
    public int? PageNumber { get; set; }
    public List<string> ForceDispositions { get; set; } = [];
    public string RawMatch { get; set; } = "";
    public string Status { get; set; } = "";
    public string Note { get; set; } = "";
}
