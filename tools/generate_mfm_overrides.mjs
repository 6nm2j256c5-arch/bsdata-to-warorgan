import { readFileSync, writeFileSync } from "node:fs";
import { join } from "node:path";
import { parse } from "yaml";

const [dataDir = "mfm-data", existingPath, outputPath = "MFM-2026-12-09-v1.7.candidate.json"] = process.argv.slice(2);
const factions = [
  ["death-guard", "Death Guard"],
  ["chaos-knights", "Chaos Knights"],
  ["adeptus-custodes", "Adeptus Custodes"],
  ["orks", "Orks"],
];

const base = existingPath
  ? JSON.parse(readFileSync(existingPath, "utf8"))
  : { Source: "Games Workshop — Munitorum Field Manual", Updated: "2026-12-09", Factions: [] };

const byName = new Map((base.Factions ?? []).map(f => [f.Name.toLowerCase(), f]));
const report = [];

function copyCeiling(range, unit, tier) {
  const match = /^\[(\d+),(\d+|)\)$/.exec(range) ?? /^\[(\d+),(\d+)\]$/.exec(range);
  if (!match) throw new Error(`${unit}: unsupported MFM pricing range "${range}"`);
  const start = Number(match[1]);
  const end = match[2] === "" ? null : Number(match[2]);
  if (end !== null && end < start) throw new Error(`${unit}: invalid range "${range}"`);
  // WarOrgan stores the highest copy number in each pricing run, not the range start.
  return end;
}

for (const [slug, factionName] of factions) {
  const source = parse(readFileSync(join(dataDir, `${slug}.yaml`), "utf8"));
  if (source.name !== factionName || source.version !== "1.7")
    throw new Error(`${slug}: expected official ${factionName} MFM v1.7`);

  const faction = byName.get(factionName.toLowerCase()) ?? { Name: factionName };
  faction.UnitPoints = source.units.map(unit => ({
    Unit: unit.name,
    Points: unit.pricing.flatMap(tier => {
      const ceiling = copyCeiling(tier.range, unit.name, tier);
      return tier.costs.map(cost => ({
        ...(ceiling === null ? {} : { UnitCount: ceiling }),
        ModelCount: cost.models,
        Cost: cost.points,
      }));
    }),
  }));

  const enhancements = [];
  for (const detachment of source.detachments) {
    for (const enhancement of detachment.enhancements ?? []) {
      enhancements.push({
        Detachment: detachment.name,
        Name: enhancement.name,
        Cost: enhancement.points,
      });
    }
  }
  faction.Enhancements = enhancements;

  const wargear = source.units.flatMap(unit =>
    (unit.wargear ?? []).map(item => ({ Unit: unit.name, Weapon: item.item, Cost: item.points }))
  );

  const existingIndex = (base.Factions ?? []).findIndex(f => f.Name.toLowerCase() === factionName.toLowerCase());
  if (existingIndex >= 0) base.Factions[existingIndex] = faction;
  else base.Factions.push(faction);
  report.push({
    faction: factionName,
    sourceUnits: source.units.length,
    generatedUnitPriceRows: faction.UnitPoints.reduce((n, u) => n + u.Points.length, 0),
    enhancements: enhancements.length,
    paidWargearRows: wargear.length,
    // These remain candidates until exact unit/detachment names are checked against the converted roster.
    unitNameReviewRequired: source.units.map(u => u.name),
    detachmentNameReviewRequired: source.detachments.map(d => d.name),
  });
}

base.PointsValidation = "pending-roster-reconciliation";
base.OfficialUrl = "https://mfm.warhammer-community.com/en";
base.Factions.sort((a, b) => a.Name.localeCompare(b.Name));
writeFileSync(outputPath, JSON.stringify(base, null, 2) + "\n");
console.log(JSON.stringify({ outputPath, report }, null, 2));
