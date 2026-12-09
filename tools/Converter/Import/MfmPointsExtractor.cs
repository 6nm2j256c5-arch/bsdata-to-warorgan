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
    private static readonly Regex ModelLabel = new(
        @"(?<count>\d+)[\s.]*models?\b|models?[\s.]*(?<countAfter>\d+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex Number = new(@"\d{1,4}", RegexOptions.Compiled);
    private static readonly Regex Requisition = new(
        @"^YOUR\s+(?<start>\d+)(?:ST|ND|RD|TH)?(?:\s+TO\s+(?<end>\d+)(?:ST|ND|RD|TH)?)?(?<plus>\s*\+)?\s+UNITS?\s+COSTS?$",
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

        // The live MFM endpoint is a client-rendered application shell. Its HTML snapshot
        // is not a verified faction table and must never be treated as PDF-derived point data.
        if (Uri.TryCreate(source.SourceUrl, UriKind.Absolute, out var sourceUri) &&
            sourceUri.Host.Equals("mfm.warhammer-community.com", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "Live MFM HTML snapshots are diagnostic only and cannot be parsed as point tables. " +
                "Use a verified official PDF/text source until structured live faction data is implemented.");
        }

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
            var costCondition = "standard";
            int? currentUnitCount = null;
            var previousLineWasHeading = false;
            for (var lineIndex = 0; lineIndex < lines.Length; lineIndex++)
            {
                var line = lines[lineIndex];
                if (line.Length == 0)
                {
                    previousLineWasHeading = false;
                    continue;
                }
                if (line.Equals("YOUR UNIT COSTS", StringComparison.OrdinalIgnoreCase) || Requisition.IsMatch(line))
                {
                    currentUnitName = HeadingBefore(lines, lineIndex) ?? currentUnitName;
                    inUnitCosts = true;
                    var threshold = Requisition.Match(line);
                    if (threshold.Success)
                    {
                        var first = int.Parse(threshold.Groups["start"].Value);
                        var last = threshold.Groups["end"].Success
                            ? int.Parse(threshold.Groups["end"].Value)
                            : first;
                        costCondition = threshold.Groups["end"].Success
                            ? Ordinal(first) + "-" + Ordinal(last)
                            : threshold.Groups["plus"].Success
                                ? Ordinal(first) + "-plus"
                                : Ordinal(first) + "-only";
                        costCondition = costCondition switch
                        {
                            "1st-2nd" => "first-second",
                            "1st-3rd" => "first-third",
                            "3rd-plus" => "third-plus",
                            "1st-only" => "first-only",
                            "2nd-plus" => "second-plus",
                            "4th-plus" => "fourth-plus",
                            _ => costCondition
                        };
                        currentUnitCount = last;
                    }
                    else
                    {
                        costCondition = "standard";
                        currentUnitCount = null;
                    }
                    previousLineWasHeading = false;
                    continue;
                }
                if (line.Equals("DETACHMENTS", StringComparison.OrdinalIgnoreCase))
                {
                    inUnitCosts = false;
                    previousLineWasHeading = false;
                    continue;
                }
                if (!inUnitCosts)
                {
                    previousLineWasHeading = false;
                    continue;
                }

                if (currentUnitName is not null && line.Contains("model", StringComparison.OrdinalIgnoreCase))
                {
                    var window = lines.Skip(lineIndex).Take(3).ToArray();
                    var label = ModelLabel.Match(line);
                    var modelCount = label.Success
                        ? (label.Groups["count"].Success ? label.Groups["count"].Value : label.Groups["countAfter"].Value)
                        : null;
                    var inlineNumbers = Number.Matches(line).Select(m => m.Value)
                        .Select(x => int.TryParse(x, out var n) ? n : 0)
                        .Where(x => x > 0 && x <= 9999).ToArray();
                    var nextLineNumbers = lineIndex + 1 < lines.Length
                        ? Number.Matches(lines[lineIndex + 1]).Select(m => m.Value)
                            .Select(x => int.TryParse(x, out var n) ? n : 0)
                            .Where(x => x > 0 && x <= 9999).ToArray()
                        : Array.Empty<int>();

                    var points = 0;
                    if (int.TryParse(modelCount, out var models) && models > 0)
                    {
                        // MFM layouts can print a per-model change (e.g. "(+60)") on the
                        // model-count line and the actual total on the following line.
                        // Prefer the following line so the delta is never mistaken for
                        // the unit's total points cost.
                        points = line.Contains("pts", StringComparison.OrdinalIgnoreCase)
                            ? inlineNumbers.LastOrDefault()
                            : nextLineNumbers.LastOrDefault();
                    }
                    else if (nextLineNumbers.Length >= 2)
                    {
                        models = nextLineNumbers.First();
                        points = nextLineNumbers.Last();
                    }
                    else if (nextLineNumbers.Length == 1 && lineIndex > 0)
                    {
                        var previousLineNumbers = Number.Matches(lines[lineIndex - 1]).Select(m => m.Value)
                            .Select(x => int.TryParse(x, out var n) ? n : 0)
                            .Where(x => x > 0 && x <= 9999).ToArray();
                        models = previousLineNumbers.Length == 1 ? previousLineNumbers[0] : 0;
                        points = models > 0 ? nextLineNumbers[0] : 0;
                    }
                    else
                    {
                        models = 0;
                    }

                    if (models > 0)
                    {
                        if (points > 0)
                        {
                            report.UnitTiers.Add(new MfmUnitPointCandidate
                            {
                                Name = currentUnitName,
                                Models = models,
                                Points = points,
                                CostCondition = costCondition,
                                UnitCount = currentUnitCount,
                                PageNumber = page.PageNumber,
                                RawMatch = string.Join(" | ", window).Trim()
                            });
                            continue;
                        }
                    }
                }

                var heading = Clean(line);
                if (heading.Length >= 3 && heading.Length <= 90 &&
                    heading.Any(char.IsLetter) &&
                    heading.Where(char.IsLetter).All(char.IsUpper) &&
                    !heading.StartsWith("YOUR ", StringComparison.OrdinalIgnoreCase) &&
                    !heading.Equals("LEADER", StringComparison.OrdinalIgnoreCase) &&
                    !heading.Equals("UNITS", StringComparison.OrdinalIgnoreCase) &&
                    !heading.Equals("WARGEAR OPTIONS", StringComparison.OrdinalIgnoreCase))
                {
                    currentUnitName = previousLineWasHeading && currentUnitName is not null
                        ? currentUnitName + " " + heading
                        : heading;
                    costCondition = "standard";
                    previousLineWasHeading = true;
                }
                else
                {
                    previousLineWasHeading = false;
                }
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

    private static string Ordinal(int value) => value switch
    {
        1 => "1st",
        2 => "2nd",
        3 => "3rd",
        _ => value + "th"
    };

    private static string? HeadingBefore(string[] lines, int markerIndex)
    {
        var parts = new List<string>();
        for (var i = markerIndex - 1; i >= 0 && parts.Count < 3; i--)
        {
            var candidate = Clean(lines[i]);
            if (candidate.Length == 0 || candidate.Length > 90 ||
                candidate.StartsWith("YOUR ", StringComparison.OrdinalIgnoreCase) ||
                candidate.Equals("LEADER", StringComparison.OrdinalIgnoreCase) ||
                candidate.Equals("UNITS", StringComparison.OrdinalIgnoreCase) ||
                candidate.Equals("WARGEAR OPTIONS", StringComparison.OrdinalIgnoreCase) ||
                !candidate.Any(char.IsLetter) ||
                !candidate.Where(char.IsLetter).All(char.IsUpper))
                break;
            parts.Insert(0, candidate);
        }
        return parts.Count == 0 ? null : string.Join(" ", parts);
    }

    private static string Clean(string value) =>
        Regex.Replace(value, @"[.▲\s]+", " ").Trim(' ', '.', ':', '…');
}

public sealed class MfmPointsReport
{
    public string SourceFile { get; set; } = "";
    public string? SourceUrl { get; set; }
    public string? SourceVersion { get; set; }
    public string? SourceLanguage { get; set; }
    public string? SourceSha256 { get; set; }
    public string? Faction { get; set; }
    public DateTimeOffset ExtractedUtc { get; set; }
    public List<MfmUnitPointCandidate> UnitTiers { get; set; } = [];
    public List<MfmDetachmentPointCandidate> Detachments { get; set; } = [];
    public List<MfmOtherCostCandidate> OtherCosts { get; set; } = [];

    // Browser-capture completeness metadata. The points applier requires a fully parsed snapshot.
    public int? PointRowCount { get; set; }
    public int? ParsedUnitTierCount { get; set; }
    public List<JsonElement> UnparsedPointRows { get; set; } = [];
}

public sealed class MfmUnitPointCandidate
{
    public string Name { get; set; } = "";
    public int Models { get; set; }
    public int Points { get; set; }
    public string CostCondition { get; set; } = "standard";
    public int? UnitCount { get; set; }
    public int PageNumber { get; set; }
    public string RawMatch { get; set; } = "";
}

public sealed class MfmDetachmentPointCandidate
{
    public string Name { get; set; } = "";
    public int DetachmentPoints { get; set; }
    public List<string> ForceDispositions { get; set; } = [];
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
