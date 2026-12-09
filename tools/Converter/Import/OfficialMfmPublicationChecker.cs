using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace WarOrganConverter.Import;

/// <summary>
/// Reads the official Warhammer 40,000 downloads listing for the MFM's displayed update date.
/// This is publication metadata only; it does not parse points or faction rows.
/// </summary>
public static class OfficialMfmPublicationChecker
{
    private static readonly Uri DownloadsPage =
        new("https://www.warhammer-community.com/en-gb/downloads/warhammer-40000/");

    public static async Task<DateOnly> CheckPublishedDateAsync(CancellationToken cancellationToken = default)
    {
        using var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "bsdata-to-warorgan/0.1.1 (+https://github.com/6nm2j256c5-arch/bsdata-to-warorgan; personal-use)");

        var robotsUri = new Uri("https://www.warhammer-community.com/robots.txt");
        var robots = await client.GetStringAsync(robotsUri, cancellationToken);
        if (!RobotsTxtPolicy.IsAllowed(robots, DownloadsPage, "bsdata-to-warorgan/0.1.1"))
            throw new InvalidOperationException($"Warhammer Community robots.txt disallows {DownloadsPage.AbsolutePath}; check stopped.");

        await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
        using var response = await client.GetAsync(DownloadsPage, cancellationToken);
        response.EnsureSuccessStatusCode();
        var finalUri = response.RequestMessage?.RequestUri;
        if (finalUri is null || finalUri.Scheme != Uri.UriSchemeHttps ||
            !finalUri.Host.Equals("www.warhammer-community.com", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Official downloads request redirected outside warhammer-community.com.");

        var html = await response.Content.ReadAsStringAsync(cancellationToken);
        return ParsePublishedDate(LiveMfmDownloader.HtmlToText(html));
    }

    public static DateOnly ParsePublishedDate(string pageText)
    {
        var match = Regex.Match(pageText,
            @"Munitorum Field Manual[\s\S]{0,1200}?updated\s+(\d{1,2}/\d{1,2}/\d{4})",
            RegexOptions.IgnoreCase);
        if (!match.Success ||
            !DateOnly.TryParseExact(match.Groups[1].Value, "d/M/yyyy",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            throw new InvalidDataException("Could not identify the displayed Munitorum Field Manual update date on the official downloads page.");
        return date;
    }
}
