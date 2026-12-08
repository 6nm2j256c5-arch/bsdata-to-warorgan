using System.Text.Json;
using WarOrganConverter.Import;

namespace Converter.Tests;

public class MfmPointsExtractorTests
{
    [Fact]
    public void Extracts_unit_tiers_and_detachment_dp_with_page_provenance()
    {
        var dir = Path.Combine(Path.GetTempPath(), "mfm-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var input = Path.Combine(dir, "pages.json");
            File.WriteAllText(input, JsonSerializer.Serialize(new OfficialPdfTextReport
            {
                SourceFile = "sample-mfm.pdf",
                Pages =
                [
                    new OfficialPdfTextPage
                    {
                        PageNumber = 3,
                        Text = """
                            DEATH GUARD
                            UNITS
                            PLAGUE MARINES
                            YOUR UNIT COSTS
                            5 models ................................ 90 pts
                            7 models ................................ 125 pts
                            DETACHMENTS
                            CONTAGION ENGINES 1DP
                            """
                    }
                ]
            }));

            var result = MfmPointsExtractor.Extract(input);

            Assert.Equal("sample-mfm.pdf", result.SourceFile);
            Assert.Equal(
                [(5, 90, 3), (7, 125, 3)],
                result.UnitTiers.Select(x => (x.Models, x.Points, x.PageNumber)));
            var detachment = Assert.Single(result.Detachments);
            Assert.Equal("CONTAGION ENGINES", detachment.Name);
            Assert.Equal((1, 3), (detachment.DetachmentPoints, detachment.PageNumber));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Extracts_realistic_pdf_text_when_model_counts_and_points_are_on_separate_lines()
    {
        var dir = Path.Combine(Path.GetTempPath(), "mfm-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var input = Path.Combine(dir, "pages.json");
            File.WriteAllText(input, JsonSerializer.Serialize(new OfficialPdfTextReport
            {
                SourceFile = "death-guard-mfm-v1.6.pdf",
                Pages =
                [
                    new OfficialPdfTextPage
                    {
                        PageNumber = 6,
                        Text = """
                            PLAGUE MARINES
                            YOUR UNIT COSTS
                            .5. models
                            ........................................90
                            . . . .pts
                            . . models
                            7   ....................................125
                            . . . .pts
                            . . . models
                            10  ....................................175
                            . . . .pts
                            PLAGUE SURGEON
                            YOUR UNIT COSTS
                            1. .model
                            .........................................50
                            . . . .pts
                            """
                    }
                ]
            }));

            var result = MfmPointsExtractor.Extract(input);

            Assert.Equal(
                [(5, 90), (7, 125), (10, 175), (1, 50)],
                result.UnitTiers.Select(x => (x.Models, x.Points)));
            Assert.Equal("PLAGUE MARINES", result.UnitTiers[0].Name);
            Assert.Equal("PLAGUE SURGEON", result.UnitTiers[3].Name);
            Assert.All(result.UnitTiers, x => Assert.Equal(6, x.PageNumber));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

}
