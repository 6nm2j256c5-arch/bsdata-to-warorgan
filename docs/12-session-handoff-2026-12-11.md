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

## New evidence — official MFM v1.7 capture (10 December 2026)

See `docs/14-official-mfm-v1.7-live-capture-audit-2026-12-10.md`.

- Main HEAD at next review: `d9e5d0f9ba9f76a359bc9ffdfed61bf40e8dd073`; CI run 1274 / Actions workflow run associated with this commit: success.
- Separate branch `wahapedia-integration`, commit `2c6a84ec6bf0e0f78faf333e811933fd4ac1d233`, captured official MFM v1.7 from the rendered Games Workshop page: HTTP 200, 63/63 Death Guard point rows parsed, zero unparsed, all 9 detachment cards captured.
- The transactional MFM apply-check and candidate ZIP build succeeded in Actions run `48465324817`; candidate ZIP SHA-256: `00dcc615ab4765f67bfc641e4f47fbc5b711fcad28e9ff41df57fef74c843488`.
- Candidate is **not release-ready**: that branch's build still imported 10 Core and 45 detachment Stratagems from Wahapedia, and the two new detachments did not map into the old catalogue. No iOS WarOrgan import was tested.
- Official MFM values verified in that capture include Mortarion 390, Typhus 105, Poxwalkers 10/20 = 65/140, Myphitic Blight-haulers 105/190 for first–second unit tiers and 115/200 for third-plus tiers, Daemon Prince of Nurgle 170, Defiler 300 first / 350 second-plus, Hades Lascannon 10 per option, Heavy Reaper Autocannon 15 per option.

## Exact next action on resume

1. Continue from current `main` HEAD `d9e5d0f9ba9f76a359bc9ffdfed61bf40e8dd073`; do not repeat the successful overlay-loader work.
2. Port/rebase the official browser capture and transactional MFM applier from `wahapedia-integration` after reviewing dependencies and source policy; do not merge the four-faction branch wholesale.
3. Keep the final Death Guard deliverable official-only for Stratagems; remove any Wahapedia-sourced stratagem leakage.
4. Reconcile all in-scope units and nine detachment DP/dispositions, then rebuild and validate ZIP. Actual WarOrgan 3.1 iOS import remains a separate release gate.


## New implementation work — isolated official MFM capture (12 December 2026)

- Added draft PR #5: https://github.com/6nm2j256c5-arch/bsdata-to-warorgan/pull/5
- Branch: `work/death-guard-official-mfm-capture`, based on current main before PR.
- Added `scripts/probe-official-mfm.mjs`: browser-based capture of the rendered Games Workshop MFM site; checks `robots.txt`, follows the faction link discovered from official navigation, captures unit price tiers and detachment DP/dispositions, records source URL/version/retrieval timestamp/rendered-page SHA-256.
- Added isolated workflow `.github/workflows/death-guard-official-mfm-capture.yml`: Death Guard only; fail-closed sentinels expect v1.7, 63/63 parsed price rows, zero unparsed rows, and all nine known detachment cards; stores a seven-day evidence artifact.
- Added `docs/15-isolated-official-mfm-capture.md` describing purpose and limitations.
- Capture workflow run: `48941085279` (started, still running at handoff). The package-install/browser setup step was in progress; no capture validation result yet.
- PR #5 generic `build-and-test` CI: run `48941144223` (in progress at handoff).
- This PR does not touch points, dataset builder, stratagems or release ZIP. Do not merge until both workflows are checked and the script/workflow is reviewed. It is only the automated official-source evidence capture stage.

## Immediate next actions

1. Poll Actions run `48941085279`; inspect job logs. If capture passes, download and inspect `death-guard.json`, confirm exact values/version/counts and keep artifact as dated evidence.
2. Poll PR #5 CI run `48941144223`; fix any failures.
3. Review PR #5 for accidental source or scope issues; only then consider merging the isolated capture stage.
4. Continue implementing the typed MFM reconciliation and transactional applier against current main, not by merging the 494-commit experimental branch wholesale.
5. Keep official-only stratagem policy intact; the current main overlay has nine official v1.4 stratagem entries for the three new detachments, but core and older-detachment stratagem coverage remains incomplete.
6. Build a candidate ZIP only after all official points, paid wargear, datasheets, detachment metadata and stratagem coverage are reconciled; perform a real WarOrgan 3.1 iOS import before release.


## Verified follow-up — official MFM capture PR #5 (12 December 2026, 06:33 UTC)

