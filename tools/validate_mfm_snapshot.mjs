import { readFileSync } from "node:fs";
import { join } from "node:path";
import { parse } from "yaml";
import { copyCeiling, warOrganUnitName } from "./mfm_ranges.mjs";

const dataDir = process.argv[2] ?? "mfm-data";
const candidatePath = process.argv[3] ?? "MFM-2026-12-09-v1.7.candidate.json";
const overridePath = process.argv[4] ?? "../tools/Converter/Overrides/MFM-2026-12-09-v1.7.json";

const expected = [
  ["death-guard", "Death Guard"],
  ["chaos-knights", "Chaos Knights"],
  ["adeptus-custodes", "Adeptus Custodes"],
  ["orks", "Orks"],
];

const norm = value => String(value ?? "").normalize("NFKC").toLocaleLowerCase("en")
  .replace(/[’‘ʼ]/g, "'").replace(/[‑‐−–—]/g, "-").replace(/\s+/g, " ").trim();
const sortRows = rows => rows.map(row => JSON.stringify(row)).sort();

const report = [];
const snapshots = new Map();
for (const [slug, name] of expected) {
  const path = join(dataDir, `${slug}.yaml`);
  const faction = parse(readFileSync(path, "utf8"));
  if (faction.name !== name) throw new Error(`${slug}: expected faction ${name}, got ${faction.name}`);
  if (faction.version !== "1.7") throw new Error(`${slug}: expected official MFM version 1.7, got ${faction.version}`);
  if (!Array.isArray(faction.units) || faction.units.length === 0) throw new Error(`${slug}: no units parsed`);
  if (!Array.isArray(faction.detachments) || faction.detachments.length === 0) throw new Error(`${slug}: no detachments parsed`);

  for (const unit of faction.units) {
    if (!Array.isArray(unit.pricing) || unit.pricing.length === 0) throw new Error(`${slug}/${unit.name}: missing pricing tiers`);
    for (const tier of unit.pricing) {
      if (!Array.isArray(tier.costs) || tier.costs.length === 0) throw new Error(`${slug}/${unit.name}: empty pricing tier`);
      for (const cost of tier.costs) {
        if (!Number.isInteger(cost.models) || !Number.isInteger(cost.points) || cost.models < 0 || cost.points < 0)
          throw new Error(`${slug}/${unit.name}: invalid cost row ${JSON.stringify(cost)}`);
      }
    }
  }
  snapshots.set(name, faction);
  report.push({
    faction: name,
    version: faction.version,
    firstSeen: faction.firstSeen,
    units: faction.units.length,
    detachments: faction.detachments.length,
    enhancements: faction.detachments.reduce((sum, d) => sum + d.enhancements.length, 0),
    unitsWithWargearCosts: faction.units.filter(u => (u.wargear ?? []).length > 0).length,
  });
}

const candidate = JSON.parse(readFileSync(candidatePath, "utf8"));
const candidateFactions = new Map((candidate.Factions ?? []).map(f => [norm(f.Name), f]));
const dgSource = snapshots.get("Death Guard");
const dgCandidate = candidateFactions.get(norm("Death Guard"));
if (!dgCandidate) throw new Error("Generated MFM candidate has no Death Guard faction section");

if (dgSource.units.length !== 36) throw new Error(`Death Guard: expected 36 official MFM datasheets including Plague Legions allies, got ${dgSource.units.length}`);
if (dgSource.detachments.length !== 9) throw new Error(`Death Guard: expected 9 official detachments, got ${dgSource.detachments.length}`);
const enhancementCount = dgSource.detachments.reduce((sum, d) => sum + (d.enhancements ?? []).length, 0);
if (enhancementCount !== 30) throw new Error(`Death Guard: expected 30 official enhancements, got ${enhancementCount}`);

// The official MFM lists Plague Legions allies alongside Death Guard; keep the faction-only roster scoped to its own 30 datasheets.
const excludedAlliedUnits = [
  "Beasts Of Nurgle", "Great Unclean One", "Nurglings",
  "Plague Drones", "Plaguebearers", "Rotigus",
];
const excludedKeys = new Set(excludedAlliedUnits.map(norm));
const actualExcludedAllies = dgCandidate.ExcludedAlliedUnits ?? [];
if (actualExcludedAllies.map(norm).sort().join("\n") !== excludedAlliedUnits.map(norm).sort().join("\n"))
  throw new Error("Death Guard: Plague Legions ally exclusion list does not match the six official MFM ally datasheets.");
