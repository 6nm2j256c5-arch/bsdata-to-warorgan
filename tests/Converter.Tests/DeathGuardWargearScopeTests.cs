using WarOrganConverter.Extract;
using WarOrganConverter.Load;

namespace Converter.Tests;

public class DeathGuardWargearScopeTests
{
    [IntegrationFact]
    public void Death_guard_does_not_receive_Aeldari_only_upgrade_options()
    {
        var db = BsdDatabase.Load(IntegrationTests.Source!);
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
}
