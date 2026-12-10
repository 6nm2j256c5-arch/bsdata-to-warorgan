using System.Collections;
using System.Reflection;
using WarOrganConverter.Import;

namespace Converter.Tests;

public class WahapediaUnitCompositionImporterTests
{
    private static List<(int Min, int Max, string ModelName)> Parse(string description, bool singleModelType)
    {
        var method = typeof(WahapediaUnitCompositionImporter).GetMethod(
            "ParseRanges", BindingFlags.NonPublic | BindingFlags.Static)!;
        var values = (IEnumerable)method.Invoke(null, [description, singleModelType])!;
        return values.Cast<object>().Select(value =>
        {
            var type = value.GetType();
            return (
                (int)type.GetField("Item1")!.GetValue(value)!,
                (int)type.GetField("Item2")!.GetValue(value)!,
                (string)type.GetField("Item3")!.GetValue(value)!);
        }).ToList();
    }

    [Theory]
    [InlineData("3-6 Plague Marines", 3, 6, "Plague Marines")]
    [InlineData("1 Plague Champion", 1, 1, "Plague Champion")]
    [InlineData("2–4 Boyz", 2, 4, "Boyz")]
    public void Parses_named_model_ranges(string description, int min, int max, string modelName)
    {
        Assert.Equal([(min, max, modelName)], Parse(description, singleModelType: false));
    }

    [Fact]
    public void Parses_generic_range_for_single_model_type()
    {
        Assert.Equal([(10, 20, string.Empty)], Parse("10-20 models", singleModelType: true));
    }

    [Fact]
    public void Does_not_parse_generic_range_when_multiple_model_types_exist()
    {
        Assert.Empty(Parse("10-20 models", singleModelType: false));
    }
}
