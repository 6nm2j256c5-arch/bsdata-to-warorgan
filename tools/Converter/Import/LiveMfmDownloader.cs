using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace WarOrganConverter.Import;

/// <summary>
/// Retrieves the public Munitorum Field Manual root page hosted by Games Workshop.
/// This is a diagnostic HTML snapshot only: it does not select faction data or change dataset points.
/// </summary>
public static class LiveMfmDownloader
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static readonly Dictionary<string, string> FactionSlugs = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Adeptus Custodes"] = "adeptus-custodes",
        ["Chaos Knights"] = "chaos-knights",
        ["Death Guard"] = "death-guard",
        ["Orks"] = "orks"
    };

    public static IReadOnlyCollection<string> SupportedFactions => FactionSlugs.Keys;

    public static async Task<IReadOnlyList<string>> DownloadAsync(
        IEnumerable<string> factions,
        string cacheDirectory,
        bool refresh = false,
        CancellationToken cancellationToken = default)
    {
        var requested = factions.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (requested.Count == 0)
            throw new ArgumentException("Specify at least one faction.", nameof(factions));

        foreach (var faction in requested)
            if (!FactionSlugs.ContainsKey(faction))
                throw new ArgumentException($"Unsupported live MFM faction '{faction}'. Supported: {string.Join(", ", FactionSlugs.Keys)}.");

        Directory.CreateDirectory(cacheDirectory);
        using var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "bsdata-to-warorgan/0.1.1 (+https://github.com/6nm2j256c5-arch/bsdata-to-warorgan; personal-use)");
        var outputs = new List<string>();

        foreach (var faction in requested)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var slug = FactionSlugs[faction];
            // The official manual is a single interactive application at /en;
            // faction selection is client-side, not a documented per-faction URL.
            var url = new Uri("https://mfm.warhammer-community.com/en");
            var stem = $"live-mfm-{slug}";
            var htmlPath = Path.Combine(cacheDirectory, stem + ".html");
            var reportPath = Path.Combine(cacheDirectory, stem + ".text.json");

            if (!refresh && File.Exists(htmlPath) && File.Exists(reportPath))
            {
                outputs.Add(reportPath);
                continue;
            }

            using var response = await client.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();
            var finalUri = response.RequestMessage?.RequestUri;
            if (finalUri is null || finalUri.Scheme != Uri.UriSchemeHttps ||
                !finalUri.Host.Equals("mfm.warhammer-community.com", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Live MFM request for '{faction}' redirected outside the official MFM host.");

            var html = await response.Content.ReadAsStringAsync(cancellationToken);
            var text = HtmlToText(html);
            if (!text.Contains("MUNITORUM FIELD MANUAL", StringComparison.OrdinalIgnoreCase) ||
                !text.Contains(faction.ToUpperInvariant(), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"The official page for '{faction}' did not contain the expected MFM and faction text. No review report was written.");

            var versionMatch = Regex.Match(text, @"\bv\d+(?:\.\d+)+\b", RegexOptions.IgnoreCase);
            if (!versionMatch.Success)
                throw new InvalidDataException($"Could not identify the MFM version on the official page for '{faction}'. No review report was written.");

            var report = new OfficialPdfTextReport
            {
                SourceFile = stem + ".html",
                SourceUrl = finalUri.AbsoluteUri,
                SourceVersion = versionMatch.Value,
                Faction = faction,
                PageCount = 1,
                PagesWithText = 1,
                PagesWithoutText = 0,
                ExtractedUtc = DateTimeOffset.UtcNow,
                Pages =
                [
                    new OfficialPdfTextPage
                    {
                        PageNumber = 1,
                        Text = text,
                        CharacterCount = text.Length,
                        HasExtractableText = true
                    }
                ]
            };

            await File.WriteAllTextAsync(htmlPath, html, cancellationToken);
            await File.WriteAllTextAsync(reportPath, JsonSerializer.Serialize(report, JsonOptions), cancellationToken);
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(html))).ToLowerInvariant();
            await File.WriteAllTextAsync(Path.Combine(cacheDirectory, stem + ".sha256"), hash + "  " + Path.GetFileName(htmlPath) + Environment.NewLine, cancellationToken);
            outputs.Add(reportPath);
            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        }

        return outputs;
    }

    public static string HtmlToText(string html)
    {
        var value = Regex.Replace(html, @"<(script|style|noscript)\b[^>]*>.*?</\1>", " ", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        value = Regex.Replace(value, @"</?(?:br|p|div|li|h[1-6]|section|article|header|footer|tr|td|th|ul|ol|main|nav|button|label)\b[^>]*>", "\n", RegexOptions.IgnoreCase);
        value = Regex.Replace(value, @"<[^>]+>", " ");
        value = WebUtility.HtmlDecode(value).Replace('\u00a0', ' ');
        value = Regex.Replace(value, @"[ \t]+", " ");
        value = Regex.Replace(value, @" *\n *", "\n");
        value = Regex.Replace(value, @"\n{2,}", "\n").Trim();
        return value;
    }
}
