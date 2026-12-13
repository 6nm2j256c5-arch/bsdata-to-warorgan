using System.Text.Json;
using WarOrgan.Model.UserData;

namespace Converter.Tests;

/// <summary>Backward-compatibility contract for saved roster model wargear.</summary>
public class SavedWargearCompatibilityTests
{
    [Fact]
    public void Legacy_saved_model_wargear_deserializes_and_round_trips()
    {
        const string legacy = """
            {
              "ModelCount": 2,
              "ModelName": "Chaos Rhino",
              "Wargear": ["combi-bolter", "combi-bolter", "armoured tracks"]
            }
            """;

        var model = JsonSerializer.Deserialize<ModelWargearRef>(legacy);

        Assert.NotNull(model);
        Assert.Equal(2, model.ModelCount);
        Assert.Equal("Chaos Rhino", model.ModelName);
        Assert.Equal(["combi-bolter", "combi-bolter", "armoured tracks"], model.Wargear);
        Assert.Null(model.WargearSetIndex);
        Assert.Empty(model.OptionSelections);

        var savedAgain = JsonSerializer.Deserialize<ModelWargearRef>(JsonSerializer.Serialize(model));
        Assert.NotNull(savedAgain);
        Assert.Equal(model.Wargear, savedAgain.Wargear);
        Assert.Null(savedAgain.WargearSetIndex);
        Assert.Empty(savedAgain.OptionSelections);
    }

    [Fact]
    public void Slot_aware_selections_preserve_duplicate_items_as_separate_applications()
    {
        var model = new ModelWargearRef
        {
            ModelCount = 1,
            ModelName = "Chaos Rhino",
            Wargear = ["combi-bolter", "combi-bolter"],
            WargearSetIndex = 0,
            OptionSelections =
            [
                // The first Rhino slot's Combi-bolter is choice 0 (Combi-weapon is choice 1).
                new ModelWargearOptionRef { OptionIndex = 0, ChoiceIndex = 0, Items = ["combi-bolter"] },
                // The second Rhino slot contains only Combi-bolter, also choice 0.
                new ModelWargearOptionRef { OptionIndex = 1, ChoiceIndex = 0, Items = ["combi-bolter"] }
            ]
        };

        var json = JsonSerializer.Serialize(model);
        var restored = JsonSerializer.Deserialize<ModelWargearRef>(json);

        Assert.NotNull(restored);
        Assert.Equal(0, restored.WargearSetIndex);
        Assert.Equal(2, restored.OptionSelections.Count);
        Assert.Equal([0, 1], restored.OptionSelections.Select(x => x.OptionIndex));
        Assert.Equal([0, 0], restored.OptionSelections.Select(x => x.ChoiceIndex));
        Assert.Equal(["combi-bolter", "combi-bolter"], restored.OptionSelections.SelectMany(x => x.Items));
        Assert.Equal(["combi-bolter", "combi-bolter"], restored.Wargear);
    }
}
