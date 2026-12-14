using WarOrgan.Data.BuildDataset.Utils;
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
    public void Full_Death_Guard_dataset_registers_allies_and_excludes_Legends()
    {
        var db = SourceDatabase.Value;
        var report = new BuildReport();
        var manifest = Path.Combine(AppContext.BaseDirectory, "MFM-2026-12-09-v1.7.json");
        var allyManifest = Path.Combine(AppContext.BaseDirectory, "MFM-Chaos-Knights-Allies-2026-12-09-v1.7.json");
        var settings = new BuildSettings(
            "Death Guard Ally Integration",
            new Version(1, 7, 0, 0),
            Path.Combine(Path.GetTempPath(), "bsdata-to-warorgan-tests", Guid.NewGuid().ToString("N")),
            ["Death Guard"],
            null,
            manifest,
            allyManifest);

        var model = DatasetBuilder.Build(db, settings, report);
        try
        {
            DatasetBuilder.Validate(model);
        }
        catch (Exception exception)
        {
            var originalOut = Console.Out;
            using var diagnostics = new StringWriter();
            try
            {
                Console.SetOut(diagnostics);
                LoggingBuffer.Print(waitForInput: false);
            }
            finally
            {
                Console.SetOut(originalOut);
            }
            throw new Exception($"{exception.Message}{Environment.NewLine}{diagnostics}", exception);
        }

        var deathGuard = Assert.Single(model.Rosters, entry => entry.NameOverride is null).Roster;
        var daemonEntry = Assert.Single(model.Rosters, entry =>
            entry.NameOverride?.Invoke(entry.Roster) == "Legiones Daemonica.json");
        var knightEntry = Assert.Single(model.Rosters, entry =>
            entry.NameOverride?.Invoke(entry.Roster) == "Chaos Knights.json");
        Assert.DoesNotContain(model.Rosters, entry =>
            (entry.NameOverride?.Invoke(entry.Roster) ?? string.Empty).Contains("Legends", StringComparison.OrdinalIgnoreCase));
        var daemons = daemonEntry.Roster;
        var chaosKnights = knightEntry.Roster;
        var deathGuardFaction = Assert.Single(model.Definition.Factions, faction => faction.Name == "Death Guard");
        Assert.Single(model.Definition.Factions);
        Assert.Equal("Death Guard", daemons.Name);
        Assert.Equal("Death Guard", chaosKnights.Name);

        var daemonAlly = Assert.Single(deathGuardFaction.Allies, item => item.FactionKeyword == "Legiones Daemonica");
        var knightAlly = Assert.Single(deathGuardFaction.Allies, item => item.FactionKeyword == "Chaos Knights");

        Assert.Equal(30, deathGuard.Units.Count);
        Assert.Equal(56, report.Units);
        Assert.Equal(6, daemons.Units.Count);
        Assert.Equal(20, chaosKnights.Units.Count);
        Assert.DoesNotContain(deathGuard.Units, unit => (unit.DisplayName ?? string.Empty).EndsWith("[Legends]", StringComparison.OrdinalIgnoreCase));
        Assert.All(daemons.Units, unit => Assert.DoesNotContain(unit.Id, deathGuard.Units.Select(primary => primary.Id)));
        Assert.All(chaosKnights.Units, unit => Assert.DoesNotContain(unit.Id, deathGuard.Units.Select(primary => primary.Id)));
        Assert.Equal(6, daemons.Units.Select(unit => unit.Id).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(20, chaosKnights.Units.Select(unit => unit.Id).Distinct(StringComparer.Ordinal).Count());
        var knightNames = chaosKnights.Units.Select(unit => unit.DisplayName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.Contains("Knight Ruinator", knightNames);
        Assert.Contains("Chaos Questoris Knight Magaera", knightNames);

        Assert.False(daemonAlly.IsIncludedInPrimaryRoster);
        Assert.Equal(new[] { "Tallyband Summoners" }, daemonAlly.AllowedDetachments);
        Assert.Equal(6, Assert.Single(daemonAlly.UnitIncludeRules!).AffectedUnitsFilter!.Count);
        Assert.False(knightAlly.IsIncludedInPrimaryRoster);
        Assert.Null(knightAlly.AllowedDetachments);
        Assert.Equal(20, Assert.Single(knightAlly.UnitIncludeRules!).AffectedUnitsFilter!.Count);

        Assert.DoesNotContain("Legiones Daemonica", deathGuardFaction.AdditionalFactionKeywords ?? []);
        Assert.Contains("Chaos Knights", deathGuardFaction.AdditionalFactionKeywords ?? []);
        Assert.Contains("Legiones Daemonica",
            Assert.Single(deathGuard.Detachments, detachment => detachment.Name == "Tallyband Summoners").AdditionalFactionKeywords ?? []);

        var magaera = Assert.Single(chaosKnights.Units, unit => unit.DisplayName == "Chaos Questoris Knight Magaera");
        Assert.Equal(new[] { "Chaos Knights" }, magaera.FactionKeywords);
        Assert.Equal(375, magaera.Points.Single(point => point.UnitCount == 1).Cost);
        Assert.Equal(390, magaera.Points.Single(point => point.UnitCount == 2).Cost);

        var despoiler = Assert.Single(chaosKnights.Units, unit => unit.DisplayName == "Knight Despoiler");
        Assert.Equal(360, despoiler.Points.Single(point => point.UnitCount == 1).Cost);
        Assert.Equal(390, despoiler.Points.Single(point => point.UnitCount == 2).Cost);
        var despoilerPaid = despoiler.UnitComposition.WargearDefinitions;
        Assert.Equal(25, despoilerPaid.Single(definition => definition.Key == "despoiler gatling cannon::slot:reaper chainsword").Cost);
        Assert.Equal(25, despoilerPaid.Single(definition => definition.Key == "despoiler gatling cannon::slot:warpstrike claw").Cost);
        Assert.Equal(10, despoilerPaid.Single(definition => definition.Key == "despoiler battle cannon::slot:reaper chainsword").Cost);
        Assert.Equal(10, despoilerPaid.Single(definition => definition.Key == "despoiler battle cannon::slot:warpstrike claw").Cost);
        Assert.Empty(chaosKnights.Detachments);
        Assert.Equal(3, report.Rosters);
    }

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
        MfmRosterImportApplier.Apply(db, factions, rosters, manifest, report,
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Death Guard"] = BsdDatabase.Str(db.Roots["Chaos - Death Guard.json"], "id")!
            });
        MfmOverrideApplier.Apply(rosters, manifest, report);

        Assert.Equal(36, deathGuard.Units.Count);
        Assert.DoesNotContain(report.Warnings, warning => warning.Contains("Beasts of Nurgle: points: unsupported instanceOf", StringComparison.OrdinalIgnoreCase));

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
