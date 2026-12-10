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
        var detachmentPlans = new List<(WarOrgan.Model.Faction.Detachment Detachment, int Cost, List<string>? Dispositions)>();
        var obsoleteDetachmentPlans = new List<(FactionRoster Roster, List<WarOrgan.Model.Faction.Detachment> Detachments)>();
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
                var modelCompositions = unit.UnitComposition?.ModelCompositions ?? [];
                if (modelCompositions.Count == 0 || modelCompositions.Any(model => model.Limit is null))
                    throw new InvalidDataException(
                        $"Official MFM has point rows for '{roster.Name}: {unit.DisplayName}', but current Wahapedia/BSData model-count limits are unavailable.");

                var minModels = modelCompositions.Sum(model => model.Limit!.Min);
                var maxModels = modelCompositions.Sum(model => model.Limit!.Max);
                if (minModels <= 0 || maxModels < minModels)
                    throw new InvalidDataException(
                        $"Invalid model-count range for '{roster.Name}: {unit.DisplayName}' (min={minModels}, max={maxModels}).");

                var candidateGroups = candidateRows.GroupBy(x => x.UnitCount)
                    .OrderBy(g => g.Key ?? 0)
                    .Select(g => (UnitCount: g.Key, Candidates: g.OrderBy(x => x.Models).ToList()))
                    .ToList();
                var expectedModelStarts = candidateGroups[0].Candidates.Select(x => x.Models).ToArray();
                if (candidateGroups.Any(group =>
                    !group.Candidates.Select(x => x.Models).SequenceEqual(expectedModelStarts)))
                    throw new InvalidDataException(
                        $"MFM copy-count bands do not share the same model-count tiers for '{roster.Name}: {unit.DisplayName}'.");

                if (expectedModelStarts.Length == 0 ||
                    expectedModelStarts.Distinct().Count() != expectedModelStarts.Length ||
                    expectedModelStarts[0] != minModels ||
                    expectedModelStarts[^1] != maxModels)
                    throw new InvalidDataException(
                        $"MFM model-count tiers do not cover the current composition for '{roster.Name}: {unit.DisplayName}' (composition {minModels}-{maxModels}; MFM starts {string.Join(",", expectedModelStarts)}).");

                var newPoints = new List<PointsDefinition>();
                foreach (var group in candidateGroups)
                {
                    var candidates = group.Candidates;
                    for (var i = 0; i < candidates.Count; i++)
                    {
                        if (candidates[i].Points < 0)
                            throw new InvalidDataException($"Negative MFM points for '{unit.DisplayName}'.");
                        var upperModelBoundary = i + 1 < candidates.Count
                            ? candidates[i + 1].Models - 1
                            : maxModels;
                        if (upperModelBoundary < candidates[i].Models)
                            throw new InvalidDataException(
                                $"Overlapping MFM model-count tiers for '{roster.Name}: {unit.DisplayName}'.");
                        newPoints.Add(new PointsDefinition
                        {
                            UnitCount = group.UnitCount,
                            ModelCount = upperModelBoundary,
                            Cost = candidates[i].Points
                        });
                        matchedCandidates.Add(candidates[i]);
                        appliedTiers++;
                    }
                }

                if (unit.Points.Count != newPoints.Count ||
                    unit.Points.OrderBy(point => point.UnitCount ?? 0).ThenBy(point => point.ModelCount)
                        .Select(point => (point.UnitCount, point.ModelCount))
                        .SequenceEqual(newPoints.OrderBy(point => point.UnitCount ?? 0).ThenBy(point => point.ModelCount)
                            .Select(point => (point.UnitCount, point.ModelCount))) is false)
                    warnings.Add($"{roster.Name}: replaced {unit.Points.Count} BSData point tier(s) for '{unit.DisplayName}' with {newPoints.Count} current official MFM tier(s), using current model composition {minModels}-{maxModels}.");
                plans.Add((unit, newPoints));
            }

            // Detachment DP and force dispositions are part of the same official MFM release.
            // Match by normalized name and validate all rows before mutating any unit or detachment.
            var matchedDetachments = new HashSet<MfmDetachmentPointCandidate>();
            foreach (var candidate in report.Detachments)
            {
                if (candidate.DetachmentPoints < 0)
                    throw new InvalidDataException($"Negative MFM detachment DP for '{candidate.Name}'.");
                var matches = roster.Detachments
                    .Where(detachment => Normalize(detachment.Name) == Normalize(candidate.Name))
                    .ToList();
                if (matches.Count == 0)
                {
                    warnings.Add($"{roster.Name}: MFM detachment '{candidate.Name}' has no matching BSData/Wahapedia detachment and was not applied.");
                    continue;
                }
                if (matches.Count > 1)
                    throw new InvalidDataException($"MFM detachment mapping is ambiguous in '{roster.Name}': {matches.Count} detachments normalize to '{Normalize(candidate.Name)}'.");
                var dispositions = (candidate.ForceDispositions ?? [])
                    .Where(value => !string.IsNullOrWhiteSpace(value))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                detachmentPlans.Add((matches[0], candidate.DetachmentPoints, dispositions.Count > 0 ? dispositions : null));
                matchedDetachments.Add(candidate);
            }
            var unmatchedDetachments = report.Detachments
                .Where(candidate => !matchedDetachments.Contains(candidate))
                .Select(candidate => candidate.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (unmatchedDetachments.Count > 0)
                warnings.Add($"{roster.Name}: {unmatchedDetachments.Count} MFM detachment candidate(s) were not applied: {string.Join(", ", unmatchedDetachments)}");

            // The official MFM detachment list is the current matched-play allow-list.
            // Remove catalogue-only legacy detachments that are absent from this complete official snapshot.
            if (report.Detachments.Count > 0)
            {
                var officialDetachmentNames = report.Detachments
                    .Select(candidate => Normalize(candidate.Name))
                    .ToHashSet(StringComparer.Ordinal);
                var obsolete = roster.Detachments
                    .Where(detachment => !officialDetachmentNames.Contains(Normalize(detachment.Name)))
                    .ToList();
                if (obsolete.Count > 0)
                {
                    obsoleteDetachmentPlans.Add((roster, obsolete));
                    warnings.Add($"{roster.Name}: removed {obsolete.Count} detachment(s) absent from the current official MFM matched-play list: {string.Join(", ", obsolete.Select(x => x.Name))}.");
                }
            }

            // Candidate rows not represented in the selected four-faction roster are reported, never guessed or applied.
            var unmatched = report.UnitTiers.Where(x => !matchedCandidates.Contains(x)).Select(x => x.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (unmatched.Count > 0)
                warnings.Add($"{roster.Name}: {unmatched.Count} official MFM candidate row(s) have no unit in this selected roster and were not applied: {string.Join(", ", unmatched)}");
        }

        // Transactional in-memory update: no value is changed until every faction, unit tier and detachment has passed validation.
        foreach (var (unit, newPoints) in plans)
        {
            unit.Points.Clear();
            unit.Points.AddRange(newPoints);
        }
        foreach (var (detachment, cost, dispositions) in detachmentPlans)
        {
            detachment.Cost = cost;
            if (dispositions is not null) detachment.ForceDispositions = dispositions;
        }
        foreach (var (roster, obsolete) in obsoleteDetachmentPlans)
            foreach (var detachment in obsolete)
                roster.Detachments.Remove(detachment);

        return appliedTiers + detachmentPlans.Count;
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
            "VIGILATORSQUAD" => "VIGILATORS",
            "WITCHSEEKERSQUAD" => "WITCHSEEKERS",
            _ => normalized
        };
    }
}
