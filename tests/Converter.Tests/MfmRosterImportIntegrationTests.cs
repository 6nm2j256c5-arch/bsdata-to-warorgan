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
        var rosters = new List<FactionRoster>();

        foreach (var (file, name) in new[]
        {
            ("Chaos - Death Guard.json", "Death Guard"),
            ("Chaos - Chaos Knights.json", "Chaos Knights")
        })
        {
            var extractionWarnings = new List<string>();
            var extracted = RosterExtractor.Extract(db, file, extractionWarnings);
            report.Warnings.AddRange(extractionWarnings);
            var roster = new FactionRoster { Name = name };
            roster.Units.AddRange(extracted.Units);
            roster.Detachments.AddRange(extracted.Detachments);
            rosters.Add(roster);
        }

        var manifest = Path.Combine(AppContext.BaseDirectory, "MFM-2026-12-09-v1.7.json");
        MfmRosterImportApplier.Apply(db, rosters, manifest, report);
        MfmOverrideApplier.Apply(rosters, manifest, report);

        var deathGuard = Assert.Single(rosters, r => r.Name == "Death Guard");
        var chaosKnights = Assert.Single(rosters, r => r.Name == "Chaos Knights");

        Assert.Equal(36, deathGuard.Units.Count);
        Assert.Contains(chaosKnights.Units, u => u.DisplayName == "Chaos Questoris Knight Magaera");

        var daemonNames = new[]
        {
            "Beasts of Nurgle", "Great Unclean One", "Nurglings",
            "Plaguebearers", "Plague Drones", "Rotigus"
        };
        foreach (var name in daemonNames)
        {
            var daemon = Assert.Single(deathGuard.Units, u => string.Equals(u.DisplayName, name, StringComparison.OrdinalIgnoreCase));
            Assert.Contains("Plague Legions", daemon.Keywords);
            Assert.NotEmpty(daemon.Points);
        }

        var tallyband = Assert.Single(deathGuard.Detachments, d => d.Name == "Tallyband Summoners");
        Assert.Contains("Legiones Daemonica", tallyband.AdditionalFactionKeywords);

        var defiler = Assert.Single(deathGuard.Units, u => u.DisplayName == "Defiler");
        Assert.Equal(new[] { 10, 10, 15, 15 }, defiler.UnitComposition.WargearDefinitions
            .Select(d => d.Cost ?? 0).OrderBy(cost => cost).ToArray());

        Assert.Equal(9, deathGuard.Detachments.Count);
        Assert.Equal(30, deathGuard.Detachments.Sum(d => d.Enhancements.Count));
        Assert.Equal(63, deathGuard.Units.Sum(u => u.Points.Count));
    }
}
