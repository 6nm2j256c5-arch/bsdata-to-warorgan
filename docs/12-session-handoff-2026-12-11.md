# WarOrgan Death Guard — session handoff (11 December 2026)

## Scope and non-negotiable rules

- Active deliverable: **Death Guard only**. Do not include Chaos Knights, Orks, Adeptus Custodes, allies, or any other faction in this ZIP.
- Primary authority: official Warhammer Community / Games Workshop publications. Wahapedia is secondary cross-check only.
- Never invent or promote unverified points, wargear costs, rules, stratagems, DP, or dispositions to official data.
- Do not call a candidate ZIP final until official-data reconciliation, builder validation, and an actual WarOrgan import are complete.
- UI requirements (selected-only wargear in View Roster, compact stats, attached leaders, selected-detachment stratagem/enhancement filtering, Secondary Missions accordion) are not considered implemented unless the actual WarOrgan client is changed and tested.

## Repository checkpoint

- Repository: https://github.com/6nm2j256c5-arch/bsdata-to-warorgan
- Branch: `main`
- Latest known HEAD at handoff: `ffb8d49c3c1eef291785dd5b504754f3210a0212`
- Immediately preceding commits in this session:
  - `aa9c1179cb3b8a339ecd5d617a59453eb9a66052` — removed stale claims that other factions were part of the current Death Guard deliverable.
  - `ffb8d49c3c1eef291785dd5b504754f3210a0212` — clarified README status: Death Guard-only, allies out of scope, stratagem coverage incomplete, not release-certified.
- Previous verified CI:
  - Commit `fcd80f31f3627fa19a21984a52238b7b2712824e`: CI run #1271, success.
  - Commit `aa9c1179cb3b8a339ecd5d617a59453eb9a66052`: CI run #1272 was **in progress** at last check. Recheck before relying on it.
  - Check CI for the latest HEAD `ffb8d49c3c1eef291785dd5b504754f3210a0212`.
- Submodule WarOrgan.Data remains pinned at `45f934b8efcf4c988cd2cfd124458d78f09920c7`.

## Work already present in repository

1. Official source policy: `docs/09-authoritative-source-policy.md`.
2. Candidate dataset audit: `docs/10-death-guard-data-audit-2026-12-11.md`.
3. Official overlay design: `docs/11-official-source-overlay.md`.
4. Overlay loader and CLI option `--official-stratagem-overlay`; the loader rejects non-verified/invalid records and clears legacy Core/detachment stratagem lists before applying the curated overlay.
5. Tests in `tests/Converter.Tests/OfficialStratagemOverlayTests.cs`, including valid Core/detachment handling, non-DG/unverified/unknown detachment rejection, and clearing legacy entries.
6. Official Death Guard v1.4 stratagem JSON: `data/official/death-guard-faction-pack-v1.4-stratagems.json`.
   - Contains 9 entries: 3 each for Contagion Engines, Flyblown Host, Paragons of Putrescence.
   - Contains no Core Stratagems.
   - Six older detachments in the dataset have no verified entries from this v1.4 pack; absence must not be interpreted as proof they have no stratagems.
7. The previous CI runs #1254 and #1255 passed for overlay tests/changes.
8. The README has been brought closer to the current scope/status, but continue auditing it and old docs for stale Wahapedia-first or multi-faction statements.

## Candidate ZIP status — NOT FINAL

Previous candidate inspected: `/mnt/data/files/WarOrgan-Death-Guard-2026-12-11.zip`.

Inventory recorded in the audit:
- 36 unit records; 9 detachments; 2 ArmyRules; 16 CoreAbilities; 25 WeaponAbilities.
- 0 CoreStratagems.
- 11 detachment stratagem entries total: 3 Flyblown Host, 3 Contagion Engines, 3 Paragons of Putrescence, 1 Shamblerot Vectorium, 1 Mortarion's Hammer; four further detachments have zero.
- Candidate point values and paid wargear values have **not** been independently reconciled against the live official December 2026 MFM in this environment.
- Candidate archive must not be handed over as a final ZIP.

## Official sources checked

- Warhammer Community 40k Rules, Updates and Points hub (updated 9 Dec 2026): https://www.warhammer-community.com/en-gb/downloads/warhammer-40000/
- Official Death Guard Faction Pack v1.4, legal from 9 Dec 2026: https://assets.warhammer-community.com/eng_09-12_warhammer_40000_faction_pack_death_guard-htbogv6ded-qlv3ptlitn.pdf
- Official Forces of Chaos update (8 Dec 2026): https://www.warhammer-community.com/en-gb/articles/moqhz9rf/warhammer-40000-december-update-forces-of-chaos/
- Official MFM Death Guard route discovered: https://mfm.warhammer-community.com/en/death-guard
- The official MFM page could not be opened by the current web retrieval tool. The official landing page confirms MFM includes unit and upgrade points, Leader eligibility, Detachment Points and Force Dispositions. Do not treat this access failure as permission to use Wahapedia as authority.
- The Chaos update confirms headline changes only: Daemon Prince of Nurgle discount, Defiler lascannon option cheaper, 20-model Poxwalkers, Mortarion, Typhus and Myphitic Blight-haulers increased. Exact numbers remain to be obtained from the current MFM.

## Remaining work — priority order

### P0 — current official points and paid wargear
- Obtain the current official MFM Death Guard data from the 9 Dec 2026 rules/points hub or official app/export.
- Reconcile every Death Guard unit/model-count tier and repeat-unit surcharge.
- Reconcile every paid wargear option and every independently priced weapon slot.
- Specifically verify Mortarion, Typhus, 20-model Poxwalkers, Myphitic Blight-haulers, Daemon Prince of Nurgle, Defiler repeat-unit costs, Defiler Hades Lascannon and Heavy Reaper Autocannon options.
- Record source version/date and exact official values in a machine-readable overlay; add tests for tier and per-slot cost arithmetic.

### P1 — rules and stratagem completeness
- Obtain current full Core Rules plus FAQ/errata and build the complete official Core Stratagem inventory into `DataSetDefinition.CoreStratagems`.
- Reconcile all Death Guard detachments and older Codex stratagems against their applicable official sources; do not infer missing entries from Wahapedia.
- Reconcile Death Guard faction/datasheet rules, weapon profiles, abilities, Leader eligibility, detachments, DP, dispositions, tags, mutual exclusions, Enhancements and costs.
- Review all 9 v1.4 overlay stratagem records against PDF source text again before release; preserve complete timing, target, effect, restrictions and correct phase mapping.

### P2 — Secondary Missions and dataset behaviour
- Add full Secondary Missions list and full descriptions in the dataset if the WarOrgan model supports it; otherwise document the model/client limitation and design a safe compatible extension.
- Confirm selected-detachment-only Enhancements/Stratagems, attached leaders, and correct roster point calculation.
- Ensure Edit Roster exposes legal weapon/wargear choices, while View Roster displays only selected wargear.

### P3 — final build and verification
- Rebuild from clean current source.
- Run all unit and integration tests plus WarOrgan builder validation.
- Inspect ZIP contents: only Death Guard, correct required JSON assets, accurate README/provenance, dated version.
- Import the ZIP into the actual WarOrgan app and record the result. If client access is unavailable, state that explicitly; do not claim import verified.
- Only then publish the dated final ZIP and a final validation report.

## Exact next action on resume

1. Fetch latest commit/CI for HEAD `ffb8d49c3c1eef291785dd5b504754f3210a0212`.
2. Continue from P0: retrieve the official MFM Death Guard points and wargear table; do not repeat already completed overlay-loader work.
3. Update this handoff file with the new HEAD, CI result, verified official values and next blocker.
