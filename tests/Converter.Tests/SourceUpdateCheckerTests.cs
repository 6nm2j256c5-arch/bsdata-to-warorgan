using WarOrganConverter.Report;
using WarOrganConverter.Import;

namespace Converter.Tests;

public class SourceUpdateCheckerTests
{
    [Fact]
    public void Missing_source_caches_are_reported_without_being_treated_as_corruption()
    {
        var root = Path.Combine(Path.GetTempPath(), "warorgan-update-check-" + Guid.NewGuid().ToString("N"));

        var report = SourceUpdateChecker.Check(
            Path.Combine(root, "wahapedia"),
            Path.Combine(root, "official"));

        Assert.False(report.HasIntegrityErrors);
        Assert.Contains(report.Lines, line => line.Contains("Remote publication discovery: NOT PERFORMED"));
        Assert.Contains(report.Lines, line => line.Contains("does not mean that the upstream source has no newer release"));
        Assert.Contains(report.Lines, line => line.Contains("Wahapedia NOT DOWNLOADED"));
        Assert.Contains(report.Lines, line => line.Contains("Warhammer Community NOT DOWNLOADED"));
        Assert.Contains(report.Lines, line => line.Contains("no source data was changed"));
    }

    [Fact]
    public void Malformed_local_cache_indexes_are_reported_as_integrity_errors()
    {
        var root = Path.Combine(Path.GetTempPath(), "warorgan-update-check-" + Guid.NewGuid().ToString("N"));
        var wahapedia = Path.Combine(root, "wahapedia");
        var official = Path.Combine(root, "official");
        Directory.CreateDirectory(wahapedia);
        Directory.CreateDirectory(official);
        File.WriteAllText(Path.Combine(wahapedia, "cache-index.json"), "{ not-json");
        File.WriteAllText(Path.Combine(official, "official-pdf-index.json"), "{ not-json");

        try
        {
            var report = SourceUpdateChecker.Check(wahapedia, official);

            Assert.True(report.HasIntegrityErrors);
            Assert.Contains(report.Lines, line => line.Contains("Wahapedia CHECK FAILED"));
            Assert.Contains(report.Lines, line => line.Contains("Warhammer Community CHECK FAILED"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
    [Fact]
    public void Empty_official_snapshot_index_is_not_reported_as_healthy()
    {
        var root = Path.Combine(Path.GetTempPath(), "warorgan-update-check-" + Guid.NewGuid().ToString("N"));
        var official = Path.Combine(root, "official");
        Directory.CreateDirectory(official);
        File.WriteAllText(Path.Combine(official, "official-pdf-index.json"), "{ \"Sources\": [] }");

        try
        {
            var report = SourceUpdateChecker.Check(
                Path.Combine(root, "wahapedia"),
                official);

            Assert.True(report.HasIntegrityErrors);
            Assert.Contains(report.Lines, line => line.Contains("integrity check: FAIL"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Official_snapshot_report_includes_document_version_and_effective_date()
    {
        var root = Path.Combine(Path.GetTempPath(), "warorgan-update-check-" + Guid.NewGuid().ToString("N"));
        var official = Path.Combine(root, "official");
        Directory.CreateDirectory(official);
        var pdf = "%PDF-"u8.ToArray();
        File.WriteAllBytes(Path.Combine(official, "mfm.pdf"), pdf);
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(pdf)).ToLowerInvariant();
        File.WriteAllText(Path.Combine(official, "official-pdf-index.json"),
            $$"""{"RetrievedUtc":"2026-12-09T08:00:00Z","Sources":[{"Id":"mfm-dg","Title":"Munitorum Field Manual","Version":"October 2026","EffectiveDate":"2026-10-14","FileName":"mfm.pdf","Bytes":5,"Sha256":"{{hash}}"}]}""");

        try
        {
            var report = SourceUpdateChecker.Check(
                Path.Combine(root, "wahapedia"),
                official);

            Assert.False(report.HasIntegrityErrors);
            Assert.Contains(report.Lines, line => line.Contains("version October 2026; effective date 2026-10-14"));
            Assert.Contains(report.Lines, line => line.Contains("2026-12-09T08:00:00Z"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Wahapedia_last_update_csv_timestamp_is_parsed()
    {
        var value = WahapediaCsvDownloader.ParseLastUpdateValue(
            "last_update\n2026-12-09 08:15:00\n");

        Assert.Equal("2026-12-09 08:15:00", value);
    }

    [Theory]
    [InlineData("last_update\n")]
    [InlineData("last_update\nnot-a-date\n")]
    [InlineData("last_update\n2026-12-09|08:15:00\n")]
    public void Invalid_wahapedia_last_update_csv_is_rejected(string csv)
    {
        Assert.Throws<InvalidDataException>(() =>
            WahapediaCsvDownloader.ParseLastUpdateValue(csv));
    }

    [Fact]
    public void Official_mfm_listing_date_is_parsed_from_published_text()
    {
        var date = OfficialMfmPublicationChecker.ParsePublishedDate(
            "Munitorum Field Manual See the unit points values updated 14/10/2026");

        Assert.Equal(new DateOnly(2026, 10, 14), date);
    }

    [Theory]
    [InlineData("Munitorum Field Manual updated soon")]
    [InlineData("Munitorum Field Manual updated 2026-10-14")]
    [InlineData("Other document updated 14/10/2026")]
    public void Invalid_official_mfm_listing_date_is_rejected(string text)
    {
        Assert.Throws<InvalidDataException>(() =>
            OfficialMfmPublicationChecker.ParsePublishedDate(text));
    }

}
