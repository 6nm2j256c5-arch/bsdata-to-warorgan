using System.Net;
using System.Text.RegularExpressions;
using WarOrgan.Model.Faction;

namespace WarOrganConverter.Import;

/// <summary>Imports Wahapedia detachment cards, rules and enhancements into the selected faction rosters.</summary>
public static class WahapediaDetachmentImporter
{
    private static readonly string[] KnownDispositions =
        ["Disruption", "Priority Assets", "Purge the Foe", "Take and Hold", "Reconnaissance"];

    public static int ImportDirectory(string directory, IReadOnlyList<FactionRoster> rosters, ICollection<string> warnings)
    {
        var required = new[] { "Factions.csv", "Detachments.csv", "Detachment_abilities.csv", "Enhancements.csv" };
        foreach (var file in required)
        {
            var path = Path.Combine(directory, file);
            if (!File.Exists(path)) throw new FileNotFoundException($"Wahapedia detachment import requires {file}.", path);
        }

        var factions = WahapediaStratagemImporter.ParsePipeCsv(File.ReadAllText(Path.Combine(directory, "Factions.csv")))
            .Where(row => Value(row, "id").Length > 0 && Value(row, "name").Length > 0)
            .ToDictionary(row => Value(row, "id"), row => Value(row, "name"), StringComparer.Ordinal);
        var detachmentRows = WahapediaStratagemImporter.ParsePipeCsv(File.ReadAllText(Path.Combine(directory, "Detachments.csv")));
        var abilityRows = WahapediaStratagemImporter.ParsePipeCsv(File.ReadAllText(Path.Combine(directory, "Detachment_abilities.csv")));
        var enhancementRows = WahapediaStratagemImporter.ParsePipeCsv(File.ReadAllText(Path.Combine(directory, "Enhancements.csv")));
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        var selectedFactionIds = factions
            .Where(pair => rosters.Any(roster => Normalize(roster.Name) == Normalize(pair.Value)))
            .Select(pair => pair.Key)
            .ToHashSet(StringComparer.Ordinal);
        var selectedDetachmentIds = new HashSet<string>(StringComparer.Ordinal);
        var added = 0;

        foreach (var row in detachmentRows)
        {
            var id = Value(row, "id");
            var factionId = Value(row, "faction_id");
            var name = WebUtility.HtmlDecode(Value(row, "name")).Trim();
            if (id.Length == 0 || factionId.Length == 0 || name.Length == 0) continue;
            if (!seenIds.Add(id))
            {
                warnings.Add($"Wahapedia: duplicate detachment id '{id}' ({name}) skipped.");
                continue;
            }
            if (!factions.TryGetValue(factionId, out var factionName))
            {
                warnings.Add($"Wahapedia: detachment '{name}' references unknown faction id '{factionId}'.");
                continue;
            }
            var roster = rosters.FirstOrDefault(candidate => Normalize(candidate.Name) == Normalize(factionName));
            if (roster is null)
            {
                warnings.Add($"Wahapedia: detachment '{name}' belongs to '{factionName}', outside the selected faction scope.");
                continue;
            }
            if (!int.TryParse(Value(row, "dp"), out var cost) || cost <= 0)
            {
                warnings.Add($"Wahapedia: detachment '{name}' has invalid DP '{Value(row, "dp")}'; using 1.");
                cost = 1;
            }

            var dispositions = ParseDispositions(Value(row, "force_disposition"), out var unknownDispositions);
            if (unknownDispositions.Count > 0)
                warnings.Add($"Wahapedia: detachment '{name}' contains unrecognized force disposition value(s): {string.Join(", ", unknownDispositions)}.");
            selectedDetachmentIds.Add(id);
            var target = roster.Detachments.FirstOrDefault(candidate => Normalize(candidate.Name) == Normalize(name));
            if (target is null)
            {
                target = new Detachment { Name = name, Cost = cost, ForceDispositions = dispositions.Count > 0 ? dispositions : null };
                roster.Detachments.Add(target);
                added++;
            }
            else
            {
                target.Cost = cost;
                if (dispositions.Count > 0) target.ForceDispositions = dispositions;
            }

            var abilities = abilityRows.Where(candidate =>
                Value(candidate, "detachment_id") == id && Value(candidate, "faction_id") == factionId).ToList();
            var sections = abilities.Select(ability =>
            {
                var title = WebUtility.HtmlDecode(Value(ability, "name")).Trim();
                if (title.Length == 0) title = WebUtility.HtmlDecode(Value(ability, "legend")).Trim();
                return (Title: title, Text: PlainText(Value(ability, "description")));
            }).Where(section => section.Title.Length > 0 || section.Text.Length > 0).ToList();
            if (sections.Count > 0)
            {
                var title = sections[0].Title.Length > 0 ? sections[0].Title : "Detachment abilities";
                var text = string.Join("\n\n", sections.Select(section =>
                    section.Title.Length > 0 && section.Title != title ? $"**{section.Title}**\n{section.Text}" : section.Text));
                target.Rule = new DetachmentRule { Title = title, Text = text };
            }
            else warnings.Add($"Wahapedia: no detachment ability rows matched '{name}' (id {id}).");

            var enhancements = enhancementRows.Where(candidate =>
                Value(candidate, "detachment_id") == id && Value(candidate, "faction_id") == factionId);
            foreach (var enhancementRow in enhancements)
            {
                var enhancementName = WebUtility.HtmlDecode(Value(enhancementRow, "name")).Trim();
                if (enhancementName.Length == 0 || target.Enhancements.Any(existing =>
                    Normalize(existing.Name) == Normalize(enhancementName))) continue;
                if (!int.TryParse(Value(enhancementRow, "cost"), out var enhancementCost) || enhancementCost < 0)
                {
                    warnings.Add($"Wahapedia: enhancement '{enhancementName}' has invalid cost '{Value(enhancementRow, "cost")}'; using 0.");
                    enhancementCost = 0;
                }
                var isUpgrade = Value(enhancementRow, "upgrade").Equals("true", StringComparison.OrdinalIgnoreCase);
                if (Value(enhancementRow, "support_leader").Length > 0)
                    warnings.Add($"Wahapedia: enhancement '{enhancementName}' has support_leader metadata not represented in the current WarOrgan enhancement model.");
                target.Enhancements.Add(new Enhancement
                {
                    Name = enhancementName,
                    Description = PlainText(Value(enhancementRow, "description")),
                    Cost = enhancementCost,
                    Features = isUpgrade ? EnhancementFeature.Upgrade : EnhancementFeature.None
                });
            }

            if (Value(row, "type").Length > 0 || Value(row, "legend").Length > 0)
                warnings.Add($"Wahapedia: type/legend metadata for '{name}' is not represented by the current WarOrgan detachment model.");
        }

        // Chapter-specific DP adjustments have no equivalent in the current WarOrgan detachment model.
        // Keep them visible as warnings rather than silently folding them into the base detachment DP.
        var chapterDpPath = Path.Combine(directory, "Detachments_chapter_dp.csv");
        if (File.Exists(chapterDpPath))
        {
            var chapterDpRows = WahapediaStratagemImporter.ParsePipeCsv(File.ReadAllText(chapterDpPath));
            foreach (var chapterRow in chapterDpRows)
            {
                var detachmentId = Value(chapterRow, "detachment_id");
                if (detachmentId.Length == 0) continue;

                if (!selectedDetachmentIds.Contains(detachmentId))
                {
                    if (selectedFactionIds.Count > 0 &&
                        !detachmentRows.Any(row => Value(row, "id") == detachmentId &&
                            selectedFactionIds.Contains(Value(row, "faction_id"))))
                        continue;

                    if (selectedFactionIds.Count > 0 &&
                        detachmentRows.Any(row => Value(row, "id") == detachmentId &&
                            selectedFactionIds.Contains(Value(row, "faction_id"))))
                        warnings.Add($"Wahapedia: chapter DP row references detachment id '{detachmentId}', but that detachment was not imported.");
                    else if (!detachmentRows.Any(row => Value(row, "id") == detachmentId))
                        warnings.Add($"Wahapedia: orphan chapter DP row references unknown detachment id '{detachmentId}'.");
                    continue;
                }

                var keyword = Value(chapterRow, "keyword");
                var chapterCost = Value(chapterRow, "dp");
                if (!int.TryParse(chapterCost, out var parsedChapterCost) || parsedChapterCost <= 0)
                    warnings.Add($"Wahapedia: detachment id '{detachmentId}' has invalid chapter DP '{chapterCost}' for keyword '{keyword}'.");
                else
                    warnings.Add($"Wahapedia: detachment id '{detachmentId}' has chapter-specific DP {parsedChapterCost} for keyword '{keyword}'; current WarOrgan model cannot represent this override, so base DP was retained.");
            }
        }

        if (added > 0 || rosters.Any(roster => roster.Detachments.Any(detachment => detachment.Enhancements.Count > 0)))
            warnings.Add($"Wahapedia: added {added} detachment cards and imported matching rule/enhancement records.");
        return added;
    }

    private static List<string> ParseDispositions(string raw, out List<string> unknown)
    {
        var result = new List<string>();
        unknown = [];
        foreach (var value in Regex.Split(raw, @"\s*(?:;|,|\||\r?\n)\s*").Where(value => value.Length > 0))
        {
            var match = KnownDispositions.FirstOrDefault(candidate => candidate.Equals(value, StringComparison.OrdinalIgnoreCase));
            if (match is not null && !result.Contains(match)) result.Add(match);
            else if (match is null) unknown.Add(value);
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
        return Regex.Replace(text, @"\n{2,}", "\n").Trim();
    }

    private static string Normalize(string value) =>
        Regex.Replace(value.Normalize(), @"[^\p{L}\p{N}]+", "").ToUpperInvariant();

    private static string Value(IReadOnlyDictionary<string, string> row, string key) =>
        row.TryGetValue(key, out var value) ? value.Trim() : "";
}
