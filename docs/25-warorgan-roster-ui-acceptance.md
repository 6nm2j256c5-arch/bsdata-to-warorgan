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


## Screenshot-driven UI change request — 2026-12-12

The following requirements were confirmed by the user from WarOrgan iOS screenshots. They are additive to the acceptance criteria above and take precedence where a layout detail is more specific.

### Roster builder: dedicated ally and transport groups

- Chaos Knights Dreadblades must not appear in the ordinary **Character** category, even though some Knight datasheets carry the Character keyword. Render them only in the dedicated **Allies: Chaos Knights** group.
- Rhino and every other datasheet with the exact **Dedicated Transport** keyword must render in the dedicated **Dedicated Transport** group, not in Vehicle or Character. This group is part of the main category order above.
- Keep the separate **Allies: Chaos Knights** group after the standard roster categories. Do not mix its units into Character, Vehicle, or other ordinary categories.
- Nurgle daemon / Plague Legions units must be absent from the selectable roster list unless the selected detachment is **Tallyband Summoners**. Switching away from that detachment must remove those units from the available list; do not merely disable their add buttons.

### Finished roster: weapon presentation

- Remove the standalone weapon heading rows currently prefixed with **#**. Those are grouping artifacts and must not be visible in the finished roster.
- Replace them with exactly two presentation groups: **Ranged Weapons** and **Melee Weapons**.
- Classify each selected weapon by its actual profile type/range: ranged profiles (including pistols, rapid-fire, torrent, etc.) go under Ranged Weapons; melee profiles go under Melee Weapons. Do not classify by the name of the wargear option alone.
- In finished roster view, render only the weapon profiles actually equipped after applying the selected wargear/options and model composition. Omit unselected options entirely: no headings, empty rows, or profile rows for unequipped Bolt Pistols, Plasma Pistols, Blight Launchers, Meltaguns, Plague Belchers, etc.
- Preserve full profile columns and weapon abilities for every selected weapon. A weapon option that has no profile for the current unit must not create an empty profile heading.


### Mixed firing-mode regression case

A source WeaponSet can contain profiles with different Range types. The pinned Chaos Cerastus Knight Atrapos datasheet has one **Atrapos lascutter** set containing both a Melee low-intensity profile and a 24" high-intensity profile. The client must classify individual weapon profiles by each profile's actual Range value, not assign the whole WeaponSet to one visual section. The ranged high-intensity profile belongs under **Ranged Weapons** and the low-intensity profile under **Melee Weapons**. Keep this as a client regression case.

### Unit stat layout

- Main stat line order is **M, T, SV, W, LD, OC** (W immediately follows SV).
- Place **Invulnerable Save** and **Feel No Pain** on the secondary line directly beneath the SV column, not in the main stat line and not after OC.
- If either value is absent, do not invent a value; retain the compact alignment for the value that exists.
- Preserve the existing requirement that FNP is prominent at the top of the unit card where that card layout uses a header callout.

### Required screenshot acceptance cases

- [ ] A Chaos Knight Character-keyword datasheet appears only in **Allies: Chaos Knights**, never in Character.
- [ ] Chaos Knights group is separate and visible below the standard categories.
- [ ] Rhino appears under **Dedicated Transport**, not Vehicle.
- [ ] Nurgle daemon allies are absent for every detachment except Tallyband Summoners and become available when it is selected.
- [ ] Finished roster has only **Ranged Weapons** and **Melee Weapons** group headings; no # headings remain.
- [ ] A selected pistol/ranged profile appears under Ranged Weapons; a selected melee profile appears under Melee Weapons.
- [ ] Unequipped weapon options and their profile headings are completely absent from finished roster view.
- [ ] Main stat row reads M, T, SV, W, LD, OC; Invulnerable Save and FNP sit on the line beneath SV.

## Implementation boundary

These screenshot-driven changes are client UI behaviour, not converter-only data transformations. The installed repositories available for this project are bsdata-to-warorgan (dataset converter) and WarOrgan.Data (shared model); neither contains the WarOrgan iOS client UI source. Therefore this document records the exact implementation contract and test cases, but a converter commit cannot honestly claim these visual changes are implemented. The client repository/source must be made available before modifying the actual screens. Dataset-side ally and keyword data can be audited independently, but must not be used to fake completion of the UI requirements.


### Finished roster: Secondary Missions entry

- The finished/saved roster view must contain a distinct, visible row or menu entry named **Secondary Missions**. It must not be hidden only inside roster editing, the main menu, or an external reference.
- Selecting/expanding **Secondary Missions** opens an in-app section listing all Secondary Missions available for the active mission deck, with each mission's complete description and any relevant conditions/instructions.
- The section must be usable on iPhone/iPad: long content scrolls within the page, and individual mission descriptions can be expanded/collapsed without losing the roster.
- The entry must remain visible when viewing an already completed/saved roster, including when the roster has no currently selected secondary mission.
- Do not populate the section with guessed, abbreviated, or outdated card text. Only display verified text for the active deck; if the full current deck text is unavailable, preserve the UI entry and show a clear unavailable-data state rather than silently omitting the section.

