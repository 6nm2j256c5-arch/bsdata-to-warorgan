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
- The interactive MFM currently exposes faction routes and section headings, but the browser probe has not yet verified a complete set of faction point rows. No faction points are considered imported solely because a route returns HTTP 200.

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

## Current implementation boundary

The converter currently checks the official downloads listing's displayed MFM date. Its existing live-MFM HTML downloader is diagnostic only and does not provide verified faction point rows. Do not feed that diagnostic text to the points importer.

The public BSData scraper is a technical reference only. It is not a replacement for Games Workshop's official publication, and it must not override official values or wording.
