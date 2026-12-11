using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace WarOrganConverter.Cache;

public sealed class WahapediaCacheService : IDisposable
{
    private const string CoreRulesUrl = "https://wahapedia.ru/wh40k11ed/the-rules/";
    private const string RobotsUrl = "https://wahapedia.ru/robots.txt";
    private const string UserAgent = "bsdata-to-warorgan/0.1 (personal-use WarOrgan dataset builder; project: https://github.com/6nm2j256c5-arch/bsdata-to-warorgan)";
    private static readonly TimeSpan RequestDelay = TimeSpan.FromSeconds(2);
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _cacheDirectory;
    private readonly HttpClient _client;
    private readonly bool _ownsClient;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;

    public WahapediaCacheService(string cacheDirectory, HttpMessageHandler? handler = null,
        Func<TimeSpan, CancellationToken, Task>? delay = null)
    {
        _cacheDirectory = Path.GetFullPath(cacheDirectory);
        if (handler is null)
        {
            handler = new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate | DecompressionMethods.Brotli,
            };
            _ownsClient = true;
        }
        _client = new HttpClient(handler, disposeHandler: true) { Timeout = TimeSpan.FromSeconds(30) };
        _client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        _client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));
        _delay = delay ?? Task.Delay;
    }

    public static string DefaultCacheDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "bsdata-to-warorgan", "cache", "wahapedia");

    public async Task<IReadOnlyList<CachePageStatus>> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_cacheDirectory);
        var index = await ReadIndexAsync(cancellationToken);
        return index.Pages.Values
            .OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase)
            .Select(p =>
            {
                var path = Path.Combine(_cacheDirectory, p.FileName);
                var exists = File.Exists(path);
                return new CachePageStatus(p.Key, p.Url, p.FetchedAt, p.StatusCode, exists,
                    exists ? new FileInfo(path).Length : 0, p.Sha256);
            }).ToList();
    }

    public async Task<CacheFetchResult> RebuildAsync(IEnumerable<string> factions, CancellationToken cancellationToken = default)
    {
        var specs = new List<PageSpec> { new("core-rules", CoreRulesUrl, "core-rules.html") };
        specs.AddRange(factions.Select(FactionPage).DistinctBy(p => p.Key, StringComparer.OrdinalIgnoreCase));
        return await FetchPagesAsync(specs, cancellationToken);
    }

    public async Task<CacheFetchResult> RefreshFactionAsync(string faction, CancellationToken cancellationToken = default) =>
        await FetchPagesAsync([FactionPage(faction)], cancellationToken);

    public void Clear()
    {
        if (Directory.Exists(_cacheDirectory))
            Directory.Delete(_cacheDirectory, recursive: true);
    }

    private async Task<CacheFetchResult> FetchPagesAsync(IReadOnlyList<PageSpec> pages, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_cacheDirectory);
        var index = await ReadIndexAsync(cancellationToken);
        var result = new CacheFetchResult();
        var robots = await GetRobotsRulesAsync(cancellationToken);
        var lastRequestAt = DateTimeOffset.UtcNow;

        foreach (var page in pages)
        {
            var uri = new Uri(page.Url);
            if (!RobotsAllows(uri.AbsolutePath, robots))
            {
                result.Failures.Add($"{page.Key}: robots.txt disallows {uri.AbsolutePath}; no request was made.");
                result.Blocked = true;
                break;
            }

            var existing = index.Pages.GetValueOrDefault(page.Key);
            if (lastRequestAt != DateTimeOffset.MinValue)
            {
                var remaining = RequestDelay - (DateTimeOffset.UtcNow - lastRequestAt);
                if (remaining > TimeSpan.Zero) await _delay(remaining, cancellationToken);
            }

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, page.Url);
                if (!string.IsNullOrWhiteSpace(existing?.ETag))
                    request.Headers.IfNoneMatch.Add(EntityTagHeaderValue.Parse(existing.ETag));
                if (existing?.LastModified is { } modified)
                    request.Headers.IfModifiedSince = modified;

                using var response = await SendWithRetryAsync(request, cancellationToken);
                lastRequestAt = DateTimeOffset.UtcNow;

                if (response.StatusCode == HttpStatusCode.NotModified && existing is not null)
                {
                    existing.FetchedAt = DateTimeOffset.UtcNow;
                    existing.StatusCode = 304;
                    result.NotModified.Add(page.Key);
                    continue;
                }

                if (response.StatusCode is HttpStatusCode.Forbidden or (HttpStatusCode)429)
                {
                    result.Failures.Add($"{page.Key}: Wahapedia returned {(int)response.StatusCode}; fetching stopped and no workaround was attempted.");
                    result.Blocked = true;
                    break;
                }

                response.EnsureSuccessStatusCode();
                var html = await response.Content.ReadAsByteArrayAsync(cancellationToken);
                var filePath = Path.Combine(_cacheDirectory, page.FileName);
                await File.WriteAllBytesAsync(filePath, html, cancellationToken);
                var record = new CacheRecord
                {
                    Key = page.Key,
                    Url = page.Url,
                    FileName = page.FileName,
                    FetchedAt = DateTimeOffset.UtcNow,
                    StatusCode = (int)response.StatusCode,
                    ETag = response.Headers.ETag?.ToString(),
                    LastModified = response.Content.Headers.LastModified ?? response.Headers.LastModified,
                    Sha256 = Convert.ToHexString(SHA256.HashData(html)).ToLowerInvariant(),
                };
                index.Pages[page.Key] = record;
                result.Downloaded.Add(page.Key);
            }
            catch (WahapediaBlockedException ex)
            {
                result.Failures.Add($"{page.Key}: {ex.Message}");
                result.Blocked = true;
                break;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
            {
                result.Failures.Add($"{page.Key}: {ex.Message}");
                break;
            }
        }

        await WriteIndexAsync(index, cancellationToken);
        return result;
    }

    private async Task<IReadOnlyList<RobotsRule>> GetRobotsRulesAsync(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, RobotsUrl);
        using var response = await SendWithRetryAsync(request, cancellationToken);
        if (response.StatusCode is HttpStatusCode.Forbidden or (HttpStatusCode)429)
            throw new WahapediaBlockedException($"robots.txt returned {(int)response.StatusCode}; fetching stopped.");
        if (response.StatusCode == HttpStatusCode.NotFound) return [];
        response.EnsureSuccessStatusCode();
        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        return ParseRobots(text);
    }

    private async Task<HttpResponseMessage> SendWithRetryAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // HttpRequestMessage cannot be sent twice; clone it for bounded 5xx/timeout retries.
        var body = request.Content is null ? null : await request.Content.ReadAsByteArrayAsync(cancellationToken);
        for (var attempt = 0; ; attempt++)
        {
            using var clone = new HttpRequestMessage(request.Method, request.RequestUri);
            foreach (var header in request.Headers)
                clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
            if (body is not null) clone.Content = new ByteArrayContent(body);

            try
            {
                var response = await _client.SendAsync(clone, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                if (response.StatusCode is HttpStatusCode.Forbidden or (HttpStatusCode)429)
                    throw new WahapediaBlockedException($"Wahapedia returned {(int)response.StatusCode}; no retry or workaround was attempted.");
                if ((int)response.StatusCode >= 500 && attempt < 2)
                {
                    response.Dispose();
                    await _delay(TimeSpan.FromSeconds(Math.Pow(2, attempt + 1)), cancellationToken);
                    continue;
                }
                return response;
            }
            catch (WahapediaBlockedException) { throw; }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested && attempt < 2)
            {
                await _delay(TimeSpan.FromSeconds(Math.Pow(2, attempt + 1)), cancellationToken);
            }
            catch (HttpRequestException) when (attempt < 2)
            {
                await _delay(TimeSpan.FromSeconds(Math.Pow(2, attempt + 1)), cancellationToken);
            }
        }
    }

    private async Task<CacheIndex> ReadIndexAsync(CancellationToken cancellationToken)
    {
        var path = Path.Combine(_cacheDirectory, "index.json");
        if (!File.Exists(path)) return new CacheIndex();
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<CacheIndex>(stream, JsonOptions, cancellationToken) ?? new CacheIndex();
    }

    private async Task WriteIndexAsync(CacheIndex index, CancellationToken cancellationToken)
    {
        var path = Path.Combine(_cacheDirectory, "index.json");
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, index, JsonOptions, cancellationToken);
    }

    private static PageSpec FactionPage(string faction)
    {
        var slug = faction.Trim().ToLowerInvariant() switch
        {
            "death guard" => "death-guard",
            "chaos knights" => "chaos-knights",
            "orks" => "orks",
            "adeptus custodes" => "adeptus-custodes",
            _ => Slugify(faction),
        };
        return new PageSpec($"faction:{slug}", $"https://wahapedia.ru/wh40k11ed/factions/{slug}/", $"{slug}.html");
    }

    private static string Slugify(string value) =>
        string.Join("-", value.Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static IReadOnlyList<RobotsRule> ParseRobots(string text)
    {
        var selectedRules = new List<RobotsRule>();
        var agents = new List<string>();
        var groupRules = new List<RobotsRule>();

        void Flush()
        {
            if (agents.Any(agent => agent == "*" || agent.Contains("bsdata-to-warorgan", StringComparison.OrdinalIgnoreCase)))
                selectedRules.AddRange(groupRules);
            agents.Clear();
            groupRules.Clear();
        }

        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Split('#', 2)[0].Trim();
            if (line.Length == 0)
            {
                if (agents.Count > 0) Flush();
                continue;
            }

            var colon = line.IndexOf(':');
            if (colon < 0) continue;
            var key = line[..colon].Trim();
            var value = line[(colon + 1)..].Trim();
            if (key.Equals("User-agent", StringComparison.OrdinalIgnoreCase))
            {
                if (groupRules.Count > 0) Flush();
                agents.Add(value);
            }
            else if (key.Equals("Disallow", StringComparison.OrdinalIgnoreCase) && value.Length > 0)
                groupRules.Add(new RobotsRule(false, value));
            else if (key.Equals("Allow", StringComparison.OrdinalIgnoreCase) && value.Length > 0)
                groupRules.Add(new RobotsRule(true, value));
        }
        if (agents.Count > 0) Flush();
        return selectedRules;
    }

    private static bool RobotsAllows(string path, IReadOnlyList<RobotsRule> rules)
    {
        var match = rules.Select(r => (Rule: r, Length: r.Path.Replace("*", "", StringComparison.Ordinal).TrimEnd('$').Length,
                Matches: RegexMatch(path, r.Path)))
            .Where(x => x.Matches)
            .OrderByDescending(x => x.Length)
            .ThenByDescending(x => x.Rule.Allow)
            .FirstOrDefault();
        return match.Rule is null || match.Rule.Allow;
    }

    private static bool RegexMatch(string path, string pattern)
    {
        var expression = "^" + System.Text.RegularExpressions.Regex.Escape(pattern)
            .Replace("\\*", ".*", StringComparison.Ordinal);
        if (expression.EndsWith("\\$", StringComparison.Ordinal)) expression = expression[..^2] + "$";
        else expression += ".*";
        return System.Text.RegularExpressions.Regex.IsMatch(path, expression, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }

    public void Dispose()
    {
        if (_ownsClient) _client.Dispose();
    }

    private sealed record PageSpec(string Key, string Url, string FileName);
    private sealed record RobotsRule(bool Allow, string Path);
    private sealed class CacheIndex { public Dictionary<string, CacheRecord> Pages { get; set; } = new(StringComparer.OrdinalIgnoreCase); }
    private sealed class CacheRecord
    {
        public string Key { get; set; } = "";
        public string Url { get; set; } = "";
        public string FileName { get; set; } = "";
        public DateTimeOffset FetchedAt { get; set; }
        public int StatusCode { get; set; }
        public string? ETag { get; set; }
        public DateTimeOffset? LastModified { get; set; }
        public string Sha256 { get; set; } = "";
    }
}

public sealed class CacheFetchResult
{
    public List<string> Downloaded { get; } = [];
    public List<string> NotModified { get; } = [];
    public List<string> Failures { get; } = [];
    public bool Blocked { get; set; }
    public bool Success => Failures.Count == 0;
}

public sealed record CachePageStatus(string Key, string Url, DateTimeOffset FetchedAt, int StatusCode, bool Exists, long SizeBytes, string Sha256);

public sealed class WahapediaBlockedException(string message) : Exception(message);
