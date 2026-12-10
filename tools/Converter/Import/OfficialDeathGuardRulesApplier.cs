using WarOrgan.Model.Faction;
using WarOrgan.Model.Unit;

namespace WarOrganConverter.Import;

/// <summary>
/// Applies the 9 December 2026 official Death Guard Faction Pack v1.4 rules updates
/// after community catalogue data has been imported. Warhammer Community remains authoritative.
/// </summary>
public static class OfficialDeathGuardRulesApplier
{
    private const string StrategicCommanderText =
        "At the start of the battle round, if a model with this ability is your WARLORD, gain 1CP.";

    public static int Apply(FactionRoster roster, List<string> warnings)
    {
        if (!Normalize(roster.Name).Equals("DEATHGUARD", StringComparison.Ordinal))
            return 0;

        var changes = 0;
        foreach (var unit in roster.Units)
        {
            var name = Normalize(unit.DisplayName ?? string.Empty);

            // Official Faction Pack v1.4, Rules Updates: weapon characteristics.
            changes += ApplyWeapon(unit, "Bolt pistol", ["PLAGUEMARINES", "PLAGUESURGEON", "MALIGNANTPLAGUECASTER"], "S", "5");
            changes += ApplyWeapon(unit, "Bolt pistol", ["PLAGUEMARINES", "PLAGUESURGEON", "MALIGNANTPLAGUECASTER"], "AP", "-1");
            changes += ApplyWeapon(unit, "Boltgun", ["ICONBEARER", "PLAGUEMARINES"], "S", "5");
            changes += ApplyWeapon(unit, "Boltgun", ["ICONBEARER", "PLAGUEMARINES"], "AP", "-1");

            var combiBolterUnits = new[] { "BLIGHTLORDTERMINATORS", "CHAOSLANDRAIDER", "CHAOSPREDATORANNIHILATOR", "CHAOSPREDATORDESTRUCTOR", "CHAOSRHINO", "HELBRUTE" };
            changes += ApplyWeapon(unit, "Combi-bolter", combiBolterUnits, "S", "5");
            changes += ApplyWeapon(unit, "Combi-bolter", combiBolterUnits, "AP", "-1");

            var combiWeaponUnits = new[] { "BLIGHTLORDTERMINATORS", "CHAOSLANDRAIDER", "CHAOSPREDATORANNIHILATOR", "CHAOSPREDATORDESTRUCTOR", "CHAOSRHINO" };
            changes += ApplyWeapon(unit, "Combi-weapon", combiWeaponUnits, "S", "5");
            changes += ApplyWeapon(unit, "Combi-weapon", combiWeaponUnits, "AP", "-1");

            var closeCombatWeaponUnits = new[] { "BLIGHTLORDTERMINATORS", "FOULBLIGHTSPAWN", "TALLYMAN" };
            changes += ApplyWeapon(unit, "Close combat weapon", closeCombatWeaponUnits, "S", "5");

            changes += ApplyWeapon(unit, "Plague knife", ["ICONBEARER"], "S", "5");
            changes += ApplyWeapon(unit, "Plague knife", ["ICONBEARER"], "AP", "-1");
            changes += ApplyWeapon(unit, "Plague knives", ["BIOLOGUSPUTRIFIER", "PLAGUEMARINES"], "S", "5");
            changes += ApplyWeapon(unit, "Plague knives", ["BIOLOGUSPUTRIFIER", "PLAGUEMARINES"], "AP", "-1");

            // Strategic Commander is added to the seven named Death Guard commanders.
            if (name is "DAEMONPRINCEOFNURGLE" or "DAEMONPRINCEOFNURGLEWITHWINGS" or
                "LORDOFCONTAGION" or "LORDOFPOXES" or "LORDOFVIRULENCE" or "MORTARION" or "TYPHUS")
                changes += UpsertAbility(unit, "Strategic Commander", StrategicCommanderText);

            if (name == "DAEMONPRINCEOFNURGLE")
                changes += ReplaceAbility(unit, "Fevered Strategist", "Tactical Leader",
                    "Tactical Leader (Once per battle round, per army): When you target this unit with a core stratagem, that use is -1 CP.");

            if (name == "DEATHSHROUDTERMINATORS")
                changes += ReplaceAbility(unit, "Death Approaches", "Death Approaches",
                    "In your Movement phase, each time this unit is set up on the battlefield using the Deep Strike ability, it can be set up anywhere on the battlefield that is more than 6\" horizontally away from all Afflicted enemy units, and more than 8\" horizontally away from all other enemy units.");

            if (name == "LORDOFCONTAGION")
                changes += ReplaceAbility(unit, "Unholy Resilience", "Unholy Resilience",
                    "(Once per battle, per unit) When a friendly model with this ability is destroyed, roll one D6 at the end of the phase. On a 2+, set that model back up on the battlefield, as close as possible to where it was destroyed, unengaged, with 3 wounds remaining.");

            if (name == "MORTARION")
            {
                changes += ReplaceAbility(unit, "Diseased Influence", "Diseased Influence",
                    "Just after an enemy unit ends a Normal, Advance or Fall Back move within 8\" of a friendly DEATH GUARD unit that is within 6\" of this model, if that DEATH GUARD unit is not within Engagement Range of one or more enemy units, it can make a Normal move of up to 5\".");
                changes += ReplaceAbility(unit, "Inflamed Reprisal", "Inflamed Reprisal",
                    "In your opponent’s Shooting phase, when a friendly DEATH GUARD unit within 6\" of this model is selected as the target of an attack, this model can use this ability. If it does, after the attacking unit has finished making its attacks, that DEATH GUARD unit can shoot as if it were your Shooting phase, but when resolving those attacks, worsen the BS characteristic of that attack by 1 and it can only target that enemy unit (and only if it is an eligible target).");
            }

            if (name == "TYPHUS")
                changes += ReplaceAbility(unit, "Eater Plague", "Eater Plague",
                    "In your Shooting phase, you can select one enemy unit within 18\" of and visible to this PSYKER (excluding units with the Lone Operative ability that are not part of an Attached unit and are not within 12\" of this PSYKER) and roll one D6: on a 1, this PSYKER’s unit suffers D3 mortal wounds; on 2-5, that enemy unit suffers D6 mortal wounds; on a 6, that enemy unit suffers D3+3 mortal wounds.");
        }

        changes += UpdateNurglesGift(roster);
        changes += UpdateShamblingWall(roster, warnings);
        warnings.Add($"Official Death Guard Faction Pack v1.4: applied {changes} rule/weapon updates.");
        return changes;
    }

