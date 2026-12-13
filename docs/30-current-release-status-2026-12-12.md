# On-device acceptance and rebuild checkpoint — 12 December 2026, 20:54 UTC

- User successfully imported the direct inner dataset ZIP into WarOrgan 3.1 on iOS. This confirms ZIP/import compatibility, not full UI acceptance.
- User screenshots confirm the dataset opens, a Death Guard roster can be created, Defiler can be added, and points update correctly for the shown paid wargear: 300 base + 30 for two Heavy Reaper Autocannons = 330.
- Screenshot failures are recorded in `docs/25-warorgan-roster-ui-acceptance.md` and `docs/26-warorgan-ios-rendering-contract-2026-12-12.md`: Chaos Knights leak into Character; Dedicated Transport is not rendered as its own section; literal `#` weapon headings and unequipped options appear; weapons are not split into Ranged Weapons then Melee Weapons; InSv is incorrectly in the main stat row. Client-side FNP placement still needs its own screenshot validation.
- Latest CI for source head `ec9cc185d58be6deda1753e381ba9d9bea5e1868`: CI `49024878544`, Death Guard focused integration `49024878580`, BSData integration `49024878563`, and dataset build `49024878627` all succeeded.
- Latest build artifact `16637519159`, 139,698 bytes, outer ZIP SHA-256 `09c511daf6cd337b9b24563dc6df4f3ba5242bba8135ff47ae95da68f320e52c`. Both inner dataset ZIP copies are identical (60,703 bytes; SHA-256 `48be422b1adc6f166fee1649034e570470eb9b45e26bcd7766a6e3ab1acb8591`). ZIP integrity check passed.
- A direct inner dataset ZIP has been extracted and verified at `WarOrgan-DeathGuard-1.7.0.0-ec9cc.zip`. Its content is a rebuild of the same 1.7.0.0 dataset; no converter feature fix for the screenshot UI defects is claimed.
- Connected owner repositories discovered: only `bsdata-to-warorgan` and `WarOrgan.Data`. The actual WarOrgan iOS application repository/source is not currently connected or discoverable among those repositories. Therefore actual screen fixes remain blocked on app source access.
- Shared model PR #1 remains Draft/open at `6a4eccf8d29ecd74faf5e3ea01c9ab3c05884f31`; it adds the `SecondaryMissions`, detachment colour and army-list limit contracts required by the dataset. The app must consume a compatible shared-model build before these fields can be accepted on device.
- PR #7 remains Draft/open against `main`; no merge or production deployment has occurred.

---

# Latest reproducible build verification — 12 December 2026, 20:43 UTC

This checkpoint supersedes the earlier 20:41 artifact record below.

- Exact source branch head: `cf4eab675ce8edc7266dc54efd68d6de6bb09e50`.
- All four GitHub Actions workflows completed successfully for this exact head:
  - CI: `49023739385`.
  - Death Guard focused integration: `49023739359`.
  - BSData source integration: `49023739358`.
  - Full Death Guard dataset build: `49023739371`.
- Latest internal build artifact: `16637987764`, dataset version `1.7.0.0`, 139,699 bytes. Outer ZIP SHA-256: `2d4e7fa342014cc7868789e29c6b86fdda6e2b4a662857046eaf4426f657fc2e`. Both embedded dataset ZIP copies are byte-identical; inner ZIP SHA-256: `b0f8728481b359df66c562d4fad5bab7c084b2a7c55fedd5f25bb08d818507cf`.
- The archive passes `unzip -t`. It contains two identical dataset ZIP copies, build/audit/reconciliation reports, MFM snapshots, pinned source commit refs, and Nginx deployment examples/scripts. The regenerated inner dataset content is semantically identical to the previous successful build; only `DataSetInfo.PublishDate` and the recorded converter source commit differ.
- The build report remains 55 converted units in 3 rosters; 3 rosters / 80 roster entries validated; 0 warnings and 0 errors. The structural audit remains 251 weapon profiles, 8 paid-wargear override mappings, 9 detachments, 30 Enhancements, 10 Core and 45 Detachment Stratagems, zero audit errors. MFM reconciliation remains 55/55 unit rows, 9/9 detachments and 30/30 Enhancements matched, with four official paid-wargear rows represented by the slot mappings.
- Inner dataset contains 18 Secondary Missions in `DataSetDefinition.json`, with mission description, scoring/action fields and 2026-27 source/version metadata. This is informational content only; no completion/progress state is defined.
- PR #7 remains open and Draft against `main`. No merge or deployment has been performed. This artifact is an internal validation build, not a final iOS-accepted release.
- Remaining acceptance blocker: the connected repositories still do not include the WarOrgan 3.1 iOS app source, and no on-device import/rendering/roster-total verification has been performed.

---

# Latest build verification — 12 December 2026, 20:41 UTC

This checkpoint supersedes the 20:36 artifact note above.

- Source branch head: `d6477f83542f72eeda7a0a10f83e4d0cc2c9c826`.
- All four workflows for this exact head completed successfully:
  - CI: `49023562925`.
  - Death Guard focused integration: `49023562988`.
  - BSData source integration: `49023562974`.
  - Full Death Guard dataset build: `49023562959`.
- Latest internal artifact: `16638265090`, dataset version `1.7.0.0`, 139,699 bytes. Outer ZIP SHA-256: `c4bc3fb70e13e11beda04ce09d10779aae8e91a13e4d466bc2b560273a17c55b`. Both embedded dataset ZIPs have SHA-256 `d07b3e5f850466c72e154db285ddfe4eaf22485e270ae8d8cd83bd9d3612072d`.
- Build report: 55 converted units in 3 rosters; 3 rosters and 80 unit entries validated (the extra entries are the separate ally roster aliases); 0 warnings and 0 errors.
- Inner ZIPs contain `Death Guard.json` (55 unit entries, including the 30 primary Death Guard datasheets plus permitted ally entries), `Chaos Knights.json` (19 ally entries), `Legiones Daemonica.json` (6 ally entries), `DataSetDefinition.json`, `DataSetInfo.json` and `README.md`. Both embedded copies are byte-identical. `DataSetDefinition.json` contains 18 Secondary Missions.
- Structural audit: 251 weapon profiles, 8 paid-wargear override mappings, 9 detachments, 30 Enhancements, 10 Core and 45 Detachment Stratagems; audit passed with zero errors. MFM reconciliation: 55/55 unit rows, 9/9 detachments and 30/30 Enhancements matched. Four official paid-wargear rows reconcile with the slot mappings.
- Category payload spot checks passed: Mortarion and Typhus include `Epic Hero`; Chaos Spawn includes `Beast`; Chaos Rhino includes `Dedicated Transport`. Weapon payloads are separated into `Ranged Weapons` and `Melee Weapons`. These checks validate dataset metadata only, not the installed iOS renderer.
- Nginx deployment examples and publish/test scripts are included. They are templates only; no server deployment has been performed.
- This remains an internal validation artifact, not a final user release. The screenshot-driven iOS client acceptance is still open, and the connected repositories still do not include the WarOrgan iOS application source. No on-device import has been verified.

---

# Follow-up verification — 12 December 2026, 20:36 UTC

