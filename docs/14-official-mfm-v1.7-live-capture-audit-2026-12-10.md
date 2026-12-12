# Official Death Guard MFM v1.7 live-capture audit — 10 December 2026

## Source and capture

- Publisher: Games Workshop.
- Official MFM page: https://mfm.warhammer-community.com/en/death-guard
- Official Rules, Updates and Points hub: https://www.warhammer-community.com/en-gb/downloads/warhammer-40000/
- Hub update marker: 9 December 2026.
- Captured faction page: `https://40k-rules.warhammer-community.com/en/death-guard`.
- Displayed MFM version: **v1.7**.
- Capture run: GitHub Actions run **48465324817**, workflow `Death Guard official MFM build`, branch `wahapedia-integration`, commit `2c6a84ec6bf0e0f78faf333e811933fd4ac1d233`.
- Job: `probe`, conclusion: **success**.
- Browser capture returned HTTP 200; **63/63** point rows parsed, **0** unparsed rows; all **9/9** detachment cards were captured.
- Capture and conversion used the official rendered website, not a guessed private API endpoint.

## Confirmed live MFM points relevant to Death Guard

The following values were visible in the official v1.7 capture:

| Unit / option | Official MFM value |
|---|---:|
| Mortarion | 390 pts |
| Typhus | 105 pts |
| Poxwalkers, 10 models | 65 pts |
| Poxwalkers, 20 models | 140 pts |
| Myphitic Blight-hauler, first–second unit, 1 model | 105 pts |
| Myphitic Blight-hauler, first–second unit, 2 models | 190 pts |
| Myphitic Blight-hauler, third-plus unit, 1 model | 115 pts |
| Myphitic Blight-hauler, third-plus unit, 2 models | 200 pts |
| Daemon Prince of Nurgle | 170 pts |
| Defiler, first unit | 300 pts |
| Defiler, second-plus unit | 350 pts |
| Defiler Hades Lascannon | 10 pts per option |
| Defiler Heavy Reaper Autocannon | 15 pts per option |
| Plague Marines, 5 models | 100 pts |
| Plague Marines, 7 models | 125 pts |
| Plague Marines, 10 models | 190 pts |
| Malignant Plaguecaster, first–second unit | 75 pts |
| Malignant Plaguecaster, third-plus unit | 85 pts |

These are MFM values observed in the dated v1.7 capture. The 10 December run is the evidence snapshot; re-capture the official page before a later release if the MFM update marker changes.

## Official Death Guard detachment metadata captured

| Detachment | DP | Force Disposition |
|---|---:|---|
| Champions of Contagion | 2 | Take and Hold |
| Contagion Engines | 1 | Reconnaissance |
| Death Lord's Chosen | 2 | Priority Assets |
| Flyblown Host | 1 | Reconnaissance |
| Mortarion's Hammer | 2 | Purge the Foe |
| Paragons of Putrescence | 1 | Priority Assets |
| Shamblerot Vectorium | 2 | Disruption |
| Tallyband Summoners | 2 | Disruption |
| Virulent Vectorium | 3 | Take and Hold; Purge the Foe |

The source capture found all nine cards and their visible DP/disposition labels. This does **not** mean every one of these values was successfully mapped into the WarOrgan model.

## Reconciliation and build results

The same run performed a read-only reconciliation against the pinned BSData catalogue:
- Unit rows: 15 matched-equal, 38 matched-different, 10 unmatched, 0 ambiguous, 0 missing-tier.
- The 10 unmatched rows were Nurgle Daemon ally rows: Beasts of Nurgle, Great Unclean One, Nurglings, Plaguebearers, Plague Drones and Rotigus. These remain outside the current Death Guard-only deliverable.
- Detachment read-only reconciliation: all 9 names/DP/disposition sets matched the catalogue.
- The transactional MFM apply-check completed successfully and the workflow built a ZIP.
- Candidate ZIP SHA-256 from the build log: `00dcc615ab4765f67bfc641e4f47fbc5b711fcad28e9ff41df57fef74c843488`.
- Temporary Actions artifact: `WH40K-11E-DeathGuard-v1.7-48465324817`, artifact ID `16363562236`, configured retention 1 day. It is not a permanent project release.

## Important limitations found in that successful run

A successful CI/build is not a release certification. The log shows:
1. Wahapedia CSV supplied **10 Core and 45 detachment Stratagems** in that branch's build. These are not verified official-source records and must not be copied into the release dataset as official.
2. The apply-check could not map the two newer MFM detachments **Contagion Engines** and **Paragons of Putrescence** to the old BSData/Wahapedia roster entries. It also reported seven older detachments without an explicit DP cost in the WarOrgan source and fell back to 1 in that check.
3. The run removed three detachments absent from the current MFM matched-play list: Vectors of Decay, Unclean Uprising and Arch-Contaminators. The current main branch still needs a controlled reconciliation with the verified v1.4 official overlay.
4. The build log reports 56 Death Guard v1.4 rule/weapon updates applied, but its stratagem provenance is not compliant with the official-only release policy.
5. The temporary ZIP was built on `wahapedia-integration`, not `main`; no actual import into WarOrgan 3.1 on iOS was performed.

## Decision

**The live official MFM capture is verified and reusable as dated evidence. The generated ZIP remains a candidate, not a release.** Reuse the browser capture and transactional apply-check design, but port/rebase only after reviewing the code against current `main` and preserve the main-branch rule: only official-verified stratagems enter the final Death Guard dataset.

