using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using WarOrgan.Model.DataSet;
using WarOrgan.Model.Faction;

namespace WarOrganConverter.Import;

/// <summary>
/// Imports the 11th-edition stratagem export supplied by Wahapedia.
/// The CSV files are user-local inputs; no game text is stored in this repository.
/// </summary>
public static class WahapediaStratagemImporter
{
    // Stable, readable accents assigned by detachment name order within each faction roster.
    // One distinct accent for every currently listed detachment in the largest target faction (Orks).
    private static readonly string[] DetachmentColors =
    [
        "#2878B5", "#C45A35", "#39845A", "#8056A8", "#B58A22", "#267F83", "#A34E75", "#5865A8",
        "#8B6B4A", "#3D6F91", "#A65D37", "#5B8E3E", "#7D5B8C", "#9A7B2F", "#367F76", "#9B4F62",
        "#536B82"
    ];
    private const string CoreStratagemColor = "#667085";
    private static readonly string[] OutOfScopePrefixes =
        ["Boarding Actions", "Combat Patrol", "Crusade", "Legends", "Unaligned Forces", "Unbound Adversaries"];

    public static int ImportDirectory(
        string directory,
        DataSetDefinition definition,
        IReadOnlyList<FactionRoster> rosters,
        ICollection<string> warnings)
    {
        var factionsPath = Path.Combine(directory, "Factions.csv");
        var stratagemsPath = Path.Combine(directory, "Stratagems.csv");
        if (!File.Exists(factionsPath) || !File.Exists(stratagemsPath))
            throw new FileNotFoundException($"Wahapedia cache must contain Factions.csv and Stratagems.csv: {directory}");

        var factionIds = ParsePipeCsv(File.ReadAllText(factionsPath))
            .Where(r => Value(r, "id").Length > 0 && Value(r, "name").Length > 0)
            .ToDictionary(r => Value(r, "id"), r => Value(r, "name"), StringComparer.Ordinal);

        var rows = ParsePipeCsv(File.ReadAllText(stratagemsPath));
        var selected = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            var name = Value(row, "name");
            var type = Value(row, "type");
            if (name.Length == 0 || !type.Contains("Stratagem", StringComparison.OrdinalIgnoreCase)) continue;
            if (OutOfScopePrefixes.Any(p => type.StartsWith(p, StringComparison.OrdinalIgnoreCase))) continue;

            var factionId = Value(row, "faction_id");
            var factionName = factionId.Length == 0 ? "Core" :
                factionIds.TryGetValue(factionId, out var mapped) ? mapped : "";
            if (factionName.Length == 0)
            {
                warnings.Add($"Wahapedia: faction id '{factionId}' for '{name}' is not in Factions.csv");
                continue;
            }

            // Only the current Core Stratagem category belongs in DataSetDefinition.CoreStratagems.
            // Older Core – Battle Tactic entries and mission-pack material are intentionally not merged.
            if (factionName == "Core" && !type.Trim().Equals("Core Stratagem", StringComparison.OrdinalIgnoreCase)) continue;
            if (factionName != "Core" && Value(row, "detachment").Length == 0) continue;

            var detachment = Value(row, "detachment");
            var key = $"{Normalize(factionName)}|{Normalize(detachment)}|{Normalize(name)}";
            if (!selected.TryGetValue(key, out var old) || StringComparer.Ordinal.Compare(Value(row, "id"), Value(old, "id")) > 0)
                selected[key] = row;
        }

