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

## Planned adapter for this converter

Do not replace the current HTML diagnostic prototype with regex extraction of points. Build the next adapter in distinct stages:

1. Capture the official MFM page and any client-rendered faction content using a browser-capable capture step, without guessing undocumented API endpoints.
2. Save the captured source and metadata locally: URL, retrieval time, displayed MFM version/date, faction, language and SHA-256.
3. Parse HTML into a typed intermediate representation. Keep the parser pure so saved fixtures can test it offline.
4. Validate required faction sections, unique unit/detachment identifiers, point values, model-count tiers, leader eligibility and detachment point/disposition fields.
5. Reject partial or ambiguous captures. A version label alone, a faction name in navigation, or a successful HTTP response is not enough.
6. Compare the candidate snapshot with the last accepted snapshot and produce a human-readable diff for the four configured factions: Death Guard, Chaos Knights, Orks and Adeptus Custodes.
7. Only a separate explicit approval/apply step may make the candidate eligible for a WarOrgan dataset build.

## Verified live MFM capture — 9 December 2026

The browser probe reached the official faction pages and captured structured point rows from the rendered unit cards:

| Faction | Rows captured | Parsed | Unparsed |
|---|---:|---:|---:|
| Death Guard | 60 | 60 | 0 |
| Chaos Knights | 35 | 35 | 0 |
| Orks | 113 | 113 | 0 |
| Adeptus Custodes | 67 | 67 | 0 |
| **Total** | **275** | **275** | **0** |

The capture artifacts contain faction, source URL, displayed MFM version, retrieval timestamp, unit name, model count, points, copy-count condition and raw price-row text. Only these structured point candidates are retained as short-lived workflow artifacts; the full rendered page HTML and rules text are not committed or uploaded.

### Reconciliation semantics

MFM displays the *starting* model count for a price tier. WarOrgan's `PointsDefinition.ModelCount` stores the *upper boundary* of that same tier. For example, an MFM row beginning at 10 models can correspond to a WarOrgan tier ending at 19 models when every size from 10 through 19 has the same cost.

The reconciler now pairs tiers by their ordered position within the same normalized unit-name and copy-count group, rather than requiring exact model-count equality. A regression test covers the 10-to-19 boundary case.

A read-only comparison against the existing four-faction ZIP found:
- 265 rows with a matching catalogue entry; all 265 point values agree with the corresponding WarOrgan tier.
- 10 Death Guard page rows remain unmatched because they are Daemon units not present in the selected four-faction dataset.
- No matched point-value differences were found in this comparison.

This result validates the current point values for the matched entries; it does not yet update or rebuild the dataset.

## Current implementation boundary

The scheduled source monitor still checks publisher update markers. The Playwright workflow now captures structured live MFM unit-price rows for the four configured factions and emits reviewable `MfmPointsReport`-compatible JSON artifacts. The reconciler compares those candidates with the BSData-derived catalogue without mutating point values.

Detachment point values, complete detachment metadata, leader eligibility and cross-faction handling for Daemon allies still require separate extraction and validation. No candidate points are automatically activated in the WarOrgan dataset.

The public BSData scraper is a technical reference only. It is not a replacement for Games Workshop's official publication, and it must not override official values or wording.
