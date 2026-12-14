using WarOrganConverter.Extract;
using WarOrganConverter.Load;

namespace Converter.Tests;

public class DeathGuardWargearScopeTests
{
    private static readonly Lazy<BsdDatabase> SourceDatabase = new(() => BsdDatabase.Load(IntegrationTests.Source!));
    [IntegrationFact]
    public void Death_guard_does_not_receive_Aeldari_only_upgrade_options()
    {
        var db = SourceDatabase.Value;
        var warnings = new List<string>();
        var units = RosterExtractor.Extract(db, "Chaos - Death Guard.json", warnings).Units;

        var aeldariOnly = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Camouflaged Snipers",
            "Assassins' Eye",
            "Shadowfall Masks",
            "Elixir of the Corpse Courts"
        };

        var leaked = units
            .SelectMany(unit => unit.UnitComposition.WargearDefinitions
                .Where(definition => aeldariOnly.Contains(definition.DisplayName ?? string.Empty))
                .Select(definition => $"{unit.DisplayName}: {definition.DisplayName}"));

        Assert.Empty(leaked);
    }


    [IntegrationFact]
    public void Chaos_rhino_preserves_two_independent_combi_bolter_option_slots()
    {
        var warnings = new List<string>();
        var units = RosterExtractor.Extract(BsdDatabase.Load(IntegrationTests.Source!), "Chaos - Death Guard.json", warnings).Units;
        var rhino = Assert.Single(units, unit => unit.DisplayName == "Chaos Rhino");
        var model = Assert.Single(rhino.UnitComposition.ModelCompositions);
        var wargear = Assert.Single(model.Wargear);

        Assert.Equal(3, wargear.Options.Count);
        Assert.Equal(
            new[] { "combi-bolter", "combi-weapon" },
            wargear.Options[0].Options.SelectMany(option => option.Items));
        Assert.Equal(
            new[] { "combi-bolter" },
            wargear.Options[1].Options.SelectMany(option => option.Items));
        Assert.Equal(
            new[] { "havoc launcher" },
            wargear.Options[2].Options.SelectMany(option => option.Items));
    }

    [IntegrationFact]
    public void Death_guard_weapon_sets_are_nonempty_and_ranged_sets_precede_melee_sets()
    {
        var warnings = new List<string>();
        var units = RosterExtractor.Extract(BsdDatabase.Load(IntegrationTests.Source!), "Chaos - Death Guard.json", warnings).Units;

        foreach (var unit in units)
        {
            Assert.All(unit.Weapons, set => Assert.NotEmpty(set.Weapons));
            var priorities = unit.Weapons.Select(set =>
            {
                var ranges = set.Weapons.Select(w => w.Stats.FirstOrDefault(s => s.Id == "Range")?.Value)
                    .Where(value => !string.IsNullOrWhiteSpace(value))
                    .ToList();
                if (ranges.Count == 0) return 2;
                return ranges.Any(value => !string.Equals(value, "Melee", StringComparison.OrdinalIgnoreCase)) ? 0 : 1;
            }).ToList();

            Assert.Equal(priorities.OrderBy(priority => priority), priorities);
        }
    }

    [IntegrationFact]
    public void Death_guard_weapon_profiles_are_reachable_from_model_wargear_selections()
    {
        var warnings = new List<string>();
        var units = RosterExtractor.Extract(BsdDatabase.Load(IntegrationTests.Source!), "Chaos - Death Guard.json", warnings).Units;

        foreach (var unit in units)
        {
            var selectedKeys = unit.UnitComposition.ModelCompositions
                .SelectMany(model => model.Wargear)
                .SelectMany(wargear => wargear.InitialWargear.Concat(
                    wargear.Options.SelectMany(option => option.Options).SelectMany(choice => choice.Items)))
                .ToHashSet(StringComparer.Ordinal);

            var weaponIds = unit.Weapons.SelectMany(set => set.Weapons)
                .Select(weapon => weapon.Id)
                .OfType<string>()
                .ToHashSet(StringComparer.Ordinal);

            // Paid/slot-specific wargear uses a distinct selected key; only a definition
            // actually present in a model's loadout may grant the linked weapon profile.
            var reachableWeaponIds = selectedKeys.Where(weaponIds.Contains).ToHashSet(StringComparer.Ordinal);
            foreach (var definition in unit.UnitComposition.WargearDefinitions.Where(definition => selectedKeys.Contains(definition.Key)))
                reachableWeaponIds.UnionWith(definition.GrantsWeapons ?? []);

            foreach (var weaponId in weaponIds)
                Assert.Contains(weaponId, reachableWeaponIds);
        }
    }

    [IntegrationFact]
    public void Death_guard_weapon_sets_use_only_nonempty_ranged_and_melee_groups()
    {
        var warnings = new List<string>();
        var units = RosterExtractor.Extract(BsdDatabase.Load(IntegrationTests.Source!), "Chaos - Death Guard.json", warnings).Units;
        var allowedNames = new HashSet<string>(["Ranged Weapons", "Melee Weapons"], StringComparer.Ordinal);

        foreach (var unit in units)
        {
            Assert.All(unit.Weapons, set =>
            {
                Assert.Contains(set.DisplayName, allowedNames);
                Assert.NotEmpty(set.Weapons);
            });
            Assert.Equal(
                unit.Weapons.Select(set => set.DisplayName).OrderBy(name => name == "Ranged Weapons" ? 0 : 1),
                unit.Weapons.Select(set => set.DisplayName));
        }
    }

    [IntegrationFact]
    public void Chaos_Knights_Atrapos_lascutter_splits_profiles_by_their_own_range()
    {
        var warnings = new List<string>();
        var units = RosterExtractor.Extract(
            BsdDatabase.Load(IntegrationTests.Source!), "Chaos - Chaos Knights.json", warnings).Units;
        var atrapos = Assert.Single(units, unit => unit.DisplayName == "Chaos Cerastus Knight Atrapos");
        var ranged = Assert.Single(atrapos.Weapons, set => set.DisplayName == "Ranged Weapons");
        var melee = Assert.Single(atrapos.Weapons, set => set.DisplayName == "Melee Weapons");

        var rangedProfile = Assert.Single(ranged.Weapons, weapon => weapon.Id == "atrapos lascutter");
        var meleeProfile = Assert.Single(melee.Weapons, weapon => weapon.Id == "atrapos lascutter");
        Assert.Contains(rangedProfile.Stats, stat => stat.Id == "Range" && stat.Value == "24\"");
        Assert.Contains(meleeProfile.Stats, stat => stat.Id == "Range" && stat.Value == "Melee");
        Assert.DoesNotContain(ranged.Weapons, weapon => weapon.Stats.Any(stat => stat.Id == "Range" && stat.Value == "Melee"));
        Assert.DoesNotContain(melee.Weapons, weapon => weapon.Stats.Any(stat => stat.Id == "Range" && stat.Value != "Melee"));
    }

    [IntegrationFact]
    public void Death_guard_statline_uses_standard_WarOrgan_Inv_identifier_after_armour_save()
    {
        var warnings = new List<string>();
        var units = RosterExtractor.Extract(BsdDatabase.Load(IntegrationTests.Source!), "Chaos - Death Guard.json", warnings).Units;
        var lord = Assert.Single(units, unit => unit.DisplayName == "Lord of Contagion");
        var statline = Assert.Single(lord.StatLines);

        // Serialized source order puts Inv after Sv; the WarOrgan client renders Inv
        // on the separate defensive row beneath the six primary characteristics.
        Assert.Equal(
            new[] { "M", "T", "Sv", "Inv", "W", "LD", "OC" },
            statline.Stats.Select(stat => stat.Id));
        Assert.Equal("4+", statline.Stats.Single(stat => stat.Id == "Inv").Value);
        Assert.DoesNotContain(statline.Stats, stat => stat.Id is "InSv" or "FNP");
    }


    [IntegrationFact]
    public void Chaos_rhino_keeps_the_exact_dedicated_transport_keyword_for_client_categorisation()
    {
        var warnings = new List<string>();
        var units = RosterExtractor.Extract(BsdDatabase.Load(IntegrationTests.Source!), "Chaos - Death Guard.json", warnings).Units;
        var rhino = Assert.Single(units, unit => unit.DisplayName == "Chaos Rhino");

        Assert.Contains("Dedicated Transport", rhino.Keywords);
        Assert.Contains("Vehicle", rhino.Keywords);
    }

    [IntegrationFact]
    public void Death_guard_leader_associations_resolve_direct_unit_ids()
    {
        var warnings = new List<string>();
        var roster = RosterExtractor.Extract(BsdDatabase.Load(IntegrationTests.Source!), "Chaos - Death Guard.json", warnings);
        var units = roster.Units;
        var typhus = Assert.Single(units, unit => unit.DisplayName == "Typhus");

        Assert.NotNull(typhus.LeaderInfo);
        var targets = units.Where(unit => typhus.LeaderInfo!.UnitNames.Contains(unit.Id))
            .Select(unit => unit.DisplayName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.Contains("Blightlord Terminators", targets);
        Assert.Contains("Deathshroud Terminators", targets);
        Assert.Contains("Poxwalkers", targets);
    }

    [IntegrationFact]
    public void Helbrute_preserves_both_independent_weapon_replacement_slots_and_all_choices()
    {
        var warnings = new List<string>();
        var units = RosterExtractor.Extract(
            BsdDatabase.Load(IntegrationTests.Source!), "Chaos - Death Guard.json", warnings).Units;
        var helbrute = Assert.Single(units, unit => unit.DisplayName == "Helbrute");
        var model = Assert.Single(helbrute.UnitComposition.ModelCompositions);
        var wargear = Assert.Single(model.Wargear);

        // BSData defines two independent replacement groups: replace the fist,
        // and replace the multi-melta. Each group's default selection is represented
        // in InitialWargear, so Options contains only the remaining alternatives.
        Assert.Equal(2, wargear.Options.Count);
        Assert.Equal(4, wargear.Options[0].Options.Count);
        Assert.Equal(9, wargear.Options[1].Options.Count);

        Assert.Contains("combi-bolter", wargear.InitialWargear);
        Assert.Contains("helbrute fist", wargear.InitialWargear);
        Assert.Contains("multi-melta", wargear.InitialWargear);

        var fistSlotKeys = wargear.Options[0].Options.SelectMany(choice => choice.Items)
            .ToHashSet(StringComparer.Ordinal);
        Assert.Contains("heavy flamer", fistSlotKeys);
        Assert.Contains("power scourge", fistSlotKeys);
        Assert.Contains("missile launcher", fistSlotKeys);
        Assert.Contains("helbrute hammer", fistSlotKeys);

        var multiMeltaSlotKeys = wargear.Options[1].Options.SelectMany(choice => choice.Items)
            .ToHashSet(StringComparer.Ordinal);
        Assert.Contains("twin autocannon", multiMeltaSlotKeys);
        Assert.Contains("plasma cannon", multiMeltaSlotKeys);
        Assert.Contains("twin heavy bolter", multiMeltaSlotKeys);
        Assert.Contains("twin lascannon", multiMeltaSlotKeys);
        Assert.Contains("power scourge", multiMeltaSlotKeys);
        Assert.Contains("helbrute hammer", multiMeltaSlotKeys);
        Assert.Contains("missile launcher", multiMeltaSlotKeys);

        var selectedKeys = wargear.InitialWargear.Concat(
            wargear.Options.SelectMany(option => option.Options).SelectMany(choice => choice.Items))
            .ToHashSet(StringComparer.Ordinal);
        var weaponIds = helbrute.Weapons.SelectMany(set => set.Weapons)
            .Select(weapon => weapon.Id).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var reachable = selectedKeys.Where(weaponIds.Contains).ToHashSet(StringComparer.Ordinal);
        foreach (var definition in helbrute.UnitComposition.WargearDefinitions
                     .Where(definition => selectedKeys.Contains(definition.Key)))
            reachable.UnionWith(definition.GrantsWeapons ?? []);

        Assert.Subset(reachable, weaponIds);
        Assert.All(weaponIds, id => Assert.Contains(id, reachable));
    }

    [IntegrationFact]
    public void Knight_Despoiler_keeps_paid_cannon_choices_in_both_independent_replacement_slots()
    {
        var warnings = new List<string>();
        var units = RosterExtractor.Extract(
            BsdDatabase.Load(IntegrationTests.Source!), "Chaos - Chaos Knights.json", warnings).Units;
        var despoiler = Assert.Single(units, unit => unit.DisplayName == "Knight Despoiler");
        var model = Assert.Single(despoiler.UnitComposition.ModelCompositions);
        var wargear = Assert.Single(model.Wargear);

        var slotsWithGatling = wargear.Options.Count(option =>
            option.Options.SelectMany(choice => choice.Items).Contains("despoiler gatling cannon"));
        var slotsWithBattleCannon = wargear.Options.Count(option =>
            option.Options.SelectMany(choice => choice.Items).Contains("despoiler battle cannon"));

        // The same paid weapon is selectable independently in the chainsword
        // and warpstrike-claw replacement slots; its MFM price is per cannon.
        Assert.Equal(2, slotsWithGatling);
        Assert.Equal(2, slotsWithBattleCannon);
    }
}
