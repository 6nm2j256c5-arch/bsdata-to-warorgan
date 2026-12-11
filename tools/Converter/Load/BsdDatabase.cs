using System.Text.Json;
using System.Text.Json.Nodes;

namespace WarOrganConverter.Load;

/// <summary>All BSData catalogues of one checkout, with an id index (first definition wins, as in the analysis scripts).</summary>
public sealed class BsdDatabase
{
    public Dictionary<string, JsonObject> Roots { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, (JsonObject Node, string File)> ById { get; } = new(StringComparer.Ordinal);
    private readonly Dictionary<(string File, string Id), JsonObject> _byIdInFile = [];
    private readonly Dictionary<JsonObject, string> _fileByNode = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<string, string> _rootFileById = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _linkedFilesByFile = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Resolve within the owning catalogue first, then only through catalogues explicitly linked by it
    /// (including its game system). BSData IDs are not globally unique across faction catalogues.
    /// </summary>
    public bool TryResolve(JsonObject context, string id, out (JsonObject Node, string File) entry)
    {
        if (!_fileByNode.TryGetValue(context, out var file))
        {
            entry = default;
            return false;
        }
        if (_byIdInFile.TryGetValue((file, id), out var local))
        {
            entry = (local, file);
            return true;
        }
        if (_linkedFilesByFile.TryGetValue(file, out var linked))
            foreach (var linkedFile in linked)
                if (_byIdInFile.TryGetValue((linkedFile, id), out var external))
                {
                    entry = (external, linkedFile);
                    return true;
                }
        entry = default;
        return false;
    }

    public string? Name(JsonObject context, string? id) =>
        id is not null && TryResolve(context, id, out var e) ? Str(e.Node, "name") : id;

    public string? FileOf(JsonObject context) => _fileByNode.TryGetValue(context, out var file) ? file : null;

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
        db.BuildLinkedCatalogueIndex();
        return db;
    }


    private void BuildLinkedCatalogueIndex()
    {
        foreach (var (file, root) in Roots)
            if (Str(root, "id") is { } id)
                _rootFileById.TryAdd(id, file);

        foreach (var (file, root) in Roots)
        {
            var linked = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { file };
            var queue = new Queue<string>();

            // The catalogue's game system is an explicit dependency even when it is not a catalogueLink.
            if (Str(root, "gameSystemId") is { } gameSystemId
                && _rootFileById.TryGetValue(gameSystemId, out var gameSystemFile)
                && seen.Add(gameSystemFile))
                queue.Enqueue(gameSystemFile);

            foreach (var link in Arr(root, "catalogueLinks"))
                if (Str(link, "targetId") is { } targetId
                    && _rootFileById.TryGetValue(targetId, out var targetFile)
                    && seen.Add(targetFile))
                    queue.Enqueue(targetFile);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                linked.Add(current);
                if (!Roots.TryGetValue(current, out var linkedRoot)) continue;
                foreach (var link in Arr(linkedRoot, "catalogueLinks"))
                    if (Str(link, "targetId") is { } targetId
                        && _rootFileById.TryGetValue(targetId, out var nextFile)
                        && seen.Add(nextFile))
                        queue.Enqueue(nextFile);
            }
            _linkedFilesByFile[file] = linked;
        }
    }

    private void Index(JsonNode? n, string file)
    {
        switch (n)
        {
            case JsonObject o:
                _fileByNode[o] = file;
                if (o["id"] is JsonValue v && v.TryGetValue<string>(out var id))
                {
                    ById.TryAdd(id, (o, file));
                    _byIdInFile.TryAdd((file, id), o);
                }
                foreach (var kv in o) Index(kv.Value, file);
                break;
            case JsonArray a:
                foreach (var x in a) Index(x, file);
                break;
        }
    }

    public string? Name(string? id) => id is not null && ById.TryGetValue(id, out var e) ? Str(e.Node, "name") : id;

    public static string? Str(JsonNode? n, string key) => n?[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    public static IEnumerable<JsonObject> Arr(JsonNode? n, string key) =>
        n?[key] is JsonArray a ? a.OfType<JsonObject>() : Enumerable.Empty<JsonObject>();
}
