using WarOrgan.Model.Faction;
using WarOrgan.Model.Unit;
using WarOrganConverter.Import;

namespace Converter.Tests;

public class OfficialDeathGuardRulesApplierTests
{
    [Fact]
    public void Applies_official_v14_weapon_and_unit_ability_updates()
    {
        var roster = new FactionRoster { Name = "Death Guard" };
        var marines = new Unit { DisplayName = "Plague Marines" };
        marines.Weapons.Add(new WeaponSet
        {
            Id = "BOLTGUN",
            DisplayName = "Boltgun",
            Weapons = [new Weapon
            {
                Id = "boltgun",
                DisplayName = "Boltgun",
                Stats = [new Characteristic { Id = "S", Value = "4" }, new Characteristic { Id = "AP", Value = "0" }]
            }]
        });
        marines.Weapons.Add(new WeaponSet
        {
            Id = "PLAGUE KNIVES",
            DisplayName = "Plague knives",
            Weapons = [new Weapon
            {
                Id = "plague knives",
                DisplayName = "Plague knives",
                Stats = [new Characteristic { Id = "S", Value = "4" }, new Characteristic { Id = "AP", Value = "0" }]
            }]
        });
        roster.Units.Add(marines);

        var typhus = new Unit { DisplayName = "Typhus" };
        typhus.UnitAbilities.Add(new UnitInfoSection { Title = "Eater Plague", Text = "old rule text" });
        roster.Units.Add(typhus);

        roster.ArmyRules.Add(new UnitInfoSection
        {
            Title = "Nurgle's Gift (Aura)",
            Text = "CONTAGION RANGE\n1st Battle Round: Contagion Range = 3\"\n2nd Battle Round: Contagion Range = 6\"\n3rd Battle Round Onwards: Contagion Range = 9\"\n\nAFFLICTED\nSkullsquirm Blight\nEach time a model in this unit makes an attack, subtract 1 from the Hit roll.\n\nRattlejoint Ague\nWorsen the Save characteristic of models in this unit by 1."
        });

        var warnings = new List<string>();
        var applied = OfficialDeathGuardRulesApplier.Apply(roster, warnings);

        Assert.True(applied >= 5);
        Assert.Equal("5", marines.Weapons.Single(x => x.DisplayName == "Boltgun").Weapons.Single().Stats.Single(x => x.Id == "S").Value);
        Assert.Equal("-1", marines.Weapons.Single(x => x.DisplayName == "Boltgun").Weapons.Single().Stats.Single(x => x.Id == "AP").Value);
        Assert.Equal("5", marines.Weapons.Single(x => x.DisplayName == "Plague knives").Weapons.Single().Stats.Single(x => x.Id == "S").Value);
        Assert.Contains(typhus.UnitAbilities, x => x.Title == "Strategic Commander");
        Assert.Contains(typhus.UnitAbilities, x => x.Title == "Eater Plague" && x.Text.Contains("D3+3 mortal wounds"));
        Assert.Contains("cannot be greater than 12", roster.ArmyRules.Single().Text);
        Assert.Contains("Benefit of Cover", roster.ArmyRules.Single().Text);
    }

    [Fact]
    public void Does_not_apply_death_guard_overrides_to_other_factions()
    {
        var roster = new FactionRoster { Name = "Orks" };
        var unit = new Unit { DisplayName = "Plague Marines" };
        unit.Weapons.Add(new WeaponSet
        {
            Id = "BOLTGUN",
            DisplayName = "Boltgun",
            Weapons = [new Weapon
            {
                Id = "boltgun",
                DisplayName = "Boltgun",
                Stats = [new Characteristic { Id = "S", Value = "4" }]
            }]
        });
        roster.Units.Add(unit);

        var applied = OfficialDeathGuardRulesApplier.Apply(roster, []);

        Assert.Equal(0, applied);
        Assert.Equal("4", unit.Weapons.Single().Weapons.Single().Stats.Single().Value);
    }
}
