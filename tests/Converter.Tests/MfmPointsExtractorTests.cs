using System.Text.Json;
using WarOrganConverter.Import;

namespace Converter.Tests;

public class MfmPointsExtractorTests
{
    [Fact]
    public void Rejects_live_mfm_html_snapshot_as_unverified_point_source()
    {
        var dir = Path.Combine(Path.GetTempPath(), "mfm-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var input = Path.Combine(dir, "live-mfm.text.json");
            File.WriteAllText(input, JsonSerializer.Serialize(new OfficialPdfTextReport
            {
                SourceFile = "live-mfm-death-guard.html",
                SourceUrl = "https://mfm.warhammer-community.com/en",
                SourceVersion = "v1.7",
                Faction = "Death Guard",
                Pages =
                [
                    new OfficialPdfTextPage
                    {
                        PageNumber = 1,
                        Text = "MUNITORUM FIELD MANUAL\\nDEATH GUARD\\nv1.7\\nPLAGUE MARINES\\n7 models 130 pts"
                    }
                ]
            }));

            var error = Assert.Throws<InvalidDataException>(() => MfmPointsExtractor.Extract(input));

            Assert.Contains("diagnostic only", error.Message);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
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
                            FOETID BLOAT-DRONE WITH HEAVY
                            BLIGHT LAUNCHER
                            YOUR 1ST TO 2ND UNITS COST
                            .1.model
                            .........................................100
                            . . . .pts
                            YOUR 3RD + UNIT COSTS
                            .1.model
                            .........................................110
                            . . . .pts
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
                            MORTARION
                            YOUR UNIT COSTS
                            .1.model
                            .........................................375
                            . . . .pts
                            MYPHITIC BLIGHT-HAULERS
                            YOUR UNIT COSTS
                            .1.model
                            .........................................95
                            . . . .pts
                            .2. models
                            .........................................190
                            . . . .pts
                            POXWALKERS
                            YOUR UNIT COSTS
                            .10. . .models
                            .........................................65
                            .20
                            . . .models
                            .........................................130
                            . . . .pts
                            TYPHUS
                            YOUR UNIT COSTS
                            .1.model
                            .........................................90
                            . . . .pts
                            KNIGHT TYRANT
                            YOUR 1ST UNIT COSTS
                            .1.model
                            .........................................390
                            . . . .pts
                            YOUR 2ND + UNIT COSTS
                            .1.model
                            .........................................410
                            . . . .pts
                            VENATARI WITH KINETIC DESTROYERS
                            YOUR 1ST TO 2ND UNITS COST
                            .3.models
                            .........................................255
                            . . . .pts
                            YOUR 3RD + UNIT COSTS
                            .3.models
                            .........................................280
                            . . . .pts
                            SQUIGHOG BOYZ
                            YOUR 1ST TO 3RD UNITS COST
                            .4.models
                            .........................................130
                            . . . .pts
                            .8.models
                            .........................................260
                            . . . .pts
                            YOUR 4TH + UNIT COSTS
                            .4.models
                            .........................................150
                            . . . .pts
                            .8.models
                            .........................................300
                            . . . .pts
                            """
                    }
                ]
            }));

            var result = MfmPointsExtractor.Extract(input);

            Assert.Equal(
                [(1, 100, "first-second"), (1, 110, "third-plus"),
                 (5, 90, "standard"), (7, 125, "standard"), (10, 175, "standard"), (1, 50, "standard"),
                 (1, 375, "standard"), (1, 95, "standard"), (2, 190, "standard"),
                 (10, 65, "standard"), (20, 130, "standard"), (1, 90, "standard"),
                 (1, 390, "first-only"), (1, 410, "second-plus"),
                 (3, 255, "first-second"), (3, 280, "third-plus"),
                 (4, 130, "first-third"), (8, 260, "first-third"),
                 (4, 150, "fourth-plus"), (8, 300, "fourth-plus")],
                result.UnitTiers.Select(x => (x.Models, x.Points, x.CostCondition)));
            Assert.Equal([2, 3], result.UnitTiers.Take(2).Select(x => x.UnitCount));
            Assert.All(result.UnitTiers.Skip(2).Take(10), x => Assert.Null(x.UnitCount));
            Assert.Equal([1, 2, 2, 3, 3, 3, 4, 4], result.UnitTiers.TakeLast(8).Select(x => x.UnitCount));
            Assert.Equal("FOETID BLOAT-DRONE WITH HEAVY BLIGHT LAUNCHER", result.UnitTiers[0].Name);
            Assert.Equal("PLAGUE MARINES", result.UnitTiers[2].Name);
            Assert.Equal("PLAGUE SURGEON", result.UnitTiers[5].Name);
            Assert.Contains(result.UnitTiers, x => x.Name == "MORTARION" && x.Models == 1 && x.Points == 375);
            Assert.Contains(result.UnitTiers, x => x.Name == "MORTARION" && x.Models == 1 && x.Points == 375);
            Assert.Contains(result.UnitTiers, x => x.Name == "MYPHITIC BLIGHT-HAULERS" && x.Models == 1 && x.Points == 95);
            Assert.Contains(result.UnitTiers, x => x.Name == "MYPHITIC BLIGHT-HAULERS" && x.Models == 2 && x.Points == 190);
            Assert.Contains(result.UnitTiers, x => x.Name == "POXWALKERS" && x.Models == 10 && x.Points == 65);
            Assert.Contains(result.UnitTiers, x => x.Name == "POXWALKERS" && x.Models == 20 && x.Points == 130);
            Assert.Contains(result.UnitTiers, x => x.Name == "TYPHUS" && x.Models == 1 && x.Points == 90);
            Assert.All(result.UnitTiers, x => Assert.Equal(6, x.PageNumber));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

}
