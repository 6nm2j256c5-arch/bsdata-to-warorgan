using System.Text.Json;
using WarOrganConverter.Import;

namespace Converter.Tests;

public class MfmPointsExtractorDeltaTests
{
    [Fact]
    public void Uses_total_points_instead_of_inline_per_model_delta()
    {
        var dir = Path.Combine(Path.GetTempPath(), "mfm-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var input = Path.Combine(dir, "pages.json");
            File.WriteAllText(input, JsonSerializer.Serialize(new OfficialPdfTextReport
            {
                SourceFile = "custodes-mfm-v1.6.pdf",
                Pages =
                [
                    new OfficialPdfTextPage
                    {
                        PageNumber = 1,
                        Text = """
                            ALLARUS CUSTODIANS ▲
                            YOUR 1ST TO 2ND UNITS COST
                            .2. models ................................ (+60)
                            ........................................180
                            . . . .pts
                            .3. models ................................ (+90)
                            ........................................270
                            . . . .pts
                            """
                    }
                ]
            }));

            var result = MfmPointsExtractor.Extract(input);

            Assert.Equal(
                [(2, 180), (3, 270)],
                result.UnitTiers.Select(x => (x.Models, x.Points)));
            Assert.All(result.UnitTiers, x => Assert.Equal("ALLARUS CUSTODIANS", x.Name));
            Assert.All(result.UnitTiers, x => Assert.Equal("first-second", x.CostCondition));
            Assert.All(result.UnitTiers, x => Assert.Equal(2, x.UnitCount));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
