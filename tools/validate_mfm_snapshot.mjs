import { readFileSync } from "node:fs";
import { join } from "node:path";
import { parse } from "yaml";

const dataDir = process.argv[2] ?? "mfm-data";

const expected = [
  ["death-guard", "Death Guard"],
  ["chaos-knights", "Chaos Knights"],
  ["adeptus-custodes", "Adeptus Custodes"],
  ["orks", "Orks"],
];

const report = [];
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
console.log(JSON.stringify(report, null, 2));