        var imported = 0;
        var coreImported = 0;
        foreach (var row in selected.Values)
        {
            var name = Value(row, "name");
            var factionId = Value(row, "faction_id");
            var factionName = factionId.Length == 0 ? "Core" : factionIds[factionId];
            var stratagem = BuildStratagem(row, CoreStratagemColor);

            if (factionName == "Core")
            {
                var existingCoreIndex = definition.CoreStratagems.FindIndex(existing =>
                    Normalize(existing.Name) == Normalize(stratagem.Name));
                if (existingCoreIndex < 0) definition.CoreStratagems.Add(stratagem);
                else definition.CoreStratagems[existingCoreIndex] = stratagem;
                imported++;
                coreImported++;
                continue;
            }

            var roster = rosters.FirstOrDefault(r => Normalize(r.Name) == Normalize(factionName));
            if (roster is null)
            {
                warnings.Add($"Wahapedia: faction '{factionName}' has stratagem '{name}', but no matching roster was generated");
                continue;
            }

            var detachmentName = Value(row, "detachment");
            var target = roster.Detachments.FirstOrDefault(d => Normalize(d.Name) == Normalize(detachmentName));
            if (target is null)
            {
                warnings.Add($"Wahapedia: detachment '{detachmentName}' for '{factionName}' has no exact match in BSData; stratagem '{name}' was skipped");
                continue;
            }

            var orderedDetachments = roster.Detachments
                .Select(d => d.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();
            var colorIndex = orderedDetachments.FindIndex(n => Normalize(n) == Normalize(detachmentName));
            stratagem.DisplayColor = DetachmentColors[Math.Max(0, colorIndex) % DetachmentColors.Length];
            stratagem.DetachmentName = target.Name;
            var existingIndex = target.Stratagems.FindIndex(existing =>
                Normalize(existing.Name) == Normalize(stratagem.Name));
            if (existingIndex < 0) target.Stratagems.Add(stratagem);
            else target.Stratagems[existingIndex] = stratagem;
            imported++;
        }

        if (imported > 0)
            definition.Features |= DataSetFeatures.Stratagems;
        warnings.Add($"Wahapedia: imported {coreImported} core and {imported - coreImported} detachment stratagems from local CSV export.");
        return imported;
    }

    public static List<Dictionary<string, string>> ParsePipeCsv(string csv)
    {
        var records = WahapediaCsvValidator.ParseRecords(csv.TrimStart('\uFEFF'));
        if (records.Count == 0) return [];

        var headers = records[0];
        if (headers.Count > 1 && headers[^1].Length == 0)
            headers.RemoveAt(headers.Count - 1);
        if (headers.Count == 0 || headers.Any(string.IsNullOrWhiteSpace))
            throw new InvalidDataException("Wahapedia CSV has an empty header.");

        var result = new List<Dictionary<string, string>>();
        foreach (var row in records.Skip(1))
        {
            if (row.All(string.IsNullOrWhiteSpace)) continue;
            if (row.Count > 0 && row[^1].Length == 0 && row.Count == headers.Count + 1)
                row.RemoveAt(row.Count - 1);
            if (row.Count != headers.Count)
                throw new InvalidDataException($"Wahapedia CSV record has {row.Count} fields; expected {headers.Count}.");
            result.Add(headers.Select((header, i) => (header, value: row[i]))
                .ToDictionary(x => x.header, x => x.value, StringComparer.OrdinalIgnoreCase));
        }
        return result;
    }

    private static Stratagem BuildStratagem(IReadOnlyDictionary<string, string> row, string displayColor)
    {
        var description = Value(row, "description");
        var sections = ExtractSections(description);
        var effectHtml = sections.TryGetValue("EFFECT", out var rawEffect) ? rawEffect : description;
        var options = ExtractOptions(effectHtml, out effectHtml);
        return new Stratagem
        {
            Name = WebUtility.HtmlDecode(Value(row, "name")).Trim(),
            Category = Category(Value(row, "type")),
            DisplayColor = displayColor,
            CPCost = int.TryParse(Value(row, "cp_cost"), out var cp) ? cp : 0,
            Phase = Value(row, "phase") is { Length: > 0 } phase ? phase : "Any phase",
            When = sections.TryGetValue("WHEN", out var when) ? PlainText(when) : "Unknown",
            Target = sections.TryGetValue("TARGET", out var target) ? PlainText(target) : null,
            Effect = PlainText(effectHtml),
            Restrictions = sections.TryGetValue("RESTRICTIONS", out var restrictions) ? PlainText(restrictions) : null,
            Options = options.Count > 0 ? options : null
        };
    }

