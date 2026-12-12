# Death Guard Stratagem coverage — verified build 1.7.0.0

This document replaces earlier preview notes in this file that described a zero-stratagem dataset or incomplete coverage.

## Verified source and build coverage

The successful build is GitHub Actions run [49000197782](https://github.com/6nm2j256c5-arch/bsdata-to-warorgan/actions/runs/49000197782), converter commit `6a375f359713f48ef7c52d17c0db0282cd2c93a4`, dataset version 1.7.0.0.

The generated `DataSetDefinition.json` contains **10 Core Stratagems**. The Death Guard roster contains **45 detachment Stratagems** across all nine detachments. The strict overlay was applied successfully; the build report records 19 official-verified and 36 secondary-verified records across the Core and detachment data.

Coverage distribution by detachment is 6/6/6/6/6/6/3/3/3:
- Virulent Vectorium — 6
- Mortarion's Hammer — 6
- Champions of Contagion — 6
- Tallyband Summoners — 6
- Shamblerot Vectorium — 6
- Death Lord's Chosen — 6
- Contagion Engines — 3
- Flyblown Host — 3
- Paragons of Putrescence — 3

Source fragments and tests are committed under `data/official/`, `data/secondary/` and `tools/test_*stratagem*`. The overlay validator requires exact coverage, unique names, correct CP costs, full Phase/When/Target/Effect fields, and source provenance; summary-only records are rejected.

## Rules and provenance notes

- Official-verified means full text checked against the relevant official Games Workshop source.
- Secondary-verified means full text checked against the current Wahapedia 11th-edition page where a matching official full-text source was not available.
- The Shambling Wall wording was corrected against the current FAQ: Devastating Wounds critical wounds end the attack sequence; mortal wounds remain on the target, and damage remaining after the last Poxwalker is destroyed is lost.
- Mortarion's Hammer / Stinking Mire uses the official Faction Pack v1.4 Target/Effect correction.
- The source workbook is used for names and CP inventory only where its descriptions are shortened; it is not treated as full rules text.

## Acceptance checks still required

1. Confirm that WarOrgan 3.1 displays Core Stratagems plus only the selected detachment's Stratagems.
2. Confirm that each detachment Stratagem displays its detachment name and the matching detachment colour accent.
3. Confirm that changing selected detachments updates the visible Stratagem set without stale entries.
4. Confirm the same behavior on iPhone/iPad.

The dataset payload is verified; the app's visual behavior is not. Current remaining project blockers, including colours, Poxwalker limits and Secondary Missions, are tracked in [docs/30-current-release-status-2026-12-12.md](30-current-release-status-2026-12-12.md).
