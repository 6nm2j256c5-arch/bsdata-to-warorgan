using WarOrgan.Model.DataSet;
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
        string? stratagemPath = null;
        try
        {
            File.WriteAllText(path, """
                {
                  "Source": "test MFM",
                  "Updated": "2026-12-09",
                  "PointsValidation": "verified-official-mfm",
                  "PricingValidation": "verified-official-mfm",
                  "Factions": [{
                    "Name": "Death Guard",
                    "ArmyRules": [{ "Name": "Nurgle's Gift (Aura)", "TextReplacements": [{ "Find": "old army rule", "Replace": "updated army rule" }] }],
                    "UnitAbilities": [{ "Unit": "Defiler", "Name": "Damaged", "TextReplacements": [{ "Find": "old ability", "Replace": "updated ability" }] }],
                    "Keywords": [{ "Unit": "Defiler", "Add": ["FRAME"] }],
                    "WeaponProfiles": [{ "Unit": "Defiler", "Weapon": "Heavy missile launcher - krak", "Stat": "A", "Value": "D6+3" }],
                    "RemoveEnhancements": [{ "Detachment": "Champions of Contagion", "Name": "Old Enhancement" }],
                    "UnitPoints": [{
                      "Unit": "Defiler",
                      "Points": [{ "ModelCount": 1, "Cost": 300 }]
                    }],
                    "DetachmentPoints": [{ "Detachment": "Champions of Contagion", "Cost": 2 }],
                    "Enhancements": [{
                      "Detachment": "Champions of Contagion",
                      "Name": "Cornucophagus",
                      "Cost": 20,
                      "TextReplacements": [{ "Find": "old description", "Replace": "updated enhancement" }]
                    }, {
                      "Detachment": "Tallyband Summoners",
                      "Name": "Beckoning Blight",
                      "Text": "corrected Beckoning Blight wording"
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
                        Enhancements = [new Enhancement { Name = "Beckoning Blight", Cost = 50, Description = "old Beckoning Blight wording" }]
                    }
                ]
            };
            var report = new BuildReport();

            MfmOverrideApplier.Apply([roster], path, report);

            stratagemPath = Path.GetTempFileName();
            File.WriteAllText(stratagemPath, """
                {
                  "Factions": [{
                    "Name": "Death Guard",
                    "IncludeDetachmentInStratagemCategory": true,
                    "RenameStratagems": [{ "Detachment": "Champions of Contagion", "From": "Test Stratagem", "To": "Renamed Test Stratagem" }],
                    "Stratagems": [{
                      "Detachment": "Champions of Contagion",
                      "Name": "Official Test Stratagem",
                      "Category": "Strategic Ploy Stratagem",
                      "CPCost": 1,
                      "Phase": "Shooting phase",
                      "When": "Your Shooting phase, after this unit is selected to shoot.",
                      "Target": "That unit.",
                      "Effect": "The unit can re-roll Hit rolls of 1.",
                      "Restrictions": "Once per phase.",
                      "Options": [{ "Title": "Enhanced", "Text": "Add one extra effect.", "CPCost": 2 }]
                    }]
                  }]
                }
                """);
            MfmOverrideApplier.ApplyStratagems([roster], stratagemPath, report);
            File.Delete(stratagemPath);

            Assert.Equal(300, Assert.Single(defiler.Points).Cost);
            Assert.Equal(2, roster.Detachments.Single(d => d.Name == "Champions of Contagion").Cost);
            Assert.Equal(20, Assert.Single(roster.Detachments.Single(d => d.Name == "Champions of Contagion").Enhancements).Cost);
            Assert.Equal("updated enhancement", Assert.Single(roster.Detachments.Single(d => d.Name == "Champions of Contagion").Enhancements).Description);
            var beckoning = Assert.Single(roster.Detachments.Single(d => d.Name == "Tallyband Summoners").Enhancements);
            Assert.Equal(50, beckoning.Cost);
            Assert.Equal("corrected Beckoning Blight wording", beckoning.Description);
            Assert.Contains(roster.Detachments.Single(d => d.Name == "Champions of Contagion").Stratagems, s => s.Name == "Renamed Test Stratagem");
            var importedStratagem = roster.Detachments.Single(d => d.Name == "Champions of Contagion").Stratagems.Single(s => s.Name == "Official Test Stratagem");
            Assert.Equal("Champions of Contagion — Strategic Ploy Stratagem", importedStratagem.Category);
            Assert.Equal("Shooting phase", importedStratagem.Phase);
            Assert.Equal("Your Shooting phase, after this unit is selected to shoot.", importedStratagem.When);
            Assert.Equal("That unit.", importedStratagem.Target);
            Assert.Equal("The unit can re-roll Hit rolls of 1.", importedStratagem.Effect);
            Assert.Equal("Once per phase.", importedStratagem.Restrictions);
            Assert.Equal(2, Assert.Single(importedStratagem.Options!).CPCost);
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
            if (stratagemPath is not null && File.Exists(stratagemPath)) File.Delete(stratagemPath);
        }
    }
    [Fact]
    public void Official_death_guard_errata_updates_rules_datasheets_and_detachment_enhancements()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """
                {
                  "PointsValidation": "verified-official-mfm",
                  "PricingValidation": "verified-official-mfm",
                  "Factions": [{
                    "Name": "Death Guard",
                    "ArmyRules": [{
                      "Name": "Nurgle's Gift (Aura)",
                      "TextReplacements": [
                        { "Find": "3rd Battle Round Onwards: Contagion Range = 9\"", "Replace": "3rd Battle Round Onwards: Contagion Range = 9\"\nContagion Range cannot be greater than 12\" after modifiers." },
                        { "Find": "Each time a model in this unit makes an attack, subtract 1 from the Hit roll.", "Replace": "Each time a model in this unit makes a melee attack, subtract 1 from the Hit roll." }
                      ]
                    }],
                    "UnitAbilities": [
                      { "Unit": "Typhus", "Name": "Eater Plague (Psychic)", "TextReplacements": [{ "Find": "not within 12\" of this Psyker and roll one D6", "Replace": "not within 12\" of this Psyker) and roll one D6" }] },
                      { "Unit": "Deathshroud Terminators", "Name": "Death Approaches", "TextReplacements": [{ "Find": "more than 9\" horizontally away from any other enemy units", "Replace": "more than 8\" horizontally away from all other enemy units" }] }
                    ],
                    "WeaponProfiles": [
                      { "Unit": "Defiler", "Weapon": "Heavy missile launcher - krak", "Stat": "A", "Value": "D6+3" },
                      { "Unit": "Chaos Predator Destructor", "Weapon": "Predator autocannon", "Stat": "S", "Value": "9" }
                    ],
                    "Keywords": [{ "Unit": "Chaos Land Raider", "Add": ["Frame"] }],
                    "Enhancements": [
                      { "Detachment": "Paragons of Putrescence", "Name": "Rejuvenating Swarm", "Cost": 30, "TextReplacements": [{ "Find": "with a S greater than this unit’s T", "Replace": "with a Strength greater than this unit’s Toughness" }] },
                      { "Detachment": "Paragons of Putrescence", "Name": "Host of the Hybridised Pox", "Cost": 25, "TextReplacements": [{ "Find": "one of the Plague listed", "Replace": "one of the Plagues listed" }] },
                      { "Detachment": "Tallyband Summoners", "Name": "Beckoning Blight", "TextReplacements": [{ "Find": "instead of more than 8\"", "Replace": "instead of more than 6\"" }] }
                    ],
                    "RemoveEnhancements": [
                      { "Detachment": "Flyblown Host", "Name": "Droning Chorus" },
                      { "Detachment": "Flyblown Host", "Name": "Rejuvenating Swarm" }
                    ]
                  }]
                }
                """);

            var defiler = new Unit
            {
                DisplayName = "Defiler",
                Weapons = [new WeaponSet { Weapons = [new Weapon {
                    DisplayName = "➤ Heavy missile launcher - krak",
                    Stats = [new Characteristic { Id = "A", Value = "2" }]
                }]}]
            };
            var predator = new Unit
            {
                DisplayName = "Chaos Predator Destructor",
                Weapons = [new WeaponSet { Weapons = [new Weapon {
                    DisplayName = "Predator autocannon",
                    Stats = [new Characteristic { Id = "S", Value = "8" }]
                }]}]
            };
            var landRaider = new Unit { DisplayName = "Chaos Land Raider", Keywords = ["Vehicle"] };
            var typhus = new Unit
            {
                DisplayName = "Typhus",
                UnitAbilities = [new UnitInfoSection { Title = "Eater Plague (Psychic)", Text = "not within 12\" of this Psyker and roll one D6" }]
            };
            var deathshroud = new Unit
            {
                DisplayName = "Deathshroud Terminators",
                UnitAbilities = [new UnitInfoSection { Title = "Death Approaches", Text = "more than 9\" horizontally away from any other enemy units" }]
            };
            var roster = new FactionRoster
            {
                Name = "Death Guard",
                Units = [defiler, predator, landRaider, typhus, deathshroud],
                ArmyRules = [new UnitInfoSection { Title = "Nurgle's Gift (Aura)", Text = "3rd Battle Round Onwards: Contagion Range = 9\"\nEach time a model in this unit makes an attack, subtract 1 from the Hit roll." }],
                Detachments =
                [
                    new Detachment { Name = "Flyblown Host", Enhancements = [
                        new Enhancement { Name = "Droning Chorus", Cost = 15 },
                        new Enhancement { Name = "Rejuvenating Swarm", Cost = 10 }
                    ]},
                    new Detachment { Name = "Paragons of Putrescence", Enhancements = [
                        new Enhancement { Name = "Rejuvenating Swarm", Cost = 20, Description = "Attacks with a S greater than this unit’s T." },
                        new Enhancement { Name = "Host of the Hybridised Pox", Cost = 40, Description = "Select one of the Plague listed." }
                    ]},
                    new Detachment { Name = "Tallyband Summoners", Enhancements = [
                        new Enhancement { Name = "Beckoning Blight", Cost = 20, Description = "Deep Strike instead of more than 8\"." }
                    ]}
                ]
            };

            var report = new BuildReport();
            MfmOverrideApplier.Apply([roster], path, report);

            Assert.Contains("Contagion Range cannot be greater than 12\" after modifiers.", roster.ArmyRules.Single().Text);
            Assert.Contains("makes a melee attack", roster.ArmyRules.Single().Text);
            Assert.Contains("this Psyker) and roll one D6", typhus.UnitAbilities.Single().Text);
            Assert.Contains("more than 8\" horizontally away from all other enemy units", deathshroud.UnitAbilities.Single().Text);
            Assert.Equal("D6+3", defiler.Weapons.Single().Weapons.Single().Stats.Single().Value);
            Assert.Equal("9", predator.Weapons.Single().Weapons.Single().Stats.Single().Value);
            Assert.Contains("Frame", landRaider.Keywords);
            Assert.Empty(roster.Detachments.Single(d => d.Name == "Flyblown Host").Enhancements);
            var paragons = roster.Detachments.Single(d => d.Name == "Paragons of Putrescence").Enhancements;
            Assert.Equal(30, paragons.Single(e => e.Name == "Rejuvenating Swarm").Cost);
            Assert.Equal(25, paragons.Single(e => e.Name == "Host of the Hybridised Pox").Cost);
            Assert.Contains("Strength greater than this unit’s Toughness", paragons.Single(e => e.Name == "Rejuvenating Swarm").Description);
            Assert.Contains("one of the Plagues listed", paragons.Single(e => e.Name == "Host of the Hybridised Pox").Description);
            Assert.Equal(20, roster.Detachments.Single(d => d.Name == "Tallyband Summoners").Enhancements.Single().Cost);
            Assert.Contains("more than 6\"", roster.Detachments.Single(d => d.Name == "Tallyband Summoners").Enhancements.Single().Description);
            Assert.Empty(report.Warnings);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Pricing_preflight_rejects_a_late_missing_paid_slot_before_any_price_mutation()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """
                {
                  "PointsValidation": "verified-official-mfm",
                  "PricingValidation": "verified-official-mfm",
                  "Factions": [{
                    "Name": "Death Guard",
                    "UnitPoints": [
                      { "Unit": "Plague Marines", "Points": [{ "ModelCount": 7, "Cost": 130 }] }
                    ],
                    "Wargear": [
                      { "Unit": "Foetid Bloat-Drone", "Slot": "missing slot", "Weapon": "Heavy Blight Launcher", "Cost": 15 }
                    ]
                  }]
                }
                """);

            var plagueMarines = new Unit { DisplayName = "Plague Marines" };
            plagueMarines.Points.Add(new PointsDefinition { ModelCount = 7, Cost = 125 });
            var drone = new Unit { DisplayName = "Foetid Bloat-Drone" };
            var roster = new FactionRoster { Name = "Death Guard", Units = [plagueMarines, drone] };
            var report = new BuildReport();

            var error = Assert.Throws<InvalidDataException>(() => MfmOverrideApplier.Apply([roster], path, report));

            Assert.Contains("preflight failed", error.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(125, Assert.Single(plagueMarines.Points).Cost);
            Assert.Empty(drone.UnitComposition.WargearDefinitions);
            Assert.Empty(report.Warnings);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Core_stratagem_overrides_populate_definition_and_enable_feature_flag()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """
                {
                  "CoreStratagems": [{
                    "Name": "Core Test Stratagem",
                    "Category": "Core Stratagem",
                    "CPCost": 1,
                    "Phase": "Movement phase",
                    "When": "Your Movement phase.",
                    "Target": "One unit.",
                    "Effect": "That unit can make a Normal move.",
                    "Restrictions": "Once per phase.",
                    "Options": [{ "Title": "Enhanced", "Text": "Add 1 to the move.", "CPCost": 1 }]
                  }]
                }
                """);

            var definition = new DataSetDefinition();
            var report = new BuildReport();
            MfmOverrideApplier.ApplyCoreStratagems(definition, path, report);

            var stratagem = Assert.Single(definition.CoreStratagems);
            Assert.Equal("Core Test Stratagem", stratagem.Name);
            Assert.Equal("Movement phase", stratagem.Phase);
            Assert.Equal(1, Assert.Single(stratagem.Options!).CPCost);
            Assert.True(definition.Features.HasFlag(DataSetFeatures.Stratagems));
            Assert.Contains(report.Notes, n => n.Contains("Imported 1 core stratagem"));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Statline_value_overrides_fill_missing_values_without_changing_other_stats()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """
                {
                  "PointsValidation": "verified-official-mfm",
                  "PricingValidation": "verified-official-mfm",
                  "Factions": [{
                    "Name": "Adeptus Custodes",
                    "StatlineValues": [{
                      "Unit": "Custodian Guard Sodality",
                      "StatLine": "Custodian Guard (Shield)",
                      "Stat": "Sv",
                      "Value": "2+"
                    }]
                  }]
                }
                """);

            var unit = new Unit
            {
                DisplayName = "Custodian Guard Sodality",
                StatLines =
                [
                    new StatLine
                    {
                        StatName = "Custodian Guard (Shield)",
                        Stats = [new Characteristic { Id = "T", Value = "6" }]
                    }
                ]
            };
            var roster = new FactionRoster { Name = "Adeptus Custodes", Units = [unit] };
            var report = new BuildReport();

            MfmOverrideApplier.Apply([roster], path, report);

            Assert.Equal("2+", unit.StatLines.Single().Stats.Single(s => s.Id == "Sv").Value);
            Assert.Equal("6", unit.StatLines.Single().Stats.Single(s => s.Id == "T").Value);
            Assert.Empty(report.Warnings);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Official_curly_apostrophes_match_ascii_detachment_names()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """
                {
                  "PointsValidation": "verified-official-mfm",
                  "PricingValidation": "verified-official-mfm",
                  "Factions": [{
                    "Name": "Death Guard",
                    "DetachmentPoints": [
                      { "Detachment": "Mortarion’s Hammer", "Cost": 2 }
                    ]
                  }]
                }
                """);

            var roster = new FactionRoster
            {
                Name = "Death Guard",
                Detachments = [new Detachment { Name = "Mortarion's Hammer" }]
            };

            MfmOverrideApplier.Apply([roster], path, new BuildReport());

            Assert.Equal(2, Assert.Single(roster.Detachments).Cost);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Official_upgrade_enhancement_names_match_catalogue_without_upgrade_suffix()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """
                {
                  "PointsValidation": "verified-official-mfm",
                  "PricingValidation": "verified-official-mfm",
                  "Factions": [{
                    "Name": "Death Guard",
                    "Enhancements": [
                      { "Detachment": "Contagion Engines", "Name": "Lancet of the Worldsore (Upgrade)", "Cost": 15 },
                      { "Detachment": "Contagion Engines", "Name": "Parasitic Woe‑reaper (Upgrade)", "Cost": 15 }
                    ]
                  }]
                }
                """);

            var roster = new FactionRoster
            {
                Name = "Death Guard",
                Detachments =
                [
                    new Detachment
                    {
                        Name = "Contagion Engines",
                        Enhancements =
                        [
                            new Enhancement { Name = "Lancet of the Worldsore", Cost = 0 },
                            new Enhancement { Name = "Parasitic Woe-reaper", Cost = 0 }
                        ]
                    }
                ]
            };

            MfmOverrideApplier.Apply([roster], path, new BuildReport());

            var enhancements = roster.Detachments.Single().Enhancements;
            Assert.Equal(15, enhancements.Single(e => e.Name == "Lancet of the Worldsore").Cost);
            Assert.Equal(15, enhancements.Single(e => e.Name == "Parasitic Woe-reaper").Cost);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Mfm_override_rejects_unresolved_mapping_instead_of_silently_publishing_partial_data()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """
                {
                  "PointsValidation": "verified-official-mfm",
                  "PricingValidation": "verified-official-mfm",
                  "Factions": [{
                    "Name": "Death Guard",
                    "Keywords": [{ "Unit": "Defiler", "Add": ["FRAME"] }],
                    "WeaponProfiles": [{
                      "Unit": "Defiler",
                      "Weapon": "Missing weapon profile",
                      "Stat": "S",
                      "Value": "10"
                    }]
                  }]
                }
                """);

            var defiler = new Unit { DisplayName = "Defiler" };
            var roster = new FactionRoster { Name = "Death Guard", Units = [defiler] };
            var report = new BuildReport();

            var error = Assert.Throws<InvalidDataException>(
                () => MfmOverrideApplier.Apply([roster], path, report));

            Assert.Contains("was rejected", error.Message);
            Assert.Contains(report.Warnings, warning => warning.Contains("Missing weapon profile"));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Paid_wargear_pricing_is_generic_for_non_defiler_units_and_each_selected_slot()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """
                {
                  "PointsValidation": "verified-official-mfm",
                  "PricingValidation": "verified-official-mfm",
                  "Factions": [{
                    "Name": "Death Guard",
                    "Wargear": [
                      { "Unit": "Plague Marines", "Slot": "special weapon", "Weapon": "Plague Spewer", "Cost": 10 },
                      { "Unit": "Plague Marines", "Slot": "heavy weapon", "Weapon": "Plague Spewer", "Cost": 10 },
                      { "Unit": "Foetid Bloat-Drone", "Slot": "plaguespitters", "Weapon": "Heavy Blight Launcher", "Cost": 15 }
                    ]
                  }]
                }
                """);

            var plagueMarines = new Unit { DisplayName = "Plague Marines" };
            plagueMarines.UnitComposition.ModelCompositions.Add(new ModelComposition
            {
                ModelName = "Plague Marine",
                Wargear =
                [
                    new ModelWargear
                    {
                        Options =
                        [
                            new WargearOption
                            {
                                Replaces = ["special weapon"],
                                Options = [new WargearChoice { Items = ["plague spewer"] }]
                            },
                            new WargearOption
                            {
                                Replaces = ["heavy weapon"],
                                Options = [new WargearChoice { Items = ["plague spewer"] }]
                            }
                        ]
                    }
                ]
            });
            plagueMarines.UnitComposition.ModelCompositions.Add(new ModelComposition
            {
                ModelName = "Plague Marine (second model)",
                Wargear =
                [
                    new ModelWargear
                    {
                        Options =
                        [
                            new WargearOption
                            {
                                Replaces = ["special weapon"],
                                Options = [new WargearChoice { Items = ["plague spewer"] }]
                            }
                        ]
                    }
                ]
            });

            var drone = new Unit { DisplayName = "Foetid Bloat-Drone" };
            drone.UnitComposition.ModelCompositions.Add(new ModelComposition
            {
                ModelName = "Foetid Bloat-Drone",
                Wargear =
                [
                    new ModelWargear
                    {
                        Options =
                        [
                            new WargearOption
                            {
                                Replaces = ["plaguespitters"],
                                Options = [new WargearChoice { Items = ["heavy blight launcher"] }]
                            }
                        ]
                    }
                ]
            });

            var roster = new FactionRoster { Name = "Death Guard", Units = [plagueMarines, drone] };
            var report = new BuildReport();
            MfmOverrideApplier.Apply([roster], path, report);

            Assert.Empty(report.Warnings);
            var definitions = plagueMarines.UnitComposition.WargearDefinitions;
            Assert.Equal(2, definitions.Count);
            Assert.All(definitions, definition =>
            {
                Assert.Equal(10, definition.Cost);
                Assert.Equal(["plague spewer"], definition.GrantsWeapons);
            });

            var selectedKeys = plagueMarines.UnitComposition.ModelCompositions
                .SelectMany(model => model.Wargear)
                .SelectMany(gear => gear.Options)
                .SelectMany(option => option.Options)
                .SelectMany(choice => choice.Items)
                .ToList();
            Assert.Equal(3, selectedKeys.Count);
            Assert.Equal(2, selectedKeys.Distinct().Count());
            var selectedCost = selectedKeys.Sum(key => definitions.Single(definition => definition.Key == key).Cost!.Value);
            Assert.Equal(30, selectedCost);

            var droneDefinition = Assert.Single(drone.UnitComposition.WargearDefinitions);
            Assert.Equal(15, droneDefinition.Cost);
            Assert.Equal("Heavy Blight Launcher", droneDefinition.DisplayName);
            Assert.Equal(["heavy blight launcher"], droneDefinition.GrantsWeapons);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Chaos_Knights_Despoiler_charges_paid_weapons_per_independent_replacement_slot()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """
                {
                  "PointsValidation": "verified-official-mfm",
                  "PricingValidation": "verified-official-mfm",
                  "Factions": [{
                    "Name": "Chaos Knights",
                    "UnitPoints": [
                      { "Unit": "Knight Despoiler", "Points": [{ "ModelCount": 1, "Cost": 360, "UnitCount": 1 }, { "ModelCount": 1, "Cost": 390, "UnitCount": 2 }] }
                    ],
                    "Wargear": [
                      { "Unit": "Knight Despoiler", "Slot": "reaper chainsword", "Weapon": "Despoiler gatling cannon", "Cost": 25 },
                      { "Unit": "Knight Despoiler", "Slot": "warpstrike claw", "Weapon": "Despoiler gatling cannon", "Cost": 25 },
                      { "Unit": "Knight Despoiler", "Slot": "reaper chainsword", "Weapon": "Despoiler battle cannon", "Cost": 10 },
                      { "Unit": "Knight Despoiler", "Slot": "warpstrike claw", "Weapon": "Despoiler battle cannon", "Cost": 10 }
                    ]
                  }]
                }
                """);

            var despoiler = new Unit { DisplayName = "Knight Despoiler" };
            despoiler.Points.Add(new PointsDefinition { ModelCount = 1, Cost = 365 });
            despoiler.UnitComposition.ModelCompositions.Add(new ModelComposition
            {
                ModelName = "Knight Despoiler",
                Wargear =
                [
                    new ModelWargear
                    {
                        Options =
                        [
                            new WargearOption
                            {
                                Replaces = ["reaper chainsword"],
                                Options =
                                [
                                    new WargearChoice { Items = ["despoiler gatling cannon"] },
                                    new WargearChoice { Items = ["despoiler battle cannon"] }
                                ]
                            },
                            new WargearOption
                            {
                                Replaces = ["warpstrike claw"],
                                Options =
                                [
                                    new WargearChoice { Items = ["despoiler gatling cannon"] },
                                    new WargearChoice { Items = ["despoiler battle cannon"] }
                                ]
                            }
                        ]
                    }
                ]
            });

            var roster = new FactionRoster { Name = "Chaos Knights", Units = [despoiler] };
            var report = new BuildReport();

            MfmOverrideApplier.Apply([roster], path, report);

            Assert.Empty(report.Warnings);
            Assert.Equal(360, despoiler.Points.Single(p => p.UnitCount == 1).Cost);
            Assert.Equal(390, despoiler.Points.Single(p => p.UnitCount == 2).Cost);
            var definitions = despoiler.UnitComposition.WargearDefinitions;
            Assert.Equal(4, definitions.Count);
            Assert.Equal(2, definitions.Count(d => d.Cost == 25));
            Assert.Equal(2, definitions.Count(d => d.Cost == 10));

            var modelGear = Assert.Single(despoiler.UnitComposition.ModelCompositions).Wargear;
            var options = Assert.Single(modelGear).Options;
            Assert.Equal(2, options[0].Options.Count);
            Assert.Equal(2, options[1].Options.Count);

            options[0].Options = [new WargearChoice { Items = ["despoiler gatling cannon::slot:reaper chainsword"] }];
            options[1].Options = [new WargearChoice { Items = ["despoiler gatling cannon::slot:warpstrike claw"] }];
            var selected = options.SelectMany(o => o.Options).SelectMany(choice => choice.Items).ToList();
            Assert.Equal(2, selected.Count);
            Assert.Equal(2, selected.Distinct().Count());
            Assert.Equal(50, selected.Sum(key => definitions.Single(d => d.Key == key).Cost!.Value));

            options[1].Options = [new WargearChoice { Items = ["despoiler battle cannon::slot:warpstrike claw"] }];
            selected = options.SelectMany(o => o.Options).SelectMany(choice => choice.Items).ToList();
            Assert.Equal(35, selected.Sum(key => definitions.Single(d => d.Key == key).Cost!.Value));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Pending_paid_pricing_is_rejected_before_any_roster_mutation()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """
                {
                  "PointsValidation": "verified-official-mfm",
                  "PricingValidation": "pending-official-capture",
                  "Factions": [{
                    "Name": "Death Guard",
                    "Wargear": [
                      { "Unit": "Defiler", "Slot": "heavy missile launcher", "Weapon": "Hades Lascannon", "Cost": 10 }
                    ]
                  }]
                }
                """);

            var defiler = new Unit { DisplayName = "Defiler" };
            var roster = new FactionRoster { Name = "Death Guard", Units = [defiler] };
            var report = new BuildReport();

            Assert.Throws<InvalidDataException>(() => MfmOverrideApplier.Apply([roster], path, report));
            Assert.Empty(defiler.UnitComposition.WargearDefinitions);
        }
        finally
        {
            File.Delete(path);
        }
    }

}
