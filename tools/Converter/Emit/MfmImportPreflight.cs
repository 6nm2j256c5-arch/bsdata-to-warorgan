using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace WarOrganConverter.Emit;

/// <summary>
/// Validates a complete, explicitly reconciled Death Guard MFM candidate before any dataset object is mutated.
/// This class deliberately has no references to mutable WarOrgan models and performs no application.
/// </summary>
public static class MfmImportPreflight
{
    private const string OfficialHost = "40k-rules.warhammer-community.com";
    private static readonly Regex Sha256Pattern = new("^[0-9a-fA-F]{64}$", RegexOptions.CultureInvariant);

    public static MfmPreflightResult Validate(
        MfmCaptureProvenance provenance,
        MfmImportPlan plan)
    {
        ArgumentNullException.ThrowIfNull(provenance);
        ArgumentNullException.ThrowIfNull(plan);

        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(provenance.Version))
            errors.Add("MFM version is missing.");
        if (!Uri.TryCreate(provenance.SourceUrl, UriKind.Absolute, out var sourceUri)
            || sourceUri.Scheme != Uri.UriSchemeHttps
            || !string.Equals(sourceUri.Host, OfficialHost, StringComparison.OrdinalIgnoreCase))
            errors.Add($"Capture source must be the official rendered host '{OfficialHost}'.");
        if (provenance.CapturedAtUtc.Offset != TimeSpan.Zero)
            errors.Add("Capture timestamp must be UTC (zero offset).");
        if (!Sha256Pattern.IsMatch(provenance.RenderedPageSha256 ?? string.Empty))
            errors.Add("Rendered-page SHA-256 must contain exactly 64 hexadecimal characters.");

        ValidateKeys("unit point tier", plan.RequiredUnitTierKeys, plan.UnitPointTiers.Select(x => x.Key), errors);
        ValidateKeys("detachment", plan.RequiredDetachmentKeys, plan.DetachmentCosts.Select(x => x.Key), errors);
        ValidateKeys("paid wargear", plan.RequiredWargearKeys, plan.WargearCosts.Select(x => x.Key), errors);

        foreach (var tier in plan.UnitPointTiers)
        {
            if (tier.Cost <= 0) errors.Add($"Unit point tier '{tier.Key}' must have a positive cost.");
            ValidateOfficialCost("Unit point tier", tier.Key, tier.Cost, tier.OfficialCost, errors);
        }
        foreach (var detachment in plan.DetachmentCosts)
        {
            if (detachment.Cost < 0) errors.Add($"Detachment '{detachment.Key}' cannot have a negative cost.");
            ValidateOfficialCost("Detachment", detachment.Key, detachment.Cost, detachment.OfficialCost, errors);
        }
        foreach (var wargear in plan.WargearCosts)
        {
            if (wargear.Cost < 0) errors.Add($"Paid wargear '{wargear.Key}' cannot have a negative cost.");
            ValidateOfficialCost("Paid wargear", wargear.Key, wargear.Cost, wargear.OfficialCost, errors);
        }

        return new MfmPreflightResult(errors.Count == 0, errors);
    }

    private static void ValidateOfficialCost(
        string category,
        string key,
        int candidateCost,
        int? officialCost,
        ICollection<string> errors)
    {
        if (officialCost is null)
        {
            errors.Add($"{category} '{key}' has no reconciled official cost.");
            return;
        }

        if (candidateCost != officialCost.Value)
            errors.Add($"{category} '{key}' candidate cost {candidateCost} does not match official cost {officialCost.Value}.");
    }

    private static void ValidateKeys(
        string category,
        IReadOnlyCollection<string> requiredKeys,
        IEnumerable<string> candidateKeys,
        ICollection<string> errors)
    {
        var required = requiredKeys.Select(Normalize).ToArray();
        var candidates = candidateKeys.Select(Normalize).ToArray();

        if (required.Any(string.IsNullOrWhiteSpace))
            errors.Add($"Required {category} keys contain an empty value.");
        if (candidates.Any(string.IsNullOrWhiteSpace))
            errors.Add($"Candidate {category} keys contain an empty value.");

        var duplicateRequired = required.GroupBy(x => x, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1).Select(g => g.Key);
        foreach (var key in duplicateRequired)
            errors.Add($"Required {category} key '{key}' is duplicated.");

        var duplicateCandidates = candidates.GroupBy(x => x, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1).Select(g => g.Key);
        foreach (var key in duplicateCandidates)
            errors.Add($"Candidate {category} key '{key}' is duplicated or ambiguous.");

        var requiredSet = required.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var candidateSet = candidates.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var missing in requiredSet.Except(candidateSet, StringComparer.OrdinalIgnoreCase))
            errors.Add($"Required {category} '{missing}' has no reconciled candidate.");
        foreach (var unexpected in candidateSet.Except(requiredSet, StringComparer.OrdinalIgnoreCase))
            errors.Add($"Candidate {category} '{unexpected}' is not in the approved Death Guard scope.");
    }

    private static string Normalize(string? value) => (value ?? string.Empty).Trim();
}

public sealed record MfmCaptureProvenance(
    string Version,
    string SourceUrl,
    DateTimeOffset CapturedAtUtc,
    string RenderedPageSha256);

public sealed record MfmUnitPointTier(string Key, int Cost, int? OfficialCost = null);
public sealed record MfmDetachmentCost(string Key, int Cost, int? OfficialCost = null);
public sealed record MfmWargearCost(string Key, int Cost, int? OfficialCost = null);

public sealed record MfmImportPlan(
    IReadOnlyCollection<string> RequiredUnitTierKeys,
    IReadOnlyCollection<MfmUnitPointTier> UnitPointTiers,
    IReadOnlyCollection<string> RequiredDetachmentKeys,
    IReadOnlyCollection<MfmDetachmentCost> DetachmentCosts,
    IReadOnlyCollection<string> RequiredWargearKeys,
    IReadOnlyCollection<MfmWargearCost> WargearCosts);

public sealed record MfmPreflightResult(bool IsValid, IReadOnlyList<string> Errors);