Additional acceptance cases:
- [ ] Opening a saved/finished roster shows a separate **Secondary Missions** entry.
- [ ] Tapping it opens the mission list in the same app; the list and full descriptions are scrollable on iPhone/iPad.
- [ ] The entry is present even when no secondary mission is selected for the roster.
- [ ] Mission text is tied to the active deck/version and is not fabricated or silently taken from an older deck.


## On-device screenshot review — 2026-12-12 (still failing acceptance)

The user imported the generated database into WarOrgan on iOS and supplied three screenshots (Defiler, Plague Marines, Lord of Contagion). The following failures are confirmed in the actual app output and must remain unchecked until fixed and re-tested:

- Finished-roster weapon headings still render with a literal `#` prefix.
- Unequipped weapon options remain visible as empty or misleading headings (for example Heavy missile launcher on the shown Defiler card); selected wargear is not being used to filter finished-roster weapon presentation.
- Ranged and melee weapons are interleaved rather than presented in two distinct groups, with Ranged Weapons first.
- Invulnerable Save remains in the main stat row and is ordered before ordinary Save; it is not shown beneath SV.
- The requested FNP secondary-line placement is not demonstrated as correct in the supplied screenshots.
- Chaos Rhino is still not rendered in the Dedicated Transport section.
- Chaos Knights datasheets with Character keyword still appear under Character instead of only in Allies: Chaos Knights.

Do not mark these acceptance cases complete from a converter ZIP audit. The current repository does not include the WarOrgan iOS UI source, so the actual fixes for the literal heading marker, selected-wargear filtering, stat-cell layout and client category rendering require the iOS app repository/source.

Converter-side follow-up can improve source ordering and prevent genuinely empty profile sets, but cannot by itself prove the saved-roster UI behaviour. The current acceptance checklist remains open.


Implementation-level rendering contract: see docs/26-warorgan-ios-rendering-contract-2026-12-12.md. It records the verified shared-model fields and the exact client rules for selected-wargear filtering, ranged/melee grouping, stat placement, Dedicated Transport, and Allies: Chaos Knights. All screenshot acceptance cases remain open until validated in an updated iOS app.


### Explicit Chaos Knights category override — user reconfirmation, 2026-12-12

- Every datasheet whose source is the **Chaos Knights allied roster** must be routed to **Allies: Chaos Knights** before evaluating datasheet role keywords.
- This override applies to **all 19 allied Chaos Knights datasheets**, including every datasheet carrying the `Character` keyword. None of those units may appear in the Death Guard **Character** category or be duplicated in any ordinary Death Guard category.
- Do not use the `Character` keyword to decide the display section for an allied Chaos Knight. Determine ownership from the ally-roster/faction provenance first; only use role keywords to categorise units inside their owning faction/roster.
- The dedicated **Allies: Chaos Knights** section is the sole selectable/display location for these 19 units. Their Character keyword and datasheet rules remain intact for rules purposes; only the UI category is overridden.

Additional acceptance cases:
- [ ] Iterate all 19 Chaos Knights ally datasheets: every one appears exactly once in **Allies: Chaos Knights**.
- [ ] Zero Chaos Knights ally datasheets appear in Death Guard **Character**, including all Character-keyword Knight datasheets.
- [ ] Category routing uses ally/faction provenance before `Character` keyword classification.


### Final roster category order and Epic Hero placement — user screenshot, 2026-12-12

The main roster category accordion must use this exact order and these labels:

1. `Epic Hero`
2. `Character`
3. `Battleline`
4. `Infantry`
5. `Swarm`
6. `Beast`
7. `Vehicle`
8. `Dedicated Transport`
9. `Fortification`
10. `Allies: Chaos Knights`

Category routing requirements:
- **Mortarion** and **Typhus** must be listed under `Epic Hero`.
- They must not also be listed under `Character`; `Epic Hero` is a distinct top-level category, not a subcategory or visual alias for `Character`.
- Preserve the source datasheet keywords/rules. The UI category takes precedence for display and must avoid duplicate entries.
- Keep `Allies: Chaos Knights` as its own final top-level section. All 19 Chaos Knights ally datasheets, including those with the `Character` keyword, belong only there.
- `Beast` remains a separate top-level category.

Additional acceptance cases:
- [ ] The roster screen displays all ten sections in the exact order above.
- [ ] Mortarion appears exactly once in `Epic Hero` and zero times in `Character`.
- [ ] Typhus appears exactly once in `Epic Hero` and zero times in `Character`.
- [ ] Epic Hero classification is evaluated before ordinary Character grouping.
- [ ] The existing Beast and Dedicated Transport sections remain distinct and in the specified positions.


### User-confirmed unit category assignments — Beast and Dedicated Transport, 2026-12-12

- **Chaos Spawn** belong in the top-level `Beast` category.
- **Chaos Rhino** belongs in the top-level `Dedicated Transport` category.
- These are display/category assignments; preserve the source datasheet keywords and rules. Each unit must appear once in the correct category and must not be duplicated in another category.

Additional acceptance cases:
- [ ] Chaos Spawn appears under `Beast` and nowhere else.
- [ ] Chaos Rhino appears under `Dedicated Transport` and nowhere else.
