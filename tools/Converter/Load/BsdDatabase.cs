using System.Text.Json;
using System.Text.Json.Nodes;

namespace WarOrganConverter.Load;

/// <summary>All BSData catalogues of one checkout, with an id index (first definition wins, as in the analysis scripts).</summary>
public sealed class BsdDatabase
{
    public Dictionary<string, JsonObject> Roots { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, (JsonObject Node, string File)> ById { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, Dictionary<string, JsonObject>> ByFileId { get; } = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<JsonObject, string> _ownerByNode = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<string, List<string>> _linkedFiles = new(StringComparer.OrdinalIgnoreCase);

    public static BsdDatabase Load(string directory)
    {
        if (!Directory.Exists(directory))
            throw new DirectoryNotFoundException($"BSData folder not found: {directory}");
        var db = new BsdDatabase();
        foreach (var path in Directory.GetFiles(directory, "*.json").Order(StringComparer.Ordinal))
        {
            var doc = JsonNode.Parse(File.ReadAllText(path)) as JsonObject;
            var root = (doc?["catalogue"] ?? doc?["gameSystem"]) as JsonObject;
            if (root is null) continue;
            var file = Path.GetFileName(path);
            db.Roots[file] = root;
            db.Index(root, file);
        }
        if (db.Roots.Count == 0)
            throw new InvalidOperationException($"No BSData catalogues found in {directory}");
        db.BuildCatalogueLinks();
        return db;
    }

    private void Index(JsonNode? n, string file)
    {
        switch (n)
        {
            case JsonObject o:
                _ownerByNode[o] = file;
                if (o["id"] is JsonValue v && v.TryGetValue<string>(out var id))
                {
                    ById.TryAdd(id, (o, file));
                    if (!ByFileId.TryGetValue(file, out var fileIndex))
                        ByFileId[file] = fileIndex = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
                    fileIndex.TryAdd(id, o);
                }
                foreach (var kv in o) Index(kv.Value, file);
                break;
            case JsonArray a:
                foreach (var x in a) Index(x, file);
                break;
        }
    }

    public string? OwnerOf(JsonObject? node) =>
        node is not null && _ownerByNode.TryGetValue(node, out var file) ? file : null;

    /// <summary>
    /// Resolve an id in the catalogue that owns the referencing node first, then in that catalogue's
    /// explicitly linked libraries, and only then use the legacy global index. BSData reuses some
    /// group ids between faction catalogues, so a global first-match lookup can import another
    /// faction's upgrades into the wrong roster.
    /// </summary>
    public (JsonObject Node, string File)? Resolve(string? id, string? preferredFile = null)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        if (preferredFile is not null
            && ByFileId.TryGetValue(preferredFile, out var local)
            && local.TryGetValue(id, out var localNode))
            return (localNode, preferredFile);

        if (preferredFile is not null && _linkedFiles.TryGetValue(preferredFile, out var linked))
            foreach (var file in linked)
                if (ByFileId.TryGetValue(file, out var linkedIndex) && linkedIndex.TryGetValue(id, out var linkedNode))
                    return (linkedNode, file);

        return ById.TryGetValue(id, out var fallback) ? fallback : null;
    }

    public (JsonObject Node, string File)? Resolve(string? id, JsonObject? contextNode) =>
        Resolve(id, OwnerOf(contextNode));

    public string? Name(string? id, string? preferredFile = null) =>
        id is null ? null : Resolve(id, preferredFile)?.Node is { } node ? Str(node, "name") : id;

    private void BuildCatalogueLinks()
    {
        var fileByCatalogueId = Roots
            .Where(kv => Str(kv.Value, "id") is not null)
            .GroupBy(kv => Str(kv.Value, "id")!, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First().Key, StringComparer.Ordinal);

        foreach (var (file, root) in Roots)
        {
            var linked = new List<string>();
            foreach (var link in Arr(root, "catalogueLinks"))
                if (Str(link, "targetId") is { } targetId && fileByCatalogueId.TryGetValue(targetId, out var linkedFile))
                    linked.Add(linkedFile);
            _linkedFiles[file] = linked;
        }
    }

    public static string? Str(JsonNode? n, string key) => n?[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    public static IEnumerable<JsonObject> Arr(JsonNode? n, string key) =>
        n?[key] is JsonArray a ? a.OfType<JsonObject>() : Enumerable.Empty<JsonObject>();
}
