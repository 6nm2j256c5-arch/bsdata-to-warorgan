using WarOrganConverter.Cache;

namespace WarOrganConverter;

public static class WahapediaCacheCommand
{
    public static async Task<int> RunAsync(string[] args)
    {
        if (args.Length == 0)
        {
            PrintUsage();
            return 2;
        }

        var command = args[0].ToLowerInvariant();
        var cacheDir = Value(args, "--cache-dir") ?? WahapediaCacheService.DefaultCacheDirectory;
        var factions = Values(args, "--faction");
        using var cache = new WahapediaCacheService(cacheDir);

        try
        {
            switch (command)
            {
                case "status":
                {
                    var pages = await cache.GetStatusAsync();
                    Console.WriteLine($"Cache: {cacheDir}");
                    if (pages.Count == 0)
                    {
                        Console.WriteLine("No cached Wahapedia pages.");
                        return 0;
                    }
                    foreach (var page in pages)
                        Console.WriteLine($"{page.Key}: {(page.Exists ? "cached" : "missing")} | HTTP {page.StatusCode} | {page.FetchedAt:u} | {page.SizeBytes} bytes | {page.Url}");
                    return 0;
                }
                case "rebuild":
                {
                    if (factions.Count == 0)
                    {
                        Console.Error.WriteLine("cache rebuild requires at least one --faction <name>.");
                        return 2;
                    }
                    var result = await cache.RebuildAsync(factions);
                    PrintResult(result);
                    return result.Success ? 0 : result.Blocked ? 3 : 1;
                }
                case "refresh":
                {
                    if (factions.Count != 1)
                    {
                        Console.Error.WriteLine("cache refresh requires exactly one --faction <name>.");
                        return 2;
                    }
                    var result = await cache.RefreshFactionAsync(factions[0]);
                    PrintResult(result);
                    return result.Success ? 0 : result.Blocked ? 3 : 1;
                }
                case "clear":
                {
                    if (!args.Contains("--yes", StringComparer.Ordinal))
                    {
                        Console.Write($"Delete the entire Wahapedia cache at '{cacheDir}'? [y/N] ");
                        var answer = Console.ReadLine();
                        if (!string.Equals(answer, "y", StringComparison.OrdinalIgnoreCase)
                            && !string.Equals(answer, "yes", StringComparison.OrdinalIgnoreCase))
                        {
                            Console.WriteLine("Cancelled; cache was not changed.");
                            return 0;
                        }
                    }
                    cache.Clear();
                    Console.WriteLine($"Deleted Wahapedia cache: {cacheDir}");
                    return 0;
                }
                default:
                    PrintUsage();
                    return 2;
            }
        }
        catch (WahapediaBlockedException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 3;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Wahapedia cache error: {ex.Message}");
            return 1;
        }
    }

    private static string? Value(string[] args, string name)
    {
        var index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    private static List<string> Values(string[] args, string name)
    {
        var values = new List<string>();
        for (var i = 0; i < args.Length - 1; i++)
            if (args[i] == name && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
                values.Add(args[i + 1]);
        return values;
    }

    private static void PrintResult(CacheFetchResult result)
    {
        foreach (var key in result.Downloaded) Console.WriteLine($"Downloaded: {key}");
        foreach (var key in result.NotModified) Console.WriteLine($"Not modified: {key}");
        foreach (var failure in result.Failures) Console.Error.WriteLine($"Stopped: {failure}");
        if (result.Success) Console.WriteLine("Wahapedia cache update completed.");
    }

    private static void PrintUsage()
    {
        Console.WriteLine("""
            cache status [--cache-dir <folder>]
            cache rebuild --faction <name> [--faction <name> ...] [--cache-dir <folder>]
            cache refresh --faction <name> [--cache-dir <folder>]
            cache clear [--cache-dir <folder>] [--yes]

            Rebuild fetches the 11th-edition Core Rules page and each requested faction page.
            Requests follow robots.txt, use conditional ETag/Last-Modified headers, and are rate-limited.
            HTTP 403/429 or a robots.txt disallow stops fetching; no workaround is attempted.
            """);
    }
}
