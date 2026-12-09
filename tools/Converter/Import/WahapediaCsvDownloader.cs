using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace WarOrganConverter.Import;

/// <summary>Downloads only Wahapedia's published 11th-edition export files into a user-local cache.</summary>
public static class WahapediaCsvDownloader
{
    private const string BaseUrl = "https://wahapedia.ru/wh40k11ed/";
    private const string ExportPage = "https://wahapedia.ru/wh40k11ed/the-rules/data-export/";
    private const string SpecUrl = BaseUrl + "Export%20Data%20Specs.xlsx";
    public const string WorkbookFileName = "Export Data Specs.xlsx";
    private static readonly string[] RequiredFiles =
    [
        "Factions.csv",
        "Datasheets.csv",
        "Datasheets_abilities.csv",
        "Datasheets_keywords.csv",
        "Datasheets_models.csv",
        "Datasheets_options.csv",
        "Datasheets_wargear.csv",
        "Datasheets_unit_composition.csv",
        "Datasheets_models_cost.csv",
        "Datasheets_stratagems.csv",
        "Datasheets_enhancements.csv",
        "Datasheets_detachment_abilities.csv",
        "Datasheets_leader.csv",
        "Stratagems.csv",
        "Abilities.csv",
        "Enhancements.csv",
        "Enhancements_wargear.csv",
        "Detachment_abilities.csv",
        "Detachments.csv",
        "Detachments_chapter_dp.csv",
        "Last_update.csv"
    ];

    public static IReadOnlyList<string> SupportedFiles => RequiredFiles;

