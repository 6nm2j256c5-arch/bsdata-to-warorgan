using System.Text.Json;
using System.Text.Json.Nodes;
using WarOrgan.Model.Faction;
using WarOrgan.Model.Unit;
using WarOrganConverter.Extract;
using WarOrganConverter.Load;
using WarOrganConverter.Resolve;

namespace WarOrganConverter.Emit;

/// <summary>
/// Imports the explicitly approved allied datasheets and detachment faction keywords
/// from the official MFM override manifest. All targets and source entries are resolved
/// before any roster is mutated.
/// </summary>
public static class MfmRosterImportApplier
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static void Apply(BsdDatabase db, IReadOnlyList<FactionInfo> factions, IReadOnlyList<FactionRoster> rosters, string path, BuildReport report, IReadOnlyDictionary<string, string>? primaryCatalogueIds = null)
    {
        if (!File.Exists(path)) return;

        var manifest = JsonSerializer.Deserialize<ImportManifest>(File.ReadAllText(path), JsonOptions)
            ?? throw new InvalidDataException($"MFM import manifest '{path}' is empty.");

        var errors = new List<string>();
        var unitPlan = new List<(FactionRoster Roster, UnitImport Import, JsonObject Entry)>();
        var keywordPlan = new List<(Detachment Detachment, List<string> Keywords)>();

        foreach (var import in manifest.UnitImports)
        {
            var targets = rosters.Where(r => NameEquals(r.Name, import.Faction)).ToList();
            if (targets.Count != 1)
            {
                errors.Add($"MFM unit import '{import.UnitName}': expected one target roster '{import.Faction}', found {targets.Count}.");
                continue;
            }

            var roster = targets[0];
            if (roster.Units.Any(u => NameEquals(u.DisplayName ?? u.Id, import.UnitName)))
                continue;

            if (!db.Roots.TryGetValue(import.SourceFile, out var sourceRoot))
            {
                errors.Add($"MFM unit import '{import.UnitName}': source catalogue '{import.SourceFile}' was not loaded.");
                continue;
            }

            var entries = BsdDatabase.Arr(sourceRoot, "sharedSelectionEntries")
                .Where(e => NameEquals(BsdDatabase.Str(e, "name") ?? "", import.UnitName)
                    && BsdDatabase.Str(e, "type") is "unit" or "model")
                .ToList();

            if (entries.Count != 1)
            {
                errors.Add($"MFM unit import '{import.UnitName}': expected one source entry in '{import.SourceFile}', found {entries.Count}.");
                continue;
            }

            unitPlan.Add((roster, import, entries[0]));
        }

        foreach (var item in manifest.DetachmentAdditionalFactionKeywords)
        {
            var targets = rosters.Where(r => NameEquals(r.Name, item.Faction)).ToList();
            if (targets.Count != 1)
            {
                errors.Add($"MFM detachment keyword override: expected one roster '{item.Faction}', found {targets.Count}.");
                continue;
            }

            var detachments = targets[0].Detachments.Where(d => NameEquals(d.Name, item.Detachment)).ToList();
            if (detachments.Count != 1)
            {
                errors.Add($"MFM detachment keyword override: expected one detachment '{item.Detachment}' in '{item.Faction}', found {detachments.Count}.");
                continue;
            }

            keywordPlan.Add((detachments[0], item.Keywords));
        }

        if (errors.Count > 0)
        {
            report.Warnings.AddRange(errors);
            throw new InvalidDataException("MFM roster import preflight failed; no imports or detachment keywords were applied.");
        }

        // Extract every unit into a temporary plan before mutating any roster.
        var extracted = new List<(FactionRoster Roster, UnitImport Import, Unit Unit)>();
        foreach (var (roster, import, entry) in unitPlan)
        {
            var extractionWarnings = new List<string>();
            var primaryCatalogueId = primaryCatalogueIds is not null && primaryCatalogueIds.TryGetValue(roster.Name, out var catalogueId)
                ? catalogueId
                : null;
            var unit = new UnitExtractor(db).Extract(
                new ResolvedUnit(entry, import.SourceFile, Imported: true),
                new HashSet<string>(StringComparer.Ordinal),
                extractionWarnings,
                primaryCatalogueId);

            if (import.FactionKeywordsOverride.Count > 0)
            {
                unit.FactionKeywords = import.FactionKeywordsOverride
                    .Where(keyword => !string.IsNullOrWhiteSpace(keyword))
                    .Distinct(StringComparer.Ordinal)
                    .ToList();
            }
            else if (!import.PreserveFactionKeywords)
            {
                var targetFactionKeyword = roster.Units
                    .SelectMany(u => u.FactionKeywords)
                    .GroupBy(k => k, StringComparer.Ordinal)
                    .OrderByDescending(g => g.Count())
                    .Select(g => g.Key)
                    .FirstOrDefault();

                if (string.IsNullOrWhiteSpace(targetFactionKeyword))
                {
                    report.Warnings.Add($"MFM unit import '{import.UnitName}': target roster '{roster.Name}' has no faction keyword to inherit.");
                    throw new InvalidDataException("MFM roster import extraction failed; no imports were applied.");
                }

                unit.FactionKeywords = [targetFactionKeyword];
            }

            foreach (var keyword in import.AdditionalKeywords)
                if (!unit.Keywords.Contains(keyword, StringComparer.Ordinal))
                    unit.Keywords.Add(keyword);

            foreach (var weapon in unit.Weapons.SelectMany(set => set.Weapons))
                if (string.Equals(weapon.Keywords?.Trim(), "-", StringComparison.Ordinal))
                    weapon.Keywords = null;

            report.Warnings.AddRange(extractionWarnings);
            extracted.Add((roster, import, unit));
        }

        // Resolve ally metadata against the combined existing + planned imported units before any roster mutation.
        var allyPlans = new List<(FactionInfo Faction, FactionAllyImport Import, List<string> UnitIds)>();
        foreach (var import in manifest.FactionAllies)
        {
            var targetFactions = factions.Where(f => NameEquals(f.Name, import.Faction)).ToList();
            var targetRosters = rosters.Where(r => NameEquals(r.Name, import.Faction)).ToList();
            if (targetFactions.Count != 1 || targetRosters.Count != 1)
            {
                errors.Add($"MFM faction ally '{import.FactionKeyword}': expected one faction and roster '{import.Faction}', found {targetFactions.Count} faction(s) and {targetRosters.Count} roster(s).");
                continue;
            }

            var targetRoster = targetRosters[0];
            var availableUnits = targetRoster.Units.Concat(extracted.Where(x => x.Roster == targetRoster).Select(x => x.Unit)).ToList();
            var matchedUnits = import.UnitNames.Select(name => availableUnits.FirstOrDefault(u =>
                NameEquals(u.DisplayName ?? u.Id, name) && u.FactionKeywords.Contains(import.FactionKeyword, StringComparer.Ordinal)))
                .Where(u => u is not null).Cast<Unit>().ToList();
            if (matchedUnits.Count != import.UnitNames.Count)
            {
                var missing = import.UnitNames.Where(name => !matchedUnits.Any(u => NameEquals(u.DisplayName ?? u.Id, name))).ToList();
                errors.Add($"MFM faction ally '{import.FactionKeyword}': units missing or have the wrong faction keyword: {string.Join(", ", missing)}.");
                continue;
            }

            foreach (var detachmentName in import.AllowedDetachments)
                if (!targetRoster.Detachments.Any(d => NameEquals(d.Name, detachmentName)))
                    errors.Add($"MFM faction ally '{import.FactionKeyword}': allowed detachment '{detachmentName}' was not found in '{import.Faction}'.");

            allyPlans.Add((targetFactions[0], import, matchedUnits.Select(u => u.Id).Distinct().ToList()));
        }

        if (errors.Count > 0)
        {
            report.Warnings.AddRange(errors);
            throw new InvalidDataException("MFM roster import preflight failed; no imports, ally metadata or detachment keywords were applied.");
        }

        foreach (var (roster, _, unit) in extracted)
            roster.Units.Add(unit);

        foreach (var (faction, import, unitIds) in allyPlans)
        {
            faction.AdditionalFactionKeywords ??= [];
            if (!faction.AdditionalFactionKeywords.Contains(import.FactionKeyword, StringComparer.Ordinal))
                faction.AdditionalFactionKeywords.Add(import.FactionKeyword);
            faction.Allies ??= [];
            faction.Allies.RemoveAll(a => NameEquals(a.FactionKeyword, import.FactionKeyword));
            faction.Allies.Add(new FactionAlly
            {
                FactionKeyword = import.FactionKeyword,
                IsIncludedInPrimaryRoster = import.IsIncludedInPrimaryRoster,
                AllowedDetachments = import.AllowedDetachments.Count > 0 ? import.AllowedDetachments : null,
                UnitIncludeRules = unitIds.Count > 0
                    ? [new UnitIncludeRule { AffectedUnitsFilter = unitIds }]
                    : null
            });
        }

        foreach (var (detachment, keywords) in keywordPlan)
        {
            detachment.AdditionalFactionKeywords ??= [];
            foreach (var keyword in keywords)
                if (!detachment.AdditionalFactionKeywords.Contains(keyword, StringComparer.Ordinal))
                    detachment.AdditionalFactionKeywords.Add(keyword);
        }
    }

    private static bool NameEquals(string? left, string? right) =>
        string.Equals(left?.Trim(), right?.Trim(), StringComparison.OrdinalIgnoreCase);

    private sealed class ImportManifest
    {
        public List<UnitImport> UnitImports { get; set; } = [];
        public List<DetachmentKeywordImport> DetachmentAdditionalFactionKeywords { get; set; } = [];
        public List<FactionAllyImport> FactionAllies { get; set; } = [];
    }

    private sealed class UnitImport
    {
        public string Faction { get; set; } = "";
        public string SourceFile { get; set; } = "";
        public string UnitName { get; set; } = "";
        public bool PreserveFactionKeywords { get; set; }
        public List<string> FactionKeywordsOverride { get; set; } = [];
        public List<string> AdditionalKeywords { get; set; } = [];
    }

    private sealed class DetachmentKeywordImport
    {
        public string Faction { get; set; } = "";
        public string Detachment { get; set; } = "";
        public List<string> Keywords { get; set; } = [];
    }
    
    private sealed class FactionAllyImport
    {
        public string Faction { get; set; } = "";
        public string FactionKeyword { get; set; } = "";
        public bool IsIncludedInPrimaryRoster { get; set; }
        public List<string> AllowedDetachments { get; set; } = [];
        public List<string> UnitNames { get; set; } = [];
    }
}
