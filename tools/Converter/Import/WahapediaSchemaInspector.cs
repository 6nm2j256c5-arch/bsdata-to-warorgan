namespace WarOrganConverter.Import;

public sealed record WahapediaRelationshipReport(
    string SourceFile,
    string ForeignKeyColumn,
    string TargetFile,
    int ReferenceCount,
    int MatchedCount,
    int OrphanCount);

public sealed record WahapediaSchemaTableReport(
    string FileName,
    int RowCount,
    IReadOnlyList<string> Headers,
    int EmptyIdCount,
    int DuplicateIdCount);

public sealed record WahapediaSchemaInspectionReport(
    IReadOnlyList<WahapediaSchemaTableReport> Tables,
    IReadOnlyList<WahapediaRelationshipReport> Relationships);

/// <summary>
/// Read-only structural inspection of the local Wahapedia export.
/// It reports observed headers and only tests foreign-key candidates whose
/// column stem corresponds to another export table name.
/// </summary>
public static class WahapediaSchemaInspector
{
    public static WahapediaSchemaInspectionReport InspectDirectory(
        string directory,
        IReadOnlyList<string>? files = null)
    {
        var fileNames = files ?? WahapediaCsvDownloader.SupportedFiles;
        var parsed = new Dictionary<string, List<Dictionary<string, string>>>(StringComparer.OrdinalIgnoreCase);
        var tableReports = new List<WahapediaSchemaTableReport>();

        foreach (var fileName in fileNames)
        {
            var path = Path.Combine(directory, fileName);
            if (!File.Exists(path))
                throw new FileNotFoundException($"Required Wahapedia table is missing: {fileName}", path);

            var content = File.ReadAllText(path);
            var rows = string.IsNullOrWhiteSpace(content) &&
                       fileName.Equals("Detachments_chapter_dp.csv", StringComparison.OrdinalIgnoreCase)
                ? []
                : WahapediaStratagemImporter.ParsePipeCsv(content);
            if (rows.Count == 0 &&
                !fileName.Equals("Detachments_chapter_dp.csv", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"Wahapedia table has no header: {fileName}");

            parsed[fileName] = rows;
            var ids = rows.Select(row => Get(row, "id")).ToArray();
            var nonEmptyIds = ids.Where(id => id.Length > 0).ToArray();
            tableReports.Add(new(
                fileName,
                rows.Count,
                rows.Count == 0
                    ? Array.Empty<string>()
                    : rows[0].Keys.OrderBy(key => key, StringComparer.Ordinal).ToArray(),
                ids.Count(id => id.Length == 0),
                nonEmptyIds.Length - nonEmptyIds.Distinct(StringComparer.Ordinal).Count()));
        }

        var tableByStem = fileNames.ToDictionary(
            file => Normalize(Path.GetFileNameWithoutExtension(file)),
            file => file,
            StringComparer.OrdinalIgnoreCase);
        var relationships = new List<WahapediaRelationshipReport>();

        foreach (var (sourceFile, rows) in parsed)
        {
            if (rows.Count == 0) continue;
            var columns = rows[0].Keys.ToArray();
            foreach (var column in columns.Where(name =>
                         name.EndsWith("_id", StringComparison.OrdinalIgnoreCase) &&
                         !name.Equals("id", StringComparison.OrdinalIgnoreCase)))
            {
                var stem = Normalize(column[..^3]);
                var targetStem = Pluralize(stem);
                if (!tableByStem.TryGetValue(targetStem, out var targetFile) &&
                    !tableByStem.TryGetValue(stem, out targetFile))
                    continue;

                var targetIds = parsed[targetFile]
                    .Select(row => Get(row, "id"))
                    .Where(id => id.Length > 0)
                    .ToHashSet(StringComparer.Ordinal);
                var references = rows.Select(row => Get(row, column)).Where(id => id.Length > 0).ToArray();
                var matched = references.Count(targetIds.Contains);
                relationships.Add(new(
                    sourceFile,
                    column,
                    targetFile,
                    references.Length,
                    matched,
                    references.Length - matched));
            }
        }

        return new(tableReports, relationships
            .OrderBy(item => item.SourceFile, StringComparer.Ordinal)
            .ThenBy(item => item.ForeignKeyColumn, StringComparer.Ordinal)
            .ToArray());
    }

    private static string Get(IReadOnlyDictionary<string, string> row, string key) =>
        row.TryGetValue(key, out var value) ? value.Trim() : "";

    private static string Normalize(string value) =>
        new(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    private static string Pluralize(string value) =>
        value.EndsWith("y", StringComparison.Ordinal) && value.Length > 1
            ? value[..^1] + "ies"
            : value + "s";
}
