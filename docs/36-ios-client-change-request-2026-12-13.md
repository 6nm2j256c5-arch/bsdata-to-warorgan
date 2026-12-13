> **Update 13 December 2026 — import compatibility:** Dataset 1.7.0.1 imported but was marked Failed validation. The released WarOrgan.Data schema uses strict unmapped-member handling and does not include the draft SecondaryMissions, ArmyListLimits and Detachment.Color members. The 1.7.1.0 legacy-compatible candidate removes those members and unsupported feature flags while preserving the two full Army Rule records and omitting the ArmyRules viewer feature. The user has now supplied unit-card screenshots from the 1.7.1.0 test and confirms that selected-wargear display is correct. The screenshots do not include the dataset status screen or the saved-roster Army Rule area, so those two results are not marked visually accepted yet. Legacy 1.7.1.0 intentionally cannot show the Secondary Missions section or the new roster-limit/detachment-colour metadata.

# WarOrgan iOS client change request — 13 December 2026

This document is a client-developer handoff based on direct import tests in WarOrgan 3.1 on iOS. It does not claim that any client change has been implemented.

## Scope

Keep the existing generic dataset format and Death Guard / allied rosters. Implement the following display behavior in the WarOrgan client without deleting rules-critical unit keywords or source data.

## Required changes

### 1. Saved-roster Army Rule visibility

The saved-roster viewer currently renders two faction Army Rule accordions:
- `Army Rule: Deadly Demise`
- `Army Rule: Nurgle's Gift (aura)`

For the Death Guard roster, suppress exactly these two rows in the saved-roster viewer. Do not remove the corresponding rule records from the loaded dataset, and do not disable the global `ShowArmyRulesInViewer` preference: other Army Rules and factions must remain unaffected. The filter should use stable rule identifiers where available, with exact normalized titles as a fallback.

Acceptance:
- Neither of the two named accordions appears in the finished Death Guard roster viewer.
- No blank accordion or spacer remains where they were.
- Detachment, disposition, stratagem and unit sections remain visible.
- Underlying rule data remains present and can still be resolved for any rules logic.

### 2. Category routing must be separate from game keywords

The current imported UI shows Chaos Knights inside the generic `Character` group, although their datasheets are loaded through the separate allied roster. It shows Chaos Rhino in `Vehicle`, although it also has the `Dedicated Transport` keyword.

Required routing:
- Any unit loaded from the Death Guard faction's `Chaos Knights` ally roster appears only in `Allied Chaos Knights`, regardless of whether its datasheet has `Character`, `Vehicle` or another normal unit keyword.
- Chaos Rhino appears only in `Dedicated Transport`, not also in `Vehicle`.
- Mortarion and Typhus appear only in `Epic Hero`.
- Chaos Spawn appears only in `Beast`.
- Keep all original game keywords intact. Do not remove `Character`, `Vehicle` or `Dedicated Transport` from the datasheets to influence presentation.
- Preserve the requested visible category order: Epic Hero, Character, Battleline, Infantry, Swarm, Beast, Vehicle, Dedicated Transport, Fortification, Allied Chaos Knights.

Implementation note: treat category selection as a presentation-routing decision with explicit precedence/ownership, separate from the unit's rules keywords and the order in which category headers are displayed. The source faction/ally roster is the reliable identifier for the Allied Chaos Knights category. A generic extra keyword alone can result in duplicate category placement or cannot guarantee faction-specific routing.

Acceptance:
- Every one of the 19 eligible Chaos Knights appears exactly once, in `Allied Chaos Knights`.
- No Chaos Knight appears under `Character` or `Vehicle`.
- Chaos Rhino appears exactly once, under `Dedicated Transport`.
- All rules keywords remain unchanged in the loaded model.

### 3. Unit card statline layout

Current Mortarion card displays `M, T, Sv, W, Ld, OC, InSv, FNP` together in one horizontal row.

Required:
- Main row: `M, T, Sv, W, Ld, OC`.
- `InSv` and `FNP`, when present, belong on a distinct secondary line directly beneath the ordinary Save value.
- Keep the existing prominent FNP callout where supported.
- Do not change the underlying statline values or IDs.

Acceptance: Mortarion (InSv 4+, FNP 5+) shows the main six stats, then a secondary save line with 4+ and 5+ below Save. Poxwalkers' FNP 5+ remains visible.

### 4. Finished-roster weapon presentation

