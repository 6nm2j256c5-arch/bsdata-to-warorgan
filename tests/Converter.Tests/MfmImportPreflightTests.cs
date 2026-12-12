using WarOrganConverter.Emit;

namespace Converter.Tests;

public class MfmImportPreflightTests
{
    private static MfmCaptureProvenance ValidProvenance() => new(
        "v1.7",
        "https://40k-rules.warhammer-community.com/en/death-guard",
        new DateTimeOffset(2026, 12, 12, 6, 33, 19, TimeSpan.Zero),
        new string('a', 64));

    private static MfmImportPlan ValidPlan() => new(
        ["Mortarion|1", "Plague Marines|5", "Plague Marines|7"],
        [
            new("Mortarion|1", 390, 390),
            new("Plague Marines|5", 100, 100),
            new("Plague Marines|7", 125, 125)
        ],
        ["Champions of Contagion", "Contagion Engines", "Death Lord's Chosen"],
        [
            new("Champions of Contagion", 2, 2),
            new("Contagion Engines", 1, 1),
            new("Death Lord's Chosen", 2, 2)
        ],
        ["Defiler|heavy missile launcher|hades lascannon", "Defiler|heavy baleflamer|hades lascannon"],
        [
            new("Defiler|heavy missile launcher|hades lascannon", 10, 10),
            new("Defiler|heavy baleflamer|hades lascannon", 10, 10)
        ]);

    [Fact]
    public void Complete_exactly_reconciled_candidate_passes()
    {
        var result = MfmImportPreflight.Validate(ValidProvenance(), ValidPlan());

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }


    [Fact]
    public void Candidate_price_mismatch_blocks_preflight_even_when_all_keys_match()
    {
        var plan = ValidPlan() with
        {
            UnitPointTiers =
            [
                new("Mortarion|1", 395, 390),
                new("Plague Marines|5", 100, 100),
                new("Plague Marines|7", 125, 125)
            ]
        };

        var result = MfmImportPreflight.Validate(ValidProvenance(), plan);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("candidate cost 395 does not match official cost 390", StringComparison.Ordinal));
    }

    [Fact]
    public void Missing_official_cost_blocks_preflight()
    {
        var plan = ValidPlan() with
        {
            WargearCosts =
            [
                new("Defiler|heavy missile launcher|hades lascannon", 10, 10),
                new("Defiler|heavy baleflamer|hades lascannon", 10)
            ]
        };

        var result = MfmImportPreflight.Validate(ValidProvenance(), plan);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("has no reconciled official cost", StringComparison.Ordinal));
    }

    [Fact]
    public void Missing_unit_tier_blocks_preflight()
    {
        var plan = ValidPlan() with
        {
            UnitPointTiers = [new("Mortarion|1", 390, 390), new("Plague Marines|7", 125, 125)]
        };

        var result = MfmImportPreflight.Validate(ValidProvenance(), plan);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("Plague Marines|5", StringComparison.Ordinal));
    }

    [Fact]
    public void Duplicate_candidate_mapping_is_ambiguous_and_blocks_preflight()
    {
        var plan = ValidPlan() with
        {
            UnitPointTiers =
            [
                new("Mortarion|1", 390, 390),
                new("Plague Marines|5", 100, 100),
                new("Plague Marines|5", 100, 100),
                new("Plague Marines|7", 125, 125)
            ]
        };

        var result = MfmImportPreflight.Validate(ValidProvenance(), plan);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("duplicated or ambiguous", StringComparison.Ordinal));
    }

    [Fact]
    public void Missing_detachment_blocks_preflight_without_mutating_candidate_records()
    {
        var original = ValidPlan();
        var plan = original with
        {
            DetachmentCosts = original.DetachmentCosts.Where(x => x.Key != "Contagion Engines").ToArray()
        };

        var result = MfmImportPreflight.Validate(ValidProvenance(), plan);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("Contagion Engines", StringComparison.Ordinal));
        Assert.Equal(2, original.DetachmentCosts.Single(x => x.Key == "Champions of Contagion").Cost);
        Assert.Equal(1, original.DetachmentCosts.Single(x => x.Key == "Contagion Engines").Cost);
    }

    [Fact]
    public void Missing_paid_wargear_entry_blocks_preflight_independently()
    {
        var plan = ValidPlan() with
        {
            WargearCosts = [new("Defiler|heavy missile launcher|hades lascannon", 10, 10)]
        };

        var result = MfmImportPreflight.Validate(ValidProvenance(), plan);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("heavy baleflamer", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("https://wahapedia.ru/wh40k10ed/factions/death-guard")]
    [InlineData("http://40k-rules.warhammer-community.com/en/death-guard")]
    [InlineData("https://example.com/death-guard")]
    public void Non_official_or_insecure_source_blocks_preflight(string sourceUrl)
    {
        var result = MfmImportPreflight.Validate(
            ValidProvenance() with { SourceUrl = sourceUrl },
            ValidPlan());

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("official rendered host", StringComparison.Ordinal));
    }

    [Fact]
    public void Invalid_capture_hash_blocks_preflight()
    {
        var result = MfmImportPreflight.Validate(
            ValidProvenance() with { RenderedPageSha256 = "not-a-hash" },
            ValidPlan());

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("SHA-256", StringComparison.Ordinal));
    }

    [Fact]
    public void Unexpected_candidate_is_rejected_instead_of_silently_imported()
    {
        var plan = ValidPlan() with
        {
            UnitPointTiers = [.. ValidPlan().UnitPointTiers, new("Great Unclean One|1", 250)]
        };

        var result = MfmImportPreflight.Validate(ValidProvenance(), plan);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("not in the approved Death Guard scope", StringComparison.Ordinal));
    }
}
