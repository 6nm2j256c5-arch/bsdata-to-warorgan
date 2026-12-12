using WarOrgan.Model.Faction;

namespace WarOrganConverter.Emit;

/// <summary>
/// Stable UI accent palette for Death Guard detachments. These are project UI accents,
/// not official Games Workshop detachment colours.
/// </summary>
public static class DetachmentAccentPalette
{
    public static readonly IReadOnlyDictionary<string, string> Colors =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Virulent Vectorium"] = "#A64B55",
            ["Mortarion's Hammer"] = "#416B91",
            ["Champions of Contagion"] = "#8B6AA8",
            ["Tallyband Summoners"] = "#397D78",
            ["Shamblerot Vectorium"] = "#9A7138",
            ["Death Lord's Chosen"] = "#657A45",
            ["Contagion Engines"] = "#A45F37",
            ["Flyblown Host"] = "#6D718F",
            ["Paragons of Putrescence"] = "#9A547D"
        };

    public static void Apply(IEnumerable<Detachment> detachments)
    {
        foreach (var detachment in detachments)
        {
            if (!Colors.TryGetValue(detachment.Name, out var color))
                throw new InvalidDataException($"No stable UI accent colour is configured for Death Guard detachment '{detachment.Name}'.");
            detachment.Color = color;
        }
    }
}
