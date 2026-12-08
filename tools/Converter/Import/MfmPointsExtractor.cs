using System.Text.Json;
using System.Text.RegularExpressions;

namespace WarOrganConverter.Import;

/// <summary>
/// Extracts reviewable MFM point candidates from page-aware PDF text.
/// Candidates are deliberately not merged into WarOrgan automatically: names and tier boundaries
/// must be reconciled with the BSData catalogue first.
/// </summary>
public static class MfmPointsExtractor
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private static readonly Regex UnitTier = new(
        @"(?<models>\d+)\s+models?[^\r\n]*?(?<points>\d{1,4})\s*pts\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex Detachment = new(
        @"(?<name>[A-Z][A-Z0-9’' -]{2,}?)\s+(?<dp>\d+)\s*DP\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex Cost = new(
        @"(?<name>[A-Za-z][A-Za-z0-9’'’ -]{2,}?)\s+(?<points>\d{1,4})\s*\.?\s*pts\b",
        RegexOptions.Compiled);

    public static MfmPointsReport Extract(string pageTextJsonPath)
    {
        if (!File.Exists(pageTextJsonPath))
            throw new FileNotFoundException($"Page text JSON was not found: {pageTextJsonPath}");
        var source = JsonSerializer.Deserialize<OfficialPdfTextReport>(
            File.ReadAllText(pageTextJsonPath), JsonOptions)
            ?? throw new InvalidDataException("Page text JSON is empty or invalid.");

        var report = new MfmPointsReport
        {
            SourceFile = source.SourceFile,
            ExtractedUtc = DateTimeOffset.UtcNow
        };

        foreach (var page in source.Pages)
        {
            var text = Normalize(page.Text);
            var lines = text.Split('\n', StringSplitOptions.TrimEntries);
            var inUnitCosts = false;
            string? currentUnitName = null;
            foreach (var line in lines)
            {
                if (!inUnitCosts && line.Equals("YOUR UNIT COSTS", StringComparison.OrdinalIgnoreCase))
                {
                    currentUnitName = lines.TakeWhile(x => !x.Equals(line, StringComparison.OrdinalIgnoreCase))
                        .Reverse()
                        .Select(Clean)
                        .FirstOrDefault(x => x.Length >= 3 && x.Length <= 90 &&
                            x.Any(char.IsLetter) && x.Where(char.IsLetter).All(char.IsUpper) &&
                            !x.Equals("UNITS", StringComparison.OrdinalIgnoreCase));
                    inUnitCosts = true;
                    continue;
                }
                if (line.Equals("DETACHMENTS", StringComparison.OrdinalIgnoreCase))
                {
                    inUnitCosts = false;
                    continue;
                }
                if (!inUnitCosts || line.Length == 0) continue;

                var tierMatch = UnitTier.Match(line);
                if (tierMatch.Success && currentUnitName is not null)
                {
                    report.UnitTiers.Add(new MfmUnitPointCandidate
                    {
                        Name = currentUnitName,
                        Models = int.Parse(tierMatch.Groups["models"].Value),
                        Points = int.Parse(tierMatch.Groups["points"].Value),
                        PageNumber = page.PageNumber,
                        RawMatch = tierMatch.Value.Trim()
                    });
                    continue;
                }

                var heading = Clean(line);
                if (heading.Length >= 3 && heading.Length <= 90 &&
                    heading.Any(char.IsLetter) &&
                    heading.Where(char.IsLetter).All(char.IsUpper))
                    currentUnitName = heading;
            }

            var detachmentSection = After(text, "DETACHMENTS");
            if (detachmentSection is not null)
            {
                foreach (Match match in Detachment.Matches(detachmentSection))
                    report.Detachments.Add(new MfmDetachmentPointCandidate
                    {
                        Name = Clean(match.Groups["name"].Value),
                        DetachmentPoints = int.Parse(match.Groups["dp"].Value),
                        PageNumber = page.PageNumber,
                        RawMatch = match.Value.Trim()
                    });
            }

            foreach (Match match in Cost.Matches(text))
            {
                var name = Clean(match.Groups["name"].Value);
                if (name.Length < 3 || name.Equals("YOUR UNIT COSTS", StringComparison.OrdinalIgnoreCase))
                    continue;
                report.OtherCosts.Add(new MfmOtherCostCandidate
                {
                    Name = name,
                    Points = int.Parse(match.Groups["points"].Value),
                    PageNumber = page.PageNumber,
                    RawMatch = match.Value.Trim()
                });
            }
        }

        report.UnitTiers = report.UnitTiers.DistinctBy(x => (x.Name, x.Models, x.Points, x.PageNumber)).ToList();
        report.Detachments = report.Detachments.DistinctBy(x => (x.Name, x.DetachmentPoints, x.PageNumber)).ToList();
        report.OtherCosts = report.OtherCosts.DistinctBy(x => (x.Name, x.Points, x.PageNumber)).ToList();
        return report;
    }

    private static string Normalize(string value) =>
        Regex.Replace(value.Replace('\u00a0', ' '), @"[ \t]+", " ").Trim();

    private static string? Between(string value, string start, string end)
    {
        var i = value.IndexOf(start, StringComparison.OrdinalIgnoreCase);
        if (i < 0) return null;
        i += start.Length;
        var j = value.IndexOf(end, i, StringComparison.OrdinalIgnoreCase);
        return value[i..(j < 0 ? value.Length : j)];
    }

    private static string? After(string value, string start)
    {
        var i = value.IndexOf(start, StringComparison.OrdinalIgnoreCase);
        return i < 0 ? null : value[(i + start.Length)..];
    }

    private static string? LastHeading(string prefix)
    {
        var lines = prefix.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var line in lines.Reverse())
        {
            var candidate = Clean(line);
            if (candidate.Length < 3 || candidate.Length > 90) continue;
            if (candidate.Equals("UNITS", StringComparison.OrdinalIgnoreCase) || candidate.Equals("YOUR UNIT COSTS", StringComparison.OrdinalIgnoreCase) || candidate.Equals("DETACHMENTS", StringComparison.OrdinalIgnoreCase)) continue;
            if (candidate.All(c => char.IsUpper(c) || !char.IsLetter(c))) return candidate;
        }
        return null;
    }

    private static string Clean(string value) =>
        Regex.Replace(value, @"[.\s]+", " ").Trim(' ', '.', ':', '…');
}

public sealed class MfmPointsReport
{
    public string SourceFile { get; set; } = "";
    public DateTimeOffset ExtractedUtc { get; set; }
    public List<MfmUnitPointCandidate> UnitTiers { get; set; } = [];
    public List<MfmDetachmentPointCandidate> Detachments { get; set; } = [];
    public List<MfmOtherCostCandidate> OtherCosts { get; set; } = [];
}

public sealed class MfmUnitPointCandidate
{
    public string Name { get; set; } = "";
    public int Models { get; set; }
    public int Points { get; set; }
    public int PageNumber { get; set; }
    public string RawMatch { get; set; } = "";
}

public sealed class MfmDetachmentPointCandidate
{
    public string Name { get; set; } = "";
    public int DetachmentPoints { get; set; }
    public int PageNumber { get; set; }
    public string RawMatch { get; set; } = "";
}

public sealed class MfmOtherCostCandidate
{
    public string Name { get; set; } = "";
    public int Points { get; set; }
    public int PageNumber { get; set; }
    public string RawMatch { get; set; } = "";
}
