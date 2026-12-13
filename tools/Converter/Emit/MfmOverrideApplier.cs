using System.Text.Json;
using WarOrgan.Model.DataSet;
using WarOrgan.Model.Faction;
using WarOrgan.Model.Unit;
using WarOrgan.Model.Unit.Wargear;

namespace WarOrganConverter.Emit;

/// <summary>Applies versioned Games Workshop MFM corrections that are not reliably present in BSData.</summary>
public static class MfmOverrideApplier
{
    private sealed class OverrideFile
    {
        public string? Source { get; set; }
        public string? Updated { get; set; }
        public string? PointsValidation { get; set; }
        public string? PricingValidation { get; set; }
        public string? SourceVersion { get; set; }
        public string? SourceUrl { get; set; }
        public string? SourceSha256 { get; set; }
        public string? CapturedAt { get; set; }
        public string? OfficialUrl { get; set; }
        public string? DownloadsPageUrl { get; set; }
        public string? CrossCheck { get; set; }
        public string? CrossCheckUrl { get; set; }
        public string? RulesSource { get; set; }
        public string? RulesUpdated { get; set; }
        public string? RulesOfficialUrl { get; set; }
        public List<CoreStratagemOverride> CoreStratagems { get; set; } = [];
        public List<FactionOverride> Factions { get; set; } = [];
    }

    private sealed class CoreStratagemOverride
    {
        public string Name { get; set; } = "";
        public string Category { get; set; } = "Core Stratagem";
        public int CPCost { get; set; }
        public string Phase { get; set; } = "";
        public string When { get; set; } = "";
        public string? Target { get; set; }
        public string Effect { get; set; } = "";
        public string? Restrictions { get; set; }
        public List<StratagemOptionOverride> Options { get; set; } = [];
    }

    private sealed class FactionOverride
    {
        public string Name { get; set; } = "";
        public List<string> ExcludedAlliedUnits { get; set; } = [];
        public List<UnitPointsOverride> UnitPoints { get; set; } = [];
        public List<DetachmentPointsOverride> DetachmentPoints { get; set; } = [];
        public List<EnhancementOverride> Enhancements { get; set; } = [];
        public List<WargearOverride> Wargear { get; set; } = [];
        public List<WeaponProfileOverride> WeaponProfiles { get; set; } = [];
        public List<StatlineValueOverride> StatlineValues { get; set; } = [];
        public List<KeywordOverride> Keywords { get; set; } = [];
        public List<EnhancementRemovalOverride> RemoveEnhancements { get; set; } = [];
        public List<DetachmentRuleOverride> DetachmentRules { get; set; } = [];
        public List<ArmyRuleOverride> ArmyRules { get; set; } = [];
        public List<UnitAbilityOverride> UnitAbilities { get; set; } = [];
        public List<StratagemOverride> Stratagems { get; set; } = [];
        public List<StratagemRenameOverride> RenameStratagems { get; set; } = [];
        public bool IncludeDetachmentInStratagemCategory { get; set; }
    }

    private sealed class UnitPointsOverride
    {
        public string Unit { get; set; } = "";
        public List<PointTier> Points { get; set; } = [];
    }

    private sealed class DetachmentPointsOverride
    {
        public string Detachment { get; set; } = "";
        public int Cost { get; set; }
    }

    private sealed class PointTier
    {
        public int? UnitCount { get; set; }
        public int ModelCount { get; set; }
        public int Cost { get; set; }
    }

    private sealed class EnhancementOverride
    {
        public string Detachment { get; set; } = "";
        public string Name { get; set; } = "";
        public int? Cost { get; set; }
        public string? Text { get; set; }
        public List<TextReplacement> TextReplacements { get; set; } = [];
    }

    private sealed class WargearOverride
    {
        public string Unit { get; set; } = "";
        public string Slot { get; set; } = "";
        public string Weapon { get; set; } = "";
        public string? Key { get; set; }
        public int Cost { get; set; }
    }

    private sealed class WeaponProfileOverride
    {
        public string Unit { get; set; } = "";
        public string Weapon { get; set; } = "";
        public string Stat { get; set; } = "";
        public string Value { get; set; } = "";
    }

    private sealed class StatlineValueOverride
    {
        public string Unit { get; set; } = "";
        public string StatLine { get; set; } = "";
        public string Stat { get; set; } = "";
        public string Value { get; set; } = "";
    }