The Mortarion card currently renders source weapon-set headings such as `Rotwind`, `Lantern` and `Silence`, rather than the requested two presentation groups.

Required saved-roster presentation:
1. `Ranged Weapons` — only equipped/inherent profiles whose own Range is not `Melee`.
2. `Melee Weapons` — only equipped/inherent profiles whose own Range is `Melee`.

- Ranged group above Melee group.
- Filter by the selected loadout in the saved roster, not by all legal datasheet options.
- Preserve all legal options in the roster editor.
- Do not show empty groups, unselected weapon choices or literal `#` markers.
- Classify each weapon profile by its own Range; one source weapon set may contain both melee and ranged profiles.
- Keep paid wargear costs included in the unit total.

Acceptance:
- The equipped Defiler shows only the selected profiles and includes its selected 2 Heavy Reaper Autocannons cost.
- Plague Marine saved-roster cards show only the selected weapon profiles.
- The editor remains capable of selecting every legal option.

### 5. Secondary Missions

Provide a read-only Secondary Missions reference, with a list of cards and expandable full instructions/scoring text. The interface must be scrollable on iPhone/iPad. Do not add mission selection, assignment, checkboxes, status or progress tracking.

## Evidence already observed

The 13 December import tests confirm:
- The two named Army Rule rows are visible in the saved-roster viewer (failure of item 1).
- Chaos Knights are shown in the Character category (failure of item 2).
- Chaos Rhino is shown in Vehicle (failure of item 2).
- Mortarion appears under Epic Hero; Plague Marines under Battleline; Defiler under Vehicle.
- Mortarion's InSv/FNP are on the main horizontal row (failure of item 3).
- Mortarion weapon sets are shown under their source names rather than the two required presentation groups (failure of item 4).
- The displayed points match the committed official MFM v1.7 capture for the sampled units: Mortarion 390; Plague Marines (5) 100; Chaos Rhino 85; Defiler 300.
- The saved Defiler's selected 2 Heavy Reaper Autocannons add 30 points, producing 330. This is a positive check for the sampled paid-wargear calculation.

## Dependency and test boundary

The connected project repositories contain the converter and shared data model, but not the WarOrgan iOS application source. The converter cannot implement client rendering changes. A dataset ZIP must not be presented as fixing these items unless an actual supported data contract has been changed and the result is validated in WarOrgan 3.1 on-device.

The client change should be regression-tested in both the editor and saved-roster viewer. Converter CI and JSON archive inspection are not substitutes for that device acceptance test.


## Follow-up iOS 3.1 screenshots — 13 December 2026, dataset 1.7.1.0

The user tested the legacy-compatible 1.7.1.0 dataset and supplied four additional unit-card/editor screenshots. The user's explicit acceptance is that **selected-wargear display is now correct and should be left unchanged**. Do not regress the working display while addressing the separate items below.

### Accepted in this test

- The saved Plague Marine card shows its current equipped weapon profiles, separated into Ranged Weapons then Melee Weapons and Melee Weapons below. The user explicitly says the selected-wargear display is good and should remain as shown.
- Mortarion's own/inherent weapon display is also correctly divided into ranged and melee groups in the screenshots.
- The Chaos Rhino editor exposes three independent option groups in the current screenshot; the underlying 1.7.1.0 JSON independently confirms the exact structure: (1) Combi-bolter OR Combi-weapon; (2) a separate additional Combi-bolter slot; (3) Havoc launcher. The second Combi-bolter choice is visibly present but appears unselected in the screenshot. Therefore the data option is present; what remains to prove is that the user can select that second slot while retaining the first slot's choice and that both selections persist in the saved roster. Do not add a duplicate fourth option group or change the legal choices.

### Remaining client presentation changes

1. **Hide the # count-column label on selectable-wargear units only.**
   - In the Plague Marines weapon table, the first column heading is rendered as # and the rows retain numeric counts (for example 2 Boltguns and 5 Plague Knives).
   - Remove only the visible # heading/marker from cards whose weapon rows are driven by selectable wargear.
   - Preserve the numeric weapon counts and all weapon data.
   - Units whose equipment is inherent/fixed do not show this problem in the supplied screenshots; do not alter their current presentation.

2. **Move defensive characteristics to a second line.**
   - Primary line remains M, T, Sv, W, Ld, OC.
   - InSv and FNP, when present, must move together to a distinct line directly below the primary line, aligned beneath/starting at the Save area as appropriate to the existing card layout.
   - Keep the existing FNP callout prominent; do not remove or change its value.
   - The supplied Mortarion screenshot still places all eight characteristics on one line, so this remains failed on device.

