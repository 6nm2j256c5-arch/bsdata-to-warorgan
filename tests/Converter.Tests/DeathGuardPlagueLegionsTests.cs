using WarOrganConverter.Emit;
using WarOrganConverter.Load;

namespace Converter.Tests;

public class DeathGuardPlagueLegionsTests
{
    [IntegrationFact]
    public void Plague_legions_allies_are_imported_priced_and_gated_to_Tallyband_Summoners()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """
                {
                  "Source": "official Games Workshop MFM v1.7 fixture",
                  "Updated": "2026-12-09",
                  "PointsValidation": "verified-official-mfm",
                  "UnitImports": [
                    { "Faction": "Death Guard", "SourceFile": "Chaos - Chaos Daemons Library.json", "UnitName": "Beasts of Nurgle", "PreserveFactionKeywords": true, "AdditionalKeywords": ["Plague Legions"] },
                    { "Faction": "Death Guard", "SourceFile": "Chaos - Chaos Daemons Library.json", "UnitName": "Great Unclean One", "PreserveFactionKeywords": true, "AdditionalKeywords": ["Plague Legions"] },
                    { "Faction": "Death Guard", "SourceFile": "Chaos - Chaos Daemons Library.json", "UnitName": "Nurglings", "PreserveFactionKeywords": true, "AdditionalKeywords": ["Plague Legions"] },
                    { "Faction": "Death Guard", "SourceFile": "Chaos - Chaos Daemons Library.json", "UnitName": "Plague Drones", "PreserveFactionKeywords": true, "AdditionalKeywords": ["Plague Legions"] },
                    { "Faction": "Death Guard", "SourceFile": "Chaos - Chaos Daemons Library.json", "UnitName": "Plaguebearers", "PreserveFactionKeywords": true, "AdditionalKeywords": ["Plague Legions"] },
                    { "Faction": "Death Guard", "SourceFile": "Chaos - Chaos Daemons Library.json", "UnitName": "Rotigus", "PreserveFactionKeywords": true, "AdditionalKeywords": ["Plague Legions"] }
                  ],
                  "DetachmentAdditionalFactionKeywords": [
                    { "Faction": "Death Guard", "Detachment": "Tallyband Summoners", "Keywords": ["Legiones Daemonica"] }
                  ],
                  "Factions": [{
                    "Name": "Death Guard",
                    "UnitPoints": [
                      { "Unit": "Beasts of Nurgle", "Points": [{ "ModelCount": 1, "Cost": 70 }, { "ModelCount": 2, "Cost": 140 }] },
                      { "Unit": "Great Unclean One", "Points": [{ "UnitCount": 2, "ModelCount": 1, "Cost": 255 }, { "UnitCount": 3, "ModelCount": 1, "Cost": 270 }] },
                      { "Unit": "Nurglings", "Points": [{ "ModelCount": 3, "Cost": 40 }, { "ModelCount": 6, "Cost": 90 }] },
                      { "Unit": "Plague Drones", "Points": [{ "ModelCount": 3, "Cost": 100 }, { "ModelCount": 6, "Cost": 200 }] },
                      { "Unit": "Plaguebearers", "Points": [{ "ModelCount": 10, "Cost": 105 }] },
                      { "Unit": "Rotigus", "Points": [{ "ModelCount": 1, "Cost": 270 }] }
                    ]
                  }]
                }
                """);

            var db = BsdDatabase.Load(IntegrationTests.Source!);
            var settings = new BuildSettings(
                "Death Guard Plague Legions Test",
                new Version(1, 0, 0, 0),
                Path.Combine(Path.GetTempPath(), "warorgan-plague-legions-tests"),
                ["Chaos - Death Guard.json"],
                MfmOverridesPath: path);
            var report = new BuildReport();

            var model = DatasetBuilder.Build(db, settings, report);
            DatasetBuilder.Validate(model);

            var roster = Assert.Single(model.Rosters).Roster;
            var expected = new Dictionary<string, (int Models, int Cost)[]>
            {
                ["Beasts of Nurgle"] = [(1, 70), (2, 140)],
                ["Great Unclean One"] = [(1, 255), (1, 270)],
                ["Nurglings"] = [(3, 40), (6, 90)],
                ["Plague Drones"] = [(3, 100), (6, 200)],
                ["Plaguebearers"] = [(10, 105)],
                ["Rotigus"] = [(1, 270)]
            };

            foreach (var (name, tiers) in expected)
            {
                var unit = Assert.Single(roster.Units, u => u.DisplayName == name);
                Assert.Contains("Plague Legions", unit.Keywords);
                Assert.Contains("Legiones Daemonica", unit.FactionKeywords);
                Assert.Equal(tiers, unit.Points.Select(p => (p.ModelCount, p.Cost)).ToArray());
            }

            var tallyband = Assert.Single(roster.Detachments, d => d.Name == "Tallyband Summoners");
            Assert.Contains("Legiones Daemonica", tallyband.AdditionalFactionKeywords);
            Assert.All(roster.Detachments.Where(d => d.Name != "Tallyband Summoners"),
                d => Assert.DoesNotContain("Legiones Daemonica", d.AdditionalFactionKeywords ?? []));
            Assert.Contains(report.Notes, n => n.Contains("MFM unit import: added 'Beasts of Nurgle'"));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