    private sealed class KeywordOverride
    {
        public string Unit { get; set; } = "";
        public List<string> Add { get; set; } = [];
    }

    private sealed class EnhancementRemovalOverride
    {
        public string Detachment { get; set; } = "";
        public string Name { get; set; } = "";
    }

    private sealed class DetachmentRuleOverride
    {
        public string Detachment { get; set; } = "";
        public string? Text { get; set; }
        public List<TextReplacement> TextReplacements { get; set; } = [];
    }

    private sealed class ArmyRuleOverride
    {
        public string Name { get; set; } = "";
        public string? Text { get; set; }
        public List<TextReplacement> TextReplacements { get; set; } = [];
    }

    private sealed class UnitAbilityOverride
    {
        public string Unit { get; set; } = "";
        public string Name { get; set; } = "";
        public string? Text { get; set; }
        public List<TextReplacement> TextReplacements { get; set; } = [];
    }

    private sealed class StratagemOverride
    {
        public string Detachment { get; set; } = "";
        public string Name { get; set; } = "";
        public string Category { get; set; } = "";
        public int CPCost { get; set; }
        public string Phase { get; set; } = "";
        public string When { get; set; } = "";
        public string? Target { get; set; }
        public string Effect { get; set; } = "";
        public string? Restrictions { get; set; }
        public List<StratagemOptionOverride> Options { get; set; } = [];
    }

    private sealed class StratagemRenameOverride
    {
        public string Detachment { get; set; } = "";
        public string From { get; set; } = "";
        public string To { get; set; } = "";
    }

    private sealed class StratagemOptionOverride
    {
        public string Title { get; set; } = "";
        public string Text { get; set; } = "";
        public int CPCost { get; set; }
    }

    private sealed class TextReplacement
    {
        public string Find { get; set; } = "";
        public string Replace { get; set; } = "";
    }

