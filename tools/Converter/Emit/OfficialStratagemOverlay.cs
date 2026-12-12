using System.Text.Json;
using System.Text.Json.Nodes;
using WarOrgan.Model.DataSet;
using WarOrgan.Model.Faction;

namespace WarOrganConverter.Emit;

/// <summary>Applies manually curated, official-source stratagem records to the WarOrgan model.</summary>
public static class OfficialStratagemOverlay
{
    private static readonly int ExpectedCoreStratagemCount = DeathGuardStratagemCatalog.CoreNames.Count;

    private static readonly IReadOnlyDictionary<string, int> ExpectedDetachmentCounts =
        DeathGuardStratagemCatalog.DetachmentNames.ToDictionary(x => x.Key, x => x.Value.Count, StringComparer.Ordinal);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
    };

    public static void Apply(string path, DataSetDefinition definition, IReadOnlyList<FactionRoster> rosters, BuildReport report)
    {
        var root = JsonNode.Parse(File.ReadAllText(path))?.AsObject()
            ?? throw new InvalidDataException("Official stratagem overlay must be a JSON object.");
        if (Require(root, "schemaVersion") != "1.0") throw new InvalidDataException("Unsupported overlay schema version.");
        var faction = Require(root, "faction");
        if (!string.Equals(faction, "Death Guard", StringComparison.Ordinal))
            throw new InvalidDataException($"This build accepts only the Death Guard official overlay; got '{faction}'.");
        Require(root, "rulesetVersion");
        Require(root, "effectiveDate");
        var sources = root["sources"]?.AsArray() ?? throw new InvalidDataException("Overlay 'sources' array is required.");
        if (sources.Count == 0) throw new InvalidDataException("Overlay must cite at least one official source.");
        foreach (var source in sources)
        {
            var s = source?.AsObject() ?? throw new InvalidDataException("Each overlay source must be an object.");
            Require(s, "id"); Require(s, "title"); Require(s, "url"); Require(s, "version"); Require(s, "publicationDate");
            var url = Require(s, "url");
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
                throw new InvalidDataException($"Overlay source URL must be HTTPS: '{url}'.");
        }

        var sourceIdList = sources.Select(s => Require(s!.AsObject(), "id")).ToList();
        if (sourceIdList.Distinct(StringComparer.Ordinal).Count() != sourceIdList.Count)
            throw new InvalidDataException("Overlay source IDs must be unique.");
        var sourceIds = sourceIdList.ToHashSet(StringComparer.Ordinal);
        var verificationCounts = new Dictionary<string, int>(StringComparer.Ordinal);

        // Parse and validate the entire replacement before mutating the dataset.
        // A partial overlay must never erase the legacy Core or detachment Stratagems.
        var core = root["coreStratagems"]?.AsArray()
            ?? throw new InvalidDataException("Overlay 'coreStratagems' array is required.");
        var loadedCore = core.Select(n => ReadRecord(n, sourceIds, "Core", verificationCounts)).ToList();
        if (loadedCore.Count != ExpectedCoreStratagemCount)
            throw new InvalidDataException($"Death Guard overlay must contain exactly {ExpectedCoreStratagemCount} Core Stratagems; found {loadedCore.Count}.");
        ValidateExpectedNames(loadedCore, DeathGuardStratagemCatalog.CoreNames, "Core");

        var datasetDetachments = rosters.SelectMany(r => r.Detachments).ToList();
        var duplicateDatasetNames = datasetDetachments.GroupBy(d => d.Name, StringComparer.Ordinal)
            .Where(g => g.Count() != 1).Select(g => g.Key).ToList();
        if (duplicateDatasetNames.Count > 0)
            throw new InvalidDataException("Dataset contains duplicate detachment names: " + string.Join(", ", duplicateDatasetNames));

        var datasetNames = datasetDetachments.Select(d => d.Name).ToHashSet(StringComparer.Ordinal);
        var expectedNames = ExpectedDetachmentCounts.Keys.ToHashSet(StringComparer.Ordinal);
        if (!datasetNames.SetEquals(expectedNames))
        {
            var missing = expectedNames.Except(datasetNames).OrderBy(x => x, StringComparer.Ordinal);
            var unexpected = datasetNames.Except(expectedNames).OrderBy(x => x, StringComparer.Ordinal);
            throw new InvalidDataException($"Death Guard dataset detachment set is incomplete or unexpected. Missing: [{string.Join(", ", missing)}]. Unexpected: [{string.Join(", ", unexpected)}].");
        }

        var detachmentRecords = root["detachments"]?.AsArray()
            ?? throw new InvalidDataException("Overlay 'detachments' array is required.");
        var parsedDetachments = new Dictionary<string, List<Stratagem>>(StringComparer.Ordinal);
        foreach (var node in detachmentRecords)
        {
            var item = node?.AsObject() ?? throw new InvalidDataException("Each detachment overlay entry must be an object.");
            var name = Require(item, "name");
            if (!ExpectedDetachmentCounts.TryGetValue(name, out var expectedCount))
                throw new InvalidDataException($"Unknown Death Guard detachment in stratagem overlay: '{name}'.");
            if (parsedDetachments.ContainsKey(name))
                throw new InvalidDataException("Duplicate detachment entry in official overlay: " + name);

            var records = item["stratagems"]?.AsArray()
                ?? throw new InvalidDataException($"Detachment '{name}' needs a stratagems array.");
            if (records.Count != expectedCount)
                throw new InvalidDataException($"Detachment '{name}' must contain exactly {expectedCount} Stratagems; found {records.Count}.");

            var loaded = records.Select(n => ReadRecord(n, sourceIds, name, verificationCounts)).ToList();
            ValidateExpectedNames(loaded, DeathGuardStratagemCatalog.DetachmentNames[name], name);
            parsedDetachments.Add(name, loaded);
        }

        var missingDetachments = expectedNames.Except(parsedDetachments.Keys, StringComparer.Ordinal).ToList();
        if (missingDetachments.Count > 0)
            throw new InvalidDataException("Stratagem overlay is missing detachments: " + string.Join(", ", missingDetachments));

        // Commit the validated replacement atomically.
        definition.CoreStratagems = loadedCore;
        foreach (var detachment in datasetDetachments)
            detachment.Stratagems = parsedDetachments[detachment.Name];

        var officialCount = verificationCounts.GetValueOrDefault("official-verified");
        var secondaryCount = verificationCounts.GetValueOrDefault("secondary-verified");
        report.Notes.Add($"Source-verified stratagem overlay applied: {loadedCore.Count} Core Stratagem(s), {parsedDetachments.Count} detachment(s), {parsedDetachments.Values.Sum(x => x.Count)} detachment Stratagem(s); {officialCount} official-verified and {secondaryCount} secondary-verified record(s); source provenance recorded in overlay.");
    }

    private static void ValidateExpectedNames(IReadOnlyCollection<Stratagem> stratagems, IReadOnlyCollection<string> expectedNames, string category)
    {
        var actualNames = stratagems.Select(s => DeathGuardStratagemCatalog.NormalizeName(s.Name)).ToList();
        var duplicates = actualNames.GroupBy(x => x, StringComparer.Ordinal)
            .Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (duplicates.Count > 0)
            throw new InvalidDataException($"{category} overlay contains duplicate Stratagem names: {string.Join(", ", duplicates)}.");

        var expected = expectedNames.Select(DeathGuardStratagemCatalog.NormalizeName).ToHashSet(StringComparer.Ordinal);
        var actual = actualNames.ToHashSet(StringComparer.Ordinal);
        if (!actual.SetEquals(expected))
        {
            var missing = expected.Except(actual).OrderBy(x => x, StringComparer.Ordinal);
            var unexpected = actual.Except(expected).OrderBy(x => x, StringComparer.Ordinal);
            throw new InvalidDataException($"{category} overlay Stratagem names do not match the verified index. Missing: [{string.Join(", ", missing)}]. Unexpected: [{string.Join(", ", unexpected)}].");
        }
    }

    private static Stratagem ReadRecord(JsonNode? node, HashSet<string> sourceIds, string category, Dictionary<string, int> verificationCounts)
    {
        var record = node?.AsObject() ?? throw new InvalidDataException("Each stratagem record must be an object.");
        var sourceId = Require(record, "sourceId");
        if (!sourceIds.Contains(sourceId)) throw new InvalidDataException($"Stratagem references unknown source '{sourceId}'.");
        var status = Require(record, "verificationStatus");
        if (status is not ("official-verified" or "secondary-verified"))
            throw new InvalidDataException($"Stratagem '{record["data"]?["name"]}' has unsupported verification status '{status}'; only official-verified and secondary-verified records are accepted.");
        verificationCounts[status] = verificationCounts.GetValueOrDefault(status) + 1;
        Require(record, "sourceVersion");
        Require(record, "effectiveDate");
        var data = record["data"]?.AsObject() ?? throw new InvalidDataException("Stratagem record needs a 'data' object.");
        var stratagem = data.Deserialize<Stratagem>(JsonOptions) ?? throw new InvalidDataException("Could not read Stratagem data.");
        if (string.IsNullOrWhiteSpace(stratagem.Name) || stratagem.Name == "Unknown")
            throw new InvalidDataException("Stratagem name is required.");
        if (string.IsNullOrWhiteSpace(stratagem.Phase) || stratagem.Phase == "Unknown"
            || string.IsNullOrWhiteSpace(stratagem.When) || stratagem.When == "Unknown"
            || string.IsNullOrWhiteSpace(stratagem.Target) || stratagem.Target == "Unknown"
            || string.IsNullOrWhiteSpace(stratagem.Effect) || stratagem.Effect == "Unknown")
            throw new InvalidDataException($"Stratagem '{stratagem.Name}' is missing Phase, When, Target or Effect.");
        if (stratagem.CPCost < 0) throw new InvalidDataException($"Stratagem '{stratagem.Name}' has a negative CP cost.");
        if (!DeathGuardStratagemCatalog.TryGetExpectedCPCost(category, stratagem.Name, out var expectedCpCost))
            throw new InvalidDataException($"Stratagem '{stratagem.Name}' is not in the verified Death Guard index for '{category}'.");
        if (stratagem.CPCost != expectedCpCost)
            throw new InvalidDataException($"Stratagem '{stratagem.Name}' in '{category}' must cost {expectedCpCost} CP; found {stratagem.CPCost}.");
        stratagem.Category = category;
        if (stratagem.Options is not null && stratagem.Options.Any(o => string.IsNullOrWhiteSpace(o.Title) || string.IsNullOrWhiteSpace(o.Text) || o.CPCost < 0))
            throw new InvalidDataException($"Stratagem '{stratagem.Name}' has an invalid option.");
        return stratagem;
    }

    private static string Require(JsonObject obj, string key)
    {
        var value = obj[key]?.GetValue<string>()?.Trim();
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidDataException($"Required overlay field '{key}' is missing.");
        return value;
    }
}
