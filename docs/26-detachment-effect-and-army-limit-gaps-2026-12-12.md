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
The converter now assigns stable project UI accent colours to all nine Death Guard detachments in `DetachmentExtractor.BuildDetachment`. These are interface accents, not official Games Workshop colours. Change committed in converter branch `work/bsdata-source-integration-2026-12-12`, commit `9d75ea4f3809ba1efa79dad9aad9e54ae6dc9aba`. CI and pinned-source integration checks are running; do not mark colour serialization as verified until the resulting dataset JSON audit confirms nine non-null valid hex values.

### Poxwalkers unit-count limits
Required behavior: maximum 3 Poxwalkers units by default, maximum 6 in Shamblerot Vectorium. Shared model PR #1 proposes roster defaults and detachment overrides. Converter emission and app-side enforcement remain outstanding. A note in the detachment description is not enforcement.

### Secondary Missions
The shared model contract exists in Draft PR #1, but complete current Chapter Approved 2026–27 card descriptions have not been verified from a usable source. Do not invent text or import summaries/older cards. WarOrgan's expandable Secondary Missions section remains an app-side requirement and is not verified.

### WarOrgan 3.1 iOS
No connected repository contains the iOS app source. Actual iPhone/iPad import, roster editing, selected-detachment filtering, and army-limit validation remain untested. Do not infer iOS behavior from Windows-client observations.

## Scope
Death Guard is the only primary faction deliverable. Plague Legions and eligible Chaos Knights appear only as permitted allies. Orks and Adeptus Custodes are out of scope.