This is the newest verified checkpoint and supersedes the older "active checkpoint" below.

- Branch: `work/bsdata-source-integration-2026-12-12`.
- Branch head: `c49b200bdb4892bb548f1aa0f0da8e4346d7dc0e`.
- All four workflows for this exact head completed successfully:
  - CI: run `49023169800`.
  - Death Guard focused integration: run `49023169787`.
  - BSData source integration: run `49023169811`.
  - Death Guard dataset build: run `49023169775`.
- Latest internal build artifact: `16636974749`, 139,734 bytes. Outer ZIP SHA-256: `d6893ad41a35e66f98d00c39fc2d1f43cb956a5760c56172b560afd7bd630dec`. Each embedded dataset ZIP SHA-256: `297904e16b0aaea5279f2762a1c6b8b74502798bde0faf183c95c1dbf8c0ed1c`.
- Independently inspected archive contents: the two matching dataset ZIP copies, MFM snapshots, build/audit/reconciliation reports and Nginx deployment examples/scripts. Each dataset ZIP contains `Death Guard.json`, `Chaos Knights.json`, `Legiones Daemonica.json`, `DataSetDefinition.json`, `DataSetInfo.json` and `README.md`; no Legends-named file is present.
- The Death Guard roster payload contains 55 target datasheets in total: 30 Death Guard, 6 permitted Plague Legions daemons and 19 eligible Chaos Knights. The two separate ally JSON files are the WarOrgan ally-loading aliases and repeat the corresponding 6 and 19 ally entries; they are not extra unique datasheets.
- `DataSetDefinition.json` contains 18 Secondary Missions. The structural audit reports zero errors; the build report reports zero warnings and zero errors. MFM reconciliation reports 55/55 official unit rows, 9/9 detachments and 30/30 Enhancements matched. Stratagem coverage is 10 Core plus 45 Detachment entries.
- This remains an internal validation artifact, not a final user release. The screenshot-driven iOS UI acceptance remains open: selected-only weapon rendering, removal of literal `#` headings, separate ranged/melee visual groups, InSv/FNP placement, Epic Hero/Beast/Dedicated Transport category routing, and the dedicated Allied Chaos Knights group. The iOS app source is still not present in the connected repositories, and no on-device import has been verified.

---

# Death Guard release status — 12 December 2026

## Active checkpoint — current work (supersedes historical package claims below)

- Branch: `work/bsdata-source-integration-2026-12-12`.
- Current source head: `bd65d1605eff03f3e40a59d073be5e05888dcfbe`.
- The former separate Legends roster pipeline and resolver inclusion path have been removed. The ZIP auditor now rejects Legends-named output files and any `[Legends]` unit in every roster in the archive.
- The ZIP audit now rejects Legends-named output files and `[Legends]` units in every generated roster. The old requirement for `Death Guard Legends.json` has been removed.
- The Atrapos Range assertion was corrected. All four workflows passed on the current verified head `b931782fd75a679152f417eec1d2eda35a0893c5`: CI run `49022798924`, Death Guard focused integration `49022798825`, BSData source integration `49022798823`, and full dataset build `49022798828`.
- Target roster count remains 55: 30 Death Guard datasheets, 6 Plague Legions allies and 19 Chaos Knights allies. Legends are not part of this count or any output.
- Secondary Missions is a read-only reference in the saved-roster view: list, full description and scoring instructions only. No assignment, checkbox, status, progress or game-state tracking.
- The internal build artifact `16637765722` was downloaded and inspected. Outer archive: 139,698 bytes, SHA-256 `acdbdc3f1199684e85a85c7a3574714f8a64790a2367b68b32afc5cb21d3cba2`. Each embedded dataset ZIP: SHA-256 `a6c8a16283fc047d1fcd09a8a69d26e0b9d843b046ad2cf51fbc3446b42e5243`. Both embedded dataset ZIPs contain only `Chaos Knights.json`, `DataSetDefinition.json`, `DataSetInfo.json`, `Death Guard.json`, `Legiones Daemonica.json` and `README.md`; no Legends file or `[Legends]` unit appears. All 18 Secondary Mission records have non-empty descriptions and scoring text. The structural audit reports zero errors; the build report has zero warnings and zero errors. This artifact remains an internal validation checkpoint, not a final user release. No final ZIP is being issued yet.
- iOS acceptance remains open because the connected repositories do not contain the WarOrgan iOS app source. A dataset build cannot prove the actual on-device layout or rendering.

---


## Current verified checkpoint — 12 December 2026, 18:48 UTC

This section supersedes earlier historical statements in this file that detachment colours and Poxwalker army-list limits were not emitted.

