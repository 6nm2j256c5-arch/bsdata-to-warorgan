using WarOrgan.Model.Faction;
using WarOrgan.Model.Unit;
using WarOrganConverter.Emit;
using WarOrganConverter.Extract;
using WarOrganConverter.Load;

namespace Converter.Tests;

public class MfmRosterImportIntegrationTests
{
    private static readonly Lazy<BsdDatabase> SourceDatabase = new(() => BsdDatabase.Load(IntegrationTests.Source!));

    [IntegrationFact]
    public void Official_MFM_manifest_imports_Nurgle_allies_and_applies_all_verified_Death_Guard_prices()
    {
        var db = SourceDatabase.Value;
        var report = new BuildReport();
        var extractionWarnings = new List<string>();
        var extracted = RosterExtractor.Extract(db, "Chaos - Death Guard.json", extractionWarnings);
        report.Warnings.AddRange(extractionWarnings);
        var deathGuard = new FactionRoster { Name = "Death Guard" };
        deathGuard.Units.AddRange(extracted.Units);
        deathGuard.Detachments.AddRange(extracted.Detachments);
        var rosters = new List<FactionRoster> { deathGuard };
        var deathGuardFaction = new FactionInfo { Name = "Death Guard", FactionKeyword = "Death Guard" };
        var factions = new List<FactionInfo> { deathGuardFaction };

        var manifest = Path.Combine(AppContext.BaseDirectory, "MFM-2026-12-09-v1.7.json");
        MfmRosterImportApplier.Apply(db, factions, rosters, manifest, report);
        MfmOverrideApplier.Apply(rosters, manifest, report);

        Assert.Equal(36, deathGuard.Units.Count);

        var expectedDaemonPrices = new Dictionary<string, (int? UnitCount, int ModelCount, int Cost)[]>
        {
            ["Beasts of Nurgle"] = [(null, 1, 70), (null, 2, 140)],
            ["Great Unclean One"] = [(2, 1, 255), (3, 1, 270)],
            ["Nurglings"] = [(null, 3, 40), (null, 6, 90)],
            ["Plaguebearers"] = [(null, 10, 105)],
            ["Plague Drones"] = [(null, 3, 100), (null, 6, 200)],
            ["Rotigus"] = [(null, 1, 270)]
        };
        foreach (var (name, expectedPrices) in expectedDaemonPrices)
        {
            var daemon = Assert.Single(deathGuard.Units, u => string.Equals(u.DisplayName, name, StringComparison.OrdinalIgnoreCase));
            Assert.Contains("Plague Legions", daemon.Keywords);
            Assert.Contains("Legiones Daemonica", daemon.FactionKeywords ?? []);
            var actualPrices = daemon.Points
                .Select(p => (p.UnitCount, p.ModelCount, p.Cost))
                .OrderBy(p => p.UnitCount)
                .ThenBy(p => p.ModelCount)
                .ToArray();
            Assert.Equal(expectedPrices, actualPrices);
        }

        var tallyband = Assert.Single(deathGuard.Detachments, d => d.Name == "Tallyband Summoners");
        var daemonAlly = Assert.Single(deathGuardFaction.AlliedFactions, a => a.FactionKeyword == "Legiones Daemonica");
        Assert.False(daemonAlly.IsIncludedInPrimaryRoster);
        Assert.Equal(new[] { "Tallyband Summoners" }, daemonAlly.AllowedDetachments);
        Assert.Equal(6, Assert.Single(daemonAlly.UnitIncludeRules!).AffectedUnitsFilter.Count);
        Assert.Contains("Legiones Daemonica", deathGuardFaction.AdditionalFactionKeywords ?? []);
        Assert.Contains("Legiones Daemonica", tallyband.AdditionalFactionKeywords ?? []);
        Assert.All(deathGuard.Detachments.Where(d => d.Name != "Tallyband Summoners"),
            d => Assert.DoesNotContain("Legiones Daemonica", d.AdditionalFactionKeywords ?? []));

        var defiler = Assert.Single(deathGuard.Units, u => u.DisplayName == "Defiler");
        Assert.Equal(new[] { 10, 10, 15, 15 }, defiler.UnitComposition.WargearDefinitions
            .Select(d => d.Cost ?? 0).OrderBy(cost => cost).ToArray());

        Assert.Equal(9, deathGuard.Detachments.Count);
        Assert.Equal(30, deathGuard.Detachments.Sum(d => d.Enhancements.Count));
        Assert.Equal(63, deathGuard.Units.Sum(u => u.Points.Count));
        Assert.DoesNotContain(report.Warnings, warning => warning.Contains("MFM"));
    }
}
