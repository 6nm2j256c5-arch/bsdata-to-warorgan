using WarOrganConverter.Import;

namespace Converter.Tests;

public class RobotsTxtPolicyTests
{
    private static readonly Uri ExportUri = new("https://wahapedia.ru/wh40k11ed/the-rules/data-export/");

    [Fact]
    public void Applies_wildcard_group_when_no_specific_group_matches()
    {
        const string robots = """
            User-agent: *
            Disallow: /wh40k11ed/private/
            Allow: /wh40k11ed/the-rules/
            """;

        Assert.True(RobotsTxtPolicy.IsAllowed(robots, ExportUri, "bsdata-to-warorgan/0.1"));
        Assert.False(RobotsTxtPolicy.IsAllowed(robots,
            new Uri("https://wahapedia.ru/wh40k11ed/private/file.csv"), "bsdata-to-warorgan/0.1"));
    }

    [Fact]
    public void Specific_user_agent_group_takes_precedence_over_wildcard()
    {
        const string robots = """
            User-agent: *
            Disallow: /wh40k11ed/

            User-agent: bsdata-to-warorgan
            Allow: /wh40k11ed/the-rules/
            """;

        Assert.True(RobotsTxtPolicy.IsAllowed(robots, ExportUri, "bsdata-to-warorgan/0.1"));
        Assert.False(RobotsTxtPolicy.IsAllowed(robots, ExportUri, "another-crawler/1.0"));
    }

    [Fact]
    public void Combines_consecutive_user_agents_and_prefers_longest_rule_with_allow_on_tie()
    {
        const string robots = """
            User-agent: crawler-a
            User-agent: bsdata-to-warorgan
            Disallow: /wh40k11ed/
            Allow: /wh40k11ed/the-rules/
            Disallow: /wh40k11ed/the-rules/data-export/
            Allow: /wh40k11ed/the-rules/data-export/
            """;

        Assert.True(RobotsTxtPolicy.IsAllowed(robots, ExportUri, "bsdata-to-warorgan/0.1"));
    }
    [Fact]
    public void Supports_wildcard_and_end_anchored_paths()
    {
        const string robots = """
            User-agent: *
            Disallow: /wh40k11ed/*.csv$
            Allow: /wh40k11ed/the-rules/data-export/
            """;

        Assert.False(RobotsTxtPolicy.IsAllowed(robots,
            new Uri("https://wahapedia.ru/wh40k11ed/files/export.csv"), "bsdata-to-warorgan/0.1"));
        Assert.True(RobotsTxtPolicy.IsAllowed(robots,
            new Uri("https://wahapedia.ru/wh40k11ed/files/export.csv?download=1"), "bsdata-to-warorgan/0.1"));
        Assert.True(RobotsTxtPolicy.IsAllowed(robots, ExportUri, "bsdata-to-warorgan/0.1"));
    }

    [Fact]
    public void Does_not_match_a_user_agent_by_partial_substring()
    {
        const string robots = """
            User-agent: data-to-warorgan
            Disallow: /
            User-agent: *
            Allow: /wh40k11ed/
            """;

        Assert.True(RobotsTxtPolicy.IsAllowed(robots, ExportUri, "bsdata-to-warorgan/0.1"));
    }

}
