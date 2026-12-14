using System.Text.RegularExpressions;
using WarOrgan.Model.Unit;

namespace WarOrganConverter.Emit;

/// <summary>
/// Normalizes defensive characteristics to the identifiers and representation used by
/// the standard WarOrgan dataset: Inv is a statline characteristic; Feel No Pain stays
/// in CoreAbilities (for example "Feel No Pain 5+") and is not synthesized as a stat.
/// </summary>
public static class StatlineNormalizer
{
    private static readonly Regex InvulnerableSave = new(
        @"\\b(?<value>\\d+\\+)\\s+invulnerable save\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static void Normalize(IEnumerable<Unit> units)
    {
        foreach (var unit in units)
        {
            var texts = unit.UnitAbilities.Select(a => a.Text ?? string.Empty).ToList();
            var invulnerable = FindInvulnerableSave(texts, unit.StatLines.Count);

            foreach (var statline in unit.StatLines)
            {
                NormalizeInvulnerableId(statline);
                if (invulnerable is not null)
                    SetIfMissing(statline, "Inv", invulnerable);

                // WarOrgan stores Feel No Pain as a CoreAbility. Older experimental
                // builds incorrectly wrote it into a synthetic FNP statline cell.
                statline.Stats.RemoveAll(s =>
                    string.Equals(s.Id, "FNP", StringComparison.OrdinalIgnoreCase));

                PlaceCharacteristicsInStandardOrder(statline);
            }
        }
    }

    private static string? FindInvulnerableSave(IReadOnlyList<string> texts, int statlineCount)
    {
        foreach (var text in texts)
        {
            var appliesToAll = Regex.IsMatch(
                text,
                @"^\\s*(?:Models in this unit|This unit|Each model in this unit)\\b",
                RegexOptions.IgnoreCase);
            var appliesToSingleModel = statlineCount == 1
                && Regex.IsMatch(text, @"^\\s*This model\\b", RegexOptions.IgnoreCase);

            if (!appliesToAll && !appliesToSingleModel)
                continue;

            var match = InvulnerableSave.Match(text);
            if (match.Success)
                return match.Groups["value"].Value;
        }

        return null;
    }

    private static void NormalizeInvulnerableId(StatLine statline)
    {
        var inv = statline.Stats.FirstOrDefault(s =>
            string.Equals(s.Id, "Inv", StringComparison.OrdinalIgnoreCase));
        var legacy = statline.Stats
            .Where(s => string.Equals(s.Id, "InSv", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (inv is null)
        {
            var legacyValue = legacy.FirstOrDefault(s => IsUsableSaveValue(s.Value));
            if (legacyValue is not null)
            {
                legacyValue.Id = "Inv";
                inv = legacyValue;
            }
        }
        else if (!IsUsableSaveValue(inv.Value))
        {
            var legacyValue = legacy.FirstOrDefault(s => IsUsableSaveValue(s.Value));
            if (legacyValue is not null)
                inv.Value = legacyValue.Value;
        }

        // Remove the obsolete alias and any duplicate legacy cells.
        statline.Stats.RemoveAll(s =>
            string.Equals(s.Id, "InSv", StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsUsableSaveValue(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && value != "-"
        && value != "—";

    private static void PlaceCharacteristicsInStandardOrder(StatLine statline)
    {
        // This is the order used by ordinary WarOrgan datasheets. The client recognizes
        // Inv as a special defensive characteristic and places it below the normal Save.
        var order = new[] { "M", "T", "Sv", "Inv", "W", "LD", "OC", "Base" };
        var rank = order.Select((id, index) => (id, index))
            .ToDictionary(x => x.id, x => x.index, StringComparer.OrdinalIgnoreCase);

        var ordered = statline.Stats
            .Select((stat, index) => (stat, index))
            .OrderBy(x => rank.TryGetValue(x.stat.Id ?? string.Empty, out var value)
                ? value
                : int.MaxValue)
            .ThenBy(x => x.index)
            .Select(x => x.stat)
            .ToList();

        statline.Stats.Clear();
        statline.Stats.AddRange(ordered);
    }

    private static void SetIfMissing(StatLine statline, string id, string value)
    {
        if (!IsUsableSaveValue(value))
            return;

        var existing = statline.Stats.FirstOrDefault(s =>
            string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
            statline.Stats.Add(new Characteristic { Id = id, Value = value });
        else if (!IsUsableSaveValue(existing.Value))
            existing.Value = value;
    }
}
