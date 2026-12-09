# Official MFM structured-data integration notes

## Verified publication surface

The official Warhammer Community downloads listing currently labels the Munitorum Field Manual as updated 14 October 2026. This is publication metadata only; it is not the faction dataset itself.

Games Workshop describes the current MFM as an online interactive manual that updates alongside the Warhammer 40,000 app. It is no longer safe to assume that the current authoritative source is a replaceable PDF. The online manual includes unit and upgrade points, leader attachment eligibility, Detachment Points and Force Dispositions.

## Project baseline selected for the initial dataset

The initial project baseline is the official MFM publication listed by Warhammer Community as updated **14 October 2026**. This is the baseline date selected for the first supported points snapshot; it is not a claim that the current live page has already been captured or imported.

Rules for this baseline:
- Keep the source publication date and retrieval date as separate metadata.
- Label generated or imported points as the **14 October 2026 baseline**.
- Do not silently mix later app/MFM values into this baseline.
- If the official publication date changes, report that a newer source is available, but retain this baseline until a separate capture, validation, diff and approval are completed.
- A Playwright browser capture verified MFM v1.6 and extracted 275 structured unit-price rows across the four configured factions: Death Guard 60, Chaos Knights 35, Orks 113 and Adeptus Custodes 67. All 275 rows parsed; none were left unparsed. These are review candidates, not yet imported into the dataset.

## Parsing approach: evidence from an existing community scraper

The public BSData `wh40k-11e-mfm` project documents a practical approach to this interactive source:

- server-rendered HTML is parsed with a pure HTML-to-model parser;
- Playwright browser capture is used for Legends units and rules panels that are absent from server HTML;
- parsed faction data is validated against explicit Zod schemas before it is written;
- saved HTML fixtures allow parser tests to run offline;
- YAML output is deterministic and Git history plus generated changelogs preserve point changes.

This is useful implementation evidence, not an authority for game rules. Warhammer Community remains the source of truth. The scraper's output and any third-party schema must be independently checked against the official manual before use.

## Implementation status and remaining stages

1. **Browser capture — implemented.** Playwright opens the official rendered faction pages; no undocumented API endpoint is assumed.
2. **Capture provenance — implemented.** Each JSON report records the source URL, retrieval timestamp, displayed MFM version, faction, document language and SHA-256 of the rendered page. The full rendered HTML is hashed in memory and is not retained.
3. **Typed extraction — implemented for current points and detachment cards.** Browser DOM rows are converted to MfmPointsReport-compatible JSON. The artifact contains structured values only; full page HTML and rules text are not retained.
4. **Validation — implemented for current unit tiers and detachment metadata.** The capture checks all 275 unit-price rows and 45 detachment cards. Leader attachment eligibility still needs its own extraction and comparison.
5. **Partial-capture rejection — implemented at the probe level.** The current MFM v1.6 run returned all four faction pages, with zero unparsed unit rows and all 45 detachment cards represented. An Orks regression sentinel checks the Big Mek with Shokk Attack Gun first-only and second-plus tiers so those copy-count conditions cannot silently disappear.
6. **Diff and reconciliation — implemented, with snapshot persistence still pending.** The read-only reconciler compares unit tiers, detachment DP costs and Force Disposition labels. MfmPointsDiff also detects disposition changes when the DP cost itself is unchanged. A persistent last-accepted snapshot and scheduled diff delivery remain to be wired in.
7. **Approval/apply — explicit opt-in path added; unit CI passed, four-faction live reconciliation pending.** `MfmPointsApplier` loads one official-source candidate report per selected faction, checks HTTPS provenance/version/SHA-256, matches every priced roster unit and all model/copy-count tiers, and validates all factions before changing any in-memory point. Unmatched MFM rows are reported and not applied. The converter exposes this only through `--mfm-points <folder> --apply-mfm-points`; without the explicit switch, candidate files are never applied. Unit tests cover successful mapping, provenance rejection and transactional failure. The applier and its completeness guard passed CI on 9 December 2026 (181 passed, 18 skipped; the focused Death Guard live-catalogue reconciliation also passed). The four-faction v1.7 live reconciliation is a separate release gate and must pass before any dataset build.

## Verified live MFM capture — 9 December 2026

The browser probe reached the official faction pages and captured structured point rows from the rendered unit cards:

