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
        "Source.csv",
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
        var fullCache = Path.GetFullPath(cacheDirectory);
        var parent = Path.GetDirectoryName(fullCache)
            ?? throw new InvalidOperationException("Cache directory must have a parent directory.");
        Directory.CreateDirectory(parent);
        if (!refresh && File.Exists(Path.Combine(fullCache, WorkbookFileName)) &&
            RequiredFiles.All(f => File.Exists(Path.Combine(fullCache, f))))
            return fullCache;

        // Build a complete snapshot beside the active cache. Never overwrite the last known-good
        // snapshot while downloading or validating the replacement.
        var staging = fullCache + ".staging-" + Guid.NewGuid().ToString("N");
        var backup = fullCache + ".backup-" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(staging);
        var promoted = false;
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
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
            await File.WriteAllBytesAsync(Path.Combine(staging, WorkbookFileName), workbook, cancellationToken);
            var workbookHash = Convert.ToHexString(SHA256.HashData(workbook)).ToLowerInvariant();
            var csvLinks = ExtractCsvLinks(workbook);
            var index = new Dictionary<string, object>(StringComparer.Ordinal);

            foreach (var file in RequiredFiles)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!csvLinks.TryGetValue(file, out var url))
                    throw new InvalidDataException($"Wahapedia export workbook does not link required file {file}.");

                EnsureAllowed(robots, url);
                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
                var bytes = await GetBytesAsync(client, url, cancellationToken);
                await File.WriteAllBytesAsync(Path.Combine(staging, file), bytes, cancellationToken);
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
            await File.WriteAllTextAsync(Path.Combine(staging, "cache-index.json"),
                JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true }), cancellationToken);

            // Validate the completed snapshot before making it active.
            var validation = WahapediaCsvValidator.ValidateDirectory(staging);
            if (!validation.IsValid)
                throw new InvalidDataException("Downloaded Wahapedia snapshot failed validation: " +
                    string.Join("; ", validation.Files.SelectMany(f => f.Errors.Select(e => $"{f.FileName}: {e}"))));

            if (Directory.Exists(fullCache))
                Directory.Move(fullCache, backup);
            try
            {
                Directory.Move(staging, fullCache);
                promoted = true;
            }
            catch
            {
                if (Directory.Exists(backup) && !Directory.Exists(fullCache))
                    Directory.Move(backup, fullCache);
                throw;
            }

            if (Directory.Exists(backup))
                Directory.Delete(backup, recursive: true);
            return fullCache;
        }
        finally
        {
            if (Directory.Exists(staging))
                Directory.Delete(staging, recursive: true);
            // If promotion succeeded but backup cleanup failed, retain the active snapshot.
            if (!promoted && Directory.Exists(backup) && !Directory.Exists(fullCache))
                Directory.Move(backup, fullCache);
        }
    }

    /// <summary>
    /// Reads only Wahapedia's published Last_update.csv through the export workbook.
    /// This is a read-only discovery check; it never downloads or activates the full dataset.
    /// </summary>
    public static async Task<(string? RemoteValue, string? LocalValue)> CheckRemoteLastUpdateAsync(
        string cacheDirectory, CancellationToken cancellationToken = default)
    {
        using var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "bsdata-to-warorgan/0.1.1 (+https://github.com/6nm2j256c5-arch/bsdata-to-warorgan; personal-use)");

        var robots = await GetTextAsync(client, new Uri("https://wahapedia.ru/robots.txt"), cancellationToken);
        EnsureAllowed(robots, new Uri(ExportPage));
        await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
        var page = await GetTextAsync(client, new Uri(ExportPage), cancellationToken);
        var specUrl = FindSpecUrl(page) ?? new Uri(SpecUrl);
        EnsureAllowed(robots, specUrl);

        await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
        var workbook = await GetBytesAsync(client, specUrl, cancellationToken);
        var links = ExtractCsvLinks(workbook);
        if (!links.TryGetValue("Last_update.csv", out var lastUpdateUrl))
            throw new InvalidDataException("Wahapedia export workbook does not link Last_update.csv.");
        EnsureAllowed(robots, lastUpdateUrl);

        await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
        var remoteText = await GetTextAsync(client, lastUpdateUrl, cancellationToken);
        var remoteValue = ParseLastUpdateValue(remoteText);
        var localPath = Path.Combine(cacheDirectory, "Last_update.csv");
        var localValue = File.Exists(localPath)
            ? ParseLastUpdateValue(await File.ReadAllTextAsync(localPath, cancellationToken))
            : null;
        return (remoteValue, localValue);
    }

    /// <summary>Parses the single data value from Wahapedia's pipe-delimited Last_update.csv.</summary>
    public static string ParseLastUpdateValue(string csv)
    {
        var records = WahapediaCsvValidator.ParseRecords(csv);
        if (records.Count < 2)
            throw new InvalidDataException("Last_update.csv has no data row.");

        var column = records[0].FindIndex(header =>
            header.Equals("last_update", StringComparison.OrdinalIgnoreCase));
        if (column < 0)
            throw new InvalidDataException("Last_update.csv is missing the last_update column.");
        if (records[1].Count <= column)
            throw new InvalidDataException("Last_update.csv data row is missing the last_update value.");

        var value = records[1][column].Trim();
        if (value.Length == 0)
            throw new InvalidDataException("Last_update.csv contains an empty last_update value.");
        if (!DateTime.TryParseExact(value, "yyyy-MM-dd HH:mm:ss",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out _))
            throw new InvalidDataException($"Last_update.csv timestamp has an unexpected format: {value}");
        return value;
    }

    public static string Status(string cacheDirectory)
    {
        if (!Directory.Exists(cacheDirectory)) return $"Wahapedia cache does not exist: {cacheDirectory}";
        var lines = new List<string> { $"Wahapedia cache: {cacheDirectory}" };
        var indexPath = Path.Combine(cacheDirectory, "cache-index.json");
        if (!File.Exists(indexPath))
            return string.Join(Environment.NewLine, lines.Append("cache-index.json: missing; integrity cannot be verified"));

        using var document = JsonDocument.Parse(File.ReadAllText(indexPath));
        var root = document.RootElement;
        var files = root.TryGetProperty("files", out var fileEntries) ? fileEntries : default;
        foreach (var file in RequiredFiles)
        {
            var path = Path.Combine(cacheDirectory, file);
            if (!File.Exists(path))
            {
                lines.Add($"{file}: MISSING");
                continue;
            }

            var bytes = File.ReadAllBytes(path);
            var actualHash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
            var expectedHash = files.ValueKind == JsonValueKind.Object &&
                files.TryGetProperty(file, out var metadata) &&
                metadata.TryGetProperty("sha256", out var hashValue)
                    ? hashValue.GetString()
                    : null;
            var valid = expectedHash is not null && actualHash.Equals(expectedHash, StringComparison.OrdinalIgnoreCase);
            lines.Add($"{file}: {(valid ? "OK" : "HASH MISMATCH/UNINDEXED")} | {bytes.Length:N0} bytes | SHA-256 {actualHash}");
        }

        var workbookPath = Path.Combine(cacheDirectory, WorkbookFileName);
        if (!File.Exists(workbookPath))
            lines.Add($"{WorkbookFileName}: MISSING");
        else
        {
            var workbookBytes = File.ReadAllBytes(workbookPath);
            var actualHash = Convert.ToHexString(SHA256.HashData(workbookBytes)).ToLowerInvariant();
            var expectedHash = root.TryGetProperty("workbook", out var workbook) &&
                workbook.TryGetProperty("sha256", out var hashValue) ? hashValue.GetString() : null;
            var valid = expectedHash is not null && actualHash.Equals(expectedHash, StringComparison.OrdinalIgnoreCase);
            lines.Add($"{WorkbookFileName}: {(valid ? "OK" : "HASH MISMATCH/UNINDEXED")} | {workbookBytes.Length:N0} bytes | SHA-256 {actualHash}");
        }
        lines.Add($"cache-index.json: {new FileInfo(indexPath).Length:N0} bytes");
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
        if (!RobotsTxtPolicy.IsAllowed(robots, uri, "bsdata-to-warorgan/0.1.1"))
            throw new InvalidOperationException($"Wahapedia robots.txt disallows {uri.AbsolutePath}; download stopped.");
    }

    private static async Task<string> GetTextAsync(HttpClient client, Uri uri, CancellationToken token) =>
        Encoding.UTF8.GetString(await GetBytesAsync(client, uri, token));

    private static async Task<byte[]> GetBytesAsync(HttpClient client, Uri uri, CancellationToken token)
    {
        const int maxAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, token);
                if (response.StatusCode is System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.TooManyRequests)
                    throw new HttpRequestException($"Wahapedia refused {uri} with HTTP {(int)response.StatusCode}. No retry or workaround was attempted.");
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsByteArrayAsync(token);
            }
            catch (TaskCanceledException) when (!token.IsCancellationRequested && attempt < maxAttempts)
            {
                await Task.Delay(TimeSpan.FromSeconds(2 * attempt), token);
            }
            catch (HttpRequestException ex) when (
                attempt < maxAttempts &&
                (ex.StatusCode is null || (int)ex.StatusCode.Value >= 500))
            {
                await Task.Delay(TimeSpan.FromSeconds(2 * attempt), token);
            }
        }
    }
}
