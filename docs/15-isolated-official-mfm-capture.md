# Isolated official Death Guard MFM capture workflow

## Purpose

`.github/workflows/death-guard-official-mfm-capture.yml` runs the browser capture for Death Guard only. It is intentionally separate from dataset conversion: it does not change points, update the WarOrgan dataset, or produce a release ZIP.

## Capture method

- Opens the public Games Workshop MFM site in Chromium through Playwright.
- Checks the official host's `robots.txt` before navigating.
- Reads the faction navigation link from the rendered official page; it does not guess an undocumented API endpoint.
- Captures the visible Death Guard unit price tiers and detachment DP / Force Disposition cards.
- Writes a structured JSON artifact containing source URL, displayed version, retrieval timestamp and SHA-256 of the rendered page.
- Retains the artifact for seven days in GitHub Actions.

## Hard validation gates

The workflow currently expects the captured official page to identify as MFM v1.7 and contain exactly 63 parsed unit-price rows, zero unparsed price rows, and all nine current Death Guard detachment cards. Any changed version, row count, missing tier, missing detachment, or missing disposition fails the workflow rather than silently accepting a partial capture.

These values are sentinels for the known 10 December 2026 capture. If Games Workshop publishes a newer MFM version, update the expected version/counts only after inspecting the new official capture and documenting the diff. Do not weaken the completeness checks to make a run pass.

## Current limitations

1. This is a source-capture and integrity-validation step only. It is not yet wired into `DatasetBuilder` or the official points applier.
2. It does not import points, paid wargear, leader eligibility, full datasheet rules or stratagems.
3. It does not establish that captured prices reconcile against the current pinned BSData catalogue.
4. It does not create a WarOrgan ZIP and does not replace the required actual WarOrgan 3.1 import test.
5. The JSON is a short-lived evidence artifact, not a checked-in official snapshot. A separate acceptance/reconciliation step is required before values are committed to the dataset.

## Next integration stage

Port the typed candidate model, reconciliation report and transactional MFM applier from the experimental branch only after reviewing their dependencies against current `main`. Keep the applier behind an explicit opt-in flag and ensure no Wahapedia-derived points or stratagems are promoted into an official build.