    private static List<StratagemOption> ExtractOptions(string html, out string remaining)
    {
        remaining = html;
        var options = new List<StratagemOption>();
        var blocks = Regex.Matches(html,
            @"<div[^>]*class=[""'][^""']*str11Text2[^""']*[""'][^>]*>(?<body>.*?)</div>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);
        foreach (Match block in blocks)
        {
            var body = block.Groups["body"].Value;
            var cp = Regex.Match(body, @"\+(?<cost>\d+)\s*CP", RegexOptions.IgnoreCase);
            var titleMatch = Regex.Match(body,
                @"<span[^>]*class=[""'][^""']*redPad[^""']*[""'][^>]*>(?<title>.*?)</span>",
                RegexOptions.IgnoreCase | RegexOptions.Singleline);
            var title = titleMatch.Success ? PlainText(titleMatch.Groups["title"].Value).Trim().TrimEnd(':') : "Additional option";
            var text = Regex.Replace(body,
                @"<span[^>]*class=[""'][^""']*(?:redPad|str11CP2)[^""']*[""'][^>]*>.*?</span>",
                " ", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            text = PlainText(text);
            if (text.Length == 0) text = title;
            options.Add(new StratagemOption
            {
                Title = title,
                Text = text,
                CPCost = int.TryParse(cp.Groups["cost"].Value, out var extra) ? extra : 0
            });
            remaining = remaining.Replace(block.Value, "", StringComparison.Ordinal);
        }
        return options;
    }

    private static Dictionary<string, string> ExtractSections(string html)
    {
        var source = Regex.Replace(html, @"<b>\s*(WHEN|TARGET|EFFECT|RESTRICTIONS?)\s*</b>\s*:", "$1:", RegexOptions.IgnoreCase);
        var matches = Regex.Matches(source, @"(?i)(WHEN|TARGET|EFFECT|RESTRICTIONS?)\s*:");
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < matches.Count; i++)
        {
            var match = matches[i];
            var start = match.Index + match.Length;
            var end = i + 1 < matches.Count ? matches[i + 1].Index : source.Length;
            var label = match.Groups[1].Value.ToUpperInvariant();
            if (label == "RESTRICTION") label = "RESTRICTIONS";
            var text = source[start..end].Trim();
            if (text.Length > 0) result[label] = text;
        }
        return result;
    }

    private static string PlainText(string html)
    {
        var text = Regex.Replace(html, @"<\s*br\s*/?\s*>|</\s*(?:p|div|li|ul|ol)\s*>", "\n", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"<[^>]+>", " ");
        text = WebUtility.HtmlDecode(text).Replace('\u00A0', ' ');
        text = Regex.Replace(text, @"[ \t]+", " ");
        text = Regex.Replace(text, @"\s*\n\s*", "\n");
        text = Regex.Replace(text, @"\n{2,}", "\n");
        return text.Trim();
    }

    private static string Category(string type)
    {
        var split = Regex.Split(type.Trim(), @"\s+[–-]\s+");
        return split.Length > 1 ? split[^1].Trim() : type.Trim();
    }

    private static string Normalize(string value)
    {
        var normalized = value.Normalize(NormalizationForm.FormKC)
            .Replace('’', '\'').Replace('‘', '\'')
            .Replace('‑', '-').Replace('–', '-').Replace('—', '-');
        return Regex.Replace(normalized, @"[^\p{L}\p{N}]+", "").ToUpperInvariant();
    }

    private static string Value(IReadOnlyDictionary<string, string> row, string key) =>
        row.TryGetValue(key, out var value) ? value.Trim() : "";
}
