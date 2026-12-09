using System.Text.Json;
using System.Text.RegularExpressions;
using WarOrgan.Model.Faction;
using WarOrgan.Model.Unit;

namespace WarOrganConverter.Import;

/// <summary>
/// Applies reviewed official MFM unit tiers to an in-memory roster.
/// This is deliberately opt-in at the CLI/build-settings level. It never writes files.
/// All faction reports and all tier mappings are validated before any point value is changed.
/// </summary>
public static class MfmPointsApplier
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static int ApplyDirectory(string directory, IReadOnlyList<FactionRoster> rosters, List<string> warnings)
    {
        if (!Directory.Exists(directory))
            throw new DirectoryNotFoundException($"MFM candidate directory was not found: {directory}");

        var reports = Directory.GetFiles(directory, "*.json", SearchOption.TopDirectoryOnly)
            .Select(path =>
            {
                try
                {
                    return JsonSerializer.Deserialize<MfmPointsReport>(File.ReadAllText(path), JsonOptions);
                }
                catch (JsonException)
                {
                    return null;
                }
            })
            .Where(report => report is not null && !string.IsNullOrWhiteSpace(report.SourceUrl))
            .Cast<MfmPointsReport>()
            .ToList();

        var selectedReports = new List<(FactionRoster Roster, MfmPointsReport Report)>();
        foreach (var roster in rosters)
        {
            var factionReports = reports.Where(r =>
                string.Equals(r.Faction, roster.Name, StringComparison.OrdinalIgnoreCase)).ToList();
            if (factionReports.Count != 1)
                throw new InvalidDataException(
                    $"Expected exactly one official MFM candidate report for '{roster.Name}', found {factionReports.Count}.");

            ValidateProvenance(factionReports[0], roster.Name);
            selectedReports.Add((roster, factionReports[0]));
        }

        var sourceVersions = selectedReports.Select(x => x.Report.SourceVersion!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (sourceVersions.Count != 1)
            throw new InvalidDataException(
                $"Selected faction reports do not belong to one MFM release: {string.Join(", ", sourceVersions)}.");

        var plans = new List<(Unit Unit, List<PointsDefinition> NewPoints)>();
        var matchedCandidates = new HashSet<MfmUnitPointCandidate>();
        var appliedTiers = 0;

        foreach (var (roster, report) in selectedReports)
        {
            var candidatesByName = report.UnitTiers
                .GroupBy(x => Normalize(x.Name), StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);

            var unitsByName = roster.Units
                .Where(u => !string.IsNullOrWhiteSpace(u.DisplayName))
                .GroupBy(u => Normalize(u.DisplayName!), StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);

            foreach (var (name, units) in unitsByName)
            {
                if (!candidatesByName.TryGetValue(name, out var candidateRows))
                {
                    if (units.Any(unit => unit.Points.Count > 0))
                        throw new InvalidDataException(
                            $"Official MFM report for '{roster.Name}' has no point rows for priced BSData unit '{units[0].DisplayName}'.");
                    continue;
                }
                if (units.Count != 1)
                    throw new InvalidDataException(
                        $"MFM application is ambiguous in '{roster.Name}': {units.Count} units normalize to '{name}'.");
                var unit = units[0];
                if (unit.Points.Count == 0)
                    throw new InvalidDataException(
                        $"Official MFM has point rows for '{roster.Name}: {unit.DisplayName}', but BSData provides no model-tier template. Refusing to omit this priced unit.");

                // UnitCount is the end of a copy-count band. The MFM can merge/split those bands
                // between releases, so pair the ordered bands by position, then validate each band's model tiers.
                var candidateGroups = candidateRows.GroupBy(x => x.UnitCount)
                    .OrderBy(g => g.Key ?? 0)
                    .Select(g => (UnitCount: g.Key, Candidates: g.OrderBy(x => x.Models).ToList()))
                    .ToList();
                var pointGroups = unit.Points.GroupBy(x => x.UnitCount)
                    .OrderBy(g => g.Key ?? 0)
                    .Select(g => (UnitCount: g.Key, Points: g.OrderBy(x => x.ModelCount).ToList()))
                    .ToList();

                if (pointGroups.Count == 0)
                    throw new InvalidDataException($"BSData has no model-tier template for '{roster.Name}: {unit.DisplayName}'.");
                var newPoints = new List<PointsDefinition>();
                for (var groupIndex = 0; groupIndex < candidateGroups.Count; groupIndex++)
                {
                    var group = candidateGroups[groupIndex];
                    var unitCount = group.UnitCount;
                    var candidates = group.Candidates;
                    var pointGroupIndex = pointGroups.Count == 1
                        ? 0
                        : pointGroups.Count == candidateGroups.Count
                            ? groupIndex
                            : pointGroups.FindIndex(g => g.UnitCount == unitCount);
                    if (pointGroupIndex < 0 && pointGroups
                        .Select(g => g.Points.Select(p => p.ModelCount).ToArray())
                        .All(models => models.SequenceEqual(pointGroups[0].Points.Select(p => p.ModelCount))))
                        pointGroupIndex = 0;
                    if (pointGroupIndex < 0 || pointGroupIndex >= pointGroups.Count)
                        throw new InvalidDataException(
                            $"MFM copy-count band '{unitCount?.ToString() ?? "standard"}' has no safe BSData model-tier template for '{roster.Name}: {unit.DisplayName}'.");
                    var points = pointGroups[pointGroupIndex].Points;
                    if (candidates.Select(x => x.Models).Distinct().Count() != candidates.Count ||
                        candidates.Count != points.Count ||
                        !ModelTierBoundariesAlign(candidates, points))
                        throw new InvalidDataException(
                            $"MFM model-count tiers do not align for '{roster.Name}: {unit.DisplayName}' (copy tier {unitCount?.ToString() ?? "standard"}).");

                    for (var i = 0; i < candidates.Count; i++)
                    {
                        if (candidates[i].Points < 0)
                            throw new InvalidDataException($"Negative MFM points for '{unit.DisplayName}'.");
                        newPoints.Add(new PointsDefinition
                        {
                            UnitCount = unitCount,
                            ModelCount = points[i].ModelCount,
                            Cost = candidates[i].Points
                        });
                        matchedCandidates.Add(candidates[i]);
                        appliedTiers++;
                    }
                }
                if (pointGroups.Count == 1 && candidateGroups.Count > 1)
                    warnings.Add($"{roster.Name}: '{unit.DisplayName}' now has {candidateGroups.Count} official MFM copy-count bands; the single BSData model-tier structure was reused as the template.");
                plans.Add((unit, newPoints));
            }

            // Candidate rows not represented in the selected four-faction roster are reported, never guessed or applied.
            var unmatched = report.UnitTiers.Where(x => !matchedCandidates.Contains(x)).Select(x => x.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (unmatched.Count > 0)
                warnings.Add($"{roster.Name}: {unmatched.Count} official MFM candidate row(s) have no unit in this selected roster and were not applied: {string.Join(", ", unmatched)}");
        }

        // Transactional in-memory update: no point is changed until every faction and every tier has passed validation.
        foreach (var (unit, newPoints) in plans)
        {
            unit.Points.Clear();
            unit.Points.AddRange(newPoints);
        }

        return appliedTiers;
    }

    private static bool ModelTierBoundariesAlign(
        IReadOnlyList<MfmUnitPointCandidate> candidates,
        IReadOnlyList<PointsDefinition> points)
    {
        var previousBoundary = 0;
        for (var i = 0; i < candidates.Count; i++)
        {
            // MFM lists the first model count at which a tier applies; WarOrgan stores that tier's inclusive upper boundary.
            if (candidates[i].Models <= previousBoundary || candidates[i].Models > points[i].ModelCount)
                return false;
            previousBoundary = points[i].ModelCount;
        }
        return true;
    }

    private static void ValidateProvenance(MfmPointsReport report, string faction)
    {
        var officialHosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "mfm.warhammer-community.com",
            "40k-rules.warhammer-community.com"
        };
        if (!Uri.TryCreate(report.SourceUrl, UriKind.Absolute, out var uri) ||
            !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
            !officialHosts.Contains(uri.Host))
            throw new InvalidDataException($"MFM report for '{faction}' does not have an official HTTPS source URL.");
        if (string.IsNullOrWhiteSpace(report.SourceVersion))
            throw new InvalidDataException($"MFM report for '{faction}' has no displayed source version.");
        if (string.IsNullOrWhiteSpace(report.SourceSha256) ||
            !Regex.IsMatch(report.SourceSha256, "^[a-fA-F0-9]{64}$"))
            throw new InvalidDataException($"MFM report for '{faction}' has no valid rendered-source SHA-256.");
        if (report.UnitTiers.Count == 0)
            throw new InvalidDataException($"MFM report for '{faction}' contains no unit point tiers.");
        if (!report.PointRowCount.HasValue || !report.ParsedUnitTierCount.HasValue)
            throw new InvalidDataException($"MFM report for '{faction}' is missing browser-capture completeness metadata.");
        if (report.PointRowCount.Value != report.ParsedUnitTierCount.Value ||
            report.ParsedUnitTierCount.Value != report.UnitTiers.Count ||
            report.UnparsedPointRows.Count != 0)
            throw new InvalidDataException(
                $"MFM report for '{faction}' is incomplete: DOM rows={report.PointRowCount}, parsed={report.ParsedUnitTierCount}, candidates={report.UnitTiers.Count}, unparsed={report.UnparsedPointRows.Count}.");
    }

    private static string Normalize(string value)
    {
        var normalized = new string(value.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
        return normalized switch
        {
            "MYPHITICBLIGHTHAULERS" => "MYPHITICBLIGHTHAULER",
            "RUKKATRUKKSQUIGBUGGIES" => "RUKKATRUKKSQUIGBUGGY",
            "PROSECUTORSQUAD" => "PROSECUTORS",
            _ => normalized
        };
    }
}
