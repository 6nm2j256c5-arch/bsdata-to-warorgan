using System.Net;
using System.Text.RegularExpressions;
using WarOrgan.Model.Faction;
using WarOrgan.Model.Unit.Wargear;

namespace WarOrganConverter.Import;

public static class WahapediaUnitCompositionImporter
{
    // Current Wahapedia exports use both "2-3 Custodian Guard models" and
    // short forms such as "1 Helbrute". Stop a model name before the next
    // "and <count>" segment so multiple model types remain independently parseable.
    private static readonly Regex NamedRange = new(
        @"(?<min>\d+)(?:\s*[-–—]\s*(?<max>\d+))?\s+(?<model>(?!models?\b)[^,;.!\r\n]+?)(?:\s+models?\b)?(?=\s+(?:and|&)\s+\d+\b|[,;.!\r\n]|$)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex GenericRange = new(
        @"(?<min>\d+)(?:\s*[-–—]\s*(?<max>\d+))?\s+models?\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static int ImportDirectory(string directory, IReadOnlyList<FactionRoster> rosters, List<string> warnings)
    {
        var required = new[] { "Factions.csv", "Datasheets.csv", "Datasheets_unit_composition.csv" };
        var missing = required.Where(file => !File.Exists(Path.Combine(directory, file))).ToList();
        if (missing.Count > 0)
            throw new FileNotFoundException("Wahapedia unit-composition import is missing required CSV files: " + string.Join(", ", missing));

        var factionRows = WahapediaStratagemImporter.ParsePipeCsv(File.ReadAllText(Path.Combine(directory, "Factions.csv")));
        var factionNames = factionRows
            .Where(row => Value(row, "id").Length > 0)
            .GroupBy(row => Value(row, "id"), StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => Value(group.First(), "name"), StringComparer.Ordinal);

        var datasheetRows = WahapediaStratagemImporter.ParsePipeCsv(File.ReadAllText(Path.Combine(directory, "Datasheets.csv")));
        var compositionRows = WahapediaStratagemImporter.ParsePipeCsv(File.ReadAllText(Path.Combine(directory, "Datasheets_unit_composition.csv")));
        var compositionByDatasheet = compositionRows
            .Where(row => Value(row, "datasheet_id").Length > 0)
            .GroupBy(row => Value(row, "datasheet_id"), StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => ParseLine(Value(row, "line"))).ToList(), StringComparer.Ordinal);

        var updated = 0;
        foreach (var roster in rosters)
        {
            var factionIds = factionNames
                .Where(pair => Normalize(pair.Value) == Normalize(roster.Name))
                .Select(pair => pair.Key)
                .ToHashSet(StringComparer.Ordinal);
            if (factionIds.Count == 0)
            {
                warnings.Add($"Wahapedia unit composition: no faction ID found for '{roster.Name}'.");
                continue;
            }

            var datasheets = datasheetRows
                .Where(row => factionIds.Contains(Value(row, "faction_id")))
                .GroupBy(row => CanonicalUnitName(Value(row, "name")), StringComparer.Ordinal);

            foreach (var datasheetGroup in datasheets)
            {
                var datasheetName = Value(datasheetGroup.First(), "name");
                var units = roster.Units
                    .Where(unit => CanonicalUnitName(unit.DisplayName ?? string.Empty) == datasheetGroup.Key)
                    .ToList();
                if (units.Count == 0) continue;
                if (units.Count != 1 || datasheetGroup.Count() != 1)
                {
                    warnings.Add($"Wahapedia unit composition: ambiguous datasheet-to-unit match for '{roster.Name}: {datasheetName}' (units={units.Count}, datasheets={datasheetGroup.Count()}).");
                    continue;
                }

                var datasheetId = Value(datasheetGroup.First(), "id");
                if (!compositionByDatasheet.TryGetValue(datasheetId, out var rows))
                {
                    warnings.Add($"Wahapedia unit composition: no composition rows for '{roster.Name}: {datasheetName}'.");
                    continue;
                }

                var unit = units[0];
                if (unit.UnitComposition is null || unit.UnitComposition.ModelCompositions.Count == 0)
                {
                    warnings.Add($"Wahapedia unit composition: BSData has no model-composition template for '{roster.Name}: {unit.DisplayName}'.");
                    continue;
                }

                var ranges = rows.SelectMany(row => ParseRanges(Value(row, "description"), unit.UnitComposition.ModelCompositions.Count == 1))
                    .ToList();
                if (ranges.Count == 0)
                {
                    warnings.Add($"Wahapedia unit composition: could not parse model-count limits for '{roster.Name}: {unit.DisplayName}'. Source descriptions: {DescribeRows(rows)}");
                    continue;
                }

                var matchedForUnit = 0;
                var matchedModelNames = new HashSet<string>(StringComparer.Ordinal);
                foreach (var range in ranges)
                {
                    var modelMatches = unit.UnitComposition.ModelCompositions
                        .Where(model => NormalizeModelName(model.ModelName) == NormalizeModelName(range.ModelName))
                        .ToList();

                    // Some BSData templates label a single composition entry by the
                    // unit rather than by Wahapedia's model name. A one-to-one
                    // single-entry match is safe; never apply this fallback when
                    // multiple source ranges or target model types exist.
                    if (modelMatches.Count == 0 &&
                        unit.UnitComposition.ModelCompositions.Count == 1 &&
                        ranges.Count == 1)
                    {
                        modelMatches = unit.UnitComposition.ModelCompositions.ToList();
                    }

                    if (modelMatches.Count != 1)
                    {
                        warnings.Add($"Wahapedia unit composition: model '{range.ModelName}' in '{unit.DisplayName}' matched {modelMatches.Count} BSData model-composition entries. Source descriptions: {DescribeRows(rows)}");
                        continue;
                    }

                    var model = modelMatches[0];
                    model.Limit ??= new ModelCountLimits();
                    model.Limit.Min = range.Min;
                    model.Limit.Max = range.Max;
                    matchedModelNames.Add(NormalizeModelName(model.ModelName));
                    matchedForUnit++;
                    updated++;
                }

                var parsedSourceModels = string.Join(", ", ranges.Select(range =>
                    $"{range.Min}-{range.Max} {range.ModelName}"));
                if (matchedForUnit == 0)
                    warnings.Add($"Wahapedia unit composition: no model limits were updated for '{roster.Name}: {unit.DisplayName}'. Parsed source models: {parsedSourceModels}. Source descriptions: {DescribeRows(rows)}.");
                var unmatchedModels = unit.UnitComposition.ModelCompositions
                    .Where(model => !matchedModelNames.Contains(NormalizeModelName(model.ModelName)))
                    .Select(model => model.ModelName)
                    .ToList();
                if (unmatchedModels.Count > 0)
                    warnings.Add($"Wahapedia unit composition: model limits for '{roster.Name}: {unit.DisplayName}' were not refreshed for: {string.Join(", ", unmatchedModels)}. Parsed source models: {parsedSourceModels}. Source descriptions: {DescribeRows(rows)}.");
            }
        }

        return updated;
    }

