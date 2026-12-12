# WarOrgan roster UI and legality acceptance requirements

This is a hand-off checklist for the WarOrgan client. The converter repository supplies the dataset; it does not contain the iOS client source, so app-side behaviour below is not claimed as implemented by the converter.

## Scope

The current deliverable is the Death Guard database for WarOrgan 3.1. Chaos Knights are included only as allied units; do not develop separate Chaos Knights, Orks or Adeptus Custodes faction databases in this phase. Do not add Imperial Agents or Imperial Knights.

The Death Guard build exposes two allied groups:

- Chaos Knights as Dreadblades allies, with no Death Guard detachment restriction.
- Legiones Daemonica Plague Legions (including Nurglings and the other approved Nurgle daemons) only through Tallyband Summoners.

## Roster creation sections

Use exactly this section order, with no duplicate or invented sections:

1. Character
2. Battleline
3. Infantry
4. Swarm
5. Beast
6. Vehicle
7. Dedicated Transport
8. Fortification

Beast is a distinct section. Character is not a hard-coded 0/1 section: it contains the Warlord and all other Character datasheets. Apply the actual army-building rules, datasheet copy limits and Warlord requirements to the army; do not cap the Character category itself.

## Wargear and unit cards

- In roster editing, show the legal wargear choices and let the user select the permitted options.
- In the saved/finished roster view, show only the wargear actually selected for that unit. Never show unselected alternatives as if they were equipped.
- Preserve the full selected weapon profiles: Range, Attacks, Strength, AP, Damage and all weapon abilities (including Lethal Hits, Sustained Hits and other special rules).
- Main stat row order: Move, Toughness, Save, Wounds, Leadership, Objective Control.
- Put Invulnerable Save and Feel No Pain together, side-by-side, on the line directly beneath Save. Do not put either at the end of the main stat row or in a separate abilities block.
- When a unit has Feel No Pain, make it visible at the top of the unit card as requested.

## Detachments, enhancements and stratagems

- Only show detachment abilities and Enhancements belonging to detachments selected for the roster.
- Show Core Stratagems plus Stratagems belonging to selected detachments only.
- Label each detachment Stratagem with its detachment name and use the parent `Detachment.Color` (`#RRGGBB`) for highlighting; fall back to the faction theme colour only when the detachment has no colour.
- Preserve complete Stratagem timing, target, effect, restrictions, CP cost and official alternative modes.
- Add a separate expandable **Secondary Missions** item in roster view. It must list all available Secondary Missions with their complete descriptions.

## Ally legality

### Plague Legions

- The six approved Nurgle daemon datasheets are available only when Tallyband Summoners is selected.
- Do not expose them as unrestricted Death Guard units in other detachments.

### Chaos Knights — Dreadblades

- The ally group contains the 19 Chaos Knights datasheets exposed by the pinned Death Guard BSData catalogue. Knight Ruinator is included; Chaos Questoris Knight Magaera is excluded.
- If the army includes Dreadblades, allow either one TITANIC Chaos Knights model or up to three WAR DOG models. Do not allow a mixture of the two groups.
- An allied Dreadblade cannot be the army's Warlord and cannot receive an Enhancement.
- Classify the two groups using the datasheet keywords: TITANIC for the large Knights and WAR DOG for War Dogs.

## Dataset update and release behaviour

- Use Warhammer Community / Games Workshop as the primary authority for points, rules, datasheets and official updates. Use BSData for catalogue structure and Wahapedia only as a secondary cross-check.
- Keep the dataset easy to update when official sources change. On app entry, check whether a newer dataset version is available and expose a version history; do not silently replace the user's current data.
- The release deliverables are a dated, validated ZIP containing the complete Death Guard dataset and a matching Nginx deployment file.
- A successful CI run or structural ZIP audit is not proof of product readiness. Before declaring completion, verify the ZIP contents and import it into WarOrgan 3.1 on iPhone/iPad.

## Legends filtering

All 11 Death Guard datasheets marked `[Legends]` in the pinned 11th-edition BSData source are emitted to the separate `Death Guard Legends.json` roster. WarOrgan's `FactionManager.LoadRoster` loads that filename and marks those units `IsLegend`; this keeps them out of the ordinary roster while allowing the app's Legends setting to control availability.

When Legends are disabled, the client must hide them from every normal surface:

- general unit list;
- search results;
- category filters;
- roster editor;
- cached available-unit lists.

Do not put them in `Death Guard.json`. Do not delete the source records. Keep the 11-name inventory pinned in the integration test and refresh it against official Legends updates. The app-side filtering of `IsLegend` must still be verified in WarOrgan 3.1 on iOS.

## Dataset and client validation boundary

The converter currently emits the separate ally roster files and the correct faction/detachment keyword gating. However, the installed WarOrgan client analysis in [docs/07-app-behaviour.md](07-app-behaviour.md) found that custom dataset IDs do not receive the built-in army validation rules (apart from the points cap). The converter repository does not contain the iOS client source. Therefore the Dreadblades selection limits, Warlord/Enhancement prohibition, Character/Warlord legality and the other army-building checks still require client-side implementation and tests. Do not mark those legality checks complete merely because the dataset ZIP validates structurally.

## Acceptance tests

- [ ] Roster creation displays the eight sections in the exact order above; Beast remains separate.
- [ ] Character section has no arbitrary 0/1 category cap; actual army rules govern Character and Warlord legality.
- [ ] Editing shows legal wargear choices; roster view displays only selected wargear.
- [ ] Unit cards show complete selected weapon profiles and the agreed stat order.
- [ ] Unselected detachments' Enhancements, abilities and Stratagems are not visible.
- [ ] Selected detachment Stratagems show the detachment name and detachment colour; Core Stratagems remain available.
- [ ] Plague Legions are available only with Tallyband Summoners.
- [ ] Dreadblades allow one Titanic Knight OR up to three War Dogs, never both.
- [ ] Dreadblades cannot be Warlord and cannot receive Enhancements.
- [ ] Roster view has a separate expandable Secondary Missions section containing the full list and complete descriptions.
- [ ] Legends disabled hides all 11 IsLegend units from list, search, filters, editor and cached available units; enabling Legends exposes them only through the Legends setting.
- [ ] App entry checks for a newer database version and exposes version history.
- [ ] Final dated ZIP and matching Nginx file are generated only after all official data gates pass.
- [ ] ZIP imports successfully into WarOrgan 3.1 on iPhone/iPad.
