using WarOrgan.Model.Faction;
using WarOrgan.Model.Unit;
using WarOrganConverter.Emit;

namespace Converter.Tests;

public class DeathGuardArmyListLimitTests
{
    private static FactionRoster CreateRoster(bool includeShamblerot = true)
    {
        var roster = new FactionRoster
        {
            Name = "Death Guard",
            Units = [new Unit { Id = "POXWALKERS", DisplayName = "Poxwalkers" }]
        };
        if (includeShamblerot)
            roster.Detachments.Add(new Detachment { Name = "Shamblerot Vectorium" });
        return roster;
    }

    [Fact]
    public void Poxwalkers_limit_is_three_by_default_and_six_in_shamblerot()
    {
        var roster = CreateRoster();

        DatasetBuilder.ApplyDeathGuardArmyListLimits(roster);

        var defaultLimit = Assert.Single(roster.ArmyListLimits);
        Assert.Equal("POXWALKERS", defaultLimit.UnitId);
        Assert.Equal(3, defaultLimit.MaxUnits);

        var detachment = Assert.Single(roster.Detachments);
        var overrideLimit = Assert.Single(detachment.ArmyListLimits);
        Assert.Equal("POXWALKERS", overrideLimit.UnitId);
        Assert.Equal(6, overrideLimit.MaxUnits);
    }

    [Fact]
    public void Applying_limits_is_idempotent()
    {
        var roster = CreateRoster();

        DatasetBuilder.ApplyDeathGuardArmyListLimits(roster);
        DatasetBuilder.ApplyDeathGuardArmyListLimits(roster);

        Assert.Equal(3, Assert.Single(roster.ArmyListLimits).MaxUnits);
        Assert.Equal(6, Assert.Single(Assert.Single(roster.Detachments).ArmyListLimits).MaxUnits);
    }

    [Fact]
    public void Missing_poxwalkers_datasheet_fails_closed()
    {
        var roster = CreateRoster();
        roster.Units.Clear();

        var error = Assert.Throws<InvalidDataException>(() => DatasetBuilder.ApplyDeathGuardArmyListLimits(roster));

        Assert.Contains("POXWALKERS", error.Message);
        Assert.Empty(roster.ArmyListLimits);
    }

    [Fact]
    public void Missing_shamblerot_detachment_fails_closed()
    {
        var roster = CreateRoster(includeShamblerot: false);

        var error = Assert.Throws<InvalidDataException>(() => DatasetBuilder.ApplyDeathGuardArmyListLimits(roster));

        Assert.Contains("Shamblerot Vectorium", error.Message);
        Assert.Single(roster.ArmyListLimits);
        Assert.Equal(3, roster.ArmyListLimits[0].MaxUnits);
    }
}
