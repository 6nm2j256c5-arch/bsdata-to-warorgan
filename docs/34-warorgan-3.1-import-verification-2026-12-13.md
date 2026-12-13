# WarOrgan 3.1 client verification handoff — 2026-12-13

This note defines what the dataset can safely provide to the installed client and what must be verified by importing it. It deliberately does not claim that a dataset can rewrite native UI rendering.

## Changes retained in the dataset

- Unit statlines are serialized by characteristic ID, in the intended order M, T, Sv, W, Ld, OC, followed by optional InSv and FNP. The client must resolve IDs, not assume a fixed positional schema.
- Weapon sets are named and ordered Ranged Weapons then Melee Weapons. Empty sets are omitted. Source choices and duplicate slot references are preserved.
- Unit category keywords include the exact client-recognized values: Epic Hero, Battleline, Character, Infantry, Swarm, Beast, Vehicle, Dedicated Transport, and Fortification.
- Mortarion and Typhus carry Epic Hero; Chaos Spawn carries Beast; Chaos Rhino carries Dedicated Transport.
- Chaos Knights and Legiones Daemonica remain separate allied faction rosters, not Death Guard Character entries. Chaos Knights selection cap (one Titanic OR up to three War Dogs) still requires client-side enforcement.
- Secondary Missions contains 18 read-only reference records with descriptions and scoring text. The dataset does not define interactive mission tracking.
- Detachment colors and selected-detachment data are retained in the dataset. Rendering/highlighting and filtering still depend on client support.

## Viewer settings known from the shared model

The shared settings model exposes:
- `FilterWeaponsViewerMode` (default `true`): expected to filter unselected weapons in viewer mode.
- `FilterWeaponsEditMode` (default `false`): editor filtering is independently configurable.
- `FilterAbilities` and `FilterEnhancements` (default `true`).
- `ShowArmyRulesInViewer` (default `true`): this is a global switch, not a per-rule exclusion list.

Do not change `ShowArmyRulesInViewer` to hide only the two requested entries. The required selective hiding of exactly `Army Rule: Deadly Demise` and `Army Rule: Nurgle's Gift (aura)` is not representable as a dataset-only setting in the inspected model.

## User import/verification checklist

After importing the new dataset ZIP into WarOrgan 3.1:

1. Select the new dataset and open an existing Death Guard roster.
2. Check one unit with multiple weapon options: viewer should show only the saved selection; editor should still offer all legal choices.
3. Check Rhino: the two Combi-bolter slots must remain independently selectable.
4. Check a unit with ranged and melee profiles: Ranged Weapons appears first; no empty heading and no literal `#`.
5. Check Mortarion and Typhus under Epic Hero, Chaos Spawn under Beast, Rhino under Dedicated Transport.
6. Check Chaos Knights under Allied Chaos Knights only, not under Character.
7. Check statline order and optional InSv/FNP placement on units that actually have those values.
8. Check the Secondary Missions content is readable and informational; no completion/status tracking should be introduced by the dataset.
9. Check detachment colors and detachment-specific rules after selecting a detachment.
10. Specifically note whether the two Army Rule rows remain visible. If they do, this is a client-renderer limitation; do not hide every Army Rule to work around it.

## Acceptance boundary

Passing converter tests validates the package and serialized data only. It does not validate the installed app's renderer, settings UI, saved roster behaviour, or device layout. Those checks require importing this package into WarOrgan 3.1. No app binary or source code is modified by this repository.


## Current converter CI checkpoint

The converter workstream PR #7 head `a17a0d9cef739c15ef6c7ccb5cdfc6520db0e409` has four successful GitHub Actions runs:
- CI — 49078053724
- Death Guard focused integration — 49078053737
- BSData source integration — 49078053706
- Build Death Guard WarOrgan dataset — 49078053726

These runs validate the converter branch at that exact commit. They do not execute or validate the installed iOS/WarOrgan client. The documentation-only PR #15 has no workflow runs reported yet; it must not be described as CI-passed.