    private static int ApplyWeapon(Unit unit, string setName, IReadOnlyCollection<string> eligibleUnits, string statId, string value)
    {
        if (!eligibleUnits.Contains(Normalize(unit.DisplayName ?? string.Empty), StringComparer.Ordinal))
            return 0;

        var changed = 0;
        foreach (var set in unit.Weapons.Where(x => Normalize(x.DisplayName ?? x.Id ?? string.Empty) == Normalize(setName)))
        foreach (var weapon in set.Weapons)
        foreach (var stat in weapon.Stats.Where(x => x.Id.Equals(statId, StringComparison.OrdinalIgnoreCase)))
        {
            if (stat.Value == value) continue;
            stat.Value = value;
            changed++;
        }
        return changed;
    }

    private static int UpsertAbility(Unit unit, string title, string text)
    {
        var existing = unit.UnitAbilities.FirstOrDefault(x => Normalize(x.Title ?? string.Empty) == Normalize(title));
        if (existing is null)
        {
            unit.UnitAbilities.Add(new UnitInfoSection { Title = title, Text = text });
            return 1;
        }
        if (existing.Text == text) return 0;
        existing.Text = text;
        return 1;
    }

    private static int ReplaceAbility(Unit unit, string oldTitle, string newTitle, string text)
    {
        var old = unit.UnitAbilities.FirstOrDefault(x => Normalize(x.Title ?? string.Empty) == Normalize(oldTitle));
        if (old is null) return UpsertAbility(unit, newTitle, text);
        if (Normalize(old.Title ?? string.Empty) == Normalize(newTitle) && old.Text == text) return 0;
        old.Title = newTitle;
        old.Text = text;
        return 1;
    }

    private static int UpdateNurglesGift(FactionRoster roster)
    {
        var rule = roster.ArmyRules.FirstOrDefault(x => Normalize(x.Title ?? string.Empty) == "NURGLES GIFTAURA");
        if (rule is null) return 0;

        var original = rule.Text ?? string.Empty;
        var updated = original.Replace(
            "3rd Battle Round Onwards: Contagion Range = 9\"",
            "3rd Battle Round Onwards: Contagion Range = 9\"\nContagion Range cannot be greater than 12\" after modifiers.",
            StringComparison.OrdinalIgnoreCase);

        var start = updated.IndexOf("Skullsquirm Blight", StringComparison.OrdinalIgnoreCase);
        var end = updated.IndexOf("Rattlejoint Ague", start < 0 ? 0 : start, StringComparison.OrdinalIgnoreCase);
        if (start >= 0 && end > start)
        {
            const string replacement =
                "Skullsquirm Blight\nEach time a model in this unit makes a ranged attack, enemy units have the Benefit of Cover against that attack.\nEach time a model in this unit makes a melee attack, subtract 1 from the Hit roll.\n\n";
            updated = updated[..start] + replacement + updated[end..];
        }

        if (updated == original) return 0;
        rule.Text = updated;
        return 1;
    }

    private static int UpdateShamblingWall(FactionRoster roster, List<string> warnings)
    {
        var detachment = roster.Detachments.FirstOrDefault(x => Normalize(x.Name) == "SHAMBLEROTVECTORIUM");
        var stratagem = detachment?.Stratagems.FirstOrDefault(x => Normalize(x.Name) == "SHAMBLINGWALL");
        if (stratagem is null)
        {
            warnings.Add("Official Death Guard Faction Pack v1.4: Shambling Wall was not found; its official effect could not be applied.");
            return 0;
        }

        const string effect =
            "When an enemy unit is making attacks, at the end of the Wound Rolls step, if those attacks target that DEATH GUARD unit and if your POXWALKERS unit is visible to the attacking unit, your opponent does the following:\n\n" +
            "Select one wound.\n" +
            "End the attack sequence for that wound.\n" +
            "A number of models in your POXWALKERS unit equal to that attack’s D are destroyed.\n" +
            "Your opponent repeats these steps until there are no wounds to resolve, or until your POXWALKERS unit is destroyed (whichever happens first). When your POXWALKERS unit is destroyed, the attack sequence continues for any remaining attacks.";
        if (stratagem.Effect == effect) return 0;
        stratagem.Effect = effect;
        return 1;
    }

    private static string Normalize(string value) =>
        new(value.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
}
