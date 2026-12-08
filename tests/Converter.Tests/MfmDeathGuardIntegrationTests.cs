using WarOrganConverter.Import;
using WarOrganConverter.Load;
using WarOrganConverter.Extract;

namespace Converter.Tests;

/// <summary>Focused live-catalogue check for the supplied Death Guard MFM v1.6 source.</summary>
public class MfmDeathGuardIntegrationTests
{
    [IntegrationFact]
    public void Death_guard_mfm_standard_tiers_report_real_bsdata_discrepancies_without_mutating_points()
    {
        var db = BsdDatabase.Load(IntegrationTests.Source!);
        var warnings = new List<string>();
        foreach (var id in new[] { "8467-b3a2-2597-de0d", "7c30-1e92-2faa-eb03", "35b2-7490-1a7b-cd99", "f5ac-4f37-fe7b-36b6" })
        {
            var entry = db.ById[id].Node;
            var composition = new CompositionExtractor(db).Extract(entry, warnings);
            var costs = string.Join(",", WarOrganConverter.Load.BsdDatabase.Arr(entry, "costs").Select(x => $"{WarOrganConverter.Load.BsdDatabase.Str(x, "typeId")}={x["value"]}"));
            var sourceCosts = string.Join(";", composition.Sources.Values.Select(m => $"{WarOrganConverter.Load.BsdDatabase.Str(m, "name")}:{string.Join(",", WarOrganConverter.Load.BsdDatabase.Arr(m, "costs").Select(x => $"{WarOrganConverter.Load.BsdDatabase.Str(x, "typeId")}={x["value"]}"))}"));
            Console.WriteLine($"ENTRY {WarOrganConverter.Load.BsdDatabase.Str(entry, "name")} type={WarOrganConverter.Load.BsdDatabase.Str(entry, "type")} costs=[{costs}] children={WarOrganConverter.Load.BsdDatabase.Arr(entry, "selectionEntries").Count()}/{WarOrganConverter.Load.BsdDatabase.Arr(entry, "selectionEntryGroups").Count()}/{WarOrganConverter.Load.BsdDatabase.Arr(entry, "entryLinks").Count()} composition={composition.MinModels}-{composition.MaxModels} models={string.Join(",", composition.Models.Select(m => m.ModelName))} sourceCosts=[{sourceCosts}]");
            var pointField = PointsExtractor.PtsTypeId;
            var pointModifiers = string.Join(";", WarOrganConverter.Load.BsdDatabase.Arr(entry, "modifiers")
                .Where(m => WarOrganConverter.Load.BsdDatabase.Str(m, "field") == pointField)
                .Select(m => $"direct:{WarOrganConverter.Load.BsdDatabase.Str(m, "type")}={m["value"]}"));
            var pointGroups = string.Join(";", WarOrganConverter.Load.BsdDatabase.Arr(entry, "modifierGroups")
                .SelectMany(g => WarOrganConverter.Load.BsdDatabase.Arr(g, "modifiers"))
                .Where(m => WarOrganConverter.Load.BsdDatabase.Str(m, "field") == pointField)
                .Select(m => $"group:{WarOrganConverter.Load.BsdDatabase.Str(m, "type")}={m["value"]}"));
            var childInfo = string.Join(";", WarOrganConverter.Load.BsdDatabase.Arr(entry, "selectionEntries")
                .Concat(WarOrganConverter.Load.BsdDatabase.Arr(entry, "selectionEntryGroups"))
                .Concat(WarOrganConverter.Load.BsdDatabase.Arr(entry, "entryLinks"))
                .Select(x => $"{WarOrganConverter.Load.BsdDatabase.Str(x, "name")}[{WarOrganConverter.Load.BsdDatabase.Str(x, "type")}]:{string.Join(",", WarOrganConverter.Load.BsdDatabase.Arr(x, "constraints").Select(k => $"{WarOrganConverter.Load.BsdDatabase.Str(k, "type")}:{WarOrganConverter.Load.BsdDatabase.Str(k, "field")}:{k["value"]}:{WarOrganConverter.Load.BsdDatabase.Str(k, "scope")}"))}"));
            var directPoints = new PointsExtractor().Extract(entry, WarOrganConverter.Load.BsdDatabase.Str(entry, "name") ?? "", composition.MinModels, composition.MaxModels);
            Console.WriteLine($"DETAIL {WarOrganConverter.Load.BsdDatabase.Str(entry, "name")} modifiers=[{pointModifiers}] groups=[{pointGroups}] childInfo=[{childInfo}] directPts=[{string.Join(",", directPoints.Points.Select(p => $"{p.ModelCount}:{p.Cost}"))}] unsupported=[{string.Join(",", directPoints.Unsupported)}]");
        }

        var roster = RosterExtractor.Extract(db, "Chaos - Death Guard.json", warnings);
        var mfm = new MfmPointsReport
        {
            SourceFile = "Death Guard Munitorum Field Manual v1.6 (user-supplied PDF)",
            UnitTiers =
            [
                new() { Name = "MORTARION", Models = 1, Points = 375, PageNumber = 1 },
                new() { Name = "MYPHITIC BLIGHT-HAULERS", Models = 1, Points = 95, PageNumber = 1 },
                new() { Name = "MYPHITIC BLIGHT-HAULERS", Models = 2, Points = 190, PageNumber = 1 },
                new() { Name = "PLAGUE MARINES", Models = 5, Points = 90, PageNumber = 1 },
                new() { Name = "PLAGUE MARINES", Models = 7, Points = 125, PageNumber = 1 },
                new() { Name = "PLAGUE MARINES", Models = 10, Points = 175, PageNumber = 1 },
                new() { Name = "PLAGUE SURGEON", Models = 1, Points = 50, PageNumber = 1 },
                new() { Name = "POXWALKERS", Models = 10, Points = 65, PageNumber = 1 },
                new() { Name = "POXWALKERS", Models = 20, Points = 130, PageNumber = 1 },
                new() { Name = "TALLYMAN", Models = 1, Points = 60, PageNumber = 1 },
                new() { Name = "TYPHUS", Models = 1, Points = 90, PageNumber = 1 }
            ]
        };

        var originalPoints = roster.Units.ToDictionary(
            unit => unit.DisplayName,
            unit => unit.Points.Select(point => (point.ModelCount, point.Cost)).ToArray());
        foreach (var unit in roster.Units.Where(u =>
            new[] { "PLAGUE MARINES", "POXWALKERS", "MYPHITIC BLIGHT-HAULER", "MORTARION" }
                .Contains(u.DisplayName.ToUpperInvariant())))
        {
            Console.WriteLine($"DIAG {unit.DisplayName} models={string.Join(",", unit.UnitComposition.ModelCompositions.Select(m => $"{m.ModelName}:{m.Limit?.Min}-{m.Limit?.Max}"))} points={string.Join(",", unit.Points.Select(p => $"{p.ModelCount}:{p.Cost}:copies={p.UnitCount?.ToString() ?? "-"}"))}");
        }

        var pointsBefore = roster.Units
            .SelectMany(unit => unit.Points.Select(point => $"{unit.DisplayName}:{point.ModelCount}:{point.Cost}"))
            .Order(StringComparer.Ordinal).ToArray();
        var report = MfmBsDataReconciler.Reconcile(
            mfm,
            roster.Units.Select(unit => ("Chaos - Death Guard", unit)));
        var pointsAfter = roster.Units
            .SelectMany(unit => unit.Points.Select(point => $"{unit.DisplayName}:{point.ModelCount}:{point.Cost}"))
            .Order(StringComparer.Ordinal).ToArray();

        Assert.Equal(mfm.UnitTiers.Count, report.Rows.Count);
        Assert.All(report.Rows, row =>
            Assert.NotEqual("matched-equal", row.Status));
        Assert.Contains(report.Rows, row =>
            row.MfmName == "MORTARION" && row.Models == 1 &&
            row.MfmPoints == 375 && row.Status == "matched-different");
        Assert.Contains(report.Rows, row =>
            row.MfmName == "MYPHITIC BLIGHT-HAULERS" && row.Models == 1 &&
            row.MfmPoints == 95 && row.Status == "matched-different");
        Assert.Contains(report.Rows, row =>
            row.MfmName == "PLAGUE MARINES" && row.Models == 5 &&
            row.MfmPoints == 90 && row.Status == "matched-no-tier");
        Assert.Contains(report.Rows, row =>
            row.MfmName == "POXWALKERS" && row.Models == 10 &&
            row.MfmPoints == 65 && row.Status == "matched-no-tier");
        Assert.All(roster.Units, unit =>
            Assert.Equal(originalPoints[unit.DisplayName],
                unit.Points.Select(point => (point.ModelCount, point.Cost)).ToArray()));
    }
}
