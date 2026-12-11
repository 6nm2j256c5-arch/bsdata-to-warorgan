using System.Text.RegularExpressions;
using WarOrgan.Model.Unit;

namespace WarOrganConverter.Emit;

/// <summary>
/// Ensures every unit card has consistent Invulnerable Save and Feel No Pain fields.
/// Values that do not apply are represented as an em dash. Conditional leader-only FNP is not a unit stat.
/// </summary>
public static class StatlineNormalizer
{
    private static readonly Regex InvulnerableSave = new(@"\b(?<value>\d+\+)\s+invulnerable save\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex FeelNoPain = new(@"\bFeel No Pain\s+(?<value>\d+\+)(?:\s+ability)?\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex ConditionalLeaderFnp = new(
        @"^\s*While\s+(?:a|the)\s+Character\s+model\s+is\s+leading\s+this\s+unit.*?Feel No Pain\s+\d+\+",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    public static void Normalize(IEnumerable<Unit> units)
    {
        foreach (var unit in units)
        {
            // Core abilities are emitted separately from descriptive UnitAbilities.
            // FNP labels such as "Feel No Pain 5+" are concise labels, not prose.
            var texts = unit.UnitAbilities.Select(a => a.Text ?? string.Empty).ToList();
            var coreAbilities = unit.CoreAbilities ?? [];
            var invulnerable = FindInvulnerableSave(texts, unit.StatLines.Count);
            var universalFnp = texts
                .Where(t => IsUnitWideFnpText(t, unit.StatLines.Count))
                .SelectMany(t => FeelNoPain.Matches(t).Select(m => m.Groups["value"].Value))
                .FirstOrDefault()
                ?? coreAbilities.Select(a => Regex.Match(a, @"^Feel No Pain\s+(?<value>\d+\+)$", RegexOptions.IgnoreCase))
                    .Where(m => m.Success)
                    .Select(m => m.Groups["value"].Value)
                    .FirstOrDefault();

            var conditionalLeaderFnp = texts.Any(t => ConditionalLeaderFnp.IsMatch(t));
            if (conditionalLeaderFnp && universalFnp is null)
            {
                foreach (var statline in unit.StatLines)
                    statline.Stats.RemoveAll(s => s.Id == "FNP");
            }

            foreach (var statline in unit.StatLines)
            {
                Set(statline, "InSv", invulnerable ?? "—");
                Set(statline, "FNP", universalFnp ?? ExistingValue(statline, "FNP") ?? "—");
                PlaceSaveFieldsAfterArmourSave(statline);
            }
        }
    }

    private static bool IsUnitWideFnpText(string text, int statlineCount) =>
        Regex.IsMatch(text, @"^\s*(?:Models in this unit|This unit|Each model in this unit)\b", RegexOptions.IgnoreCase)
        || (statlineCount == 1 && Regex.IsMatch(text, @"^\s*This model\b", RegexOptions.IgnoreCase));

    private static string? FindInvulnerableSave(IReadOnlyList<string> texts, int statlineCount)
    {
        foreach (var text in texts)
        {
            var appliesToAll = Regex.IsMatch(text, @"^\s*(?:Models in this unit|This unit|Each model in this unit)\b", RegexOptions.IgnoreCase);
            var appliesToSingleModel = statlineCount == 1 && Regex.IsMatch(text, @"^\s*This model\b", RegexOptions.IgnoreCase);
            if (!appliesToAll && !appliesToSingleModel) continue;
            var match = InvulnerableSave.Match(text);
            if (match.Success) return match.Groups["value"].Value;
        }
        return null;
    }

    private static string? FindValue(Regex regex, IEnumerable<string> texts) =>
        texts.SelectMany(t => regex.Matches(t).Select(m => m.Groups["value"].Value)).FirstOrDefault();

    private static string? ExistingValue(StatLine statline, string id) =>
        statline.Stats.FirstOrDefault(s => s.Id == id)?.Value;

    // Primary row: M, T, Sv, W, LD, OC. Secondary row below Sv: InSv and FNP side by side.
    // Keep additional characteristics after these standard fields, preserving their source order.
    private static void PlaceSaveFieldsAfterArmourSave(StatLine statline)
    {
        var order = new[] { "M", "T", "Sv", "W", "LD", "OC", "InSv", "FNP" };
        var rank = order.Select((id, index) => (id, index))
            .ToDictionary(x => x.id, x => x.index, StringComparer.OrdinalIgnoreCase);

        var ordered = statline.Stats
            .Select((stat, index) => (stat, index))
            .OrderBy(x => rank.TryGetValue(x.stat.Id, out var value) ? value : int.MaxValue)
            .ThenBy(x => x.index)
            .Select(x => x.stat)
            .ToList();

        statline.Stats.Clear();
        statline.Stats.AddRange(ordered);
    }

    private static void Set(StatLine statline, string id, string value)
    {
        var existing = statline.Stats.FirstOrDefault(s => s.Id == id);
        if (existing is null)
            statline.Stats.Add(new Characteristic { Id = id, Value = value });
        else if (string.IsNullOrWhiteSpace(existing.Value) || existing.Value == "—")
            existing.Value = value;
    }
}
