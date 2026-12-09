using WarOrganConverter.Import;

namespace WarOrganConverter.Report;

public sealed record SourceUpdateCheckReport(IReadOnlyList<string> Lines, bool HasIntegrityErrors);

/// <summary>
/// Read-only summary of the locally cached source snapshots. This command never downloads,
/// changes, approves, or activates source data.
/// </summary>
public static class SourceUpdateChecker
{
    private static void AppendWahapediaSnapshotMetadata(List<string> lines, string cacheDirectory)
    {
        using var document = System.Text.Json.JsonDocument.Parse(
            File.ReadAllText(Path.Combine(cacheDirectory, "cache-index.json")));
        var root = document.RootElement;
        var fetched = root.TryGetProperty("fetchedUtc", out var fetchedUtc) ? fetchedUtc.ToString() : "not recorded";
        lines.Add($"  Snapshot retrieved (UTC): {fetched}");
        if (root.TryGetProperty("workbook", out var workbook) &&
            workbook.TryGetProperty("sha256", out var hash))
            lines.Add($"  Export specification SHA-256: {hash}");
    }

    private static void AppendOfficialSnapshotMetadata(List<string> lines, string cacheDirectory)
    {
        using var document = System.Text.Json.JsonDocument.Parse(
            File.ReadAllText(Path.Combine(cacheDirectory, "official-pdf-index.json")));
        var root = document.RootElement;
        var retrieved = root.TryGetProperty("RetrievedUtc", out var timestamp) ||
                        root.TryGetProperty("retrievedUtc", out timestamp)
            ? timestamp.ToString()
            : "not recorded";
        lines.Add($"  Snapshot retrieved (UTC): {retrieved}");
        if (!root.TryGetProperty("Sources", out var sources) &&
            !root.TryGetProperty("sources", out sources))
            return;
        if (sources.ValueKind != System.Text.Json.JsonValueKind.Array)
            return;
        foreach (var source in sources.EnumerateArray())
        {
            var id = ReadString(source, "Id", "id") ?? "unnamed source";
            var version = ReadString(source, "Version", "version") ?? "version not recorded";
            var effectiveDate = ReadString(source, "EffectiveDate", "effectiveDate") ?? "effective date not recorded";
            lines.Add($"  Official document {id}: version {version}; effective date {effectiveDate}");
        }
    }

    private static string? ReadString(System.Text.Json.JsonElement element, string primary, string fallback)
    {
        if (element.TryGetProperty(primary, out var value) || element.TryGetProperty(fallback, out value))
            return value.ValueKind == System.Text.Json.JsonValueKind.String ? value.GetString() : value.ToString();
        return null;
    }

    public static SourceUpdateCheckReport Check(string wahapediaCache, string officialPdfCache)
    {
        var lines = new List<string>
        {
            "Remote publication discovery: NOT PERFORMED (this command inspects local snapshots only).",
            "A missing local cache does not mean that the upstream source has no newer release."
        };
        var hasErrors = false;

        lines.Add("Wahapedia export");
        if (!Directory.Exists(wahapediaCache))
        {
            lines.Add($"  Wahapedia NOT DOWNLOADED: {wahapediaCache}");
        }
        else
        {
            try
            {
                var validation = WahapediaCsvValidator.ValidateDirectory(wahapediaCache);
                var status = WahapediaCsvDownloader.Status(wahapediaCache);
                AppendWahapediaSnapshotMetadata(lines, wahapediaCache);
                lines.Add($"  Structure: {(validation.IsValid ? "PASS" : "FAIL")} ({validation.Files.Count} tables, {validation.TotalRows} records)");
                lines.AddRange(validation.Files.Where(file => file.Errors.Count > 0)
                    .SelectMany(file => file.Errors.Select(error => $"  INVALID {file.FileName}: {error}")));
                lines.AddRange(status.Split(Environment.NewLine).Skip(1).Select(line => "  " + line));
                var integrityOk = status.Contains(": OK", StringComparison.Ordinal) &&
                    !status.Contains("MISSING", StringComparison.Ordinal) &&
                    !status.Contains("HASH MISMATCH", StringComparison.Ordinal) &&
                    !status.Contains("UNINDEXED", StringComparison.Ordinal);
                if (!validation.IsValid || !integrityOk)
                    hasErrors = true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or
                                       InvalidDataException or System.Text.Json.JsonException or
                                       ArgumentException)
            {
                lines.Add($"  Wahapedia CHECK FAILED: {ex.Message}");
                hasErrors = true;
            }
        }

        lines.Add("Warhammer Community official PDFs");
        if (!Directory.Exists(officialPdfCache) ||
            !File.Exists(Path.Combine(officialPdfCache, "official-pdf-index.json")))
        {
            lines.Add($"  Warhammer Community NOT DOWNLOADED / NO MANIFESTED PDF SNAPSHOT: {officialPdfCache}");
        }
        else
        {
            try
            {
                var status = OfficialPdfDownloader.Status(officialPdfCache);
                AppendOfficialSnapshotMetadata(lines, officialPdfCache);
                lines.AddRange(status.Split(Environment.NewLine).Select(line => "  " + line));
                var sourceLines = status.Split(Environment.NewLine).Skip(1).Where(line => line.Length > 0).ToArray();
                if (sourceLines.Length == 0 ||
                    sourceLines.Any(line => !line.Contains(": OK", StringComparison.Ordinal)) ||
                    status.Contains("index is invalid", StringComparison.OrdinalIgnoreCase))
                {
                    lines.Add("  Warhammer Community integrity check: FAIL (empty index or one or more files are not verified).");
                    hasErrors = true;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or
                                       InvalidDataException or System.Text.Json.JsonException or
                                       ArgumentException)
            {
                lines.Add($"  Warhammer Community CHECK FAILED: {ex.Message}");
                hasErrors = true;
            }
        }

        lines.Add(hasErrors
            ? "Result: one or more local snapshots need repair or review. No source data was changed."
            : "Result: inspection completed. Missing downloads are informational; no source data was changed.");
        return new(lines, hasErrors);
    }
}
