> **Update 13 December 2026 — Army Rules:** A converter-level candidate now omits the dataset's optional `DataSetFeatures.ArmyRules` flag while retaining the two full Death Guard Army Rule records. Because these are the only top-level Army Rules in the current Death Guard dataset, this may satisfy the current hide-two-rows requirement without a client change. It remains pending iOS 3.1 device confirmation. The per-entry visibility request below is still a possible future model enhancement, not a blocker for this specific dataset if the feature-gate test succeeds.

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