3. **Route Chaos Knights exclusively to Allied Chaos Knights.**
   - The latest user confirms Chaos Knights still are not in the requested category.
   - All 19 allied Chaos Knights must appear exactly once in Allied Chaos Knights, never under Character or another normal category.
   - Preserve their original Character, Vehicle and other game keywords; route by allied-roster provenance, not by deleting rules keywords.
   - Keep the already-correct category placements for Mortarion/Epic Hero, Plague Marines/Battleline, and Defiler/Vehicle.

4. **Rhino second Combi-bolter slot — selection/persistence acceptance.**
   - The 1.7.1.0 JSON already has the correct three independent slots; the screenshot visibly shows the additional Combi-bolter-only second slot as a separate group.
   - The screenshot shows this second slot unselected, while the first Combi-bolter and Havoc launcher are selected.
   - Verify the second group is enabled and can be selected independently. With Combi-bolter selected in both slots, the saved roster must retain both copies (not collapse them to one by item ID/name) and display the correct two-profile count. Reopening the roster must preserve the two selections.
   - If the button does not respond or selections do not persist, that is an app editor/serialization defect, not a missing Rhino option in the current dataset.

5. **Add the Secondary Missions reference below Stratagems.**
   - Insert a separate Secondary Missions section immediately after Stratagems in the saved-roster information area.
   - Display the 18 mission records as a read-only reference, each with expandable full instructions and scoring text; allow scrolling on iPhone/iPad.
   - No assignment, mission selection, completion checkboxes, status, progress tracking or state changes.
   - Important compatibility boundary: legacy dataset 1.7.1.0 deliberately omits the SecondaryMissions JSON property and its feature flag, because the released WarOrgan 3.1 schema strictly rejects unknown members. The earlier extended-model contract/PR #1 contains the 18 records, but the installed app must adopt that contract and implement the viewer section before this can appear. Do not smuggle the mission text into Stratagems or corrupt the old schema to imitate the requested section.

### Verification notes and limits

- Independent inspection of the exact 1.7.1.0 archive confirms one Rhino datasheet and three separate option groups, including the additional Combi-bolter-only group. ZIP integrity passes.
- The current connector's installed GitHub repositories still contain only bsdata-to-warorgan and WarOrgan.Data; no WarOrgan iOS application repository/source is available to implement native renderer/editor changes here.
- These screenshots are unit-card/editor views. They do not show the dataset status label, the complete saved-roster Army Rules area, or the new Secondary Missions section. Do not claim those results passed based on these screenshots.
- Keep the existing correct selected-wargear display unchanged. Do not issue another ZIP as a claim to fix client-only rendering. Keep the final release blocked on the remaining app acceptance items.


### Static archive cross-check against the new screenshots

The exact 1.7.1.0 ZIP was inspected again after the user supplied the four screenshots:
- Plague Marines weapon set names in JSON are exactly Ranged Weapons and Melee Weapons; neither name contains a # prefix. The visible # is therefore a client-rendered table/count-column label, not a string emitted by the converter.
- Mortarion's serialized characteristic IDs are M, T, Sv, W, LD, OC, InSv, FNP. The stored data values and IDs are present; the defect is that the client places all eight in one horizontal row instead of rendering the defensive pair on a separate line.
- Chaos Rhino's stored Wargear.Options array has exactly three groups, with the second group being a separate Combi-bolter-only choice. The screenshot confirms the second group is rendered, but unselected.
- The legacy package has no SecondaryMissions property in DataSetDefinition. This is deliberate for released-client strict-schema compatibility, not an omitted conversion oversight.


### Proposed compatible category-routing field — shared-model PR #1 update

A presentation-only contract has now been added to the extended shared-model branch:
- `Unit.CategoryOverride`: optional key selecting the one visible category for a unit.
- `DataSetFeatures.UnitCategoryOverrides`: explicit signal that the client should consume this property.
- `DataSetDefinition.CategoryKeywords`: still defines the visible category keys and their display order.

The compatible renderer must apply CategoryOverride before ordinary keyword grouping, display the unit exactly once, and retain every source game keyword. The extended Death Guard build will use:
- Mortarion, Typhus → Epic Hero.
- Chaos Spawn → Beast.
- Chaos Rhino → Dedicated Transport.
- All datasheets from the separate Chaos Knights ally roster → Allied Chaos Knights.