| Faction | Rows captured | Parsed | Unparsed |
|---|---:|---:|---:|
| Death Guard | 60 | 60 | 0 |
| Chaos Knights | 35 | 35 | 0 |
| Orks | 113 | 113 | 0 |
| Adeptus Custodes | 67 | 67 | 0 |
| **Total** | **275** | **275** | **0** |

The capture artifacts contain faction, source URL, displayed MFM version, retrieval timestamp, unit name, model count, points, copy-count condition, detachment name, DP cost and Force Disposition labels. Only structured candidates are retained as short-lived workflow artifacts; the full rendered page HTML and rules text are not committed or uploaded.

### Detachment capture

The same rendered pages expose **45 detachment cards**:

| Faction | Detachments captured |
|---|---:|
| Death Guard | 9 |
| Chaos Knights | 8 |
| Orks | 15 |
| Adeptus Custodes | 13 |
| **Total** | **45** |

Each card yielded its exact display name, Detachment Points cost and visible Force Disposition labels. An independent comparison with the existing four-faction ZIP found all 45 names, DP costs and disposition sets match the corresponding catalogue entries. The capture includes all five labels shown in the manual: Take and Hold, Purge the Foe, Priority Assets, Disruption and Reconnaissance.

The Custodes name containing a non-breaking hyphen (Grav‑Assault Force) is retained from the card text; matching normalizes punctuation rather than truncating the name. The C# detachment reconciler now compares both DP cost and disposition labels, and the CLI includes these rows in its read-only report.

### Reconciliation semantics

MFM displays the *starting* model count for a price tier. WarOrgan's `PointsDefinition.ModelCount` stores the *upper boundary* of that same tier. For example, an MFM row beginning at 10 models can correspond to a WarOrgan tier ending at 19 models when every size from 10 through 19 has the same cost.

The reconciler now pairs tiers by their ordered position within the same normalized unit-name and copy-count group, rather than requiring exact model-count equality. A regression test covers the 10-to-19 boundary case.

A read-only comparison against the existing four-faction ZIP found:
- 265 rows with a matching catalogue entry; all 265 point values agree with the corresponding WarOrgan tier.
- 10 Death Guard page rows remain unmatched because they are Daemon units not present in the selected four-faction dataset.
- No matched point-value differences were found in this comparison.

This result validates the current point values for the matched entries; it does not yet update or rebuild the dataset.

## Building a personal candidate dataset from iOS

The default branch already contains a manual GitHub Actions workflow named **Build personal WarOrgan dataset**. It checks out the selected converter branch (default: wahapedia-integration), downloads the current BSData source and Wahapedia CSV cache, validates the converter and produces a ZIP artifact.

From an iPhone or iPad:
1. Open the repository's [Build personal WarOrgan dataset workflow](https://github.com/6nm2j256c5-arch/bsdata-to-warorgan/actions/workflows/build-personal-dataset.yml).
2. Choose **Run workflow**.
3. Keep Dataset ID as WH40K-11E and Converter branch as wahapedia-integration.
4. Start the run, then download WH40K-11E-dataset from its Artifacts section when complete.
5. Import the ZIP into WarOrgan on iOS.

**Privacy:** the repository is public and the workflow retains the ZIP artifact for one day. During that period, repository readers may be able to download it. Do not run this workflow if the generated dataset must remain private.

The source-update monitor is currently present only on the wahapedia-integration branch. Its daily schedule will not run until that workflow is merged into the repository's default branch. The current PR is still a draft; do not treat background monitoring as active yet.

## Current implementation boundary

The scheduled source monitor still checks publisher update markers. The Playwright workflow captures structured live MFM unit-price rows and detachment cards for the four configured factions and emits reviewable MfmPointsReport-compatible JSON artifacts. The combined CLI reconciliation compares unit tiers, detachment DP costs and Force Disposition labels with the BSData-derived catalogue without mutating values. A separate opt-in in-memory MFM points applier is now implemented behind an explicit CLI switch; it remains unvalidated by CI and must not be used for a release build yet.

Leader attachment eligibility, a persistent last-accepted snapshot, automated diff delivery, provenance hashing and cross-faction handling for Daemon allies still require separate work. No candidate points or metadata are automatically activated in the WarOrgan dataset.

The public BSData scraper is a technical reference only. It is not a replacement for Games Workshop's official publication, and it must not override official values or wording.
