using System.Text;

namespace WarOrganConverter.Import;

public sealed record WahapediaCsvFileReport(
    string FileName,
    int RowCount,
    int ColumnCount,
    long ByteCount,
    IReadOnlyList<string> Headers,
    IReadOnlyList<string> Errors);

public sealed record WahapediaCsvValidationReport(
    DateTimeOffset CheckedUtc,
    IReadOnlyList<WahapediaCsvFileReport> Files)
{
    public bool IsValid => Files.All(file => file.Errors.Count == 0);
    public int TotalRows => Files.Sum(file => file.RowCount);
}

/// <summary>Checks the local Wahapedia export cache without importing or modifying game data.</summary>
public static class WahapediaCsvValidator
{
    public static WahapediaCsvValidationReport ValidateDirectory(string directory)
    {
        var reports = new List<WahapediaCsvFileReport>();
        foreach (var fileName in WahapediaCsvDownloader.SupportedFiles)
        {
            var path = Path.Combine(directory, fileName);
            if (!File.Exists(path))
            {
                reports.Add(new(fileName, 0, 0, 0, [], ["File is missing."]));
                continue;
            }

            var bytes = File.ReadAllBytes(path);
            var errors = new List<string>();
            string content;
            try
            {
                content = new UTF8Encoding(false, true).GetString(bytes).TrimStart('\uFEFF');
            }
            catch (DecoderFallbackException)
            {
                reports.Add(new(fileName, 0, 0, bytes.Length, [], ["File is not valid UTF-8."]));
                continue;
            }

            if (fileName.Equals("Detachments_chapter_dp.csv", StringComparison.OrdinalIgnoreCase) &&
                string.IsNullOrWhiteSpace(content))
            {
                reports.Add(new(fileName, 0, 0, bytes.Length, [], []));
                continue;
            }

            try
            {
                var records = ParseRecords(content);
                if (records.Count == 0)
                    throw new InvalidDataException("File is empty or has no header record.");

                var headers = records[0];
                // Wahapedia's export may leave a terminal pipe after the last column.
                if (headers.Count > 1 && headers[^1].Length == 0)
                    headers.RemoveAt(headers.Count - 1);

                if (headers.Count == 0 || headers.Any(string.IsNullOrWhiteSpace))
                    errors.Add("Header contains an empty column name.");
                var duplicateHeaders = headers
                    .Where(h => h.Length > 0)
                    .GroupBy(h => h, StringComparer.OrdinalIgnoreCase)
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key)
                    .ToArray();
                if (duplicateHeaders.Length > 0)
                    errors.Add("Duplicate header(s): " + string.Join(", ", duplicateHeaders));

                var rowCount = 0;
                foreach (var row in records.Skip(1))
                {
                    if (row.All(string.IsNullOrWhiteSpace)) continue;
                    if (row.Count > 0 && row[^1].Length == 0 && row.Count == headers.Count + 1)
                        row.RemoveAt(row.Count - 1);
                    rowCount++;
                    if (row.Count != headers.Count)
                        errors.Add($"Record {rowCount + 1} has {row.Count} fields; expected {headers.Count}.");
                }

                if (fileName.Equals("Last_update.csv", StringComparison.OrdinalIgnoreCase) && rowCount == 0)
                    errors.Add("Last_update.csv contains no update record.");

                reports.Add(new(fileName, rowCount, headers.Count, bytes.Length, headers, errors));
            }
            catch (InvalidDataException ex)
            {
                reports.Add(new(fileName, 0, 0, bytes.Length, [], [ex.Message]));
            }
        }

