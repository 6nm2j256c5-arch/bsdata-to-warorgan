using System.Text.Json;
using System.Text.Json.Nodes;
using WarOrgan.Model.DataSet;
using WarOrgan.Model.Faction;

namespace WarOrganConverter.Emit;

/// <summary>Applies manually curated, official-source stratagem records to the WarOrgan model.</summary>
public static class OfficialStratagemOverlay
{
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
        if (sourceIdList.Distinct(StringComparer.Ordinal).Count() != sourceIdList.Count) throw new InvalidDataException("Overlay source IDs must be unique.");
        var sourceIds = sourceIdList.ToHashSet(StringComparer.Ordinal);
        var verificationCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        // A verified overlay is an authoritative replacement, not a partial append.
        // Clear legacy entries first so third-party stratagems cannot leak into a release.
        definition.CoreStratagems = [];
        foreach (var detachment in rosters.SelectMany(r => r.Detachments))
            detachment.Stratagems = [];
        var core = root["coreStratagems"]?.AsArray() ?? throw new InvalidDataException("Overlay 'coreStratagems' array is required.");
        var loadedCore = core.Select(n => ReadRecord(n, sourceIds, "Core", verificationCounts)).ToList();
        if (loadedCore.Count > 0) definition.CoreStratagems = loadedCore;

        var detachmentRecords = root["detachments"]?.AsArray() ?? throw new InvalidDataException("Overlay 'detachments' array is required.");
        var seenDetachments = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in detachmentRecords)
        {
            var item = node?.AsObject() ?? throw new InvalidDataException("Each detachment overlay entry must be an object.");
            var name = Require(item, "name");
            if (!seenDetachments.Add(name)) throw new InvalidDataException("Duplicate detachment entry in official overlay: " + name);
            var matches = rosters.SelectMany(r => r.Detachments).Where(d => d.Name == name).ToList();
            if (matches.Count != 1)
                throw new InvalidDataException($"Overlay detachment '{name}' matched {matches.Count} dataset detachments; exactly one is required.");
            var records = item["stratagems"]?.AsArray() ?? throw new InvalidDataException($"Detachment '{name}' needs a stratagems array.");
            var loaded = records.Select(n => ReadRecord(n, sourceIds, name, verificationCounts)).ToList();
            matches[0].Stratagems = loaded;
        }

        var officialCount = verificationCounts.GetValueOrDefault("official-verified");
        var secondaryCount = verificationCounts.GetValueOrDefault("secondary-verified");
        report.Notes.Add($"Source-verified stratagem overlay applied: {loadedCore.Count} Core Stratagem(s), {detachmentRecords.Count} detachment record(s); {officialCount} official-verified and {secondaryCount} secondary-verified record(s); source provenance recorded in overlay.");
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
