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