This is a future model/client integration contract, not an accepted fix in the installed iOS app. The 1.7.1.0 legacy package intentionally strips the new CategoryOverride member and feature flag. The installed app must adopt the extended shared model and implement the category router before a new package containing these values can be used. Do not remove Character or Vehicle keywords as a substitute.


## Latest automated verification of the extended model contract — 13 December 2026

Converter branch PR #16 now pins the extended WarOrgan.Data submodule and its full pinned-BSData integration workflow includes the new category-routing tests. On converter commit `a44250f62ba6d21912af54b7f598f977d88b753b`:
- CI run 49087446326: success.
- Full Death Guard build run 49087446315: success.
- Pinned-BSData test stage: 18 passed, 0 failed, 0 skipped.
- Full legacy build: 55 units across 3 rosters, 0 warnings, 0 errors; 55/55 MFM unit rows, 9/9 detachments, 30/30 Enhancements; structural ZIP audit passed.
- The true extended-mode integration test passed. It builds with `IncludeExtendedFeatureFlags=true`, verifies 18 Secondary Missions and the UnitCategoryOverrides feature flag, and checks all 19 Chaos Knights route to Allied Chaos Knights while Mortarion/Typhus, Spawn and Rhino route to the agreed categories.
- The companion routing test verifies the original game `Keywords` and `FactionKeywords` are unchanged.

The exact legacy-compatible output from artifact 16664873441 was independently inspected: inner ZIP 44,565 bytes, SHA-256 `27bf3be4b6ff8ba46a67e6bc775da80ab6681270060f6b03f477d775c7923d61`. It has DataSetInfo version 1.7.1.0, only the legacy feature flags, no CategoryOverride/UnitCategoryOverrides/SecondaryMissions/ArmyListLimits/Detachment.Color fields, and no orphaned Allied Chaos Knights category. Both complete Army Rule records are retained. The Rhino has exactly the three independent option groups described above.

These are converter/data contract and archive checks. They do not prove the installed iOS client has implemented category routing, secondary stats layout, the selectable-wargear # heading suppression, or the Secondary Missions viewer. Those remain native-client acceptance items. The second Rhino Combi-bolter group is present; device acceptance still requires selecting it independently and verifying the two identical selections persist after save/reopen.


## Extended ZIP round-trip verification — 13 December 2026

The pinned-BSData integration test was strengthened after the prior checkpoint. It now builds and publishes an extended-mode temporary ZIP, reopens it, and parses the serialized JSON. It passed together with the other selected pinned-source checks (18/18 passed, 0 failed, 0 skipped) on converter head `9a3ee74e18b1a876c36e15fe289aca1fdfd41530`.

The test now proves the extended output archive—not only the in-memory builder objects—contains the UnitCategoryOverrides and SecondaryMissions feature flags, 18 mission records, the Allied Chaos Knights category, all 19 CategoryOverride routes, and the Death Guard routes for Epic Hero/Beast/Dedicated Transport. The rules keywords remain unchanged.

The same commit's legacy build and schema audit passed. Its inner ZIP (version 1.7.1.0) is 44,565 bytes, SHA-256 `4a8c64d7f2f1fd1da7d47669601540566fa7daff314d86b2210b5e8f1a4d2578`; both Army Rule records are retained, and all extended fields/flags/category are omitted.

The iOS client gap remains: no connected WarOrgan app source exists in the current GitHub installation. The public Google Play listing identifies `warorgan@gmail.com` as the app support address and Luke Melvin as developer; the App Store listing also names Luke Melvin. This is a possible handoff channel for the client-only requests, not evidence that any client change has been submitted or implemented.


## Upstream app handoff channel

The connected GitHub installation still exposes only the dataset/converter and shared-model repositories, not the WarOrgan iOS application source. The public Google Play listing for War Organ identifies `warorgan@gmail.com` as the app support email and Luke Melvin as the developer:
- https://play.google.com/store/apps/details?id=com.zenchovey.warorgan
- The Apple App Store listing also identifies Luke Melvin as the War Organ developer: https://apps.apple.com/us/app/war-organ/id6737458881

The client-only requirements in this document can be handed to the app developer through the listed support address. Attach the current iOS screenshots and ask whether an iOS source/developer workflow is available for implementing and testing these renderer/editor changes. No message has been sent by this repository workflow.
