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
        @"\b(?<value>\d+\+)\s+invulnerable save\b",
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

            // Match the standard WarOrgan importer: an Inv characteristic is paired
            // with the "Invulnerable Save" CoreAbility. FNP remains its own CoreAbility
            // (for example "Feel No Pain 5+") so the card can place both side by side.
            EnsureInvulnerableSaveAbility(unit);
        }
    }

    private static void EnsureInvulnerableSaveAbility(Unit unit)
    {
        var invulnerableValues = unit.StatLines
            .SelectMany(line => line.Stats)
            .Where(stat => string.Equals(stat.Id, "Inv", StringComparison.OrdinalIgnoreCase)
                && IsUsableSaveValue(stat.Value))
            .Select(stat => stat.Value!)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (invulnerableValues.Count == 0)
            return;

        if (!unit.CoreAbilities.Any(ability =>
            string.Equals(ability, "Invulnerable Save", StringComparison.OrdinalIgnoreCase)))
            unit.CoreAbilities.Add("Invulnerable Save");

        // Emit explanatory text only when all model profiles share one Inv value.
        // Mixed profiles keep the value on their own StatLine without inventing a
        // unit-wide save description.
        if (invulnerableValues.Count != 1
            || unit.UnitAbilities.Any(section =>
                string.Equals(section.Title, "Invulnerable Save", StringComparison.OrdinalIgnoreCase)))
            return;

        var value = invulnerableValues[0];
        var isSingleModelUnit = unit.UnitComposition.ModelCompositions.Count == 1
            && unit.UnitComposition.ModelCompositions[0].Limit?.Max == 1;
        var subject = isSingleModelUnit ? "This model has" : "Models in this unit have";
        unit.UnitAbilities.Add(new UnitInfoSection
        {
            Title = "Invulnerable Save",
            Text = $"{subject} a {value} invulnerable save."
        });
    }

    private static string? FindInvulnerableSave(IReadOnlyList<string> texts, int statlineCount)
    {
        foreach (var text in texts)
        {
            var appliesToAll = Regex.IsMatch(
                text,
                @"^\s*(?:Models in this unit|This unit|Each model in this unit)\b",
                RegexOptions.IgnoreCase);
            var appliesToSingleModel = statlineCount == 1
                && Regex.IsMatch(text, @"^\s*This model\b", RegexOptions.IgnoreCase);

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
