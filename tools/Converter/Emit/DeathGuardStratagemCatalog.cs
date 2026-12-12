namespace WarOrganConverter.Emit;

/// <summary>
/// Name-only coverage index for the current 11th-edition Death Guard Stratagem set.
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
