using WarOrgan.Model.Faction;
using WarOrgan.Model.Unit;
using WarOrganConverter.Emit;

namespace Converter.Tests;

public class ExplicitAlliedRosterTests
{
    [Fact]
    public void Explicit_non_primary_ally_units_are_moved_to_registered_ally_roster()
    {
        var daemon = new Unit
        {
            Id = "beast-id",
            DisplayName = "Beasts of Nurgle",
            FactionKeywords = ["Legiones Daemonica"],
            Keywords = ["Plague Legions"]
        };
        var deathGuardRoster = new FactionRoster
        {
            Name = "Death Guard",
            Units = [new Unit { Id = "dg-id", DisplayName = "Plague Marines", FactionKeywords = ["Death Guard"] }, daemon]
        };
        var deathGuardFaction = new FactionInfo
        {
            Name = "Death Guard",
            FactionKeyword = "Death Guard",
            AdditionalFactionKeywords = ["Legiones Daemonica"],
            Allies =
            [
                new FactionAlly
                {
                    FactionKeyword = "Legiones Daemonica",
                    IsIncludedInPrimaryRoster = false,
                    AllowedDetachments = ["Tallyband Summoners"],
                    UnitIncludeRules = [new UnitIncludeRule { AffectedUnitsFilter = ["beast-id"] }]
                }
            ]
        };
        var factions = new List<FactionInfo> { deathGuardFaction };
        var rosters = new List<FactionRoster> { deathGuardRoster };

        DatasetBuilder.MaterializeExplicitAlliedRosters(factions, rosters, new BuildReport());

        Assert.Single(deathGuardRoster.Units);
        Assert.Equal("dg-id", deathGuardRoster.Units[0].Id);
        var allyRoster = Assert.Single(rosters, roster => roster.Name == "Legiones Daemonica");
        Assert.Same(daemon, Assert.Single(allyRoster.Units));
        var allyFaction = Assert.Single(factions, faction => faction.FactionKeyword == "Legiones Daemonica");
        Assert.Equal("Legiones Daemonica", allyFaction.Name);
        Assert.Equal("Chaos", allyFaction.Category);
        Assert.Null(deathGuardFaction.AdditionalFactionKeywords);
        Assert.Equal(new[] { "Tallyband Summoners" }, deathGuardFaction.Allies![0].AllowedDetachments);
        Assert.Equal(new[] { "beast-id" }, deathGuardFaction.Allies[0].UnitIncludeRules![0].AffectedUnitsFilter);
    }

    [Fact]
    public void Missing_explicit_ally_unit_fails_closed_without_mutating_source_roster()
    {
        var deathGuardRoster = new FactionRoster
        {
            Name = "Death Guard",
            Units = [new Unit { Id = "dg-id", DisplayName = "Plague Marines", FactionKeywords = ["Death Guard"] }]
        };
        var factions = new List<FactionInfo>
        {
            new()
            {
                Name = "Death Guard",
                FactionKeyword = "Death Guard",
                Allies =
                [
                    new FactionAlly
                    {
                        FactionKeyword = "Legiones Daemonica",
                        IsIncludedInPrimaryRoster = false,
                        UnitIncludeRules = [new UnitIncludeRule { AffectedUnitsFilter = ["missing-id"] }]
                    }
                ]
            }
        };
        var rosters = new List<FactionRoster> { deathGuardRoster };

        var error = Assert.Throws<InvalidDataException>(() =>
            DatasetBuilder.MaterializeExplicitAlliedRosters(factions, rosters, new BuildReport()));

        Assert.Contains("missing imported unit IDs", error.Message);
        Assert.Single(deathGuardRoster.Units);
        Assert.Single(rosters);
        Assert.Single(factions);
    }
}
