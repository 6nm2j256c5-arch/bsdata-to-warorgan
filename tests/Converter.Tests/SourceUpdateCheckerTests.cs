using WarOrganConverter.Report;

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

}
