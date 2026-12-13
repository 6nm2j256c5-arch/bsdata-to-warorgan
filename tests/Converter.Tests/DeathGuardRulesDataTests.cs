using WarOrgan.Model.DataSet;
using WarOrgan.Model.Faction;
using WarOrgan.Data.BuildDataset.Utils;
using WarOrganConverter.Emit;

namespace Converter.Tests;

public class DeathGuardRulesDataTests
{
    [Fact]
    public void Current_secondary_mission_deck_loads_all_18_unique_cards_once_for_both_sides()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "mission-deck-2026-27.json");
        var missions = SecondaryMissionDeckLoader.Load(path);

        Assert.Equal(18, missions.Count);
        Assert.Equal(18, missions.Select(x => x.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(4, missions.Count(x => x.FixedEligible));
        Assert.All(missions, x => Assert.True(x.TacticalEligible && x.AttackerEligible && x.DefenderEligible));
        Assert.All(missions, x =>
        {
            Assert.False(string.IsNullOrWhiteSpace(x.Description));
            Assert.False(string.IsNullOrWhiteSpace(x.Scoring));
            Assert.Equal("2026-27", x.SourceVersion);
            Assert.Null(x.CardImageUrl); // No stable card image URLs were verified.
        });
        Assert.Contains(missions, x => x.Name == "Plunder" && x.ObjectiveActions.Count == 1 && x.WhenDrawn is not null);
        Assert.Contains(missions, x => x.Name == "Cleanse" && x.ObjectiveActions.Count == 1);
    }


    [Fact]
    public void Dataset_builder_embeds_the_mission_deck_and_sets_the_feature_flag()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "mission-deck-2026-27.json");
        var db = Fixtures.Db(("Game.json", Fixtures.GameSystem), ("Orks.json", Fixtures.Orks));
        var settings = new BuildSettings(
            "Test Dataset", new Version(1, 0, 0, 0),
            Path.Combine(Path.GetTempPath(), "warorgan-mission-test", Guid.NewGuid().ToString("N")),
            ["Orks"], SecondaryMissionsPath: path, IncludeExtendedFeatureFlags: true);

        var model = DatasetBuilder.Build(db, settings, new BuildReport());

        Assert.True(model.Definition.Features.HasFlag(DataSetFeatures.SecondaryMissions));
        Assert.Equal(18, model.Definition.SecondaryMissions.Count);
        Assert.Equal(18, model.Definition.SecondaryMissions.Select(x => x.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        DatasetBuilder.Validate(model);
    }

    [Fact]
    public void All_nine_death_guard_detachments_have_stable_valid_unique_ui_accent_colours()
    {
        Assert.Equal(9, DetachmentAccentPalette.Colors.Count);
        Assert.Equal(9, DetachmentAccentPalette.Colors.Values.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(DetachmentAccentPalette.Colors.Values, c => Assert.Matches("^#[0-9A-Fa-f]{6}$", c));

        var detachments = DetachmentAccentPalette.Colors.Keys.Select(name => new Detachment { Name = name }).ToList();
        DetachmentAccentPalette.Apply(detachments);
        Assert.All(detachments, d => Assert.Equal(DetachmentAccentPalette.Colors[d.Name], d.Color));
    }

    [Fact]
    public void Extended_category_overrides_route_units_without_changing_game_keywords()
    {
        var deathGuard = new FactionRoster
        {
            Name = "Death Guard",
            Units =
            [
                new WarOrgan.Model.Unit.Unit { Id = "MORTARION", DisplayName = "Mortarion", Keywords = ["Character", "Epic Hero"] },
                new WarOrgan.Model.Unit.Unit { Id = "TYPHUS", DisplayName = "Typhus", Keywords = ["Character", "Epic Hero"] },
                new WarOrgan.Model.Unit.Unit { Id = "CHAOS SPAWN", DisplayName = "Chaos Spawn", Keywords = ["Beast"] },
                new WarOrgan.Model.Unit.Unit { Id = "CHAOS RHINO", DisplayName = "Chaos Rhino", Keywords = ["Vehicle", "Dedicated Transport"] },
            ]
        };
        var knights = new FactionRoster
        {
            Name = "Death Guard",
            Units =
            [
                new WarOrgan.Model.Unit.Unit
                {
                    Id = "KNIGHT DESPOILER",
                    DisplayName = "Knight Despoiler",
                    Keywords = ["Character", "Vehicle"],
                    FactionKeywords = ["Chaos Knights"]
                }
            ]
        };
        var allyEntries = new List<FactionRosterEntry>
        {
            new(knights, _ => "Chaos Knights.json")
        };

        DatasetBuilder.ApplyDeathGuardCategoryOverrides([deathGuard], allyEntries);

        Assert.Equal(
            ["Epic Hero", "Epic Hero", "Beast", "Dedicated Transport"],
            deathGuard.Units.Select(unit => unit.CategoryOverride));
        var knight = Assert.Single(knights.Units);
        Assert.Equal("Allied Chaos Knights", knight.CategoryOverride);
        Assert.Equal(["Character", "Vehicle"], knight.Keywords);
        Assert.Equal(["Chaos Knights"], knight.FactionKeywords);
    }

    [Fact]
    public void Poxwalker_limit_is_three_by_default_and_six_in_shamblerot_vectorium()
    {
        var roster = new FactionRoster { Name = "Death Guard" };
        roster.Units.Add(new WarOrgan.Model.Unit.Unit { Id = "POXWALKERS", DisplayName = "Poxwalkers" });
        roster.Detachments.Add(new Detachment { Name = "Shamblerot Vectorium" });

        DatasetBuilder.ApplyDeathGuardArmyListLimits(roster);

        var normal = Assert.Single(roster.ArmyListLimits);
        Assert.Equal(("POXWALKERS", 3), (normal.UnitId, normal.MaxUnits));
        var overrideLimit = Assert.Single(roster.Detachments.Single().ArmyListLimits);
        Assert.Equal(("POXWALKERS", 6), (overrideLimit.UnitId, overrideLimit.MaxUnits));
    }
}
