# Technical-only continuation status — 13 December 2026

## User direction

The user explicitly prefers to continue without emails or correspondence. Do not prepare, send, or suggest letters, support requests, or upstream messages. Keep work within the available repositories and local dataset validation.

## Current repository boundary

The connected GitHub installation exposes the dataset converter and shared WarOrgan data model, but no WarOrgan iOS application source. The upstream shared-model repository is `zenchovey/WarOrgan.Data`; the working model repository is a downstream fork. Its `master` branch remains at upstream initial commit `45f934b8efcf4c988cd2cfd124458d78f09920c7`. Prototype changes remain isolated in Draft PR #1.

## Completed technical checks

- Pinned-source converter integration: 18/18 passed, 0 failed, 0 skipped.
- Extended-mode temporary ZIP round-trip confirms 18 Secondary Mission records, feature flags, the ordered Allied Chaos Knights category, all 19 Chaos Knights category routes, and Death Guard routes for Epic Hero, Beast and Dedicated Transport.
- Original `Keywords` and `FactionKeywords` remain unchanged.
- Legacy WarOrgan 3.1 package 1.7.1.0 remains free of extended-only fields and flags; structural ZIP/schema audit passed.
- Legacy package retains the two complete Army Rule records.
- Rhino source data has three independent option groups, including the additional Combi-bolter-only slot.
- Saved-roster wargear compatibility test preserves duplicate Combi-bolter applications by option slot through JSON round-trip.

## Remaining client acceptance items

These are native app rendering/editor behaviors and cannot be changed in the converter-only repositories:
1. Hide the two specified Death Guard Army Rule rows only in saved-roster viewer.
2. Exclusive category display: Allied Chaos Knights, Epic Hero, Beast and Dedicated Transport, without modifying rules keywords.
3. Move InSv and FNP to a second statline row.
4. Hide the # heading only for selectable-wargear units while preserving counts.
5. Verify the Rhino second Combi-bolter can be selected independently and persists after save/reopen.
6. Add the read-only Secondary Missions section below Stratagems.

The selected-wargear Ranged/Melee display is already accepted by the user and must not be changed.

## Release gate

Do not produce an extended ZIP for released WarOrgan 3.1 while its strict schema does not support the extended fields. Do not claim converter tests implement native UI changes. Keep the final release blocked on device acceptance of the remaining client items. Continue only with useful converter/data validation, regression tests and legacy-package integrity checks.


## Rhino saved-selection test correction — 13 December 2026

A code review found the slot-aware saved-wargear compatibility test had used `ChoiceIndex = 1` for both Rhino selections. That is inconsistent with the actual extracted option groups: group 0 offers Combi-bolter as choice index 0 and Combi-weapon as index 1; group 1 contains only Combi-bolter at choice index 0. The test data has been corrected to use `OptionIndex 0 / ChoiceIndex 0` and `OptionIndex 1 / ChoiceIndex 0`, and now asserts both choice indices after JSON round-trip. This is a test-fixture correction, not a change to the Rhino dataset options.

No CI run has yet appeared for the new commit `0c8cf84023e14b493b798c050f05ba3e017c90bf`; the most recent passing CI remains on the prior head. Do not mark the corrected test as CI-verified until a workflow run for this exact commit completes.
