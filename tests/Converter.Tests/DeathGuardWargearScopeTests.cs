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
    public void Chaos_Knights_Atrapos_lascutter_preserves_both_melee_and_ranged_profiles_in_one_weapon_set()
    {
        var warnings = new List<string>();
        var units = RosterExtractor.Extract(
            BsdDatabase.Load(IntegrationTests.Source!), "Chaos - Chaos Knights.json", warnings).Units;
        var atrapos = Assert.Single(units, unit => unit.DisplayName == "Chaos Cerastus Knight Atrapos");
        var lascutter = Assert.Single(atrapos.Weapons, set => set.DisplayName == "Atrapos lascutter");

        Assert.Equal(2, lascutter.Weapons.Count);
        Assert.Contains(lascutter.Weapons, weapon =>
            weapon.Stats.Any(stat => stat.Id == "Range" && stat.Value == "Melee"));
        Assert.Contains(lascutter.Weapons, weapon =>
            weapon.Stats.Any(stat => stat.Id == "Range" && stat.Value == "24\""));
    }

    [IntegrationFact]
    public void Death_guard_main_statline_order_is_move_toughness_save_wounds_leadership_objective_control()
    {
        var warnings = new List<string>();
        var units = RosterExtractor.Extract(BsdDatabase.Load(IntegrationTests.Source!), "Chaos - Death Guard.json", warnings).Units;
        var lord = Assert.Single(units, unit => unit.DisplayName == "Lord of Contagion");
        var statline = Assert.Single(lord.StatLines);

        Assert.Equal(
            new[] { "M", "T", "Sv", "W", "LD", "OC", "InSv" },
            statline.Stats.Select(stat => stat.Id));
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
}
