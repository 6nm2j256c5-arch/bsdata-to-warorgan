using System.Net;
using System.Net.Http;
using WarOrganConverter.Cache;

namespace Converter.Tests;

public class WahapediaCacheServiceTests
{
    [Fact]
    public async Task Rebuild_obeys_robots_txt_and_writes_pages_outside_the_repository()
    {
        var directory = Path.Combine(Path.GetTempPath(), "wahapedia-cache-" + Guid.NewGuid().ToString("N"));
        var handler = new FakeHandler(request =>
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path == "/robots.txt")
                return Html(HttpStatusCode.OK, """
                    User-agent: *
                    Allow: /wh40k11ed/
                    Disallow: /wh40k11ed/factions/chaos-knights/
                    """);
            if (path == "/wh40k11ed/the-rules/")
                return Html(HttpStatusCode.OK, "<html><body>synthetic core fixture</body></html>");
            if (path == "/wh40k11ed/factions/death-guard/")
                return Html(HttpStatusCode.OK, "<html><body>synthetic faction fixture</body></html>");
            return Html(HttpStatusCode.NotFound, "");
        });
        var delays = 0;
        using var cache = new WahapediaCacheService(directory, handler, (_, _) =>
        {
            delays++;
            return Task.CompletedTask;
        });

        try
        {
            var result = await cache.RebuildAsync(["Death Guard", "Chaos Knights"]);

            Assert.False(result.Success);
            Assert.True(result.Blocked);
            Assert.Equal(["core-rules", "faction:death-guard"], result.Downloaded);
            Assert.Contains(result.Failures, x => x.Contains("robots.txt disallows"));
            Assert.Equal(2, delays);
            Assert.Contains(handler.RequestedPaths, x => x == "/wh40k11ed/the-rules/");
            Assert.Contains(handler.RequestedPaths, x => x == "/wh40k11ed/factions/death-guard/");
            Assert.DoesNotContain(handler.RequestedPaths, x => x.Contains("chaos-knights"));

            var status = await cache.GetStatusAsync();
            Assert.Equal(2, status.Count);
            Assert.All(status, page => Assert.True(page.Exists));
            Assert.True(File.Exists(Path.Combine(directory, "core-rules.html")));
            Assert.True(File.Exists(Path.Combine(directory, "death-guard.html")));
            Assert.True(File.Exists(Path.Combine(directory, "index.json")));
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task Http_403_stops_immediately_without_retry_or_fallback()
    {
        var directory = Path.Combine(Path.GetTempPath(), "wahapedia-cache-" + Guid.NewGuid().ToString("N"));
        var handler = new FakeHandler(request =>
        {
            if (request.RequestUri!.AbsolutePath == "/robots.txt")
                return Html(HttpStatusCode.OK, "User-agent: *\nAllow: /wh40k11ed/");
            return Html(HttpStatusCode.Forbidden, "");
        });
        using var cache = new WahapediaCacheService(directory, handler, (_, _) => Task.CompletedTask);

        try
        {
            var result = await cache.RebuildAsync(["Death Guard"]);
            Assert.False(result.Success);
            Assert.True(result.Blocked);
            Assert.Single(result.Failures);
            Assert.Equal(2, handler.RequestedPaths.Count);
            Assert.DoesNotContain(handler.RequestedPaths, x => x.Contains("/factions/"));
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task Cache_clear_removes_only_the_cache_directory()
    {
        var parent = Path.Combine(Path.GetTempPath(), "wahapedia-cache-clear-" + Guid.NewGuid().ToString("N"));
        var directory = Path.Combine(parent, "cache");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "index.json"), "{}");
        File.WriteAllText(Path.Combine(parent, "keep.txt"), "keep");
        using var cache = new WahapediaCacheService(directory, new FakeHandler(_ => Html(HttpStatusCode.OK, "")), (_, _) => Task.CompletedTask);

        cache.Clear();

        Assert.False(Directory.Exists(directory));
        Assert.Equal("keep", File.ReadAllText(Path.Combine(parent, "keep.txt")));
        Directory.Delete(parent, recursive: true);
    }

    private static HttpResponseMessage Html(HttpStatusCode status, string content) =>
        new(status) { Content = new StringContent(content) };

    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<string> RequestedPaths { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestedPaths.Add(request.RequestUri!.AbsolutePath);
            return Task.FromResult(respond(request));
        }
    }
}
