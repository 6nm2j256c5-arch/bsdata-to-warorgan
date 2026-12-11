import { readFileSync, writeFileSync } from "node:fs";
import { join } from "node:path";
import { parse } from "yaml";
import { copyCeiling, warOrganUnitName } from "./mfm_ranges.mjs";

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
const DEATH_GUARD_PLAGUE_LEGIONS_ALLIES = new Set([
  "Beasts Of Nurgle",
  "Great Unclean One",
  "Nurglings",
  "Plague Drones",
  "Plaguebearers",
  "Rotigus",
].map(name => name.toLowerCase()));

for (const [slug, factionName] of factions) {
  const source = parse(readFileSync(join(dataDir, `${slug}.yaml`), "utf8"));
  if (source.name !== factionName || source.version !== "1.7")
    throw new Error(`${slug}: expected official ${factionName} MFM v1.7`);
  if (!Array.isArray(source.units) || !Array.isArray(source.detachments))
    throw new Error(`${slug}: missing units or detachments arrays`);

  const faction = byName.get(factionName.toLowerCase()) ?? { Name: factionName };
  faction.DetachmentPoints = source.detachments.map(detachment => ({
    Detachment: detachment.name,
    Cost: detachment.dp,
  }));

  const excludedAlliedUnits = factionName === "Death Guard"
    ? source.units.filter(unit => DEATH_GUARD_PLAGUE_LEGIONS_ALLIES.has(unit.name.toLowerCase())).map(unit => unit.name)
    : [];
  const rosterUnits = source.units.filter(unit => !excludedAlliedUnits.includes(unit.name));
  faction.ExcludedAlliedUnits = excludedAlliedUnits;
  faction.UnitPoints = rosterUnits.map(unit => ({
    Unit: warOrganUnitName(factionName, unit.name),
    Points: unit.pricing.flatMap(tier => {
      const ceiling = copyCeiling(tier.range, unit.name);
      return tier.costs.map(cost => ({
        ...(ceiling === null ? {} : { UnitCount: ceiling }),
        ModelCount: cost.models,
        Cost: cost.points,
      }));
    }),
  }));

  // Preserve hand-authored text corrections while refreshing exact official costs.
  const priorEnhancements = new Map((faction.Enhancements ?? []).map(e =>
    [`${e.Detachment.toLowerCase()}::${e.Name.toLowerCase()}`, e]));
  faction.Enhancements = source.detachments.flatMap(detachment =>
    (detachment.enhancements ?? []).map(enhancement => {
      const key = `${detachment.name.toLowerCase()}::${enhancement.name.toLowerCase()}`;
      const prior = priorEnhancements.get(key);
      return { ...(prior ?? {}), Detachment: detachment.name, Name: enhancement.name, Cost: enhancement.points };
    })
  );

  const existingIndex = (base.Factions ?? []).findIndex(f => f.Name.toLowerCase() === factionName.toLowerCase());
  if (existingIndex >= 0) base.Factions[existingIndex] = faction;
  else base.Factions.push(faction);

  report.push({
    faction: factionName,
    sourceUnits: source.units.length,
    rosterUnits: rosterUnits.length,
    excludedAlliedUnits,
    generatedUnitPriceRows: faction.UnitPoints.reduce((n, u) => n + u.Points.length, 0),
    enhancements: faction.Enhancements.length,
    detachments: source.detachments.length,
    detachmentPoints: source.detachments.map(d => ({ name: d.name, dp: d.dp })),
    unitNamesForRosterReconciliation: source.units.map(u => ({ official: u.name, warOrgan: warOrganUnitName(factionName, u.name) })),
    detachmentNamesForRosterReconciliation: source.detachments.map(d => d.name),
    paidWargearSourcePresent: source.units.some(u => Array.isArray(u.wargear)),
  });
}
base.PointsValidation = "pending-roster-reconciliation";
base.OfficialUrl = "https://www.warhammer-community.com/en-gb/downloads/warhammer-40000/";
base.Factions.sort((a, b) => a.Name.localeCompare(b.Name));
writeFileSync(outputPath, JSON.stringify(base, null, 2) + "\n");
console.log(JSON.stringify({ outputPath, report }, null, 2));