## Next actions

1. Port the tested official MFM browser capture, schema validation and MFM points applier to a branch based on current `main`; do not merge the older four-faction branch wholesale.
2. Add the 63-row snapshot and source metadata as a review artifact or regenerate it from the official site during CI.
3. Reconcile all 36 in-scope Death Guard datasheets and every model-count/repeat-unit tier against the captured MFM; explicitly retain the six Daemon ally entries outside this dataset.
4. Add the nine current official detachment DP/disposition records and ensure the two new detachments are represented by official v1.4 records.
5. Keep Wahapedia-derived Stratagems disabled/cleared; add only verified official records.
6. Rebuild, test ZIP contents, and arrange a real WarOrgan 3.1 import test before release.


---

## Update — 12 December 2026: latest official capture

The 10 December run above is retained as historical evidence. The latest rendered-page capture supersedes its reconciliation status.

- Workflow: **Death Guard official MFM capture**, run **48962206857**.
- Branch/commit: `work/bsdata-source-integration-2026-12-12` / `859652544f3b1bb4f86fd0a3433bf6792cd2b424`.
- Job: `capture`, conclusion: **success**.
- Official page: `https://40k-rules.warhammer-community.com/en/death-guard`.
- Version: **v1.7**.
- Extracted UTC: **2026-12-12T10:17:34.183Z**.
- Rendered-source SHA-256: `49fff431c1222500659a44ea1a4754c2815bb96b0a0bedada7c70a1f8ff5419c`.
- Actions artifact: `death-guard-official-mfm-v1.7-48962206857`, ID **16611008429**, archive digest `sha256:25e201901fbcf1c44bd8b1c3661feb10bf10b6ea697e65d88625ab6bb9598ac9`, seven-day retention.

Latest capture validation:
- **63/63** official unit price tiers parsed; zero unparsed point rows.
- **36** distinct datasheets: 30 Death Guard datasheets plus six Nurgle Daemon datasheets in the PLAGUE LEGIONS section.
- All **9/9** detachment cards and their DP/disposition labels captured.
- All **30/30** Enhancement price rows parsed; zero unparsed Enhancement rows.
- The official WARGEAR OPTIONS section contains **two** paid Defiler options: Heavy Reaper Autocannon (**15 pts**) and Hades Lascannon (**10 pts**, reduced by 5). Zero unparsed WARGEAR OPTIONS rows.
- The two paid Defiler options apply independently to the heavy baleflamer and heavy missile launcher slots, producing four slot-specific WarOrgan mappings. The 15-point Parasitic Woe-reaper sample belongs to Enhancement pricing, not the WARGEAR OPTIONS section.

## Current reconciliation and integration result

The current Death Guard manifest now contains 36 datasheet price rows and 63 tiers. The six Daemon datasheets are imported into the Death Guard roster with the PLAGUE LEGIONS keyword while preserving their original LEGIONES DAEMONICA faction keyword. Tallyband Summoners alone receives LEGIONES DAEMONICA as an additional faction keyword.

The focused pinned-BSData integration verifies:
- 36 units and all six imported allies;
- nine detachments and 30 enhancements;
- 63 unit price tiers;
- four independent Defiler paid-wargear slot definitions;
- the Tallyband-only faction-keyword gate.

GitHub checks on the latest tested source branch:
- Standard CI: **success**, 142 passed, 20 skipped, 0 failed.
- Death Guard focused integration: **success**.
- In-scope BSData integration: **success**.

The broad all-catalogue test run had failures in unrelated factions. The source-integration workflow was narrowed to the agreed Death Guard/approved-ally scope plus the catalogue-load smoke test; it does not claim that every unrelated faction is release-ready.

## Scope and release limitations

- The six Nurgle Daemons are now in scope as PLAGUE LEGIONS allies; they are no longer excluded from the Death Guard deliverable.
- A standalone Chaos Knights roster is not included. Chaos Knights allied datasheets still require a separate official rule/source reconciliation before import.
- The capture does not provide the Core/Death Guard Stratagem rules text. Stratagem ingestion remains a separate incomplete task; no Wahapedia-derived text is promoted as official.
- Legends filtering, complete Secondary Missions UI, final client/card review, dataset update/history checks, full release audit, Nginx packaging and actual WarOrgan 3.1 iOS import remain outstanding.

**Decision:** the latest official MFM v1.7 snapshot is verified and its points, enhancement, detachment and paid Defiler option data are represented in the current branch. This is not a release certification. No final ZIP has been published and no iOS import has been confirmed.

### Normalized-data pin — 12 December 2026, 10:22 UTC

A subsequent capture (run **48962639763**, artifact **16611698607**) produced the same structured MFM counts and values, but a different raw rendered-page SHA-256: `91143d390abf08c7cd599e321079893f445ea9f01cbc21d9893cf8cad5261c90`. The raw hash includes page markup/cookie/UI content and is therefore not a stable pin for the actual point data.

A canonical hash over the structured unit tiers, detachment DP/dispositions, Enhancement prices and WARGEAR OPTIONS prices was computed as:

`e86cba8b97f83344f26296188e8cbe9c3678330bdc1536ab614c6e27d999a91f`

The manifest now stores both hashes. The reconciliation script compares the normalized data hash and every price row, rather than rejecting a capture solely because the rendered page markup changed. The capture's inline source checks passed; the normalized-data workflow rerun is pending.