        return new(DateTimeOffset.UtcNow, reports);
    }

    public static List<List<string>> ParseRecords(string input)
    {
        var records = new List<List<string>>();
        var record = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var quoteClosed = false;
        var atFieldStart = true;
        var fieldWasQuoted = false;

        for (var i = 0; i < input.Length; i++)
        {
            var c = input[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < input.Length && input[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                        quoteClosed = true;
                    }
                }
                else field.Append(c);
                continue;
            }

            if (quoteClosed && c != '|' && c != '\r' && c != '\n' && !char.IsWhiteSpace(c))
                throw new InvalidDataException($"Unexpected character after a closing quote at character {i + 1}.");

            if (c == '"' && atFieldStart)
            {
                inQuotes = true;
                fieldWasQuoted = true;
                atFieldStart = false;
            }
            else if (c == '|')
            {
                record.Add(fieldWasQuoted ? field.ToString() : field.ToString().Trim());
                field.Clear();
                fieldWasQuoted = false;
                atFieldStart = true;
                quoteClosed = false;
            }
            else if (c is '\r' or '\n')
            {
                if (c == '\r' && i + 1 < input.Length && input[i + 1] == '\n') i++;
                record.Add(fieldWasQuoted ? field.ToString() : field.ToString().Trim());
                field.Clear();
                fieldWasQuoted = false;
                if (record.Any(value => value.Length > 0)) records.Add(record);
                record = [];
                atFieldStart = true;
                quoteClosed = false;
            }
            else
            {
                if (quoteClosed && char.IsWhiteSpace(c)) continue;
                field.Append(c);
                if (!char.IsWhiteSpace(c)) atFieldStart = false;
            }
        }

        if (inQuotes) throw new InvalidDataException("Unclosed quoted field.");
        if (field.Length > 0 || record.Count > 0)
        {
            record.Add(fieldWasQuoted ? field.ToString() : field.ToString().Trim());
            if (record.Any(value => value.Length > 0)) records.Add(record);
        }

        // Some live Wahapedia export fields contain literal line breaks without CSV quoting.
        // Recover only short adjacent fragments that can be joined unambiguously into the
        // header's fixed column count; preserve all text and let validation reject ambiguity.
        var expectedColumns = records.Count > 0 ? records[0].Count : 0;
        if (expectedColumns > 1 && records[0][^1].Length == 0)
        {
            records[0].RemoveAt(records[0].Count - 1);
            expectedColumns--;
        }
        // Normalize the export's trailing pipe before recovery so all row widths
        // are compared against the same schema width.
        foreach (var parsedRow in records.Skip(1))
        {
            if (parsedRow.Count == expectedColumns + 1 && parsedRow[^1].Length == 0)
                parsedRow.RemoveAt(parsedRow.Count - 1);
        }

        if (records.Count > 1)
        {
            for (var rowIndex = 1; rowIndex < records.Count - 1; rowIndex++)
            {
                var current = records[rowIndex];
                while (current.Count < expectedColumns && rowIndex + 1 < records.Count)
                {
                    var next = records[rowIndex + 1];
                    if (next.Count >= expectedColumns) break;
                    var nextFields = next.ToList();
                    if (nextFields.Count > 0 && nextFields[^1].Length == 0)
                        nextFields.RemoveAt(nextFields.Count - 1);
                    if (nextFields.Count == 0) break;
                    var fieldsNeeded = expectedColumns - current.Count;
                    current[^1] += Environment.NewLine + nextFields[0];
                    current.AddRange(nextFields.Skip(1).Take(fieldsNeeded));
                    var overflow = nextFields.Skip(fieldsNeeded + 1).ToList();
                    if (overflow.Count > 0)
                        current[^1] += "|" + string.Join("|", overflow);
                    records.RemoveAt(rowIndex + 1);
                }
            }
        }

        // A few export rows split a long, unquoted description onto a following short line.
        // If that fragment follows a complete row and does not look like a numeric source ID,
        // append it to the preceding description instead of treating it as a new record.
        for (var rowIndex = 2; rowIndex < records.Count; rowIndex++)
        {
            var current = records[rowIndex];
            if (current.Count >= expectedColumns) continue;
            var firstField = current.FirstOrDefault()?.Trim() ?? string.Empty;
            var looksLikeSourceId = firstField.Length >= 5 && firstField.All(char.IsDigit);
            if (looksLikeSourceId) continue;

            var previous = records[rowIndex - 1];
            if (previous.Count != expectedColumns) continue;

            var fragment = current.ToList();
            if (fragment.Count > 0 && fragment[^1].Length == 0)
                fragment.RemoveAt(fragment.Count - 1);
            if (fragment.Count == 0) continue;
            previous[^1] += Environment.NewLine + string.Join("|", fragment);
            records.RemoveAt(rowIndex);
            rowIndex--;
        }

        return records;
    }
}