- Corrected the workflow URL assertion: the official MFM navigation resolves to `https://40k-rules.warhammer-community.com/en/death-guard`, not the initial `mfm.warhammer-community.com` host.
- Branch commit: `00510ffa0e0a144d27a23784f664e8dcc19cd380`.
- Capture workflow run `48942110730`: **success**. All seven capture/validation/upload steps completed successfully.
- PR build/test CI run `48942115649` (#1279): **success**.
- Evidence artifact: `death-guard-official-mfm-v1.7-48942110730`, artifact ID `16602624687`, expires 19 December 2026. Artifact archive SHA-256: `2119b02c437449881b12809627d236d6a2799af016acf7cd43ebe2b587ad1650`.
- Downloaded and inspected `death-guard.json`: official source URL is the rendered Games Workshop host above; displayed version v1.7; capture time `2026-12-12T06:33:19.478Z`; rendered-page SHA-256 `c2630458dd032e03b840d3f4386967dc1e6ce44ce519d45b718951dade507eca`; 63/63 point tiers parsed; zero unparsed; all 9 detachment cards captured.
- The 63 rows cover 36 distinct names: 30 Death Guard entries and 6 Nurgle daemon allies (still outside the Death Guard-only deliverable). The JSON has no extracted wargear price entries; the presence of the source headings/samples is not a completed paid-wargear reconciliation.
- This confirms a reusable current official MFM v1.7 evidence snapshot. It does **not** apply any prices to the dataset, resolve roster/catalogue mapping, verify paid wargear, produce a release ZIP, or verify WarOrgan 3.1 iOS import.
- PR #5 remains draft and unmerged. Its branch is one commit behind main; review/rebase is required before merge. Do not merge the 494-commit `wahapedia-integration` branch wholesale (it is 40 commits behind and 494 ahead of the common base).

## Exact next step after capture validation

Review the old MFM reconciliation/applier implementation file-by-file and port only the required, tested parts onto a branch based on current main. Strengthen it before use: fail closed on unknown/ambiguous in-scope unit mappings and missing model tiers; do not silently delete unmatched detachments; do not apply any candidate until the entire in-scope Death Guard reconciliation passes. Keep paid wargear as a separate unresolved official-source task because the captured JSON contains no wargear price rows.


## MFM reuse audit added (12 December 2026)

- Added `docs/16-mfm-implementation-reuse-audit-2026-12-12.md` (commit `034cc2957772f2a096ce02acdf12f94f51482806`).
- Inspected PR #2 head `c6517840f0a3abe46ff36f52bca51b4ef5bf1a69`: it already contains a tested MFM override applier, a v1.7 override JSON, point-tier extraction, paid-wargear extraction and Defiler two-slot regression tests. Do not duplicate these components.
- Important limitation: PR #2's applier mutates points as it iterates and merely warns/skips when units or detachments are missing. Its manual `PointsValidation` string is not cryptographically bound to the official capture artifact or a complete reconciliation report. It is not safe for direct use as a fail-closed transactional importer.
- PR #2's Defiler slot-specific paid-wargear implementation is valuable and should be retained for later review; the current official browser capture JSON itself does not contain paid-wargear prices.
- PR #4 is a separate four-faction candidate reconciliation branch with unresolved mappings; do not merge wholesale.
- Older `wahapedia-integration` applier is also unsafe to port unchanged because it can skip unmatched detachments and remove catalogue-only detachments.
- Next technical task: design/add a Death Guard-only preflight/reconciliation layer that validates every required unit tier, all nine detachments and paid wargear independently, ties approval to the capture provenance, and proves no roster mutation occurs on any failed preflight. Reuse tested PR #2 code only behind that safety layer.
- No dataset points were changed and no release ZIP was created by this audit.


## PR #6 preflight CI result and next boundary (12 December 2026)

- PR #6: https://github.com/6nm2j256c5-arch/bsdata-to-warorgan/pull/6
- Branch: `work/death-guard-mfm-preflight`, head `879737d3b9c3f56d3eff449cdf50b2b2f6042ca2`.
- CI run `48942648778`: **success**; `dotnet test bsdata-to-warorgan.slnx` passed. PR remains draft/open and unmerged.
- Added a pure, read-only `MfmImportPreflight` validator and tests. It checks HTTPS official rendered host, UTC timestamp, SHA-256 shape, exact unique key sets for unit tiers/detachments/paid wargear, and positive/non-negative costs. It does not mutate dataset records or apply prices.
- The current validator's test plan is synthetic. It is not yet populated from the captured official MFM JSON or the real Death Guard catalogue; therefore passing tests do not establish that actual MFM mappings are complete.
- Main converter repository contains no faction game data: it consumes external BSData catalogue files at runtime via `--bsdata`. The current checked-in test fixtures are synthetic and intentionally contain no real game content. Consequently a real one-to-one Death Guard mapping cannot be truthfully generated from this repository alone without the exact BSData catalogue snapshot used for the previous 30-unit/9-detachment candidate (or the corresponding prior reconciliation artifact).
- Do not invent mapping keys from display names or prior roster notes. Next step is to recover and inspect the exact prior Death Guard candidate/reconciliation artifact or input catalogue, then generate the actual required-key manifest and read-only reconciliation report. If the artifact is not recoverable, request/provide the BSData snapshot once rather than rerunning the whole conversion pipeline.
- The current preflight validator is a foundation, not a finished production gate: it validates the shape and equality of caller-supplied key sets but does not itself verify the capture artifact bytes, calculate the page hash, or prove catalogue-to-MFM identity. These bindings must be implemented before wiring it to the applier.
