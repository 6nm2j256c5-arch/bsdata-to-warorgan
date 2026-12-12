# Chaos Knights official MFM capture audit — 12 December 2026

## Source provenance

- Source: Games Workshop, Munitorum Field Manual v1.7 — Chaos Knights.
- Official URL: https://40k-rules.warhammer-community.com/en/chaos-knights
- Captured: 2026-12-12T11:57:33.571Z
- Rendered source SHA-256: `2876061e96a024dc2399bc51efc16a5f73e7ab5b67123716572daa773be7ea4d`
- GitHub Actions workflow: Chaos Knights official MFM capture, run 48971333977.
- Artifact: `chaos-knights-official-mfm-v1.7` (artifact 16616270312).

## Capture results

| Data | Captured |
|---|---:|
| Unit price tiers | 35 |
| Detachments | 8 |
| Enhancement price rows | 28 |
| Paid Wargear option cards | 1 |
| Paid Wargear price rows | 2 |
| Unparsed point rows | 0 |
| Unparsed Wargear rows | 0 |
| Unparsed Enhancement rows | 0 |

Paid Wargear options captured for Knight Despoiler:

- Despoiler gatling cannon — 25 points per cannon.
- Despoiler battle cannon — 10 points per cannon.

The BSData model exposes two independent replacement slots (`Reaper chainsword` and `Warpstrike claw`), each with both paid alternatives. The generic MFM applier therefore needs four slot-specific mappings, not two unit-wide prices. PR #8 adds a regression test that checks both alternatives in both slots and the official first/second unit price tiers (360/390 points).

## Death Guard ally integration status

The Death Guard BSData catalogue imports 19 Chaos Knights ally candidates. The official Chaos Knights MFM capture contains 20 unique datasheets; Knight Ruinator is the one not exposed as a Death Guard ally because its BSData primary-catalogue visibility rule hides it when Death Guard is the primary catalogue. PR #8 pins the 19-candidate expectation in an integration test. The `RosterExtractor` implementation was also found to store uppercased display names in `ImportedByFaction`, although downstream `DatasetBuilder.AddAllies` compares those values with stable `Unit.Id` values. PR #8 changes the extractor to retain the BSData entry IDs and verifies that all 19 IDs resolve.

The official Chaos Knights capture is available and complete at the rendered-row level, but its unit tiers, Despoiler paid options, and Enhancement prices have not yet been reconciled to the 19 eligible Death Guard ally datasheets or integrated into the Death Guard build. Do not use stale BSData points or mark Chaos Knights allies complete until that mapping is done.

The roster UI also needs to enforce the agreed Dreadblades selection constraints (one Titanic Knight or up to three War Dogs, not a mixture) and prevent Warlord/Enhancement selection for allied Knights. These are app-side army-building rules; the converter repository alone does not establish that the iOS client enforces them.

## Release status

**Capture complete; ally roster integration and app-side legality checks remain outstanding.**
