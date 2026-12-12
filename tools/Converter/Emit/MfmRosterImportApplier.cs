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

    public static void Apply(BsdDatabase db, IReadOnlyList<FactionRoster> rosters, string path, BuildReport report)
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
            var unit = new UnitExtractor(db).Extract(
                new ResolvedUnit(entry, import.SourceFile, Imported: true),
                new HashSet<string>(StringComparer.Ordinal),
                extractionWarnings);

            if (!import.PreserveFactionKeywords)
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

        foreach (var (roster, _, unit) in extracted)
            roster.Units.Add(unit);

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
    }

    private sealed class UnitImport
    {
        public string Faction { get; set; } = "";
        public string SourceFile { get; set; } = "";
        public string UnitName { get; set; } = "";
        public bool PreserveFactionKeywords { get; set; }
        public List<string> AdditionalKeywords { get; set; } = [];
    }

    private sealed class DetachmentKeywordImport
    {
        public string Faction { get; set; } = "";
        public string Detachment { get; set; } = "";
        public List<string> Keywords { get; set; } = [];
    }
}
