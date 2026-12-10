using WarOrgan.Model.Unit;
using WarOrganConverter.Emit;

namespace Converter.Tests;

public class StatlineNormalizerTests
{
    private static StatLine Stats(params (string Id, string Value)[] values) =>
        new() { StatName = "Test", Stats = values.Select(x => new Characteristic { Id = x.Id, Value = x.Value }).ToList() };

    private static string? Value(StatLine line, string id) => line.Stats.Single(s => s.Id == id).Value;

    [Fact]
    public void Conditional_leader_only_fnp_is_not_reported_as_a_unit_stat()
    {
        var line = Stats(("M", "5\""), ("T", "7"), ("Sv", "2+"), ("W", "4"), ("LD", "6+"), ("OC", "1"), ("InSv", "4+"), ("FNP", "4+"));
        var unit = new Unit
        {
            DisplayName = "Deathshroud Terminators",
            StatLines = [line],
            UnitAbilities =
            [
                new UnitInfoSection { Title = "Invulnerable Save", Text = "Models in this unit have a 4+ invulnerable save." },
                new UnitInfoSection { Title = "Silent Bodyguard", Text = "While a Character model is leading this unit, that Character model has the Feel No Pain 4+ ability." }
            ]
        };

        StatlineNormalizer.Normalize([unit]);

        Assert.Equal("4+", Value(line, "InSv"));
        Assert.Equal("—", Value(line, "FNP"));
    }

    [Fact]
    public void Universal_saves_are_extracted_and_missing_fields_are_explicit()
    {
        var line = Stats(("M", "5\""), ("T", "4"), ("Sv", "7+"), ("W", "1"), ("LD", "8+"), ("OC", "1"));
        var unit = new Unit
        {
            DisplayName = "Poxwalkers",
            StatLines = [line],
            UnitAbilities =
            [
                new UnitInfoSection { Title = "Invulnerable Save", Text = "This model has a 5+ invulnerable save." },
                new UnitInfoSection { Title = "Feel No Pain", Text = "Models in this unit have the Feel No Pain 5+ ability." }
            ]
        };

        StatlineNormalizer.Normalize([unit]);

        Assert.Equal("5+", Value(line, "InSv"));
        Assert.Equal("5+", Value(line, "FNP"));
        Assert.Equal(["M", "T", "W", "InSv", "Sv", "LD", "OC", "FNP"], line.Stats.Select(s => s.Id));
    }

    [Fact]
    public void Units_without_these_saves_still_receive_displayable_placeholder_fields()
    {
        var line = Stats(("M", "6\""), ("T", "5"), ("Sv", "3+"), ("W", "5"), ("LD", "6+"), ("OC", "1"));
        var unit = new Unit { DisplayName = "Test unit", StatLines = [line] };

        StatlineNormalizer.Normalize([unit]);

        Assert.Equal("—", Value(line, "InSv"));
        Assert.Equal("—", Value(line, "FNP"));
        Assert.Equal(["M", "T", "W", "InSv", "Sv", "LD", "OC", "FNP"], line.Stats.Select(s => s.Id));
    }
    [Fact]
    public void Model_specific_saves_are_not_copied_to_every_profile_in_a_multi_model_unit()
    {
        var champion = Stats(("M", "5\""), ("T", "5"), ("Sv", "3+"), ("W", "4"), ("LD", "6+"), ("OC", "1"));
        var trooper = Stats(("M", "5\""), ("T", "5"), ("Sv", "3+"), ("W", "2"), ("LD", "6+"), ("OC", "1"));
        var unit = new Unit
        {
            DisplayName = "Mixed unit",
            StatLines = [champion, trooper],
            UnitAbilities = [new UnitInfoSection { Title = "Invulnerable Save", Text = "This model has a 4+ invulnerable save." }]
        };

        StatlineNormalizer.Normalize([unit]);

        Assert.Equal("—", Value(champion, "InSv"));
        Assert.Equal("—", Value(trooper, "InSv"));
    }

}
