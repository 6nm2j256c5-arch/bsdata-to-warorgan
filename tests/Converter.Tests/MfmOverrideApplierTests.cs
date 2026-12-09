using WarOrgan.Model.Faction;
using WarOrgan.Model.Unit;
using WarOrgan.Model.Unit.Wargear;
using WarOrganConverter.Emit;

namespace Converter.Tests;

public class MfmOverrideApplierTests
{
    [Fact]
    public void Mfm_overrides_update_points_enhancements_and_charge_identical_weapons_per_slot()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """
                {
                  "Source": "test MFM",
                  "Updated": "2026-12-09",
                  "Factions": [{
                    "Name": "Death Guard",
                    "IncludeDetachmentInStratagemCategory": true,
                    "ArmyRules": [{ "Name": "Nurgle's Gift (Aura)", "TextReplacements": [{ "Find": "old army rule", "Replace": "updated army rule" }] }],
                    "UnitAbilities": [{ "Unit": "Defiler", "Name": "Damaged", "TextReplacements": [{ "Find": "old ability", "Replace": "updated ability" }] }],
                    "Keywords": [{ "Unit": "Defiler", "Add": ["FRAME"] }],
                    "WeaponProfiles": [{ "Unit": "Defiler", "Weapon": "Heavy missile launcher - krak", "Stat": "A", "Value": "D6+3" }],
                    "RemoveEnhancements": [{ "Detachment": "Champions of Contagion", "Name": "Old Enhancement" }],
                    "UnitPoints": [{
                      "Unit": "Defiler",
                      "Points": [{ "ModelCount": 1, "Cost": 300 }]
                    }],
                    "Enhancements": [{
                      "Detachment": "Champions of Contagion",
                      "Name": "Cornucophagus",
                      "Cost": 20,
                      "TextReplacements": [{ "Find": "old description", "Replace": "updated enhancement" }]
                    }, {
                      "Detachment": "Tallyband Summoners",
                      "Name": "Beckoning Blight",
                      "TextReplacements": [{ "Find": "instead of more than 8\"", "Replace": "instead of more than 6\"" }]
                    }],
                    "Wargear": [
                      { "Unit": "Defiler", "Slot": "heavy missile launcher", "Weapon": "Hades Lascannon", "Cost": 10 },
                      { "Unit": "Defiler", "Slot": "heavy baleflamer", "Weapon": "Hades Lascannon", "Cost": 10 }
                    ]
                  }]
                }
                """);

            var defiler = new Unit
            {
                DisplayName = "Defiler",
                Keywords = ["Vehicle"],
                UnitAbilities = [new UnitInfoSection { Title = "Damaged", Text = "old ability" }],
                Weapons =
                [
                    new WeaponSet
                    {
                        Weapons =
                        [
                            new Weapon
                            {
                                Id = "heavy missile launcher - krak",
                                DisplayName = "➤ Heavy missile launcher - krak",
                                Stats = [new Characteristic { Id = "A", Value = "2" }]
                            }
                        ]
                    }
                ]
            };
            defiler.UnitComposition.ModelCompositions.Add(new ModelComposition
            {
                ModelName = "Defiler",
                Wargear =
                [
                    new ModelWargear
                    {
                        Options =
                        [
                            new WargearOption
                            {
                                Replaces = ["heavy missile launcher"],
                                Options = [new WargearChoice { Items = ["hades lascannon"] }]
                            },
                            new WargearOption
                            {
                                Replaces = ["heavy baleflamer"],
                                Options = [new WargearChoice { Items = ["hades lascannon"] }]
                            }
                        ]
                    }
                ]
            });

            var roster = new FactionRoster
            {
                Name = "Death Guard",
                Units = [defiler],
                ArmyRules = [new UnitInfoSection { Title = "Nurgle's Gift (Aura)", Text = "old army rule" }],
                Detachments =
                [
                    new Detachment
                    {
                        Name = "Champions of Contagion",
                        Enhancements =
                        [
                            new Enhancement { Name = "Cornucophagus", Cost = 35, Description = "old description" },
                            new Enhancement { Name = "Old Enhancement", Cost = 5 }
                        ],
                        Stratagems = [new Stratagem { Name = "Test Stratagem", Category = "Battle Tactic Stratagem", CPCost = 1 }]
                    },
                    new Detachment
                    {
                        Name = "Tallyband Summoners",
                        Enhancements = [new Enhancement { Name = "Beckoning Blight", Cost = 50, Description = "deep strike instead of more than 8\" horizontally away" }]
                    }
                ]
            };
            var report = new BuildReport();

            MfmOverrideApplier.Apply([roster], path, report);

            Assert.Equal(300, Assert.Single(defiler.Points).Cost);
            Assert.Equal(20, Assert.Single(roster.Detachments.Single().Enhancements).Cost);
            Assert.Equal("updated enhancement", Assert.Single(roster.Detachments.Single().Enhancements).Description);
            var beckoning = Assert.Single(roster.Detachments.Single(d => d.Name == "Tallyband Summoners").Enhancements);
            Assert.Equal(50, beckoning.Cost);
            Assert.Contains("instead of more than 6\"", beckoning.Description);
            Assert.Equal("Champions of Contagion — Battle Tactic Stratagem", Assert.Single(roster.Detachments.Single().Stratagems).Category);
            Assert.Equal("updated army rule", Assert.Single(roster.ArmyRules).Text);
            Assert.Equal("updated ability", Assert.Single(defiler.UnitAbilities).Text);
            Assert.Contains("FRAME", defiler.Keywords);
            Assert.Equal("D6+3", Assert.Single(defiler.Weapons.Single().Weapons.Single().Stats).Value);

            var definitions = defiler.UnitComposition.WargearDefinitions;
            Assert.Equal(2, definitions.Count);
            Assert.All(definitions, d =>
            {
                Assert.Equal(10, d.Cost);
                Assert.Equal(["hades lascannon"], d.GrantsWeapons);
            });
            Assert.Equal(2, definitions.Select(d => d.Key).Distinct().Count());

            var selectedKeys = defiler.UnitComposition.ModelCompositions.Single().Wargear.Single()
                .Options.SelectMany(o => o.Options).SelectMany(c => c.Items).ToList();
            Assert.Equal(2, selectedKeys.Count);
            Assert.Equal(2, selectedKeys.Distinct().Count());
            Assert.Equal(20, selectedKeys.Sum(k => definitions.Single(d => d.Key == k).Cost!.Value));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
