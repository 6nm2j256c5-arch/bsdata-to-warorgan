using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WarOrganConverter.Import;

/// <summary>
/// Downloads official Warhammer Community PDFs into a user-local cache.
/// URLs must be supplied in a manifest after selecting the current files on the official downloads portal.
/// </summary>
public static class OfficialPdfDownloader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public static string DefaultCacheDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "bsdata-to-warorgan", "cache", "official-pdfs");

    public static async Task<string> DownloadAsync(
        string manifestPath,
        string cacheDirectory,
        bool refresh = false,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(manifestPath))
            throw new FileNotFoundException($"Official source manifest was not found: {manifestPath}");

        var manifest = JsonSerializer.Deserialize<List<OfficialPdfSource>>(
            await File.ReadAllTextAsync(manifestPath, cancellationToken), JsonOptions) ?? [];
        if (manifest.Count == 0)
            throw new InvalidDataException("Official source manifest contains no PDF entries.");

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var source in manifest)
        {
            Validate(source);
            if (!ids.Add(source.Id))
                throw new InvalidDataException($"Duplicate official PDF source id: {source.Id}");
        }

        Directory.CreateDirectory(cacheDirectory);
        using var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "bsdata-to-warorgan/0.1.1 (+https://github.com/6nm2j256c5-arch/bsdata-to-warorgan; personal-use)");

        var priorIndexPath = Path.Combine(cacheDirectory, "official-pdf-index.json");
        var priorIndex = File.Exists(priorIndexPath)
            ? JsonSerializer.Deserialize<OfficialPdfCacheIndex>(await File.ReadAllTextAsync(priorIndexPath, cancellationToken), JsonOptions)
            : null;
        var records = new List<OfficialPdfCacheRecord>();
        foreach (var source in manifest)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var fileName = $"{SafeName(source.Id)}.pdf";
            var path = Path.Combine(cacheDirectory, fileName);
            var prior = priorIndex?.Sources.FirstOrDefault(x => x.Id.Equals(source.Id, StringComparison.OrdinalIgnoreCase));
            var sourceUnchanged = prior is not null &&
                prior.Version == source.Version &&
                prior.DownloadUrl == source.DownloadUrl &&
                prior.FileName == fileName;
            if (!refresh && sourceUnchanged && File.Exists(path) && new FileInfo(path).Length > 0)
            {
                var existing = await File.ReadAllBytesAsync(path, cancellationToken);
                records.Add(ToRecord(source, fileName, existing, File.GetLastWriteTimeUtc(path)));
                continue;
            }

            using var response = await client.GetAsync(
                source.DownloadUrl!, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();
            var finalUri = response.RequestMessage?.RequestUri;
            if (finalUri is null || finalUri.Scheme != Uri.UriSchemeHttps || !IsOfficialHost(finalUri.Host))
                throw new InvalidOperationException($"Download for '{source.Id}' redirected outside the official Warhammer Community domain.");
            var mediaType = response.Content.Headers.ContentType?.MediaType;
            var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            if (bytes.Length < 5 || !bytes.AsSpan(0, 5).SequenceEqual("%PDF-"u8))
                throw new InvalidDataException($"Downloaded file for '{source.Id}' is not a PDF (Content-Type: {mediaType ?? "unknown"}).");

            await File.WriteAllBytesAsync(path, bytes, cancellationToken);
            records.Add(ToRecord(source, fileName, bytes, DateTime.UtcNow));
            // Be polite to the official host when a manifest contains several files.
            await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
        }

        var index = new OfficialPdfCacheIndex
        {
            RetrievedUtc = DateTimeOffset.UtcNow,
            Sources = records
        };
        await File.WriteAllTextAsync(Path.Combine(cacheDirectory, "official-pdf-index.json"),
            JsonSerializer.Serialize(index, JsonOptions), cancellationToken);
        return cacheDirectory;
    }

    public static string Status(string cacheDirectory)
    {
        var indexPath = Path.Combine(cacheDirectory, "official-pdf-index.json");
        if (!File.Exists(indexPath)) return $"Official PDF cache index not found: {cacheDirectory}";
        var index = JsonSerializer.Deserialize<OfficialPdfCacheIndex>(File.ReadAllText(indexPath), JsonOptions);
        if (index is null) return "Official PDF cache index is invalid.";
        var lines = new List<string> { $"Official PDF cache: {cacheDirectory}" };
        foreach (var source in index.Sources)
        {
            var path = Path.Combine(cacheDirectory, source.FileName);
            lines.Add(File.Exists(path)
                ? $"{source.Id}: {source.Title} | {source.Version} | {new FileInfo(path).Length:N0} bytes | SHA-256 {source.Sha256}"
                : $"{source.Id}: missing cached file {source.FileName}");
        }
        return string.Join(Environment.NewLine, lines);
    }

    public static void Clear(string cacheDirectory)
    {
        if (Directory.Exists(cacheDirectory)) Directory.Delete(cacheDirectory, recursive: true);
    }

    private static void Validate(OfficialPdfSource source)
    {
        if (string.IsNullOrWhiteSpace(source.Id) || string.IsNullOrWhiteSpace(source.Title) ||
            string.IsNullOrWhiteSpace(source.DocumentType) || string.IsNullOrWhiteSpace(source.Version) ||
            string.IsNullOrWhiteSpace(source.LandingPage) || string.IsNullOrWhiteSpace(source.DownloadUrl))
            throw new InvalidDataException("Each official PDF entry needs id, title, documentType, version, landingPage and downloadUrl.");

        if (!Uri.TryCreate(source.LandingPage, UriKind.Absolute, out var landing) ||
            landing.Scheme != Uri.UriSchemeHttps || !IsOfficialHost(landing.Host))
            throw new InvalidDataException($"Landing page for '{source.Id}' must be an HTTPS Warhammer Community URL.");

        if (!Uri.TryCreate(source.DownloadUrl, UriKind.Absolute, out var download) ||
            download.Scheme != Uri.UriSchemeHttps || !IsOfficialHost(download.Host))
            throw new InvalidDataException($"Download URL for '{source.Id}' must be an HTTPS Warhammer Community asset URL.");
    }

    private static bool IsOfficialHost(string host) =>
        host.Equals("warhammer-community.com", StringComparison.OrdinalIgnoreCase) ||
        host.EndsWith(".warhammer-community.com", StringComparison.OrdinalIgnoreCase);

    private static OfficialPdfCacheRecord ToRecord(
        OfficialPdfSource source, string fileName, byte[] bytes, DateTime timestamp) => new()
    {
        Id = source.Id,
        Title = source.Title,
        Faction = source.Faction,
        DocumentType = source.DocumentType,
        Version = source.Version,
        EffectiveDate = source.EffectiveDate,
        LandingPage = source.LandingPage,
        DownloadUrl = source.DownloadUrl!,
        FileName = fileName,
        Bytes = bytes.Length,
        Sha256 = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),
        RetrievedUtc = new DateTimeOffset(DateTime.SpecifyKind(timestamp, DateTimeKind.Utc))
    };

    private static string SafeName(string value)
    {
        var safe = new string(value.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '-').ToArray());
        return safe.Trim('-');
    }
}

public sealed class OfficialPdfSource
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Faction { get; set; }
    public string DocumentType { get; set; } = "";
    public string Version { get; set; } = "";
    public string? EffectiveDate { get; set; }
    public string LandingPage { get; set; } = "";
    public string? DownloadUrl { get; set; }
}

public sealed class OfficialPdfCacheIndex
{
    public DateTimeOffset RetrievedUtc { get; set; }
    public List<OfficialPdfCacheRecord> Sources { get; set; } = [];
}

public sealed class OfficialPdfCacheRecord
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Faction { get; set; }
    public string DocumentType { get; set; } = "";
    public string Version { get; set; } = "";
    public string? EffectiveDate { get; set; }
    public string LandingPage { get; set; } = "";
    public string DownloadUrl { get; set; } = "";
    public string FileName { get; set; } = "";
    public long Bytes { get; set; }
    public string Sha256 { get; set; } = "";
    public DateTimeOffset RetrievedUtc { get; set; }
}