    private static IEnumerable<(int Min, int Max, string ModelName)> ParseRanges(string description, bool singleModelType)
    {
        var text = WebUtility.HtmlDecode(Regex.Replace(description, "<[^>]+>", " ")).Trim();
        foreach (Match match in NamedRange.Matches(text))
        {
            var min = int.Parse(match.Groups["min"].Value);
            var max = match.Groups["max"].Success ? int.Parse(match.Groups["max"].Value) : min;
            var modelName = match.Groups["model"].Value.Trim().TrimEnd(':');
            // Wahapedia annotates some named characters with a trailing EPIC HERO
            // marker; it is HTML presentation, not part of the model's identity.
            modelName = Regex.Replace(modelName, @"\s*[–—-]\s*EPIC\s+HERO\b.*$", string.Empty, RegexOptions.IgnoreCase).Trim();
            if (max >= min && modelName.Length > 0)
                yield return (min, max, modelName);
        }

        if (singleModelType && !NamedRange.IsMatch(text))
        {
            var match = GenericRange.Match(text);
            if (match.Success)
            {
                var min = int.Parse(match.Groups["min"].Value);
                var max = match.Groups["max"].Success ? int.Parse(match.Groups["max"].Value) : min;
                if (max >= min)
                    yield return (min, max, string.Empty);
            }
        }
    }

    private static string DescribeRows(IEnumerable<IReadOnlyDictionary<string, string>> rows) =>
        string.Join(" || ", rows.Select(row => WebUtility.HtmlDecode(Value(row, "description"))));

    private static string CanonicalUnitName(string value)
    {
        var normalized = Normalize(value);
        return normalized switch
        {
            "PROSECUTORSQUAD" => "PROSECUTORS",
            "VIGILATORSQUAD" => "VIGILATORS",
            "WITCHSEEKERSQUAD" => "WITCHSEEKERS",
            "MYPHITICBLIGHTHAULERS" => "MYPHITICBLIGHTHAULER",
            "RUKKATRUKKSQUIGBUGGIES" => "RUKKATRUKKSQUIGBUGGY",
            _ => normalized
        };
    }

    private static string NormalizeModelName(string value)
    {
        var normalized = Normalize(value);
        return normalized switch
        {
            // Wahapedia's live 11th-edition export has a few spelling/plural
            // variants for Ork and Death Guard model names.
            "MYPHITICBLIGHTHULERS" => "MYPHITICBLIGHTHAULER",
            "STORMBOYZ" => "STORMBOY",
            "MEGANOBZ" => "MEGANOB",
            "GITZ" => "GIT",
            "BREAKABOYZ" => "BREAKABOY",
            "BEASTSNAGGABOYZ" => "BEASTSNAGGABOY",
            _ when normalized.EndsWith('S') && normalized.Length > 1 => normalized[..^1],
            _ => normalized
        };
    }

    private static string Normalize(string value) =>
        new(value.ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());

    private static int ParseLine(string value) =>
        int.TryParse(value, out var line) ? line : int.MaxValue;

    private static string Value(IReadOnlyDictionary<string, string> row, string key) =>
        row.TryGetValue(key, out var value) ? value.Trim() : string.Empty;
}
