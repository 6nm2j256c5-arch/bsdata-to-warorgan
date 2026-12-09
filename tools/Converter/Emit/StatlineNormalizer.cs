using System.Text.RegularExpressions;
using WarOrgan.Model.Unit;

namespace WarOrganConverter.Emit;

/// <summary>
/// Ensures every unit card has consistent Invulnerable Save and Feel No Pain fields.
/// Values that do not apply are represented as an em dash. Conditional leader-only FNP is not a unit stat.
/// </summary>
public static class StatlineNormalizer
{
    private static readonly Regex InvulnerableSave = new(@"\\b(?<value>\\d+\\+)\\s+invulnerable save\\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex FeelNoPain = new(@"\\bFeel No Pain\\s+(?<value>\\d+\\+)\\s+ability\\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex ConditionalLeaderFnp = new(
        @"^\\s*While\\s+(?:a|the)\\s+Character\\s+model\\s+is\\s+leading\\s+this\\s+unit.*?Feel No Pain\\s+\\d+\\+",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    public static void Normalize(IEnumerable<Unit> units)
    {
        foreach (var unit in units)
        {
            var texts = unit.UnitAbilities.Select(a => a.Text ?? string.Empty).ToList();
            var invulnerable = FindValue(InvulnerableSave, texts);
            var universalFnp = texts
                .Where(IsUnitWideFnpText)
                .SelectMany(t => FeelNoPain.Matches(t).Select(m => m.Groups["value"].Value))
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
            }
        }
    }

    private static bool IsUnitWideFnpText(string text) =>
        Regex.IsMatch(text, @"^\\s*(?:This model|Models in this unit|This unit|Each model in this unit)\\b",
            RegexOptions.IgnoreCase);

    private static string? FindValue(Regex regex, IEnumerable<string> texts) =>
        texts.SelectMany(t => regex.Matches(t).Select(m => m.Groups["value"].Value)).FirstOrDefault();

    private static string? ExistingValue(StatLine statline, string id) =>
        statline.Stats.FirstOrDefault(s => s.Id == id)?.Value;

    private static void Set(StatLine statline, string id, string value)
    {
        var existing = statline.Stats.FirstOrDefault(s => s.Id == id);
        if (existing is null)
            statline.Stats.Add(new Characteristic { Id = id, Value = value });
        else if (string.IsNullOrWhiteSpace(existing.Value) || existing.Value == "—")
            existing.Value = value;
    }
}
