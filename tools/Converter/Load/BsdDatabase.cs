using System.Text.Json;
using System.Text.Json.Nodes;
using YamlDotNet.RepresentationModel;

namespace WarOrganConverter.Load;

/// <summary>All BSData catalogues of one checkout, with an id index (first definition wins, as in the analysis scripts).</summary>
public sealed class BsdDatabase
{
    public Dictionary<string, JsonObject> Roots { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, (JsonObject Node, string File)> ById { get; } = new(StringComparer.Ordinal);

    public static BsdDatabase Load(string directory)
    {
        if (!Directory.Exists(directory))
            throw new DirectoryNotFoundException($"BSData folder not found: {directory}");
        var db = new BsdDatabase();
        var paths = Directory.EnumerateFiles(directory)
            .Where(p => Path.GetExtension(p).Equals(".json", StringComparison.OrdinalIgnoreCase)
                     || Path.GetExtension(p).Equals(".yaml", StringComparison.OrdinalIgnoreCase)
                     || Path.GetExtension(p).Equals(".yml", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal);

        foreach (var path in paths)
        {
            JsonObject? doc;
            var extension = Path.GetExtension(path);
            if (extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
            {
                doc = JsonNode.Parse(File.ReadAllText(path)) as JsonObject;
            }
            else
            {
                using var reader = File.OpenText(path);
                var yaml = new YamlStream();
                yaml.Load(reader);
                doc = yaml.Documents.Count == 0 ? null : ConvertYamlNode(yaml.Documents[0].RootNode) as JsonObject;
            }

            var root = (doc?["catalogue"] ?? doc?["gameSystem"]) as JsonObject;
            if (root is null) continue;

            // Preserve the logical .json names expected by the existing resolver and tests.
            var file = Path.GetFileNameWithoutExtension(path) + ".json";
            db.Roots[file] = root;
            db.Index(root, file);
        }

        if (db.Roots.Count == 0)
            throw new InvalidOperationException($"No BSData catalogues found in {directory} (supported formats: .json, .yaml, .yml)");
        return db;
    }

    private static JsonNode? ConvertYamlNode(YamlNode node)
    {
        if (node is YamlMappingNode mapping)
        {
            var result = new JsonObject();
            foreach (var pair in mapping.Children)
            {
                if (pair.Key is not YamlScalarNode key || string.IsNullOrEmpty(key.Value))
                    continue;
                result[key.Value] = ConvertYamlNode(pair.Value);
            }
            return result;
        }

        if (node is YamlSequenceNode sequence)
        {
            var result = new JsonArray();
            foreach (var child in sequence.Children)
                result.Add(ConvertYamlNode(child));
            return result;
        }

        if (node is YamlScalarNode scalar)
        {
            var value = scalar.Value;
            if (value is null || value is "~" || value.Equals("null", StringComparison.OrdinalIgnoreCase))
                return null;
            if (bool.TryParse(value, out var boolean))
                return JsonValue.Create(boolean);
            // The converter's numeric readers consume BSData values through TryGetValue<double>.
            // Store YAML numbers as doubles as well; JsonValue<long>/JsonValue<decimal> do not
            // satisfy TryGetValue<double>, which silently turned points and constraints into zero.
            if (double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var number))
                return JsonValue.Create(number);
            return JsonValue.Create(value);
        }

        return null;
    }

    private void Index(JsonNode? n, string file)
    {
        switch (n)
        {
            case JsonObject o:
                if (o["id"] is JsonValue v && v.TryGetValue<string>(out var id))
                    ById.TryAdd(id, (o, file));
                foreach (var kv in o) Index(kv.Value, file);
                break;
            case JsonArray a:
                foreach (var x in a) Index(x, file);
                break;
        }
    }

    public string? Name(string? id) => id is not null && ById.TryGetValue(id, out var e) ? Str(e.Node, "name") : id;

    public static string? Str(JsonNode? n, string key)
    {
        if (n?[key] is not JsonValue v) return null;
        if (v.TryGetValue<string>(out var s)) return s;
        if (v.TryGetValue<double>(out var number)) return number.ToString("G", System.Globalization.CultureInfo.InvariantCulture);
        if (v.TryGetValue<bool>(out var boolean)) return boolean ? "true" : "false";
        return null;
    }

    public static IEnumerable<JsonObject> Arr(JsonNode? n, string key) =>
        n?[key] is JsonArray a ? a.OfType<JsonObject>() : Enumerable.Empty<JsonObject>();
}
