# Death Guard remaining data and app gaps — 12 December 2026

This document is superseded as a build-status source by [docs/30-current-release-status-2026-12-12.md](30-current-release-status-2026-12-12.md). The latest verified package is dataset 1.7.0.0, build run 49000197782, commit 6a375f359713f48ef7c52d17c0db0282cd2c93a4.

## Verified package state

- 55 primary roster units: 30 Death Guard, 6 Plague Legions allies, 19 Chaos Knights allies.
- 11 Legends datasheets in separate `Death Guard Legends.json`.
- 9 detachments, 30 Enhancements, 251 weapon profiles.
- 10 Core Stratagems and 45 Death Guard detachment Stratagems.
- MFM reconciliation: 55/55 units, 9/9 detachments, 30/30 Enhancements.
- Structural audit passed with zero errors; CI, integration tests, MFM audit and Nginx package tests passed.

The previous text in this document described an earlier preview with no Stratagem overlay. Those statements are obsolete and must not be used to assess the current ZIP.

## Remaining work

### Detachment colours
The palette design was prototyped, but the current pinned `WarOrgan.Data` submodule does not yet expose `Detachment.Color`; CI caught the compile-time contract mismatch. The attempted converter assignment was therefore reverted in commit `fc45be7cea3f4d6357fe0926ca2774174e2bb9d9`. The shared-model field exists only in Draft PR #1 and must be integrated into the submodule before the converter can assign or serialize colours. Do not mark this feature as implemented until the shared contract is integrated, the build passes, and the dataset JSON audit confirms nine non-null valid hex values.

### Poxwalkers unit-count limits
Required behavior: maximum 3 Poxwalkers units by default, maximum 6 in Shamblerot Vectorium. Shared model PR #1 proposes roster defaults and detachment overrides. Converter emission and app-side enforcement remain outstanding. A note in the detachment description is not enforcement.

### Secondary Missions
The user supplied the current Wahapedia 2026–27 Mission Deck page and screenshot captures of its Secondary Mission cards. The URL is now the designated working transcription reference; the earlier statement that the texts had not been located is superseded. The screenshots confirm the current card set and show complete text for some cards, but several card bodies are cropped across the supplied captures. Do not fill cropped text from memory or older decks. Transcribe the full 18-card set from the supplied Wahapedia page where accessible, preserve each card once (Attacker/Defender availability is metadata, not duplicate records), and record Fixed/Tactical eligibility, When Drawn, timing, scoring conditions, VP values and any Objective Action. The in-app expandable Secondary Missions section remains an app-side requirement and is not verified because the WarOrgan client source is unavailable.

### WarOrgan 3.1 iOS
No connected repository contains the iOS app source. Actual iPhone/iPad import, roster editing, selected-detachment filtering, and army-limit validation remain untested. Do not infer iOS behavior from Windows-client observations.

## Scope
Death Guard is the only primary faction deliverable. Plague Legions and eligible Chaos Knights appear only as permitted allies. Orks and Adeptus Custodes are out of scope.


## Correction — Poxwalkers limit is now emitted by the converter (13 December 2026)

The earlier "Remaining work / Poxwalkers unit-count limits" paragraph above is superseded by the implementation already present in the current converter branch. `DatasetBuilder.ApplyDeathGuardArmyListLimits` is called while constructing the Death Guard roster and emits:

- Roster default: `UnitId = POXWALKERS`, `MaxUnits = 3`.
- Shamblerot Vectorium override: `UnitId = POXWALKERS`, `MaxUnits = 6`.
- The dataset feature flag `ArmyListLimits` is enabled when roster-level or detachment-level limits are present.

This is a roster-construction limit only. It does not encode or simulate Numberless Horde and does not add in-game reinforcement/game-state behavior. The shared model comments describe roster defaults and selected-detachment overrides.

New regression tests were added in `tests/Converter.Tests/DeathGuardArmyListLimitTests.cs` for the 3/6 values, idempotent application, missing Poxwalkers datasheet and missing Shamblerot detachment. These tests are awaiting the next CI run. The generated JSON still needs an artifact-level assertion that both values serialize correctly; app-side enforcement still requires the WarOrgan client to consume `DataSetFeatures.ArmyListLimits` and validate selections when editing a roster.

The earlier statement that converter emission was outstanding is no longer current. The remaining gap is test/build verification and client enforcement, not the data-model mapping itself.
