using WarOrganConverter.Import;

namespace Converter.Tests;

public class LiveMfmDownloaderTests
{
    [Fact]
    public void Converts_official_html_to_line_preserving_text_without_scripts()
    {
        const string html = """
            <html><head><title>MFM</title><script>BAD SCRIPT TEXT</script></head>
            <body><h1>DEATH GUARD</h1><p>v1.7</p><h2>PLAGUE MARINES</h2>
            <div>YOUR UNIT COSTS</div><li>7 models 130 pts</li></body></html>
            """;

        var text = LiveMfmDownloader.HtmlToText(html);

        Assert.Contains("DEATH GUARD", text);
        Assert.Contains("v1.7", text);
        Assert.Contains("PLAGUE MARINES", text);
        Assert.Contains("7 models 130 pts", text);
        Assert.DoesNotContain("BAD SCRIPT TEXT", text);
    }

    [Fact]
    public void Restricts_initial_live_source_scope_to_the_four_review_factions()
    {
        Assert.Equal(
            new[] { "Adeptus Custodes", "Chaos Knights", "Death Guard", "Orks" }.Order(),
            LiveMfmDownloader.SupportedFactions.Order());
    }
}