if ((dgCandidate.UnitPoints ?? []).length !== 30)
  throw new Error(`Death Guard: expected 30 Death Guard roster point rows after excluding six Plague Legions allies, got ${(dgCandidate.UnitPoints ?? []).length}`);

const expectedUnitRows = dgSource.units.filter(unit => !excludedKeys.has(norm(unit.name))).flatMap(unit => unit.pricing.flatMap(tier => {
  const unitCount = copyCeiling(tier.range, unit.name);
  return tier.costs.map(cost => ({
    Unit: warOrganUnitName("Death Guard", unit.name),
    ...(unitCount === null ? {} : { UnitCount: unitCount }),
    ModelCount: cost.models,
    Cost: cost.points,
  }));
}));
const actualUnitRows = (dgCandidate.UnitPoints ?? []).flatMap(unit => unit.Points.map(point => ({
  Unit: unit.Unit,
  ...(point.UnitCount == null ? {} : { UnitCount: point.UnitCount }),
  ModelCount: point.ModelCount,
  Cost: point.Cost,
})));
if (sortRows(expectedUnitRows) .join("\n") !== sortRows(actualUnitRows).join("\n"))
  throw new Error("Death Guard: generated unit point rows do not exactly match the official YAML pricing tiers.");

const expectedDetachments = dgSource.detachments.map(d => ({ Detachment: d.name, Cost: d.dp }));
const actualDetachments = dgCandidate.DetachmentPoints ?? [];
if (sortRows(expectedDetachments).join("\n") !== sortRows(actualDetachments).join("\n"))
  throw new Error("Death Guard: generated detachment points do not exactly match the official YAML.");

const expectedEnhancements = dgSource.detachments.flatMap(d => (d.enhancements ?? []).map(e => ({
  Detachment: d.name, Name: e.name, Cost: e.points,
})));
const actualEnhancements = (dgCandidate.Enhancements ?? []).map(e => ({
  Detachment: e.Detachment, Name: e.Name, Cost: e.Cost,
}));
const enhancementKey = e => `${norm(e.Detachment)}::${norm(e.Name)}::${e.Cost}`;
if (expectedEnhancements.map(enhancementKey).sort().join("\n") !== actualEnhancements.map(enhancementKey).sort().join("\n"))
  throw new Error("Death Guard: generated enhancement costs do not exactly match the official YAML.");
if ((dgCandidate.Wargear ?? []).length !== 4)
  throw new Error(`Death Guard: expected four slot-specific Defiler paid-wargear rows, got ${(dgCandidate.Wargear ?? []).length}`);
const expectedStratagemCounts = new Map([
  ["Champions of Contagion", 6],
  ["Contagion Engines", 3],
  ["Death Lord’s Chosen", 6],
  ["Flyblown Host", 3],
  ["Mortarion’s Hammer", 6],
  ["Paragons of Putrescence", 3],
  ["Shamblerot Vectorium", 6],
  ["Tallyband Summoners", 6],
  ["Virulent Vectorium", 6],
]);
if ((dgCandidate.Stratagems ?? []).length !== 45)
  throw new Error(`Death Guard: expected 45 complete detachment stratagems, got ${(dgCandidate.Stratagems ?? []).length}`);
const actualStratagemCounts = new Map();
for (const stratagem of dgCandidate.Stratagems) {
  if (!stratagem.Name || !stratagem.Detachment || !stratagem.Effect || !stratagem.When || !stratagem.Target
      || !stratagem.Phase || !Number.isInteger(stratagem.CPCost) || stratagem.CPCost < 1)
    throw new Error(`Death Guard/${stratagem.Name ?? "unnamed"}: incomplete or invalid stratagem override`);
  actualStratagemCounts.set(stratagem.Detachment, (actualStratagemCounts.get(stratagem.Detachment) ?? 0) + 1);
}
for (const [detachment, count] of expectedStratagemCounts) {
  if (actualStratagemCounts.get(detachment) !== count)
    throw new Error(`Death Guard/${detachment}: expected ${count} stratagems, got ${actualStratagemCounts.get(detachment) ?? 0}`);
}