    public static string DefaultCacheDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "bsdata-to-warorgan", "cache", "wahapedia");

    public static async Task<string> DownloadAsync(string cacheDirectory, bool refresh = false, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(cacheDirectory);
        if (!refresh && File.Exists(Path.Combine(cacheDirectory, WorkbookFileName)) &&
            RequiredFiles.All(f => File.Exists(Path.Combine(cacheDirectory, f))))
            return cacheDirectory;

        using var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "bsdata-to-warorgan/0.1.1 (+https://github.com/6nm2j256c5-arch/bsdata-to-warorgan; personal-use)");

        var robots = await GetTextAsync(client, new Uri("https://wahapedia.ru/robots.txt"), cancellationToken);
        EnsureAllowed(robots, new Uri(ExportPage));
        EnsureAllowed(robots, new Uri(SpecUrl));

        await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
        var page = await GetTextAsync(client, new Uri(ExportPage), cancellationToken);
        var specUrl = FindSpecUrl(page) ?? new Uri(SpecUrl);
        EnsureAllowed(robots, specUrl);

        await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
        var workbook = await GetBytesAsync(client, specUrl, cancellationToken);
        await File.WriteAllBytesAsync(Path.Combine(cacheDirectory, WorkbookFileName), workbook, cancellationToken);
        var workbookHash = Convert.ToHexString(SHA256.HashData(workbook)).ToLowerInvariant();
        var csvLinks = ExtractCsvLinks(workbook);
        var index = new Dictionary<string, object>(StringComparer.Ordinal);

        foreach (var file in RequiredFiles)
        {
            if (!csvLinks.TryGetValue(file, out var url))
                throw new InvalidDataException($"Wahapedia export workbook does not link required file {file}.");

            EnsureAllowed(robots, url);
            await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
            var bytes = await GetBytesAsync(client, url, cancellationToken);
            await File.WriteAllBytesAsync(Path.Combine(cacheDirectory, file), bytes, cancellationToken);
            index[file] = new
            {
                url = url.ToString(),
                downloadedUtc = DateTimeOffset.UtcNow,
                sha256 = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),
                bytes = bytes.Length
            };
        }

        var metadata = new
        {
            source = ExportPage,
            workbook = new { url = specUrl.ToString(), file = WorkbookFileName, sha256 = workbookHash, bytes = workbook.Length },
            fetchedUtc = DateTimeOffset.UtcNow,
            files = index
        };
        await File.WriteAllTextAsync(Path.Combine(cacheDirectory, "cache-index.json"),
            JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true }), cancellationToken);
        return cacheDirectory;
    }

    public static string Status(string cacheDirectory)
    {
        if (!Directory.Exists(cacheDirectory)) return $"Wahapedia cache does not exist: {cacheDirectory}";
        var lines = new List<string> { $"Wahapedia cache: {cacheDirectory}" };
        foreach (var file in RequiredFiles.Append(WorkbookFileName).Append("cache-index.json"))
        {
            var path = Path.Combine(cacheDirectory, file);
            lines.Add(File.Exists(path)
                ? $"{file}: {new FileInfo(path).Length:N0} bytes; {File.GetLastWriteTimeUtc(path):u} UTC"
                : $"{file}: missing");
        }
        return string.Join(Environment.NewLine, lines);
    }

    public static void Clear(string cacheDirectory)
    {
        if (Directory.Exists(cacheDirectory)) Directory.Delete(cacheDirectory, recursive: true);
    }

    private static Uri? FindSpecUrl(string html)
    {
        var match = System.Text.RegularExpressions.Regex.Match(html,
            "href=[\"']([^\"']*Export%20Data%20Specs\\.xlsx[^\"']*)[\"']",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (!match.Success) return null;
        return new Uri(new Uri(ExportPage), System.Net.WebUtility.HtmlDecode(match.Groups[1].Value));
    }

    private static Dictionary<string, Uri> ExtractCsvLinks(byte[] workbook)
    {
        using var stream = new MemoryStream(workbook);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        var entry = archive.GetEntry("xl/worksheets/_rels/sheet1.xml.rels")
            ?? throw new InvalidDataException("Wahapedia export workbook has no sheet1 relationship file.");
        using var reader = new StreamReader(entry.Open(), Encoding.UTF8);
        var xml = XDocument.Parse(reader.ReadToEnd());
        var result = new Dictionary<string, Uri>(StringComparer.OrdinalIgnoreCase);
        foreach (var target in xml.Descendants().Attributes().Where(a => a.Name.LocalName == "Target").Select(a => a.Value))
        {
            if (!target.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)) continue;
            var url = Uri.TryCreate(target, UriKind.Absolute, out var absolute)
                ? absolute
                : new Uri(new Uri(BaseUrl), target);
            result[Path.GetFileName(url.AbsolutePath)] = url;
        }
        return result;
    }

    private static void EnsureAllowed(string robots, Uri uri)
    {
        var inWildcardGroup = false;
        foreach (var raw in robots.Replace("\r", "").Split('\n'))
        {
            var line = raw.Split('#')[0].Trim();
            if (line.Length == 0) continue;
            if (line.StartsWith("User-agent:", StringComparison.OrdinalIgnoreCase))
            {
                inWildcardGroup = line[(line.IndexOf(':') + 1)..].Trim() == "*";
                continue;
            }
            if (!inWildcardGroup || !line.StartsWith("Disallow:", StringComparison.OrdinalIgnoreCase)) continue;
            var path = line[(line.IndexOf(':') + 1)..].Trim();
            if (path.Length > 0 && uri.AbsolutePath.StartsWith(path, StringComparison.Ordinal))
                throw new InvalidOperationException($"Wahapedia robots.txt disallows {uri.AbsolutePath}; download stopped.");
        }
    }

    private static async Task<string> GetTextAsync(HttpClient client, Uri uri, CancellationToken token) =>
        Encoding.UTF8.GetString(await GetBytesAsync(client, uri, token));

    private static async Task<byte[]> GetBytesAsync(HttpClient client, Uri uri, CancellationToken token)
    {
        using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, token);
        if (response.StatusCode is System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.TooManyRequests)
            throw new HttpRequestException($"Wahapedia refused {uri} with HTTP {(int)response.StatusCode}. No retry or workaround was attempted.");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync(token);
    }
}
