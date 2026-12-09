using System.Text.RegularExpressions;

namespace WarOrganConverter.Import;

/// <summary>
/// Minimal robots.txt evaluator for the project's own User-Agent.
/// Consecutive User-agent lines belong to one group; specific matching groups
/// take precedence over the wildcard group. Longest matching path wins and
/// Allow wins ties. Supports '*' and terminal '
/// </summary>
public static class RobotsTxtPolicy
{
    private sealed record Group(IReadOnlyList<string> Agents, IReadOnlyList<(string Path, bool Allow)> Rules);

    public static bool IsAllowed(string robotsText, Uri uri, string userAgent)
    {
        ArgumentNullException.ThrowIfNull(robotsText);
        ArgumentNullException.ThrowIfNull(uri);
        ArgumentException.ThrowIfNullOrWhiteSpace(userAgent);

        var groups = ParseGroups(robotsText);
        var matchingSpecific = groups
            .Where(group => group.Agents.Any(agent =>
                agent != "*" && userAgent.Contains(agent, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var selected = matchingSpecific.Count > 0
            ? matchingSpecific
            : groups.Where(group => group.Agents.Contains("*", StringComparer.Ordinal)).ToList();

        var path = uri.PathAndQuery;
        var rules = selected.SelectMany(group => group.Rules)
            .Where(rule => rule.Path.Length > 0 && Matches(rule.Path, path))
            .ToArray();
        if (rules.Length == 0) return true;

        var longest = rules.Max(rule => Specificity(rule.Path));
        return rules.Where(rule => Specificity(rule.Path) == longest).Any(rule => rule.Allow);
    }

    private static bool Matches(string pattern, string path)
    {
        var anchored = pattern.EndsWith('    {
        var groups = new List<Group>();
        var agents = new List<string>();
        var rules = new List<(string Path, bool Allow)>();
        var hasDirectives = false;

        void Flush()
        {
            if (agents.Count > 0)
                groups.Add(new Group(agents.ToArray(), rules.ToArray()));
            agents.Clear();
            rules.Clear();
            hasDirectives = false;
        }

        foreach (var raw in robotsText.Replace("\r", "").Split('\n'))
        {
            var line = raw.Split('#', 2)[0].Trim();
            if (line.Length == 0) continue;

            var separator = line.IndexOf(':');
            if (separator <= 0) continue;
            var directive = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();

            if (directive.Equals("User-agent", StringComparison.OrdinalIgnoreCase))
            {
                if (hasDirectives) Flush();
                if (value.Length > 0) agents.Add(value);
                continue;
            }

            if (agents.Count == 0) continue;
            if (directive.Equals("Disallow", StringComparison.OrdinalIgnoreCase))
            {
                hasDirectives = true;
                if (value.Length > 0) rules.Add((value, false));
            }
            else if (directive.Equals("Allow", StringComparison.OrdinalIgnoreCase))
            {
                hasDirectives = true;
                if (value.Length > 0) rules.Add((value, true));
            }
            else if (directive.Equals("Crawl-delay", StringComparison.OrdinalIgnoreCase))
            {
                hasDirectives = true;
            }
        }

        Flush();
        return groups;
    }
}
 path patterns.
/// </summary>
public static class RobotsTxtPolicy
{
    private sealed record Group(IReadOnlyList<string> Agents, IReadOnlyList<(string Path, bool Allow)> Rules);

    public static bool IsAllowed(string robotsText, Uri uri, string userAgent)
    {
        ArgumentNullException.ThrowIfNull(robotsText);
        ArgumentNullException.ThrowIfNull(uri);
        ArgumentException.ThrowIfNullOrWhiteSpace(userAgent);

        var groups = ParseGroups(robotsText);
        var matchingSpecific = groups
            .Where(group => group.Agents.Any(agent =>
                agent != "*" && userAgent.Contains(agent, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var selected = matchingSpecific.Count > 0
            ? matchingSpecific
            : groups.Where(group => group.Agents.Contains("*", StringComparer.Ordinal)).ToList();

        var rules = selected.SelectMany(group => group.Rules)
            .Where(rule => rule.Path.Length > 0 && uri.AbsolutePath.StartsWith(rule.Path, StringComparison.Ordinal))
            .ToArray();
        if (rules.Length == 0) return true;

        var longest = rules.Max(rule => rule.Path.Length);
        return rules.Where(rule => rule.Path.Length == longest).Any(rule => rule.Allow);
    }

    private static List<Group> ParseGroups(string robotsText)
    {
        var groups = new List<Group>();
        var agents = new List<string>();
        var rules = new List<(string Path, bool Allow)>();
        var hasDirectives = false;

        void Flush()
        {
            if (agents.Count > 0)
                groups.Add(new Group(agents.ToArray(), rules.ToArray()));
            agents.Clear();
            rules.Clear();
            hasDirectives = false;
        }

        foreach (var raw in robotsText.Replace("\r", "").Split('\n'))
        {
            var line = raw.Split('#', 2)[0].Trim();
            if (line.Length == 0) continue;

            var separator = line.IndexOf(':');
            if (separator <= 0) continue;
            var directive = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();

            if (directive.Equals("User-agent", StringComparison.OrdinalIgnoreCase))
            {
                if (hasDirectives) Flush();
                if (value.Length > 0) agents.Add(value);
                continue;
            }

            if (agents.Count == 0) continue;
            if (directive.Equals("Disallow", StringComparison.OrdinalIgnoreCase))
            {
                hasDirectives = true;
                if (value.Length > 0) rules.Add((value, false));
            }
            else if (directive.Equals("Allow", StringComparison.OrdinalIgnoreCase))
            {
                hasDirectives = true;
                if (value.Length > 0) rules.Add((value, true));
            }
            else if (directive.Equals("Crawl-delay", StringComparison.OrdinalIgnoreCase))
            {
                hasDirectives = true;
            }
        }

        Flush();
        return groups;
    }
}
);
        var body = anchored ? pattern[..^1] : pattern;
        var expression = "^" + Regex.Escape(body).Replace(@"\\*", ".*") + (anchored ? "$" : "");
        return Regex.IsMatch(path, expression, RegexOptions.CultureInvariant);
    }

    private static int Specificity(string pattern) =>
        pattern.Count(character => character != '*' && character != '    {
        var groups = new List<Group>();
        var agents = new List<string>();
        var rules = new List<(string Path, bool Allow)>();
        var hasDirectives = false;

        void Flush()
        {
            if (agents.Count > 0)
                groups.Add(new Group(agents.ToArray(), rules.ToArray()));
            agents.Clear();
            rules.Clear();
            hasDirectives = false;
        }

        foreach (var raw in robotsText.Replace("\r", "").Split('\n'))
        {
            var line = raw.Split('#', 2)[0].Trim();
            if (line.Length == 0) continue;

            var separator = line.IndexOf(':');
            if (separator <= 0) continue;
            var directive = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();

            if (directive.Equals("User-agent", StringComparison.OrdinalIgnoreCase))
            {
                if (hasDirectives) Flush();
                if (value.Length > 0) agents.Add(value);
                continue;
            }

            if (agents.Count == 0) continue;
            if (directive.Equals("Disallow", StringComparison.OrdinalIgnoreCase))
            {
                hasDirectives = true;
                if (value.Length > 0) rules.Add((value, false));
            }
            else if (directive.Equals("Allow", StringComparison.OrdinalIgnoreCase))
            {
                hasDirectives = true;
                if (value.Length > 0) rules.Add((value, true));
            }
            else if (directive.Equals("Crawl-delay", StringComparison.OrdinalIgnoreCase))
            {
                hasDirectives = true;
            }
        }

        Flush();
        return groups;
    }
}
 path patterns.
/// </summary>
public static class RobotsTxtPolicy
{
    private sealed record Group(IReadOnlyList<string> Agents, IReadOnlyList<(string Path, bool Allow)> Rules);

    public static bool IsAllowed(string robotsText, Uri uri, string userAgent)
    {
        ArgumentNullException.ThrowIfNull(robotsText);
        ArgumentNullException.ThrowIfNull(uri);
        ArgumentException.ThrowIfNullOrWhiteSpace(userAgent);

        var groups = ParseGroups(robotsText);
        var matchingSpecific = groups
            .Where(group => group.Agents.Any(agent =>
                agent != "*" && userAgent.Contains(agent, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var selected = matchingSpecific.Count > 0
            ? matchingSpecific
            : groups.Where(group => group.Agents.Contains("*", StringComparer.Ordinal)).ToList();

        var rules = selected.SelectMany(group => group.Rules)
            .Where(rule => rule.Path.Length > 0 && uri.AbsolutePath.StartsWith(rule.Path, StringComparison.Ordinal))
            .ToArray();
        if (rules.Length == 0) return true;

        var longest = rules.Max(rule => rule.Path.Length);
        return rules.Where(rule => rule.Path.Length == longest).Any(rule => rule.Allow);
    }

    private static List<Group> ParseGroups(string robotsText)
    {
        var groups = new List<Group>();
        var agents = new List<string>();
        var rules = new List<(string Path, bool Allow)>();
        var hasDirectives = false;

        void Flush()
        {
            if (agents.Count > 0)
                groups.Add(new Group(agents.ToArray(), rules.ToArray()));
            agents.Clear();
            rules.Clear();
            hasDirectives = false;
        }

        foreach (var raw in robotsText.Replace("\r", "").Split('\n'))
        {
            var line = raw.Split('#', 2)[0].Trim();
            if (line.Length == 0) continue;

            var separator = line.IndexOf(':');
            if (separator <= 0) continue;
            var directive = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();

            if (directive.Equals("User-agent", StringComparison.OrdinalIgnoreCase))
            {
                if (hasDirectives) Flush();
                if (value.Length > 0) agents.Add(value);
                continue;
            }

            if (agents.Count == 0) continue;
            if (directive.Equals("Disallow", StringComparison.OrdinalIgnoreCase))
            {
                hasDirectives = true;
                if (value.Length > 0) rules.Add((value, false));
            }
            else if (directive.Equals("Allow", StringComparison.OrdinalIgnoreCase))
            {
                hasDirectives = true;
                if (value.Length > 0) rules.Add((value, true));
            }
            else if (directive.Equals("Crawl-delay", StringComparison.OrdinalIgnoreCase))
            {
                hasDirectives = true;
            }
        }

        Flush();
        return groups;
    }
}
);

    private static List<Group> ParseGroups(string robotsText)
    {
        var groups = new List<Group>();
        var agents = new List<string>();
        var rules = new List<(string Path, bool Allow)>();
        var hasDirectives = false;

        void Flush()
        {
            if (agents.Count > 0)
                groups.Add(new Group(agents.ToArray(), rules.ToArray()));
            agents.Clear();
            rules.Clear();
            hasDirectives = false;
        }

        foreach (var raw in robotsText.Replace("\r", "").Split('\n'))
        {
            var line = raw.Split('#', 2)[0].Trim();
            if (line.Length == 0) continue;

            var separator = line.IndexOf(':');
            if (separator <= 0) continue;
            var directive = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();

            if (directive.Equals("User-agent", StringComparison.OrdinalIgnoreCase))
            {
                if (hasDirectives) Flush();
                if (value.Length > 0) agents.Add(value);
                continue;
            }

            if (agents.Count == 0) continue;
            if (directive.Equals("Disallow", StringComparison.OrdinalIgnoreCase))
            {
                hasDirectives = true;
                if (value.Length > 0) rules.Add((value, false));
            }
            else if (directive.Equals("Allow", StringComparison.OrdinalIgnoreCase))
            {
                hasDirectives = true;
                if (value.Length > 0) rules.Add((value, true));
            }
            else if (directive.Equals("Crawl-delay", StringComparison.OrdinalIgnoreCase))
            {
                hasDirectives = true;
            }
        }

        Flush();
        return groups;
    }
}
 path patterns.
/// </summary>
public static class RobotsTxtPolicy
{
    private sealed record Group(IReadOnlyList<string> Agents, IReadOnlyList<(string Path, bool Allow)> Rules);

    public static bool IsAllowed(string robotsText, Uri uri, string userAgent)
    {
        ArgumentNullException.ThrowIfNull(robotsText);
        ArgumentNullException.ThrowIfNull(uri);
        ArgumentException.ThrowIfNullOrWhiteSpace(userAgent);

        var groups = ParseGroups(robotsText);
        var matchingSpecific = groups
            .Where(group => group.Agents.Any(agent =>
                agent != "*" && userAgent.Contains(agent, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var selected = matchingSpecific.Count > 0
            ? matchingSpecific
            : groups.Where(group => group.Agents.Contains("*", StringComparer.Ordinal)).ToList();

        var rules = selected.SelectMany(group => group.Rules)
            .Where(rule => rule.Path.Length > 0 && uri.AbsolutePath.StartsWith(rule.Path, StringComparison.Ordinal))
            .ToArray();
        if (rules.Length == 0) return true;

        var longest = rules.Max(rule => rule.Path.Length);
        return rules.Where(rule => rule.Path.Length == longest).Any(rule => rule.Allow);
    }

    private static List<Group> ParseGroups(string robotsText)
    {
        var groups = new List<Group>();
        var agents = new List<string>();
        var rules = new List<(string Path, bool Allow)>();
        var hasDirectives = false;

        void Flush()
        {
            if (agents.Count > 0)
                groups.Add(new Group(agents.ToArray(), rules.ToArray()));
            agents.Clear();
            rules.Clear();
            hasDirectives = false;
        }

        foreach (var raw in robotsText.Replace("\r", "").Split('\n'))
        {
            var line = raw.Split('#', 2)[0].Trim();
            if (line.Length == 0) continue;

            var separator = line.IndexOf(':');
            if (separator <= 0) continue;
            var directive = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();

            if (directive.Equals("User-agent", StringComparison.OrdinalIgnoreCase))
            {
                if (hasDirectives) Flush();
                if (value.Length > 0) agents.Add(value);
                continue;
            }

            if (agents.Count == 0) continue;
            if (directive.Equals("Disallow", StringComparison.OrdinalIgnoreCase))
            {
                hasDirectives = true;
                if (value.Length > 0) rules.Add((value, false));
            }
            else if (directive.Equals("Allow", StringComparison.OrdinalIgnoreCase))
            {
                hasDirectives = true;
                if (value.Length > 0) rules.Add((value, true));
            }
            else if (directive.Equals("Crawl-delay", StringComparison.OrdinalIgnoreCase))
            {
                hasDirectives = true;
            }
        }

        Flush();
        return groups;
    }
}
