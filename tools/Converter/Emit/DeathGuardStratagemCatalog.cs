namespace WarOrganConverter.Emit;

/// <summary>
/// Name-and-CP coverage index for the current 11th-edition Death Guard Stratagem set.
/// Full rules text and provenance are supplied separately by the verified overlay.
/// </summary>
public static class DeathGuardStratagemCatalog
{
    public static IReadOnlyList<string> CoreNames { get; } =
    [
        "Command Re-roll",
        "Explosives",
        "Epic Challenge",
        "Crushing Impact",
        "Insane Bravery",
        "Rapid Ingress",
        "Fire Overwatch",
        "Smokescreen",
        "Heroic Intervention",
        "Counteroffensive",
    ];


    private static readonly IReadOnlyDictionary<string, int> CoreCosts = BuildCosts(
        ("Command Re-roll", 1), ("Explosives", 1), ("Epic Challenge", 1), ("Crushing Impact", 1),
        ("Insane Bravery", 1), ("Rapid Ingress", 1), ("Fire Overwatch", 1), ("Smokescreen", 1),
        ("Heroic Intervention", 1), ("Counteroffensive", 2));

    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, int>> DetachmentCosts =
        new Dictionary<string, IReadOnlyDictionary<string, int>>(StringComparer.Ordinal)
        {
            ["Virulent Vectorium"] = BuildCosts(("Putrid Detonation", 1), ("Disgustingly Resilient", 2), ("Plaguesurge", 2), ("Leechspore Eruption", 1), ("Overwhelming Generosity", 1), ("Creeping Blight", 1)),
            ["Mortarion's Hammer"] = BuildCosts(("Blighted Land", 2), ("Relentless Grind", 1), ("Drawn to Despair", 1), ("Font of Filth", 1), ("Eyestinger Storm", 1), ("Stinking Mire", 1)),
            ["Champions of Contagion"] = BuildCosts(("Blessings of Filth", 1), ("Malignance Magnified", 2), ("Grotesque Fortitude", 1), ("Rabid Infusion", 1), ("Mobile Vector", 1), ("Death’s Heads", 1)),
            ["Tallyband Summoners"] = BuildCosts(("Persistent Pests", 1), ("Clutching Corruption", 1), ("All Is Rot", 1), ("Fleshy Avalanche", 1), ("Avatars of Decay", 1), ("Mireslick", 1)),
            ["Shamblerot Vectorium"] = BuildCosts(("Grip of the Walking Pox", 1), ("Smeared with Filth", 1), ("Gnawing Hunger", 1), ("Hidden Amongst the Dead", 1), ("Shock and Horror", 1), ("Shambling Wall", 1)),
            ["Death Lord's Chosen"] = BuildCosts(("Blooming Pestilence", 1), ("Grim Reapers", 1), ("Undying Spite", 1), ("Signal Pox", 1), ("Mortarion’s Teachings", 1), ("Sickening Impact", 1)),
            ["Contagion Engines"] = BuildCosts(("Fresh Vectors", 1), ("Bloodrust Deluge", 1), ("Soulrot Flux", 1)),
            ["Flyblown Host"] = BuildCosts(("Nauseating Paroxysms", 1), ("Droning Horror", 1), ("Eye of the Swarm", 1)),
            ["Paragons of Putrescence"] = BuildCosts(("Territorial Infection", 1), ("Aggravus Spasms", 1), ("Simultaneous Contamination", 1)),
        };

    public static string NormalizeName(string value) =>
        value.Normalize(System.Text.NormalizationForm.FormKC).Trim()
            .Replace('’', '\'').Replace('‘', '\'')
            .Replace('–', '-').Replace('—', '-')
            .ToUpperInvariant();

    public static bool TryGetExpectedCPCost(string category, string name, out int cpCost)
    {
        cpCost = 0;
        var normalized = NormalizeName(name);
        if (string.Equals(category, "Core", StringComparison.Ordinal))
            return CoreCosts.TryGetValue(normalized, out cpCost);
        return DetachmentCosts.TryGetValue(category, out var costs)
            && costs.TryGetValue(normalized, out cpCost);
    }

    private static IReadOnlyDictionary<string, int> BuildCosts(params (string Name, int Cost)[] entries) =>
        entries.ToDictionary(x => NormalizeName(x.Name), x => x.Cost, StringComparer.Ordinal);

    public static IReadOnlyDictionary<string, IReadOnlyList<string>> DetachmentNames { get; } =
        new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            ["Virulent Vectorium"] =
            [
                "Putrid Detonation",
                "Disgustingly Resilient",
                "Plaguesurge",
                "Leechspore Eruption",
                "Overwhelming Generosity",
                "Creeping Blight",
            ],
            ["Mortarion's Hammer"] =
            [
                "Blighted Land",
                "Relentless Grind",
                "Drawn to Despair",
                "Font of Filth",
                "Eyestinger Storm",
                "Stinking Mire",
            ],
            ["Champions of Contagion"] =
            [
                "Blessings of Filth",
                "Malignance Magnified",
                "Grotesque Fortitude",
                "Rabid Infusion",
                "Mobile Vector",
                "Death’s Heads",
            ],
            ["Tallyband Summoners"] =
            [
                "Persistent Pests",
                "Clutching Corruption",
                "All Is Rot",
                "Fleshy Avalanche",
                "Avatars of Decay",
                "Mireslick",
            ],
            ["Shamblerot Vectorium"] =
            [
                "Grip of the Walking Pox",
                "Smeared with Filth",
                "Gnawing Hunger",
                "Hidden Amongst the Dead",
                "Shock and Horror",
                "Shambling Wall",
            ],
            ["Death Lord's Chosen"] =
            [
                "Blooming Pestilence",
                "Grim Reapers",
                "Undying Spite",
                "Signal Pox",
                "Mortarion’s Teachings",
                "Sickening Impact",
            ],
            ["Contagion Engines"] =
            [
                "Fresh Vectors",
                "Bloodrust Deluge",
                "Soulrot Flux",
            ],
            ["Flyblown Host"] =
            [
                "Nauseating Paroxysms",
                "Droning Horror",
                "Eye of the Swarm",
            ],
            ["Paragons of Putrescence"] =
            [
                "Territorial Infection",
                "Aggravus Spasms",
                "Simultaneous Contamination",
            ],
        };
}