// The release override is a curated Death Guard-only view of the full official MFM snapshot.
// Compare every retained price row and keep the six PLAGUE LEGIONS allies explicitly excluded.
const overrideFile = JSON.parse(readFileSync(overridePath, "utf8"));
const dgOverride = (overrideFile.Factions ?? []).find(f => norm(f.Name) === norm("Death Guard"));
if (!dgOverride) throw new Error("Release override has no Death Guard section");
const flattenUnitRows = rows => (rows ?? []).flatMap(unit => (unit.Points ?? []).map(point => ({
  Unit: unit.Unit,
  ...(point.UnitCount == null ? {} : { UnitCount: point.UnitCount }),
  ModelCount: point.ModelCount,
  Cost: point.Cost,
})));
const overrideUnitRows = flattenUnitRows(dgOverride.UnitPoints);
const overrideExcluded = (dgOverride.ExcludedAlliedUnits ?? []).map(norm).sort();
if (overrideExcluded.join("\\n") !== excludedAlliedUnits.map(norm).sort().join("\\n"))
  throw new Error("Release override does not explicitly exclude the six official PLAGUE LEGIONS ally datasheets");
const candidateCoreRows = flattenUnitRows(dgCandidate.UnitPoints).filter(row => !excludedKeys.has(norm(row.Unit)));
if (sortRows(candidateCoreRows).join("\\n") !== sortRows(overrideUnitRows).join("\\n"))
  throw new Error("Release override unit points do not exactly match the official MFM candidate");

const detachmentKey = x => `${norm(x.Detachment)}::${x.Cost}`;
if ((dgOverride.DetachmentPoints ?? []).map(detachmentKey).sort().join("\\n")
    !== (dgCandidate.DetachmentPoints ?? []).map(detachmentKey).sort().join("\\n"))
  throw new Error("Release override detachment points do not exactly match the official MFM candidate");
const overrideEnhancementKey = e => `${norm(e.Detachment)}::${norm(e.Name)}::${e.Cost}`;
if ((dgOverride.Enhancements ?? []).map(overrideEnhancementKey).sort().join("\\n")
    !== (dgCandidate.Enhancements ?? []).map(overrideEnhancementKey).sort().join("\\n"))
  throw new Error("Release override enhancement costs do not exactly match the official MFM candidate");
const wargearKey = w => `${norm(w.Unit)}::${norm(w.Slot)}::${norm(w.Weapon)}::${norm(w.Key)}::${w.Cost}`;
if ((dgOverride.Wargear ?? []).map(wargearKey).sort().join("\\n")
    !== (dgCandidate.Wargear ?? []).map(wargearKey).sort().join("\\n"))
  throw new Error("Release override paid wargear does not exactly match the official MFM candidate");
const officialStratagemKeys = new Set((dgCandidate.Stratagems ?? []).map(s => `${norm(s.Detachment)}::${norm(s.Name)}::${s.CPCost}`));
const overrideStratagemKeys = new Set((dgOverride.Stratagems ?? []).map(s => `${norm(s.Detachment)}::${norm(s.Name)}::${s.CPCost}`));
for (const key of officialStratagemKeys)
  if (!overrideStratagemKeys.has(key))
    throw new Error(`Release override is missing or has the wrong CP cost for official faction-pack stratagem ${key}`);

console.log(JSON.stringify({
  factions: report,
  deathGuardReconciliation: {
    unitRows: actualUnitRows.length,
    officialMfmDatasheetsIncludingAllies: dgSource.units.length,
    deathGuardRosterDatasheets: dgCandidate.UnitPoints.length,
    excludedPlagueLegionsAllies: actualExcludedAllies.length,
    detachments: actualDetachments.length,
    enhancements: actualEnhancements.length,
    paidWargearSlotRows: dgCandidate.Wargear.length,
    stratagemOverrides: dgCandidate.Stratagems.length,
    overrideParity: "PASS",
    result: "PASS",
  },
}, null, 2));
