using WarOrgan.Model.Unit;
using WarOrganConverter.Emit;

namespace Converter.Tests;

public class StatlineNormalizerTests
{
    private static StatLine Stats(params (string Id, string Value)[] values) =>
        new()
        {
            StatName = "Test",
            Stats = values.Select(x => new Characteristic { Id = x.Id, Value = x.Value }).ToList()
        };

    private static string? Value(StatLine line, string id) =>
        line.Stats.FirstOrDefault(s => s.Id == id)?.Value;

    [Fact]
    public void Legacy_InSv_is_migrated_to_the_standard_WarOrgan_Inv_identifier()
    {
        var line = Stats(
            ("M", "5"), ("T", "7"), ("Sv", "2+"), ("W", "4"),
            ("LD", "6+"), ("OC", "1"), ("InSv", "4+"), ("FNP", "—"));
        var unit = new Unit { DisplayName = "Test", StatLines = [line] };

        StatlineNormalizer.Normalize([unit]);

        Assert.Equal("4+", Value(line, "Inv"));
        Assert.Contains("Invulnerable Save", unit.CoreAbilities);
        Assert.Contains(unit.UnitAbilities, section =>
            section.Title == "Invulnerable Save" && section.Text!.Contains("4+ invulnerable save"));
        Assert.Equal(
            ["M", "T", "Sv", "Inv", "W", "LD", "OC"],
            line.Stats.Select(s => s.Id));
        Assert.DoesNotContain(line.Stats, s => s.Id is "InSv" or "FNP");
    }

    [Fact]
    public void Inv_from_the_model_profile_adds_the_standard_Invulnerable_Save_CoreAbility()
    {
        var line = Stats(
            ("M", "10"), ("T", "12"), ("Sv", "2+"), ("Inv", "4+"),
            ("W", "16"), ("LD", "5+"), ("OC", "6"));
        var unit = new Unit { DisplayName = "Mortarion", StatLines = [line] };

        StatlineNormalizer.Normalize([unit]);

        Assert.Contains("Invulnerable Save", unit.CoreAbilities);
        Assert.Contains(unit.UnitAbilities, section => section.Title == "Invulnerable Save");
    }

    [Fact]
    public void FNP_remains_a_CoreAbility_and_is_not_written_as_a_statline_cell()
    {
        var line = Stats(
            ("M", "10"), ("T", "12"), ("Sv", "2+"), ("W", "16"),
            ("LD", "5+"), ("OC", "6"));
        var unit = new Unit
        {
            DisplayName = "Mortarion",
            StatLines = [line],
            CoreAbilities = ["Feel No Pain 5+", "Invulnerable Save"]
        };

        StatlineNormalizer.Normalize([unit]);

        Assert.Contains("Feel No Pain 5+", unit.CoreAbilities);
        Assert.DoesNotContain(line.Stats, s => s.Id == "FNP");
        Assert.DoesNotContain(line.Stats, s => s.Id == "InSv");
    }

    [Fact]
    public void Unit_wide_invulnerable_save_text_is_written_as_Inv()
    {
        var line = Stats(
            ("M", "5"), ("T", "7"), ("Sv", "2+"), ("W", "4"),
            ("LD", "6+"), ("OC", "1"));
        var unit = new Unit
        {
            DisplayName = "Test unit",
            StatLines = [line],
            UnitAbilities =
            [
                new UnitInfoSection
                {
                    Title = "Invulnerable Save",
                    Text = "Models in this unit have a 4+ invulnerable save."
                }
            ]
        };

        StatlineNormalizer.Normalize([unit]);

        Assert.Equal("4+", Value(line, "Inv"));
        Assert.DoesNotContain(line.Stats, s => s.Id == "InSv");
    }

    [Fact]
    public void Missing_defensive_characteristics_are_not_fabricated()
    {
        var line = Stats(
            ("M", "6"), ("T", "5"), ("Sv", "3+"), ("W", "5"),
            ("LD", "6+"), ("OC", "1"));
        var unit = new Unit { DisplayName = "Test unit", StatLines = [line] };

        StatlineNormalizer.Normalize([unit]);

        Assert.DoesNotContain(line.Stats, s => s.Id is "Inv" or "InSv" or "FNP");
        Assert.Equal(["M", "T", "Sv", "W", "LD", "OC"], line.Stats.Select(s => s.Id));
    }

    [Fact]
    public void Conditional_leader_only_FNP_is_not_added_as_a_unit_stat()
    {
        var line = Stats(
            ("M", "5"), ("T", "7"), ("Sv", "2+"), ("W", "4"),
            ("LD", "6+"), ("OC", "1"), ("InSv", "4+"), ("FNP", "4+"));
        var unit = new Unit
        {
            DisplayName = "Deathshroud Terminators",
            StatLines = [line],
            UnitAbilities =
            [
                new UnitInfoSection
                {
                    Title = "Invulnerable Save",
                    Text = "Models in this unit have a 4+ invulnerable save."
                },
                new UnitInfoSection
                {
                    Title = "Silent Bodyguard",
                    Text = "While a Character model is leading this unit, that Character model has the Feel No Pain 4+ ability."
                }
            ]
        };

        StatlineNormalizer.Normalize([unit]);

        Assert.Equal("4+", Value(line, "Inv"));
        Assert.DoesNotContain(line.Stats, s => s.Id == "FNP");
    }


    [Fact]
    public void Inv_and_FNP_are_preserved_as_the_two_sources_for_one_defensive_row()
    {
        var line = Stats(
            ("M", "10"), ("T", "12"), ("Sv", "2+"), ("InSv", "4+"), ("FNP", "5+"),
            ("W", "16"), ("LD", "5+"), ("OC", "6"));
        var unit = new Unit
        {
            DisplayName = "Mortarion",
            StatLines = [line],
            CoreAbilities = ["Invulnerable Save", "Feel No Pain 5+"]
        };

        StatlineNormalizer.Normalize([unit]);

        Assert.Equal("4+", Value(line, "Inv"));
        Assert.Contains("Feel No Pain 5+", unit.CoreAbilities);
        Assert.DoesNotContain(line.Stats, s => s.Id is "InSv" or "FNP");
        Assert.Equal(["M", "T", "Sv", "Inv", "W", "LD", "OC"], line.Stats.Select(s => s.Id));
    }

    [Fact]
    public void Model_specific_invulnerable_save_is_not_copied_to_every_profile_in_a_multi_model_unit()
    {
        var champion = Stats(
            ("M", "5"), ("T", "5"), ("Sv", "3+"), ("W", "4"),
            ("LD", "6+"), ("OC", "1"));
        var trooper = Stats(
            ("M", "5"), ("T", "5"), ("Sv", "3+"), ("W", "2"),
            ("LD", "6+"), ("OC", "1"));
        var unit = new Unit
        {
            DisplayName = "Mixed unit",
            StatLines = [champion, trooper],
            UnitAbilities =
            [
                new UnitInfoSection
                {
                    Title = "Invulnerable Save",
                    Text = "This model has a 4+ invulnerable save."
                }
            ]
        };

        StatlineNormalizer.Normalize([unit]);

        Assert.DoesNotContain(champion.Stats, s => s.Id == "Inv");
        Assert.DoesNotContain(trooper.Stats, s => s.Id == "Inv");
    }
}