- Converter branch: `work/bsdata-source-integration-2026-12-12`.
- Current branch head after documentation and regression-note refresh: `6ba2e7b7be5ccafcd82e8d86d5a64d664f4fd99e`.
- Latest fully verified build input head: `912bdebc3ea833ba7848ccbd3622690dbc8ad0d3`; the later `5d11c61` and `6ba2e7b` commits update documentation/PR notes only. A follow-up build was started for the intervening documentation commit `0bc638c` and is pending at this checkpoint.
- All four workflows for the build input head passed: CI (163 passed, 26 skipped, 0 failed), BSData source integration, Death Guard focused integration and Death Guard dataset build.
- Latest build artifact: [16632368139](https://github.com/6nm2j256c5-arch/bsdata-to-warorgan/actions/runs/49011904028), 160,942 bytes. Downloaded and independently inspected at `/mnt/data/WarOrgan-DeathGuard-2026-12-12.zip`; SHA-256 `173bcd7ec99857d3b0dda8600fd57ed78857c8a9bb535cf9ebaf96d454e6a9a2`.
- Both inner dataset ZIPs contain 18 Secondary Missions.
- Generated Death Guard roster JSON contains Poxwalkers default maximum 3 and Shamblerot Vectorium override maximum 6.
- All nine Death Guard detachments have non-null, unique UI accent colours. These are project UI accents, not official Games Workshop colour assignments.
- The package contains the separate `Chaos Knights.json` ally roster (19 units), `Legiones Daemonica.json` ally roster (6 units), and `Death Guard Legends.json` (11 units).
- The structural auditor passed; build log reports 4 rosters / 91 units, 55 primary roster datasheets, 251 weapon profiles, zero warnings and zero errors. MFM reconciliation and Nginx bundle steps passed.

### Still open — client-side acceptance

The three user screenshots remain failing acceptance evidence for the installed iOS app: hide unequipped weapon profiles and empty groups, remove literal `#` headings, render exactly Ranged Weapons above Melee Weapons, place InSv/FNP beneath Save, route Chaos Rhino to Dedicated Transport, and route Chaos Knights into the dedicated Allies group rather than Character. The converter-side data now preserves the needed range ordering, secondary stat ordering, Rhino keyword, ally roster and detachment palette/limits, but none of that proves the iOS renderer consumes them correctly. The connected GitHub repositories still do not include the WarOrgan iOS application source. Do not mark the product UI complete or merge the draft PRs as a finished app release until client source/import testing is available.


## Scope
Death Guard is the only primary faction deliverable. The roster includes six permitted Plague Legions daemon allies and 19 eligible Chaos Knights Dreadblades. Orks and Adeptus Custodes are out of scope.

## Historical package checkpoints (superseded; not a current release)

The following older package notes are retained only for traceability. Their contents and release claims are superseded by the active checkpoint at the top of this document. Do not use those archives as the current dataset or final user ZIP.

## Latest verified package
- Dataset version: 1.7.0.0
- Artifact: `40K-11th-Death-Guard-build-1.7.0.0`
- GitHub Actions run: [49000197782](https://github.com/6nm2j256c5-arch/bsdata-to-warorgan/actions/runs/49000197782)
- Converter commit: `6a375f359713f48ef7c52d17c0db0282cd2c93a4`
- Downloaded and inspected archive: `Death-Guard-1.7.0.0.zip` (personal-use dataset; do not publish or redistribute).

Build, CI, BSData integration, focused integration, converter tests, MFM audit, Nginx package tests and artifact upload passed. Structural audit: **AUDIT PASSED**, zero errors. MFM reconciliation: 55/55 units, 9/9 detachments, 30/30 Enhancements matched; no points or rules-text mismatches reported.

Package contents:
- 55 primary roster units: 30 Death Guard, 6 Plague Legions allies, 19 Chaos Knights allies.
- 11 Legends datasheets in separate `Death Guard Legends.json`.
- 9 detachments, 30 Enhancements, 251 weapon profiles.
- 10 Core Stratagems and 45 Death Guard detachment Stratagems.
- Nginx deployment bundle and audit/build reports.
- Build completed with zero warnings and zero errors; a separate informational note remains for Poxwalkers unit-count enforcement.

## Confirmed data gaps and client gates

### Detachment colours
All nine `Detachment.Color` values in the generated dataset are currently null. The shared-model contract for optional `#RRGGBB` colours is proposed in [WarOrgan.Data PR #1](https://github.com/6nm2j256c5-arch/WarOrgan.Data/pull/1), but that PR is Draft and not merged. Converter serialization and WarOrgan 3.1 colour rendering are not yet integrated or tested. Any palette assigned by this project must be labelled as a UI accent palette, not an official Games Workshop colour scheme.

### Poxwalkers army-list limits
The intended rule data is a default maximum of 3 Poxwalkers units, overridden to 6 in Shamblerot Vectorium. The shared-model PR proposes `FactionRoster.ArmyListLimits` and `Detachment.ArmyListLimits`, but the converter does not yet emit these fields and the iOS app has not been shown to enforce them. An informational note is not enforcement.

### Secondary Missions
The shared-model PR proposes `DataSetDefinition.SecondaryMissions` with description, Fixed/Tactical eligibility and source provenance. The user supplied the current Wahapedia 2026–27 Mission Deck page and screenshot captures. Search indexing now confirms the current Secondary Mission deck has 18 shared card definitions, labelled for Attacker and Defender availability; these must be stored once each, not duplicated into 36 records. The indexed current-page result exposes mission content, while older 2025–26 material is a separate deck and must not be mixed in. Some screenshot captures are cropped, and direct page opening remains unavailable in the browser retrieval service. Transcribe only text fully visible in the current 2026–27 source/screenshots; do not reconstruct cropped passages. The in-app expandable Secondary Missions section with card imagery, saved-roster viewing and iPhone/iPad scrolling remains unverified because the app UI source is not connected.

### WarOrgan 3.1 iOS
The connected repositories contain the converter and a shared data-model fork, not the WarOrgan iOS application source. No actual import/roster-editing test on the user's iPhone/iPad has been performed. Windows client observations must not be assumed to prove iOS behavior.

## PR status
- Converter [PR #7](https://github.com/6nm2j256c5-arch/bsdata-to-warorgan/pull/7): Draft/open; main unchanged.
- Shared model [PR #1](https://github.com/6nm2j256c5-arch/WarOrgan.Data/pull/1): Draft/open; CI for the new model contracts passed; not merged.
- Do not merge either PR or call the product release-final until integration and client acceptance gates are complete.

## Next work
1. Integrate the shared-model branch into the converter's pinned model dependency on a dedicated branch; emit validated Poxwalker limits and stable detachment accent colours only after tests prove serialization.
2. Run the complete build and structural audit again, confirming the 10+45 Stratagem coverage is preserved.
3. Build the 18-card 2026–27 Secondary Missions data and image inventory from the user-designated Wahapedia source; mark any cropped/unverifiable card text or missing individual card image as pending rather than guessing.
4. Prepare a concise iOS 3.1 import checklist and obtain actual on-device validation.
5. Produce a new dated package only after the remaining data and client gates pass.

This status supersedes earlier notes that described Stratagems as absent or incomplete.

## Verification after latest compatibility fix — 12 December 2026

The attempted converter assignment of detachment colours was reverted because the currently pinned shared-model submodule does not expose `Detachment.Color`. The branch head after the compatibility fix is `af2a2b3b93622a0edeb9e488870eac8261e06bff`. All three reruns on that branch completed successfully:

- CI: [49000818103](https://github.com/6nm2j256c5-arch/bsdata-to-warorgan/actions/runs/49000818103) — success.
- Death Guard dataset build: [49000818075](https://github.com/6nm2j256c5-arch/bsdata-to-warorgan/actions/runs/49000818075) — success.
- BSData source integration: [49000818066](https://github.com/6nm2j256c5-arch/bsdata-to-warorgan/actions/runs/49000818066) — success.

This confirms the reverted converter branch is build-compatible; it does not add detachment colours or implement client UI changes.

The user supplied the Wahapedia 2026–27 Mission Deck page and screenshot captures. The source URL is now confirmed as the working reference, so the former wording that no usable source had been located is superseded. The web retrieval service currently cannot open the Wahapedia page directly. The screenshots visibly identify the 18-card set, but some card text is cropped. Only fully readable user-supplied text should be transcribed; do not infer missing wording. The complete mission content and the saved-roster UI remain open gates.

The screenshot-driven UI requirements are recorded in `docs/25-warorgan-roster-ui-acceptance.md`: Chaos Knights in a dedicated Allies group, Dedicated Transport separate (including Rhino), Plague Legions filtered to Tallyband Summoners, exactly Ranged Weapons and Melee Weapons in finished rosters, selected wargear only, and the agreed M/T/SV/W/LD/OC plus Invulnerable Save/FNP layout. These are client-side requirements; no iOS app source is present in the connected repositories.


## Converter integration progress — 12 December 2026 (latest)

The shared-model contract PR #1 is already pinned by the converter's external/WarOrgan.Data gitlink at commit 6a4eccf8d29ecd74faf5e3ea01c9ab3c05884f31; no second model import is needed.

Implemented on the existing Draft converter PR branch:
- --secondary-missions CLI input and build setting.
- A strict loader for data/secondary/mission-deck-2026-27.json: exactly 18 unique cards, four Fixed-eligible cards, all Tactical-eligible, shared Attacker/Defender availability, non-empty description/scoring and complete source provenance.
- DataSetDefinition.SecondaryMissions population and SecondaryMissions feature flag.
- Death Guard Poxwalkers default army-list limit of 3, with a Shamblerot Vectorium override of 6, using the shared model fields.
- A stable, unique nine-colour UI accent palette assigned to Death Guard detachments only. These are project UI accents, not official Games Workshop colours.
- Unit tests for mission loading, dataset-definition serialization, Poxwalker limits and detachment palette values.
- The Death Guard build workflow now passes the current 2026–27 mission deck into the converter.

Current verification:
- Four PR workflows for head 7c70b52a4d618244f7079ec6a03505809a5c4367 all completed successfully: CI #1652 (run 49009650078), Death Guard focused integration #281 (run 49009650058), BSData source integration #282 (run 49009650054) and Death Guard dataset build #428 (run 49009650132).
- Build artifact 16632415163 was downloaded and inspected. Inner dataset ZIP contains 18 unique Secondary Missions (4 Fixed-eligible, all 18 Tactical-eligible, shared Attacker/Defender), complete per-card provenance, 3 default Poxwalkers units / 6 in Shamblerot Vectorium, all nine unique detachment UI accent colours, 10 Core and 45 detachment Stratagems, 55 primary roster units, 11 separate Legends and both ally roster files.
- Structural audit passed with zero errors; official MFM reconciliation remains 55/55 units, 9/9 detachments and 30/30 Enhancements. The previous Poxwalkers informational-only warning is no longer emitted. Build report has zero warnings and zero errors.
- Matching Nginx deployment bundle is included in the downloaded workflow artifact.
- WarOrgan 3.1 iOS UI remains unverified: the connected repositories do not include the iOS app source. The screenshot-driven saved-roster Secondary Missions view, selected-only wargear presentation, category/ally rendering and actual client enforcement remain acceptance gates.


## User screenshot review and converter follow-up — 12 December 2026

Three new iOS screenshots were reviewed (Defiler, Plague Marines, Lord of Contagion). They confirm that the previous ZIP passing CI and structural audit did not mean the requested roster UI was correct. Outstanding observed failures: literal # weapon headings, unselected/empty weapon groups, ranged/melee not separated, Invulnerable Save still in the main row, FNP placement unverified, Chaos Rhino not in Dedicated Transport, and Chaos Knights Character-keyword datasheets still in Character.

A safe converter-side improvement was made on this branch:
- Weapon sets are now ordered by their actual profile Range characteristic: all ranged sets before melee sets. Classification is not based on the display name of the wargear option.
- A WeaponSet is no longer emitted when its profiles contain no characteristics, preventing genuinely empty data headings.
- Main stat order now starts M, T, Sv, W, LD, OC; InSv and FNP follow as secondary stats. This fixes the source ordering only; the iOS client must still render InSv/FNP on a separate line beneath SV.
- Added source-integration tests for non-empty weapon sets, ranged-before-melee ordering and the Lord of Contagion stat order.

This does NOT fix the literal # marker, selected-wargear filtering, separate visual section headings, Invulnerable/FNP placement, Rhino category rendering or Chaos Knights ally category rendering. Those are app presentation behaviours and remain blocked because the installed GitHub repositories include only bsdata-to-warorgan and WarOrgan.Data, not the WarOrgan iOS application source. The three supplied screenshots are now recorded as failing acceptance evidence in docs/25-warorgan-roster-ui-acceptance.md. Do not issue another release ZIP as if these UI defects were resolved.


### Follow-up regression guard

A further integration test asserts that Chaos Rhino retains both the exact `Dedicated Transport` and `Vehicle` keywords in the Death Guard source model. This protects the data needed for client categorisation; it does not claim the iOS client actually places Rhino in the Dedicated Transport group.

Latest code/test head: 72798742f8520f0e69aba975c103a78a9624443a. GitHub Actions has not yet reported a run for this latest head, so the new regression tests are pending CI verification.


### iOS rendering contract added

Added docs/26-warorgan-ios-rendering-contract-2026-12-12.md. The contract is grounded in the shared model types: saved selection is available through UnitRef.UnitCompositionRef; legal options and initial wargear through UnitComposition; effect-granted weapons through WargearDefinition; NeverFilter protects ability-granted weapons; Dedicated Transport is an exact unit keyword; ally grouping must use separate ally-roster provenance rather than Character keyword. It specifies the finished-roster filtering and presentation rules, including the three screenshots' Defiler loadout as a regression case. No iOS implementation is claimed; the connected repositories still do not contain the client.


### Audit correction after CI log review

The prior ZIP build failure was traced to the independent Python ZIP auditor still enforcing the old statline sequence `M,T,W,(InSv),Sv,LD,OC,(FNP)`. Updated `tools/audit_warorgan_zip.py` to enforce the requested card contract: `M,T,Sv,W,LD,OC`, followed by `InSv` and `FNP` when present. This aligns the audit with `UnitExtractor` and the iOS rendering contract. The latest commit is fe0c3bdbe950f2001f61343a986451ca4305ea71; four workflows have started for that exact head and are currently in progress. No success is claimed until they finish.


## Final artifact verification — 12 December 2026, 18:43 UTC

The latest branch head at this checkpoint is `ef5fb30a86aa4eb83fd1f624d028e6431aa6220a`. All four workflows for this exact head completed successfully:
- CI run 49011536757 — success (163 passed, 26 skipped, 0 failed).
- BSData source integration run 49011536791 — success.
- Death Guard focused integration run 49011536835 — success.
- Death Guard dataset build run 49011536868 — success; artifact 16632751171, 160,945 bytes.

The build job log confirms converter tests, pinned BSData integration, MFM audit scripts, Nginx deployment package, full MFM reconciliation, dataset generation and artifact upload all succeeded. The generated dataset reports 0 warnings and 0 errors; structural audit passed; MFM reconciliation is 55/55 unit rows, 9/9 detachments and 30/30 enhancements.

The uploaded outer ZIP was independently opened in the working environment. It contains both packaged dataset ZIP names, MFM source snapshots, audit/reconciliation reports, commit provenance and Nginx deployment examples. Both nested dataset ZIPs contain `DataSetDefinition.json` with exactly 18 SecondaryMissions; the four Fixed cards are Engage on All Fronts, Assassination, A Grievous Blow and Bring It Down. Feature flags are `All`. The current artifact was copied to the user-visible working path `/mnt/data/WarOrgan-DeathGuard-2026-12-12.zip` (160,944 bytes; SHA-256 `fb446e9c3eb1afeace0ea6644e10ccfeca678c5c836b8562e2420c81a2ae7873`).

Important: the successful converter/data build does not close the screenshot UI acceptance items. The iOS app source remains absent from connected repositories; selected-only wargear filtering, hiding literal # markers, visual ranged/melee sections, InSv/FNP placement and app-side Rhino/Chaos Knights grouping remain unverified and must not be described as fixed.


### Additional archive-level roster audit

The downloaded artifact was also inspected at the profile level:
- No empty weapon sets or weapon sets with empty profiles were found in the Death Guard roster JSON.
- All statlines follow the main order `M,T,Sv,W,LD,OC`; InSv/FNP are present only as secondary stat IDs.
- Chaos Rhino retains the exact `Dedicated Transport` keyword.
- The Chaos Knights ally roster contains 19 units; the Plague Legions ally roster contains 6.
- Important mixed-profile edge case: Chaos Cerastus Knight Atrapos' single Atrapos lascutter WeaponSet contains both a Melee and a 24" profile. The iOS renderer must split at individual profile level, not just move entire WeaponSets between sections.



## Latest build verification — 12 December 2026, 18:52 UTC

- Exact branch head `ef1aa4e1f207dca29e4bbb01601ba7e11a69591e` passed all four workflows: CI, BSData source integration, Death Guard focused integration, and Death Guard dataset build.
- CI, BSData integration and Death Guard focused integration all completed successfully; dataset build completed successfully and uploaded artifact `16633456810` (160,947 bytes).
- Build log confirms zero warnings and zero errors, structural audit passed, and artifact upload succeeded.
- The artifact was downloaded and independently inspected at `/mnt/data/WarOrgan-DeathGuard-2026-12-12.zip`. SHA-256: `9db58489cfd165aa41ac79367b68d00c5f899435cfc41c0231d2ddba52c22e89`.
- Both inner dataset ZIP copies contain 18 Secondary Missions; the three roster files contain 55 Death Guard roster entries, 19 Chaos Knights ally entries and 6 Legiones Daemonica ally entries; the Legends file contains 11 entries. The Nginx deployment bundle is present.
- The downloaded ZIP is a verified dataset artifact. It is not an iOS application update. All screenshot-driven iOS renderer acceptance cases remain open until the client source is available and the archive is imported and tested on-device.


## Latest verified archive — 12 December 2026, 18:55 UTC

- Branch head `ba8016471a2a80178c301c751fd1d8247a8c821d` passed all four workflows: CI, BSData source integration, Death Guard focused integration, and Death Guard dataset build.
- Dataset build run `49012704307` succeeded and uploaded artifact `16633521799` (160,943 bytes).
- Downloaded artifact independently inspected at `/mnt/data/WarOrgan-DeathGuard-2026-12-12.zip`; SHA-256 `7d5ada70bde75edd7eb55e2cc1067d2e912629e14964c895defb9c699a4f7dbe`.
- Outer archive contains both expected inner dataset ZIP copies, build/audit/reconciliation reports, MFM exports, and Nginx deployment examples/scripts.
- Each inner ZIP contains Death Guard (55 units, 9 detachments, 1 army-list limit), Chaos Knights allies (19 units), Legiones Daemonica allies (6 units), Death Guard Legends (11 units), and DataSetDefinition with 18 Secondary Missions, 10 Core Stratagems, 9 Core Abilities, and 21 Weapon Abilities.
- Build log reports zero warnings and zero errors; structural audit passed; Nginx deployment bundle was produced.
- The artifact remains a dataset package, not an iOS client build. Screenshot-driven renderer acceptance issues are still open because the iOS app source is not among the two repositories accessible to this GitHub connection (`WarOrgan.Data` and `bsdata-to-warorgan`).


---

# Follow-up audit — 13 December 2026

- Re-downloaded and inspected the latest successful dataset build artifact from source head `d76860d509362322dfdef5d56675c1d37c87e04d`. Inner ZIP integrity passes. The Death Guard primary roster contains 30 units; the two allied roster files contain 19 Chaos Knights and 6 Legiones Daemonica units.
- Direct official Death Guard MFM v1.7 capture (source URL `https://40k-rules.warhammer-community.com/en/death-guard`, captured 2026-12-12) confirms Chaos Rhino: 85 points for the 1st–3rd units and 95 points for the 4th+ unit. Defiler: 300 points for the first unit and 350 for the second+ unit. The dataset tiers match these source rows.
- Defiler paid-wargear slots are separate: Heavy Reaper Autocannon replacing Heavy Missile Launcher costs 15; Heavy Reaper Autocannon replacing Heavy Baleflamer costs 15. Both can be selected and total +30. This matches the user's previously imported 330-point loadout screenshot (300 + 30).
- Chaos Rhino composition exposes two independent weapon-choice slots: slot 1 allows Combi-bolter or Combi-weapon; slot 2 allows Combi-bolter only. The data therefore supports two Combi-bolters. App-side saved-selection persistence and rendering remain untested because iOS client source is unavailable.
- Stratagem coverage is 10 Core + 45 Death Guard detachment Stratagems. Provenance is mixed: 19 records are official-verified and 36 are secondary-verified against Wahapedia. Do not describe all 55 as official-verified. The overlay records source IDs, versions, dates and URLs; this is a known source-quality distinction, not a missing-stratagem count.
- Official Warhammer Event Companion v1.4 (Chapter Approved Mission Deck Errata & FAQs, p.4) adds two relevant clarifications not yet represented in the current Secondary Mission model: Plunder's “not within your territory” refers to the terrain area; a destroyed Beacon unit cannot be replaced. The shared-model `SecondaryMission` type currently has no dedicated FAQ/rules-note field. Tracked in `docs/25-warorgan-roster-ui-acceptance.md`; official errata display is not accepted as complete.
- Reconciled the roster category specification with the converter: Epic Hero precedes Character; Allied Chaos Knights is a separate final group; allied provenance takes precedence over ordinary keyword routing; Dedicated Transport takes precedence over Vehicle. The earlier eight-category list was incomplete and has been corrected.
- Documentation-only commit: `82924c76b75994272016c72ea6feb671aa5b158c`. Branch remains `work/bsdata-source-integration-2026-12-12`; PR #7 remains Draft/open; no merge or deployment occurred.
- Remaining acceptance gates: add a supported mission FAQ/rules-note field to the shared model and data; verify the current official mission deck and FAQ against all 18 cards; obtain the WarOrgan iOS client source to implement/test roster rendering, selected wargear persistence, detachment filtering/colours, read-only Secondary Missions UI, and app-side army-list limits; then re-import and screenshot-test in WarOrgan 3.1 on iPhone/iPad.


## Mission FAQ integration and rebuilt artifact — 13 December 2026

- Shared model branch `feature/secondary-missions-and-army-list-limits` adds `SecondaryMission.RuleNotes` and the new `SecondaryMissionRuleNote` class. Model build and sample dataset validation passed (GitHub Actions run 49028310075, commit `dffde52dd7bcafb705843fd35f78e22a5d55d7a9`).
- Converter branch pins the shared-model commit `dffde52dd7bcafb705843fd35f78e22a5d55d7a9` as its `external/WarOrgan.Data` gitlink. The converter CI, focused Death Guard integration, BSData source integration, and dataset build all passed on commit `576835afc5b1d2d5eef3c3a4d822098b9e696252` (CI run 49028390348; focused run 49028390322; BSData run 49028390320; build run 49028390315).
- Re-downloaded artifact `40K-11th-Death-Guard-build-1.7.0.0` (artifact ID `16638774802`). Both ZIP filenames inside the outer artifact contain the 18 mission records and the Plunder/Beacon `RuleNotes` payloads. Inner ZIP listing and extraction succeeded.
- Build report: 55 units across 3 rosters; Death Guard 30, Chaos Knights 19, Legiones Daemonica 6; 10 Core + 45 detachment stratagems (19 official-verified, 36 secondary-verified); 0 warnings, 0 errors.
- Structural audit passed: 55/55 official MFM unit rows matched; no unit/detachment/enhancement/ability/weapon-profile mismatches; 8 paid wargear overrides; 9 detachments; 30 enhancements. Roster reconciliation passed with no missing units, detachments, enhancements or wargear units.
- Remaining data-source caveat: stratagem text provenance is still mixed and the reconciliation report explicitly says stratagem rules text is not stored in the MFM override (external Wahapedia cache). Keep the 19/36 verification split visible; do not describe all 55 as official-verified.
- The new FAQ notes are present in the generated ZIP. Client rendering is still unverified; UI acceptance checklist now includes read-only note presentation, source labels, event-only marking, and backward compatibility.
- Latest documentation-only acceptance update: `491618ed2023b74d91b59c2888be3a7ed0fb9b8b`. Branch is still Draft/open; no merge or deployment.


## Stratagem provenance and app-source recheck — 13 December 2026

- Re-audited the pinned `data/official/death-guard-stratagem-overlay-2026-12-12.json` record-by-record. Its 55 entries resolve to 10 Core Stratagems checked against the 11th-edition Core Rules and 9 detachment Stratagems checked against Death Guard Faction Pack v1.4 (9 December 2026), plus 36 detachment Stratagems checked against the current Wahapedia Death Guard page. This is the documented 19 official-verified / 36 secondary-verified split; it is not correct to call all 55 official-source verified.
- The 36 secondary-verified records are allocated to Virulent Vectorium (6), Mortarion's Hammer (6), Champions of Contagion (6), Shamblerot Vectorium (6), Death Lord's Chosen (6) and Tallyband Summoners (6). The official Faction Pack v1.4 source covers Contagion Engines (3), Flyblown Host (3) and Paragons of Putrescence (3). The Core Rules source covers all 10 Core entries.
- The validator enforces exact stratagem names/counts, unique names, CP costs, full Phase/When/Target/Effect text, valid HTTPS source URLs and provenance references. The overlay retains the source record for every item. The 36 secondary-verified items must remain visibly distinguished in future provenance displays.
- Rechecked connected repositories and installed-repository search for `WarOrgan iOS`, `WarOrgan app` and `WarOrgan 40k`: only `bsdata-to-warorgan` and `WarOrgan.Data` are accessible; no iOS client repository is discoverable. This confirms the app-side rendering acceptance remains blocked on the client source rather than on the dataset branch.
- The shared-model branch defines roster-level `ArmyListLimits` and detachment-level overrides, but no Death Guard Poxwalkers `ArmyListLimits` records were found in the converter branch by code search. Do not invent a numeric cap: the Poxwalkers limit and any Shamblerot Battleline override require a verified rules interpretation and a clear separation between list-construction caps and the in-game Numberless Horde effect.
- No changes were made to main, no PR was merged and no deployment was performed.


## Poxwalkers limit audit fix and rebuilt ZIP — 13 December 2026

- The first build after adding Poxwalkers limit checks produced the dataset ZIP successfully but the audit failed only on the feature flag assertion: serialized `DataSetFeatures.All` was treated as if it did not include `ArmyListLimits`. The dataset itself contained the expected limit records. Corrected the auditor to accept either the explicit enum member or the serialized `All` flags value.
- Latest converter commit: `e1377c19e2cc83c3051d222770b49efce8dde15d`.
- All four latest workflows passed: CI run 49029128840; Death Guard focused integration run 49029128827; BSData source integration run 49029128814; full Death Guard dataset build run 49029128803.
- Latest build artifact ID `16639773501`, artifact digest `sha256:2fa385c6457c8aa890773e7353b5ae9c613e080a3f2b1a2519da7b9e78f5e4e7`. Outer and inner ZIPs opened; inner ZIP integrity test passed.
- Direct inspection of generated `Death Guard.json`: roster-level `ArmyListLimits` has `POXWALKERS / MaxUnits=3`; Shamblerot Vectorium has matching override `POXWALKERS / MaxUnits=6`. `DataSetDefinition.Features` serializes as `All`.
- Direct inspection of generated `DataSetDefinition.json`: exactly 18 Secondary Missions; Plunder and Beacon each retain the official Event Companion v1.4 FAQ note with source URL, p.4/version, effective date 2026-12-09 and `EventPlayOnly=true`.
- Structural audit passed with zero errors: 30 Death Guard units, 30 statlines, 131 weapon profiles, 9 detachments, 30 enhancements, 8 paid wargear overrides, 10 Core and 45 detachment Stratagems. Official MFM reconciliation matched 55/55 rows and reported no unit, points, detachment, enhancement, army/detachment ability or weapon-profile mismatches.
- Outer build report: 55 units across 3 rosters (Death Guard 30, Chaos Knights 19, Legiones Daemonica 6), 0 warnings and 0 errors. Ally files remain separated from the primary Death Guard roster. Stratagem provenance remains 19 official-verified and 36 secondary-verified; do not overstate the source coverage.
- This confirms data serialization and converter-level output. It does not confirm the iOS app enforces limits or renders FAQ notes; client source is still not available in the connected repositories. No merge or deployment.


## Final allied-roster serialization check — 13 December 2026

Inspected the generated `DataSetDefinition.json` and all three roster JSON files from artifact `16639773501` directly:

- `Death Guard.json`: exactly 30 primary units; no allied datasheets leaked into the primary roster.
- `Legiones Daemonica.json`: exactly six permitted Plague Legions datasheets (Beasts of Nurgle, Great Unclean One, Nurglings, Plague Drones, Plaguebearers, Rotigus). The faction ally entry is explicitly `IsIncludedInPrimaryRoster=false`, with `AllowedDetachments=[Tallyband Summoners]`; only Tallyband Summoners carries the `Legiones Daemonica` additional faction keyword.
- `Chaos Knights.json`: exactly 19 permitted Chaos Knights datasheets. The faction ally entry is separate from the primary roster and is not constrained to a single Death Guard detachment, consistent with the Dreadblades inclusion. The allied alias contains no Chaos Knights detachments or enhancements.
- The ZIP audit already enforces these constraints (including exact IDs/counts), and the generated JSON matches them.
- Category spot checks: Chaos Spawn includes `Beast`; Chaos Rhino includes `Dedicated Transport` as an exact keyword. Rhino routing to the dedicated-transport UI section remains an app-side behavior and is not established by keyword presence alone.


## Rebuild on acceptance-contract correction commit — 13 December 2026

- Latest converter head: `7a44d6a7098db88c8cbe7b5c99a7e4764ab93684`. CI run 49029428495, focused Death Guard integration run 49029428535, BSData source integration run 49029428520, and full dataset build run 49029428505 all completed successfully.
- Build artifact `16640078718` (`40K-11th-Death-Guard-build-1.7.0.0`), SHA-256 `8408c0c24a00a842896abde5d0257b1e7dc26169e2f02597aba20d08d978946c`. Downloaded and inspected directly: outer ZIP integrity passed; both inner ZIPs integrity passed.
- Both inner dataset ZIPs contain exactly 18 Secondary Missions; Plunder and Beacon FAQ notes include the Event Companion v1.4 source URL, p.4/version, effective date 2026-12-09 and `EventPlayOnly=true`.
- `Death Guard.json` contains the default Poxwalkers army limit of 3; Shamblerot Vectorium contains the detachment override of 6; `DataSetDefinition.Features=All`.
- Separate roster members confirmed: Chaos Knights 19, Legiones Daemonica 6; Death Guard primary roster contains 30. Both ZIPs have the same valid payload.
- Important correction to the earlier “Stratagem provenance and app-source recheck” paragraph above: its statement that no Poxwalkers ArmyListLimits records were found is obsolete and contradicted by the subsequent implementation/build verification below it. The verified records are now present and serialized as specified (3 default / 6 Shamblerot). The in-game Numberless Horde effect remains outside this list-building cap.
- No PR merge, release publication, or deployment performed. Client-side iOS behavior remains unverified because no iOS app source repository has been found.


## Chaos Rhino duplicate-slot regression test — 13 December 2026

- Added a pinned-BSData integration regression test in `tests/Converter.Tests/DeathGuardWargearScopeTests.cs` for the Chaos Rhino's three independent option groups: slot 1 offers Combi-bolter or Combi-weapon; slot 2 offers Combi-bolter only; slot 3 offers Havoc launcher only. The test asserts the three groups independently, so identical Combi-bolter choices are not collapsed by the converter.
- Regression commit: `4479a722d4d24ddc61a770602e5ace0a1e39e98c`. CI run 49029702925, Death Guard focused integration run 49029702921, BSData source integration run 49029702882, and full dataset build run 49029702883 all completed successfully.
- Latest build artifact ID `16640636069`, digest `sha256:1118af8b02e9427731bf02740c1a0cf1378b4cc30470d1f90f2c82d557276249`. Outer ZIP and both inner dataset ZIPs pass integrity checks. Build reports 55 units across 3 roster files, 0 warnings and 0 errors; structural audit says `AUDIT PASSED` and MFM reconciliation is 55/55 with no mismatches.
- Direct JSON inspection reconfirmed 18 Secondary Missions; Plunder/Beacon Event Companion v1.4 notes with event-only flags; Poxwalkers list cap 3 and Shamblerot override 6; primary Death Guard 30 units, Chaos Knights ally 19 and Legiones Daemonica ally 6.
- This test establishes converter-side preservation of separate source option groups. It does not prove that the iOS app lets the player select and retain both Combi-bolters; that remains a client acceptance test pending app source.


## Weapon grouping regression fix — 13 December 2026

- Converter head `60377035bf782da4dc3e3f4888be00a155811d24` updates `UnitExtractor.Weapons` to emit exactly two presentation groups: `Ranged Weapons` and `Melee Weapons`. A profile with Range `Melee` is assigned to Melee; every ranged profile is assigned to Ranged. When Range is absent, the BSData profile type is used as the fallback. The obsolete third `Other Weapons` group has been removed.
- The extraction regression test asserts the two group IDs/order and representative ranged/melee profiles. The Death Guard integration test asserts non-empty sets and Ranged-before-Melee ordering for all 30 primary units. The Chaos Cerastus Knight Atrapos regression separately proves that its single source Atrapos lascutter set is split by each individual profile's own Range (24-inch profile in Ranged; Melee profile in Melee).
- All four GitHub Actions workflows passed on this exact head: Death Guard focused integration run `49032330214`; dataset build run `49032329892`; BSData source integration run `49032329971`; CI run `49032329936`.
- Shared-model PR #1 is still Draft/open at `7f533db48764cac0a31d5a8852ec769ae6765651`; its build/example validation workflow passed (run `49030163944`). Converter PR #7's submodule points to that same shared-model commit, including the additive slot-aware saved-wargear selection fields.
- No WarOrgan iOS application repository was found in the connected GitHub installations or repository searches. Therefore this converter-side grouping change is verified in generated data, but the installed app must still be updated/imported and visually checked. Selected-only filtering, suppression of literal `#` headings, stat layout, category routing, slot-aware persistence, and the read-only Secondary Missions screen remain open client-side acceptance items. No PR was merged and no final ZIP/release was issued.


### Exact artifact inspection for weapon-grouping head — 13 December 2026

- Downloaded Actions artifact `16641815841` from build run `49032329892` for source head `60377035bf782da4dc3e3f4888be00a155811d24`. Outer ZIP: 113,710 bytes, SHA-256 `a32c75ca3ae562c414bff4ac4bdb75e00f6a34b722ccf3137ceb59d7d98a51a9`; both embedded dataset ZIPs are byte-identical (47,631 bytes; SHA-256 `f857e16f770a3b32616fd7ff42115c3eebb1970c5e395c1626045dfd279a9c9b`). Outer and inner archive integrity tests passed.
- Direct JSON inspection confirms three separate roster files: Death Guard 30 units, Chaos Knights 19, Legiones Daemonica 6; exactly 18 Secondary Missions; Plunder and Beacon each carry one FAQ RuleNote; no Legends file or Legends unit is present.
- Defiler's serialized weapon sets are exactly `Ranged Weapons` (9 profiles) and `Melee Weapons` (3 profiles). The artifact does not and cannot filter to a player's selected loadout because saved-roster selection is client data; the iOS app must filter profiles by the selected unit/model/slot-aware wargear references.
- Build report: 55 converted units in 3 rosters, zero warnings and zero errors. Structural audit: 30 Death Guard units, 131 Death Guard weapon profiles, 9 detachments, 30 Enhancements, 8 paid-wargear override mappings, 10 Core and 45 detachment Stratagems; audit passed. Official MFM reconciliation matched 55/55 rows, 9/9 detachments and 30/30 Enhancements with no reported mismatch.
- This is an internally inspected CI artifact, not a final user ZIP. No app import or screenshot acceptance was performed in this step.


## Finished-roster Army Rule visibility request — 13 December 2026

- User supplied a screenshot and requested removal from the finished-roster viewer of exactly two rows: `Army Rule: Deadly Demise` and `Army Rule: Nurgle's Gift (aura)`.
- Added the requirement and explicit acceptance checks to `docs/25-warorgan-roster-ui-acceptance.md` and the detailed rendering contract `docs/26-warorgan-ios-rendering-contract-2026-12-12.md`.
- This is a presentation-only exclusion. The Army Rule definitions and rules text must remain in the dataset. The viewer must omit both rows without blank accordions and must retain detachment, disposition and Stratagem sections.
- Inspected the shared model's `WarOrgan.Model.Settings.Settings`: it exposes `ShowArmyRulesInViewer`, currently defaulting to `true`. The iOS client's implementation of this setting is not available in the connected source repositories. Do not globally change its default without checking impact on all factions/datasets; prefer the existing viewer preference only if it achieves the requested result, otherwise implement a targeted saved-roster display exclusion.
- Documentation commits: acceptance checklist `099e3d8f8cc9cc2b7477d9cdf94dff59be08d23f`; rendering contract `ad0de3c63ae053ecb89a2d2bdc8c0d6ae25c3b49`. PR #7 remains Draft/open; no merge or deployment.
- Client implementation and screenshot verification remain open because the WarOrgan iOS UI source is not present in the connected repositories. This new requirement is recorded, not falsely marked implemented.


## Follow-up technical finding: Army Rule visibility is an app-wide preference

Further inspection of the exact shared-model revision pinned by this converter (`WarOrgan.Data.Model/Settings/Settings.cs`, commit `45f934b8efcf4c988cd2cfd124458d78f09920c7`, blob `e7f0f49fb89613c7b42522563914602ae7592b60`) confirms:

- `Settings.ShowArmyRulesInViewer` is a user/application setting, default `true`, alongside `ShowDetachmentsInViewer` and `ShowStratagemsInViewer`.
- It is not a field in `DataSetDefinition` or `FactionRoster`; the dataset cannot set this preference for one faction or one roster.
- The converter currently stores the two faction rules as `FactionRoster.ArmyRules` entries, with title and full description. Those records are present in the generated dataset.
- Consequently, setting `ShowArmyRulesInViewer=false` in the installed app is the existing supported mechanism to hide Army Rule rows, but it is app-wide (not Death Guard-only). The connected app source is not available, so the exact Settings-page navigation and any per-roster behavior cannot be confirmed here.
- Do not remove the two records from the dataset as a workaround: that would violate the user's explicit requirement to preserve the rule data. Do not change the shared model default: the installed client embeds its own compiled model, and a model-only change would not update the installed app.

This confirms the boundary: the dataset is correct to retain the rules; hiding them requires the client preference or a client code change. The user asked for the two Death Guard Army Rule rows to disappear from the saved-roster viewer. The existing preference can hide all Army Rule rows globally, while a faction-specific exclusion requires client source or a developer change. This remains an app-side acceptance item, not a dataset defect.


## New release gate: verify army validation with the custom dataset ID — 13 December 2026

The build workflow emits dataset ID `40K 11th Death Guard` (see `.github/workflows/build-death-guard.yml`, build step). The repository's installed-app reverse-engineering note `docs/07-app-behaviour.md` was produced from Windows War Organ executable file version 1.3.0 and states that, for dataset IDs other than the two hard-coded built-in IDs, `ArmyValidationService.GetValidationRules` returned an empty rule list and only the points cap remained. It lists disabled checks including duplicate datasheet limits, max one Epic Hero, unique enhancements, Warlord rules, required/solo leaders, allies points limit, Damned units and faction-specific rules.

This is a material compatibility risk because the Death Guard dataset uses a custom ID. However, the current Google Play listing advertises War Organ 1.3.1.0 and says it switched to a generic data format and added generic-format UI updates. The 1.3.0 reverse-engineering result must therefore **not** be assumed to describe 1.3.1.0 or iOS 3.1 without verification.

Release gate added:
- Determine whether current WarOrgan 3.1 / 1.3.1.0 applies `DataSetDefinition` / `ArmyListLimits` and generic army validation for custom dataset IDs.
- Verify copy limits, Epic Hero uniqueness, enhancement limits/uniqueness, Warlord/leader legality and ally restrictions using the current client, not the older 1.3.0 notes alone.
- If custom-ID validation is still bypassed, do not silently substitute a built-in ID: that may activate unrelated faction-specific validation rules keyed to hard-coded IDs/names. Obtain a compatible client-side solution or clearly document the limitation before release.
- The current app binary/source is not present in the connected repositories; current-version validation behavior remains unverified.

The official Google Play listing currently identifies version 1.3.1.0 and describes the generic-data-format transition. The release gate is therefore a compatibility verification item, not a confirmed defect in the current client.


## Additional weapon-selection regression coverage — 13 December 2026

- Added two real-BSData integration regressions in `tests/Converter.Tests/DeathGuardWargearScopeTests.cs` (commit `976f7036e3083c86235319b91b1f51e55c2f2d58`): every emitted Death Guard weapon profile ID must be reachable through a model's initial wargear or an available wargear option; and all emitted weapon sets must be non-empty and named only `Ranged Weapons` or `Melee Weapons`.
- These checks target the data contract required for the app to filter saved-roster weapons to selected wargear. They do not prove that the iOS viewer actually applies the filter; on-device visual acceptance remains separate.
- The new commit is on PR #7. The GitHub connection currently reports no workflow run or commit status for this commit, so these new tests are **not yet CI-verified**. Earlier four-workflow success applies to code head `60377035bf782da4dc3e3f4888be00a155811d24`, not this new test commit. Do not mark the new regression checks passed until a workflow executes successfully.
- Current official store listings identify iOS version 3.1 and Android/Windows version 1.3.1.0, with the generic-data-format transition dated 21 November 2026 / 20 November 2026 respectively. The older app-behaviour note is from Windows 1.3.0 and cannot establish current-client behavior. Current source for the app itself is still not among the two repositories accessible to this GitHub connection.


## Independent archive audit: weapon/profile selection references — 13 December 2026

The previously downloaded internal artifact `WarOrgan-DeathGuard-1.7.0.0-verified.zip` was re-opened and audited directly from its embedded dataset JSON. The audit checks each profile ID against (a) every model's `InitialWargear`, (b) every selectable `WargearOption` choice, and (c) `WargearDefinition.GrantsWeapons` for paid or slot-specific selections. The last mapping is essential: for example, Defiler and Knight Despoiler paid weapon choices use slot-specific selection keys, while the actual weapon profile IDs are exposed through `GrantsWeapons`.

Results across all three emitted roster files:
- `Death Guard.json`: 30 datasheets; only the two allowed non-empty groups (`Ranged Weapons`, `Melee Weapons`); zero empty sets; zero unreachable weapon profile IDs.
- `Chaos Knights.json`: 19 datasheets; same two allowed groups; zero empty sets; zero unreachable profile IDs.
- `Legiones Daemonica.json`: 6 datasheets; same two allowed groups; zero empty sets; zero unreachable profile IDs.

Total: 55 datasheets checked, zero empty weapon groups and zero weapon profile IDs without a saved-wargear selection path. This validates the dataset references and paid-slot grant mappings. It does **not** prove that the installed WarOrgan client actually filters weapon profiles in the saved-roster UI. The C# regression test in `DeathGuardWargearScopeTests` now includes the `GrantsWeapons` bridge. It remains pending execution in CI because the GitHub connection currently reports no Actions run for the new test commit.


## Stronger weapon-profile reachability gate — 13 December 2026

Refined the new integration regression so it does not treat every `GrantsWeapons` definition as reachable by default. A weapon profile is now considered reachable only if its direct profile ID is selected in initial/option wargear, or if a selected wargear key resolves to a `WargearDefinition` whose `GrantsWeapons` contains that profile. This specifically models the slot-specific paid-wargear mapping used by Defilers and Knight Despoilers.

The ZIP auditor `tools/audit_warorgan_zip.py` now enforces the same relationship for every emitted roster unit and additionally rejects any empty weapon group or group name other than `Ranged Weapons` / `Melee Weapons`. An independent execution of the same strict logic against the verified archive found: 55/55 datasheets checked, 251 weapon profiles, zero invalid group names, zero empty groups, zero unreachable weapon profiles. This is a local inspection of the existing artifact; the newly modified C# integration test and Python auditor commit have not yet been run in GitHub Actions, and must remain marked pending CI.
