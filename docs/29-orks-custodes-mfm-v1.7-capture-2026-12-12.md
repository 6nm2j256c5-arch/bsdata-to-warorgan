# Orks and Adeptus Custodes official MFM v1.7 capture — 12 December 2026

## Capture status

The new `.github/workflows/capture-orks-custodes-mfm.yml` workflow captures the live Games Workshop MFM site and commits the validated raw JSON captures to `mfm-captures/`. Run `48988388542` completed successfully, including source/version checks, point-row reconciliation, detachment/enhancement parsing, and paid-wargear validation.

| Faction | Unit tiers | Unique unit names | Detachments | Enhancement prices | Paid wargear rows | Unparsed rows |
|---|---:|---:|---:|---:|---:|---:|
| Orks | 113 | 55 | 15 | 38 | 4 | 0 |
| Adeptus Custodes | 68 | 29 | 13 | 29 | 1 | 0 |

Source pages:
- Orks: https://40k-rules.warhammer-community.com/en/orks
- Adeptus Custodes: https://40k-rules.warhammer-community.com/en/adeptus-custodes
- MFM portal: https://mfm.warhammer-community.com/en

Committed capture files:
- `mfm-captures/orks.json` — source SHA256 `a126f119bee1ca3aeb8121c274511c7f599fa831d8b7c3e974244a83a4ec94db`.
- `mfm-captures/adeptus-custodes.json` — source SHA256 `4b93b372978ff12cd10ee16217d2f39dc9894bc6c7233f9ef6154a746ad56095`.

Both captures report MFM `v1.7`, have non-empty unit/detachment/enhancement data, and have empty unparsed point, enhancement-price, and paid-wargear collections.

## Chaos Knights capture

The full Chaos Knights official MFM v1.7 capture is also committed at `mfm-captures/chaos-knights.json`:

- 35 unit tiers across 20 unique unit names.
- 8 detachments and 28 enhancement-price rows.
- 2 paid wargear rows.
- 0 unparsed point, enhancement, or paid-wargear rows.
- Official source SHA256: `ea671e4d131de08e0cfe199f511b8b154b847800d35b85845de2c4d609363bfa`.

This is the full Chaos Knights faction capture. The existing `CHAOS-KNIGHTS-ALLY-MFM.json` remains a separate Death Guard ally-specific pricing overlay; it must not be mistaken for the full Chaos Knights faction manifest.

## Comparison with the user-provided MFM v1.6 master CSV

The raw v1.7 captures were compared against `MFM_v1.6_visually_verified_master.csv` from the user's Library. The comparison normalizes case, punctuation, and spaces, then matches unit name, model count, cost condition, and unit-count ceiling.

### Orks

- 113 v1.6 rows compared with 113 v1.7 rows.
- 33 existing tiers changed price.
- Two Big Mek with Shokk Attack Gun tiers were re-keyed from `first-second` / `third-plus` to `first-only` / `second-plus`; the two old keys were removed and the two new keys added.
- Representative changes: Gorkanaut 325/355 → 305/335; Morkanaut 345/375 → 325/355; Breaka Boyz 120/130 → 110/120; Kommandos 125 → 115; Stormboyz 70/140 → 65/130; Nobz 5-model tiers 115/145 → 110/130 and 10-model tiers 230/260 → 220/240.
- Price increases also include Battlewagon, Kill Rig, Trukk, Tankbustas, Killa Kans, and selected Mek units. The capture JSON is the authoritative full row set.

### Adeptus Custodes

- 42 v1.6 rows compared with 68 v1.7 rows.
- 12 existing tiers changed price; 38 v1.7 rows were added and 12 v1.6 tier keys were removed/replaced.
- Representative changes: Venatari with Kinetic Destroyers 255/280 → 230/255; Coronus Grav-Carrier 225/245 → 210/230; Custodian Guard and Sentinel Guard Sodalities 240/270 → 230/260; Shield-Captain in Allarus Armour 185/205 → 175/195; Trajann Valoris 265 → 280.
- New or expanded tier structures include Allarus Custodians, Aquilon Terminators, Blade Champion, Custodian Wardens, Gyrfalcon Jetbike Sodality, Pallas Grav-Attack, Telemon Heavy Dreadnought, Vertus Praetors, and Anathema Psykana infantry squads. The capture JSON is the authoritative full row set.

## Next integration steps

1. Add Orks and Adeptus Custodes catalogue extraction to the dataset build alongside Death Guard and the existing Chaos Knights/Nurgle Daemon ally data.
2. Convert these raw captures into the versioned MFM override manifest format: unit point tiers, detachment points, enhancement costs, and paid wargear.
3. Reconcile all 55 Orks and 29 Adeptus Custodes unique unit names against the pinned BSData catalogue. Resolve every alias/missing unit before applying the override; the MFM applier intentionally rejects partial or ambiguous mappings.
4. Add structural tests for each faction's unit tiers, detachments, enhancements, and paid wargear.
5. Keep the four-faction package in preview until the Death Guard stratagem overlay and Secondary Missions/app-side requirements are also resolved.

The captures are source data only; they are not yet integrated into the WarOrgan dataset and must not be described as a completed Orks/Custodes package.