    public static void Apply(IReadOnlyList<FactionRoster> rosters, string path, BuildReport report)
    {
        var warningsBeforeApply = report.Warnings.Count;
        if (!File.Exists(path))
            throw new FileNotFoundException("MFM override file was not found.", path);

        var overrides = JsonSerializer.Deserialize<OverrideFile>(
            File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidDataException("MFM override file is empty or invalid.");

        var pointsVerified = string.Equals(
            overrides.PointsValidation, "verified-official-mfm", StringComparison.OrdinalIgnoreCase);
        var hasPointOverrides = overrides.Factions.Any(f => f.UnitPoints.Count > 0 || f.DetachmentPoints.Count > 0);
        if (hasPointOverrides && !pointsVerified)
            throw new InvalidDataException($"MFM point pricing is pending ('{overrides.PointsValidation ?? "missing"}'); no point overrides were applied.");

        var pricingVerified = string.Equals(
            overrides.PricingValidation, "verified-official-mfm", StringComparison.OrdinalIgnoreCase);
        var hasPaidPricing = overrides.Factions.Any(f =>
            f.Wargear.Count > 0 || f.Enhancements.Any(e => e.Cost.HasValue));
        if (hasPaidPricing && !pricingVerified)
            throw new InvalidDataException($"MFM paid pricing is pending ('{overrides.PricingValidation ?? "missing"}'); no enhancement or wargear costs were applied.");

        var pricingPreflightErrors = PreflightPricing(rosters, overrides);
        if (pricingPreflightErrors.Count > 0)
            throw new InvalidDataException(
                $"MFM pricing preflight failed; no point, detachment, Enhancement or paid-wargear prices were applied:"
                + Environment.NewLine + string.Join(Environment.NewLine, pricingPreflightErrors));

        foreach (var factionOverride in overrides.Factions)
        {
            var roster = rosters.SingleOrDefault(r => NameEquals(r.Name, factionOverride.Name));
            // The override file may cover several factions while this build intentionally selects only one.
            // A missing faction is therefore out of scope, not a failed mapping.
            if (roster is null)
                continue;

            foreach (var detachmentOverride in pointsVerified ? factionOverride.DetachmentPoints : [])
            {
                var detachment = roster.Detachments.SingleOrDefault(d => NameEquals(d.Name, detachmentOverride.Detachment));
                if (detachment is null)
                {
                    report.Warnings.Add($"MFM override '{roster.Name}': detachment '{detachmentOverride.Detachment}' was not found for detachment points.");
                    continue;
                }
                detachment.Cost = detachmentOverride.Cost;
            }

            foreach (var unitOverride in pointsVerified ? factionOverride.UnitPoints : [])
            {
                var unit = FindUnit(roster, unitOverride.Unit);
                if (unit is null)
                {
                    report.Warnings.Add($"MFM override '{roster.Name}': unit '{unitOverride.Unit}' was not found.");
                    continue;
                }

                unit.Points = unitOverride.Points.Select(p => new PointsDefinition
                {
                    UnitCount = p.UnitCount,
                    ModelCount = p.ModelCount,
                    Cost = p.Cost,
                }).ToList();
            }

            foreach (var enhancementOverride in factionOverride.Enhancements)
            {
                var detachment = roster.Detachments.SingleOrDefault(d => NameEquals(d.Name, enhancementOverride.Detachment));
                var enhancement = detachment?.Enhancements.SingleOrDefault(e => EnhancementNameEquals(e.Name, enhancementOverride.Name));
                if (enhancement is null)
                {
                    report.Warnings.Add($"MFM override '{roster.Name}': enhancement '{enhancementOverride.Name}' in '{enhancementOverride.Detachment}' was not found.");
                    continue;
                }
                if (enhancementOverride.Cost.HasValue) enhancement.Cost = enhancementOverride.Cost.Value;
                enhancement.Description = ApplyText(enhancement.Description, enhancementOverride.Text, enhancementOverride.TextReplacements, report, $"{roster.Name}.{enhancementOverride.Detachment}.{enhancementOverride.Name}");
            }

            foreach (var wargearOverride in factionOverride.Wargear)
                ApplyWargear(roster, wargearOverride, report);

            foreach (var weaponOverride in factionOverride.WeaponProfiles)
                ApplyWeaponProfile(roster, weaponOverride, report);

            foreach (var statlineOverride in factionOverride.StatlineValues)
                ApplyStatlineValue(roster, statlineOverride, report);

            foreach (var keywordOverride in factionOverride.Keywords)
            {
                var unit = FindUnit(roster, keywordOverride.Unit);
                if (unit is null)
                {
                    report.Warnings.Add($"MFM override '{roster.Name}': unit '{keywordOverride.Unit}' was not found for keyword additions.");
                    continue;
                }
                foreach (var keyword in keywordOverride.Add)
                    if (!unit.Keywords.Contains(keyword, StringComparer.OrdinalIgnoreCase))
                        unit.Keywords.Add(keyword);
            }

            foreach (var ruleOverride in factionOverride.ArmyRules)
            {
                var rule = roster.ArmyRules.SingleOrDefault(r => NameEquals(r.Title, ruleOverride.Name));
                if (rule is null)
                    report.Warnings.Add($"MFM override '{roster.Name}': army rule '{ruleOverride.Name}' was not found.");
                else
                    rule.Text = ApplyText(rule.Text, ruleOverride.Text, ruleOverride.TextReplacements, report, $"{roster.Name}.ArmyRule.{ruleOverride.Name}") ?? rule.Text;
            }

            foreach (var abilityOverride in factionOverride.UnitAbilities)
            {
                var unit = FindUnit(roster, abilityOverride.Unit);
                if (unit is null)
                {
                    report.Warnings.Add($"MFM override '{roster.Name}': unit '{abilityOverride.Unit}' was not found for ability '{abilityOverride.Name}'.");
                    continue;
                }

                var ability = unit.UnitAbilities.SingleOrDefault(a => NameEquals(a.Title, abilityOverride.Name));
                if (ability is null && abilityOverride.Text is not null)
                {
                    unit.UnitAbilities.Add(new UnitInfoSection { Title = abilityOverride.Name, Text = abilityOverride.Text });
                    continue;
                }
                if (ability is null)
                    report.Warnings.Add($"MFM override '{roster.Name}': ability '{abilityOverride.Name}' on '{abilityOverride.Unit}' was not found.");
                else
                    ability.Text = ApplyText(ability.Text, abilityOverride.Text, abilityOverride.TextReplacements, report, $"{roster.Name}.{abilityOverride.Unit}.{abilityOverride.Name}") ?? ability.Text;
            }

            foreach (var ruleOverride in factionOverride.DetachmentRules)
            {
                var detachment = roster.Detachments.SingleOrDefault(d => NameEquals(d.Name, ruleOverride.Detachment));
                if (detachment?.Rule is null)
                {
                    report.Warnings.Add($"MFM override '{roster.Name}': detachment rule for '{ruleOverride.Detachment}' was not found.");
                    continue;
                }
                detachment.Rule.Text = ApplyText(detachment.Rule.Text, ruleOverride.Text, ruleOverride.TextReplacements, report, $"{roster.Name}.{ruleOverride.Detachment}.Rule") ?? detachment.Rule.Text;
            }

            foreach (var removal in factionOverride.RemoveEnhancements)
            {
                var detachment = roster.Detachments.SingleOrDefault(d => NameEquals(d.Name, removal.Detachment));
                var removed = detachment?.Enhancements.RemoveAll(e => EnhancementNameEquals(e.Name, removal.Name)) ?? 0;
                if (removed == 0)
                    report.Warnings.Add($"MFM override '{roster.Name}': enhancement '{removal.Name}' in '{removal.Detachment}' was not found for removal.");
            }

        }

        // MFM corrections are release-critical. Never allow a partial/ambiguous mapping to be
        // published: DatasetBuilder owns only in-memory rosters at this stage, and an exception
        // aborts Build before validation or ZIP publication.
        var newWarnings = report.Warnings.Skip(warningsBeforeApply).ToArray();
        if (newWarnings.Length > 0)
            throw new InvalidDataException(
                $"MFM override '{Path.GetFileName(path)}' was rejected; {newWarnings.Length} mapping/validation warning(s) must be resolved before a dataset can be published:"
                + Environment.NewLine + string.Join(Environment.NewLine, newWarnings));

        report.Notes.Add($"Applied MFM override file '{Path.GetFileName(path)}' ({overrides.Source ?? "source not specified"}, {overrides.Updated ?? "date not specified"}).");
    }

    public static void ApplyStratagems(IReadOnlyList<FactionRoster> rosters, string path, BuildReport report)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException("Stratagem overlay file was not found.", path);

        var overlay = JsonSerializer.Deserialize<OverrideFile>(
            File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidDataException("Stratagem overlay file is empty or invalid.");

        var imported = 0;
        foreach (var factionOverride in overlay.Factions)
        {
            var roster = rosters.SingleOrDefault(r => NameEquals(r.Name, factionOverride.Name));
            if (roster is null)
            {
                report.Warnings.Add($"Stratagem overlay '{factionOverride.Name}': faction is not part of this dataset.");
                continue;
            }

            foreach (var rename in factionOverride.RenameStratagems)
            {
                var detachment = roster.Detachments.SingleOrDefault(d => NameEquals(d.Name, rename.Detachment));
                var stratagem = detachment?.Stratagems.SingleOrDefault(s => NameEquals(s.Name, rename.From));
                if (stratagem is null)
                {
                    report.Warnings.Add($"Stratagem overlay '{roster.Name}': stratagem '{rename.From}' in '{rename.Detachment}' was not found for rename.");
                    continue;
                }
                stratagem.Name = rename.To;
            }

            foreach (var item in factionOverride.Stratagems)
            {
                var detachment = roster.Detachments.SingleOrDefault(d => NameEquals(d.Name, item.Detachment));
                if (detachment is null)
                {
                    report.Warnings.Add($"Stratagem overlay '{roster.Name}': detachment '{item.Detachment}' was not found for stratagem '{item.Name}'.");
                    continue;
                }

                var stratagem = new Stratagem
                {
                    Name = item.Name,
                    Category = item.Category,
                    CPCost = item.CPCost,
                    Phase = item.Phase,
                    When = item.When,
                    Target = item.Target,
                    Effect = item.Effect,
                    Restrictions = item.Restrictions,
                    Options = item.Options.Count == 0 ? null : item.Options.Select(o => new StratagemOption
                    {
                        Title = o.Title,
                        Text = o.Text,
                        CPCost = o.CPCost,
                    }).ToList(),
                };
                var existing = detachment.Stratagems.SingleOrDefault(s => NameEquals(s.Name, stratagem.Name));
                if (existing is null) detachment.Stratagems.Add(stratagem);
                else detachment.Stratagems[detachment.Stratagems.IndexOf(existing)] = stratagem;
                imported++;
            }

            if (factionOverride.IncludeDetachmentInStratagemCategory)
            {
                foreach (var detachment in roster.Detachments)
                    foreach (var stratagem in detachment.Stratagems)
                        if (!stratagem.Category.Contains(detachment.Name, StringComparison.OrdinalIgnoreCase))
                            stratagem.Category = $"{detachment.Name} — {stratagem.Category}";
            }
        }

        if (imported > 0)
            report.Notes.Add($"Imported {imported} detachment stratagem(s) from external cache overlay '{Path.GetFileName(path)}'.");
    }

    public static void ApplyCoreStratagems(DataSetDefinition definition, string path, BuildReport report)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException("MFM override file was not found.", path);

        var overrides = JsonSerializer.Deserialize<OverrideFile>(
            File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidDataException("MFM override file is empty or invalid.");

        foreach (var item in overrides.CoreStratagems)
        {
            var stratagem = new Stratagem
            {
                Name = item.Name,
                Category = item.Category,
                CPCost = item.CPCost,
                Phase = item.Phase,
                When = item.When,
                Target = item.Target,
                Effect = item.Effect,
                Restrictions = item.Restrictions,
                Options = item.Options.Count == 0 ? null : item.Options.Select(o => new StratagemOption
                {
                    Title = o.Title,
                    Text = o.Text,
                    CPCost = o.CPCost,
                }).ToList(),
            };
            var existing = definition.CoreStratagems.SingleOrDefault(s => NameEquals(s.Name, stratagem.Name));
            if (existing is null) definition.CoreStratagems.Add(stratagem);
            else definition.CoreStratagems[definition.CoreStratagems.IndexOf(existing)] = stratagem;
        }

        if (definition.CoreStratagems.Count > 0)
            definition.Features |= DataSetFeatures.Stratagems;
        if (overrides.CoreStratagems.Count > 0)
            report.Notes.Add($"Imported {overrides.CoreStratagems.Count} core stratagem override(s) from '{Path.GetFileName(path)}'.");
    }

    public static string? StratagemReadmeNote(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        var overlay = JsonSerializer.Deserialize<OverrideFile>(
            File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (overlay is null) return null;

        var lines = new List<string> { "## Stratagem source" };
        if (!string.IsNullOrWhiteSpace(overlay.Source))
            lines.Add($"Stratagem cache source: {overlay.Source} ({overlay.Updated ?? "date not specified"}).");
        if (!string.IsNullOrWhiteSpace(overlay.RulesSource))
            lines.Add($"Rules cross-check: {overlay.RulesSource}.");
        if (!string.IsNullOrWhiteSpace(overlay.RulesOfficialUrl))
            lines.Add($"Official Games Workshop reference: {overlay.RulesOfficialUrl}");
        if (!string.IsNullOrWhiteSpace(overlay.CrossCheck))
            lines.Add($"Secondary cross-check: {overlay.CrossCheck}{(string.IsNullOrWhiteSpace(overlay.CrossCheckUrl) ? "" : " — " + overlay.CrossCheckUrl)}");
        return string.Join(Environment.NewLine, lines);
    }

    public static string? ReadmeNote(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        var overrides = JsonSerializer.Deserialize<OverrideFile>(
            File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (overrides is null) return null;

        var lines = new List<string> { "## Rules and points provenance" };
        if (!string.IsNullOrWhiteSpace(overrides.Source))
            lines.Add($"MFM override: {overrides.Source} ({overrides.Updated ?? "date not specified"}).");
        if (!string.IsNullOrWhiteSpace(overrides.OfficialUrl))
            lines.Add($"Official Games Workshop source: {overrides.OfficialUrl}");
        if (!string.IsNullOrWhiteSpace(overrides.DownloadsPageUrl))
            lines.Add($"Official downloads listing: {overrides.DownloadsPageUrl}");
        if (!string.IsNullOrWhiteSpace(overrides.CrossCheck))
            lines.Add($"Secondary cross-check: {overrides.CrossCheck}{(string.IsNullOrWhiteSpace(overrides.CrossCheckUrl) ? "" : " — " + overrides.CrossCheckUrl)}");
        if (!string.IsNullOrWhiteSpace(overrides.RulesSource))
            lines.Add($"Rules source: {overrides.RulesSource} ({overrides.RulesUpdated ?? "date not specified"}).");
        if (!string.IsNullOrWhiteSpace(overrides.RulesOfficialUrl))
            lines.Add($"Official faction rules: {overrides.RulesOfficialUrl}");
        foreach (var faction in overrides.Factions.Where(f => f.ExcludedAlliedUnits.Count > 0))
            lines.Add($"{faction.Name}: allied datasheets excluded from this faction-only roster: {string.Join(", ", faction.ExcludedAlliedUnits)}.");
        return string.Join(Environment.NewLine, lines);
    }

    private static string? ApplyText(
        string? current,
        string? replacement,
        IReadOnlyList<TextReplacement> changes,
        BuildReport report,
        string target)
    {
        if (replacement is not null) return replacement;
        if (changes.Count == 0) return current;
        if (string.IsNullOrEmpty(current))
        {
            foreach (var change in changes)
                report.Warnings.Add($"MFM text correction for '{target}' could not be applied because the source text is empty.");
            return current;
        }
        foreach (var change in changes)
        {
            if (string.IsNullOrEmpty(change.Find) || !current.Contains(change.Find, StringComparison.Ordinal))
            {
                report.Warnings.Add($"MFM text correction for '{target}' did not match: '{change.Find}'.");
                continue;
            }
            current = current.Replace(change.Find, change.Replace, StringComparison.Ordinal);
        }
        return current;
    }

    private static void ApplyWeaponProfile(FactionRoster roster, WeaponProfileOverride upgrade, BuildReport report)
    {
        var unit = FindUnit(roster, upgrade.Unit);
        if (unit is null)
        {
            report.Warnings.Add($"MFM override '{roster.Name}': unit '{upgrade.Unit}' was not found for weapon profile correction.");
            return;
        }

        var weapon = unit.Weapons.SelectMany(s => s.Weapons).SingleOrDefault(w =>
            NameEquals((w.DisplayName ?? w.Id ?? string.Empty).TrimStart('➤').Trim(), upgrade.Weapon));
        var stat = weapon?.Stats.SingleOrDefault(s => NameEquals(s.Id ?? string.Empty, upgrade.Stat));
        if (stat is null)
        {
            report.Warnings.Add($"MFM override '{roster.Name}.{unit.DisplayName}': weapon '{upgrade.Weapon}' or stat '{upgrade.Stat}' was not found.");
            return;
        }
        stat.Value = upgrade.Value;
    }

    private static void ApplyStatlineValue(FactionRoster roster, StatlineValueOverride value, BuildReport report)
    {
        var unit = FindUnit(roster, value.Unit);
        var statline = unit?.StatLines.SingleOrDefault(line => NameEquals(line.StatName, value.StatLine));
        if (statline is null)
        {
            report.Warnings.Add($"MFM override '{roster.Name}': statline '{value.StatLine}' on '{value.Unit}' was not found.");
            return;
        }

        var stat = statline.Stats.SingleOrDefault(item => NameEquals(item.Id, value.Stat));
        if (stat is null)
            statline.Stats.Add(new Characteristic { Id = value.Stat, Value = value.Value });
        else
            stat.Value = value.Value;
    }

    private static List<string> PreflightPricing(IReadOnlyList<FactionRoster> rosters, OverrideFile overrides)
    {
        var errors = new List<string>();
        foreach (var faction in overrides.Factions)
        {
            var roster = rosters.SingleOrDefault(r => NameEquals(r.Name, faction.Name));
            if (roster is null) continue;

            var unitNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in faction.UnitPoints)
            {
                if (!unitNames.Add(NormalizeName(item.Unit)))
                    errors.Add($"'{roster.Name}': duplicate unit-point mapping for '{item.Unit}'.");
                var unit = FindUnit(roster, item.Unit);
                if (unit is null)
                {
                    errors.Add($"'{roster.Name}': unit '{item.Unit}' was not found for point pricing.");
                    continue;
                }
                if (item.Points.Count == 0)
                    errors.Add($"'{roster.Name}.{item.Unit}': no point tiers were supplied.");
                var tiers = new HashSet<(int? UnitCount, int ModelCount)>();
                foreach (var tier in item.Points)
                {
                    if (tier.ModelCount <= 0 || (tier.UnitCount.HasValue && tier.UnitCount.Value <= 0) || tier.Cost < 0)
                        errors.Add($"'{roster.Name}.{item.Unit}': invalid point tier (units={tier.UnitCount}, models={tier.ModelCount}, cost={tier.Cost}).");
                    if (!tiers.Add((tier.UnitCount, tier.ModelCount)))
                        errors.Add($"'{roster.Name}.{item.Unit}': duplicate point tier (units={tier.UnitCount}, models={tier.ModelCount}).");
                }
            }

            var detachmentNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in faction.DetachmentPoints)
            {
                if (!detachmentNames.Add(NormalizeName(item.Detachment)))
                    errors.Add($"'{roster.Name}': duplicate detachment-point mapping for '{item.Detachment}'.");
                if (!roster.Detachments.Any(d => NameEquals(d.Name, item.Detachment)))
                    errors.Add($"'{roster.Name}': detachment '{item.Detachment}' was not found for DP pricing.");
                if (item.Cost <= 0)
                    errors.Add($"'{roster.Name}.{item.Detachment}': detachment points must be positive.");
            }

            var enhancementKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in faction.Enhancements.Where(e => e.Cost.HasValue))
            {
                var mapKey = $"{NormalizeName(item.Detachment)}::{NormalizeEnhancementName(item.Name)}";
                if (!enhancementKeys.Add(mapKey))
                    errors.Add($"'{roster.Name}': duplicate Enhancement price mapping '{item.Detachment} / {item.Name}'.");
                var detachment = roster.Detachments.SingleOrDefault(d => NameEquals(d.Name, item.Detachment));
                var enhancement = detachment?.Enhancements.SingleOrDefault(e => EnhancementNameEquals(e.Name, item.Name));
                if (enhancement is null)
                    errors.Add($"'{roster.Name}': Enhancement '{item.Name}' in '{item.Detachment}' was not found for price mapping.");
                if (item.Cost.Value <= 0)
                    errors.Add($"'{roster.Name}.{item.Detachment}.{item.Name}': Enhancement cost must be positive.");
            }

            var wargearKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var definitionKeys = new Dictionary<string, (string Slot, string Weapon, int Cost)>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in faction.Wargear)
            {
                var unit = FindUnit(roster, item.Unit);
                if (unit is null)
                {
                    errors.Add($"'{roster.Name}': unit '{item.Unit}' was not found for paid wargear.");
                    continue;
                }
                var weapon = item.Weapon.Trim().ToLowerInvariant();
                var slot = item.Slot.Trim().ToLowerInvariant();
                if (string.IsNullOrWhiteSpace(weapon) || string.IsNullOrWhiteSpace(slot) || item.Cost <= 0)
                {
                    errors.Add($"'{roster.Name}.{item.Unit}': paid wargear requires a weapon, slot and positive cost.");
                    continue;
                }
                var mappingKey = $"{NormalizeName(item.Unit)}::{slot}::{weapon}";
                if (!wargearKeys.Add(mappingKey))
                    errors.Add($"'{roster.Name}': duplicate paid-wargear mapping '{item.Unit} / {item.Slot} / {item.Weapon}'.");
                var definitionKey = string.IsNullOrWhiteSpace(item.Key) ? $"{weapon}::slot:{slot}" : item.Key.Trim();
                var scopedDefinitionKey = $"{NormalizeName(item.Unit)}::{definitionKey}";
                if (definitionKeys.TryGetValue(scopedDefinitionKey, out var existing)
                    && (!NameEquals(existing.Slot, slot) || !NameEquals(existing.Weapon, weapon) || existing.Cost != item.Cost))
                    errors.Add($"'{roster.Name}.{item.Unit}': conflicting paid-wargear definition key '{definitionKey}'.");
                else
                    definitionKeys[scopedDefinitionKey] = (slot, weapon, item.Cost);

                var optionExists = unit.UnitComposition.ModelCompositions
                    .SelectMany(model => model.Wargear)
                    .Where(gear => gear.Options.Any(option => option.Replaces?.Any(replaced => NameEquals(replaced, slot)) == true))
                    .SelectMany(gear => gear.Options.Where(option => option.Replaces?.Any(replaced => NameEquals(replaced, slot)) == true))
                    .SelectMany(option => option.Options)
                    .SelectMany(choice => choice.Items)
                    .Any(current =>
                    {
                        var currentDefinition = unit.UnitComposition.WargearDefinitions.FirstOrDefault(d => d.Key == current);
                        return NameEquals(current, weapon)
                            || currentDefinition?.GrantsWeapons?.Any(granted => NameEquals(granted, weapon)) == true;
                    });
                if (!optionExists)
                    errors.Add($"'{roster.Name}.{item.Unit}': paid option '{item.Weapon}' was not found in slot '{item.Slot}'.");
            }
        }
        return errors;
    }

    private static void ApplyWargear(FactionRoster roster, WargearOverride upgrade, BuildReport report)
    {
        var unit = FindUnit(roster, upgrade.Unit);
        if (unit is null)
        {
            report.Warnings.Add($"MFM override '{roster.Name}': unit '{upgrade.Unit}' was not found for paid wargear.");
            return;
        }

        var weapon = upgrade.Weapon.Trim().ToLowerInvariant();
        var slot = upgrade.Slot.Trim().ToLowerInvariant();
        var key = string.IsNullOrWhiteSpace(upgrade.Key) ? $"{weapon}::slot:{slot}" : upgrade.Key.Trim();
        var replaced = 0;
        var replacedKeys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var model in unit.UnitComposition.ModelCompositions)
        foreach (var gear in model.Wargear)
        foreach (var option in gear.Options.Where(o => o.Replaces?.Any(r => NameEquals(r, slot)) == true))
        foreach (var choice in option.Options)
        {
            for (var i = 0; i < choice.Items.Count; i++)
            {
                var current = choice.Items[i];
                var currentDefinition = unit.UnitComposition.WargearDefinitions.FirstOrDefault(d => d.Key == current);
                var isTarget = NameEquals(current, weapon)
                    || currentDefinition?.GrantsWeapons?.Any(w => NameEquals(w, weapon)) == true;
                if (!isTarget) continue;

                if (current != key) replacedKeys.Add(current);
                choice.Items[i] = key;
                replaced++;
            }
        }

        if (replaced == 0)
        {
            report.Warnings.Add($"MFM override '{roster.Name}.{unit.DisplayName}': option '{upgrade.Weapon}' in slot '{upgrade.Slot}' was not found.");
            return;
        }

        var definition = unit.UnitComposition.WargearDefinitions.FirstOrDefault(d => d.Key == key);
        if (definition is null)
        {
            definition = new WargearDefinition { Key = key };
            unit.UnitComposition.WargearDefinitions.Add(definition);
        }

        definition.DisplayName = upgrade.Weapon.Trim();
        definition.Cost = upgrade.Cost;
        definition.GrantsWeapons ??= [];
        if (!definition.GrantsWeapons.Contains(weapon, StringComparer.Ordinal))
            definition.GrantsWeapons.Add(weapon);

        foreach (var staleKey in replacedKeys.Where(k => k != key))
        {
            var stillUsed = unit.UnitComposition.ModelCompositions
                .SelectMany(m => m.Wargear)
                .Any(g => g.InitialWargear.Contains(staleKey)
                    || g.Options.Any(o => (o.Replaces?.Contains(staleKey) ?? false)
                        || o.Options.Any(c => c.Items.Contains(staleKey))));
            if (!stillUsed)
                unit.UnitComposition.WargearDefinitions.RemoveAll(d => d.Key == staleKey);
        }
    }

    private static Unit? FindUnit(FactionRoster roster, string name) =>
        roster.Units.SingleOrDefault(u => NameEquals(u.DisplayName ?? u.Id, name));

    private static string NormalizeName(string value) =>
        value.Replace("➤", string.Empty).Trim()
            .Replace('’', '\'')
            .Replace('‘', '\'')
            .Replace('ʼ', '\'')
            .Replace('‑', '-')
            .Replace('–', '-')
            .Replace('—', '-');

    private static string NormalizeEnhancementName(string value)
    {
        var normalized = NormalizeName(value).Trim();
        const string upgradeSuffix = " (Upgrade)";
        if (normalized.EndsWith(upgradeSuffix, StringComparison.OrdinalIgnoreCase))
            normalized = normalized[..^upgradeSuffix.Length].TrimEnd();
        return normalized;
    }

    private static bool EnhancementNameEquals(string a, string b) =>
        string.Equals(NormalizeEnhancementName(a), NormalizeEnhancementName(b), StringComparison.OrdinalIgnoreCase);

    private static bool NameEquals(string a, string b) =>
        string.Equals(NormalizeName(a), NormalizeName(b), StringComparison.OrdinalIgnoreCase);
}
