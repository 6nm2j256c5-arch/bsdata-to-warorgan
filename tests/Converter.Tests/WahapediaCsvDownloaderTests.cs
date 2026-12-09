using WarOrganConverter.Import;

namespace Converter.Tests;

public class WahapediaCsvDownloaderTests
{
    [Fact]
    public void Exposes_the_complete_wahapedia_11th_edition_export_set()
    {
        Assert.Equal(21, WahapediaCsvDownloader.SupportedFiles.Count);
        Assert.Equal("Export Data Specs.xlsx", WahapediaCsvDownloader.WorkbookFileName);
        Assert.Equal(WahapediaCsvDownloader.SupportedFiles.Count,
            WahapediaCsvDownloader.SupportedFiles.Distinct(StringComparer.Ordinal).Count());
        Assert.Contains("Datasheets.csv", WahapediaCsvDownloader.SupportedFiles);
        Assert.Contains("Datasheets_unit_composition.csv", WahapediaCsvDownloader.SupportedFiles);
        Assert.Contains("Datasheets_models_cost.csv", WahapediaCsvDownloader.SupportedFiles);
        Assert.Contains("Datasheets_leader.csv", WahapediaCsvDownloader.SupportedFiles);
        Assert.Contains("Source.csv", WahapediaCsvDownloader.SupportedFiles);
        Assert.DoesNotContain("Enhancements_wargear.csv", WahapediaCsvDownloader.SupportedFiles);
        Assert.Contains("Detachments.csv", WahapediaCsvDownloader.SupportedFiles);
        Assert.Contains("Last_update.csv", WahapediaCsvDownloader.SupportedFiles);
    }
}
