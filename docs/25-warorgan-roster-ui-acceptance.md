# WarOrgan roster UI and legality acceptance requirements

This is a hand-off checklist for the WarOrgan client. The converter repository supplies the dataset; it does not contain the iOS client source, so app-side behaviour below is not claimed as implemented by the converter.

## Scope

The current deliverable is the Death Guard database for WarOrgan 3.1. Chaos Knights are included only as allied units; do not develop separate Chaos Knights, Orks or Adeptus Custodes faction databases in this phase. Do not add Imperial Agents or Imperial Knights.

The Death Guard build exposes two allied groups:

- Chaos Knights as Dreadblades allies, with no Death Guard detachment restriction.
- Legiones Daemonica Plague Legions (including Nurglings and the other approved Nurgle daemons) only through Tallyband Summoners.

## Roster creation sections

Use exactly this section order, with no duplicate or invented sections:

1. Epic Hero
2. Character
3. Battleline
4. Infantry
5. Swarm
6. Beast
7. Vehicle
8. Dedicated Transport
9. Fortification
10. Allied Chaos Knights (separate allied group after the standard categories)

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
- Add a separate **Secondary Missions** item in the saved-roster view as a read-only reference. It lists the available missions and lets the player open a full description of what to do and how scoring works; no assignment or progress tracking.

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

## Legends exclusion

Every datasheet marked `[Legends]` in the upstream catalogue is excluded completely from generated WarOrgan data. Do not emit a separate Legends roster, JSON file, category, toggle, or selectable entry. Do not include Legends units in counts, ally lists, army composition, or validation totals. Preserve the upstream source records unchanged; filtering applies only to generated WarOrgan data.

Acceptance:
- No generated roster filename contains `Legends`.
- No generated roster contains a unit whose datasheet name ends with `[Legends]`.
- Build reports and validation counts exclude those records.
- There is no Legends enable/disable control or Legends-specific roster surface.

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
- [ ] Saved-roster view has a read-only Secondary Missions reference with the mission list and complete descriptions; no completion, status, assignment or progress controls.
- [ ] No Legends datasheets, output files, categories, selectable entries or Legends-specific controls are present.
- [ ] App entry checks for a newer database version and exposes version history.
- [ ] Final dated ZIP and matching Nginx file are generated only after all official data gates pass.
- [ ] ZIP imports successfully into WarOrgan 3.1 on iPhone/iPad.


## Screenshot-driven UI change request — 2026-12-12

The following requirements were confirmed by the user from WarOrgan iOS screenshots. They are additive to the acceptance criteria above and take precedence where a layout detail is more specific.

### Roster builder: dedicated ally and transport groups

- Chaos Knights Dreadblades must not appear in the ordinary **Character** category, even though some Knight datasheets carry the Character keyword. Render them only in the dedicated **Allied Chaos Knights** group.
- Rhino and every other datasheet with the exact **Dedicated Transport** keyword must render in the dedicated **Dedicated Transport** group, not in Vehicle or Character. This group is part of the main category order above.
- Keep the separate **Allied Chaos Knights** group after the standard roster categories. Do not mix its units into Character, Vehicle, or other ordinary categories.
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

- [ ] A Chaos Knight Character-keyword datasheet appears only in **Allied Chaos Knights**, never in Character.
- [ ] Chaos Knights group is separate and visible below the standard categories.
- [ ] Rhino appears under **Dedicated Transport**, not Vehicle.
- [ ] Nurgle daemon allies are absent for every detachment except Tallyband Summoners and become available when it is selected.
- [ ] Finished roster has only **Ranged Weapons** and **Melee Weapons** group headings; no # headings remain.
- [ ] A selected pistol/ranged profile appears under Ranged Weapons; a selected melee profile appears under Melee Weapons.
- [ ] Unequipped weapon options and their profile headings are completely absent from finished roster view.
- [ ] Main stat row reads M, T, SV, W, LD, OC; Invulnerable Save and FNP sit on the line beneath SV.

## Implementation boundary

These screenshot-driven changes are client UI behaviour, not converter-only data transformations. The installed repositories available for this project are bsdata-to-warorgan (dataset converter) and WarOrgan.Data (shared model); neither contains the WarOrgan iOS client UI source. Therefore this document records the exact implementation contract and test cases, but a converter commit cannot honestly claim these visual changes are implemented. The client repository/source must be made available before modifying the actual screens. Dataset-side ally and keyword data can be audited independently, but must not be used to fake completion of the UI requirements.


### Finished roster: informational Secondary Missions reference

- The finished/saved roster view must contain a distinct, visible row or menu entry named **Secondary Missions**. It must not be hidden only inside roster editing, the main menu, or an external reference.
- Opening **Secondary Missions** displays an informational list of available Secondary Missions. Selecting a mission reveals its complete description, what the player must do, and its scoring conditions.
- The section must be usable on iPhone/iPad: long content scrolls within the page, and individual mission descriptions can be expanded/collapsed without losing the roster.
- This is a read-only reference: no completion checkboxes, status indicators, progress tracking, mission assignment to the roster, or saved game-state changes. The entry remains visible when viewing any saved roster.
- Do not populate the section with guessed, abbreviated, or outdated card text. Only display verified text for the active deck; if the full current deck text is unavailable, preserve the UI entry and show a clear unavailable-data state rather than silently omitting the section.

Additional acceptance cases:
- [ ] Opening a saved/finished roster shows a separate **Secondary Missions** entry.
- [ ] Tapping it opens the mission list in the same app; the list and full descriptions are scrollable on iPhone/iPad.
- [ ] The section is read-only and has no completion, status, progress, assignment, or game-state controls.
- [ ] Mission text is tied to the active deck/version and is not fabricated or silently taken from an older deck.


## On-device screenshot review — 2026-12-12 (still failing acceptance)

The user imported the generated database into WarOrgan on iOS and supplied three screenshots (Defiler, Plague Marines, Lord of Contagion). The following failures are confirmed in the actual app output and must remain unchecked until fixed and re-tested:

- Finished-roster weapon headings still render with a literal `#` prefix.
- Unequipped weapon options remain visible as empty or misleading headings (for example Heavy missile launcher on the shown Defiler card); selected wargear is not being used to filter finished-roster weapon presentation.
- Ranged and melee weapons are interleaved rather than presented in two distinct groups, with Ranged Weapons first.
- Invulnerable Save remains in the main stat row and is ordered before ordinary Save; it is not shown beneath SV.
- The requested FNP secondary-line placement is not demonstrated as correct in the supplied screenshots.
- Chaos Rhino is still not rendered in the Dedicated Transport section.
- Chaos Knights datasheets with Character keyword still appear under Character instead of only in Allied Chaos Knights.

Do not mark these acceptance cases complete from a converter ZIP audit. The current repository does not include the WarOrgan iOS UI source, so the actual fixes for the literal heading marker, selected-wargear filtering, stat-cell layout and client category rendering require the iOS app repository/source.

Converter-side follow-up can improve source ordering and prevent genuinely empty profile sets, but cannot by itself prove the saved-roster UI behaviour. The current acceptance checklist remains open.


Implementation-level rendering contract: see docs/26-warorgan-ios-rendering-contract-2026-12-12.md. It records the verified shared-model fields and the exact client rules for selected-wargear filtering, ranged/melee grouping, stat placement, Dedicated Transport, and Allied Chaos Knights. All screenshot acceptance cases remain open until validated in an updated iOS app.


### Explicit Chaos Knights category override — user reconfirmation, 2026-12-12

- Every datasheet whose source is the **Chaos Knights allied roster** must be routed to **Allied Chaos Knights** before evaluating datasheet role keywords.
- This override applies to **all 19 allied Chaos Knights datasheets**, including every datasheet carrying the `Character` keyword. None of those units may appear in the Death Guard **Character** category or be duplicated in any ordinary Death Guard category.
- Do not use the `Character` keyword to decide the display section for an allied Chaos Knight. Determine ownership from the ally-roster/faction provenance first; only use role keywords to categorise units inside their owning faction/roster.
- The dedicated **Allied Chaos Knights** section is the sole selectable/display location for these 19 units. Their Character keyword and datasheet rules remain intact for rules purposes; only the UI category is overridden.

Additional acceptance cases:
- [ ] Iterate all 19 Chaos Knights ally datasheets: every one appears exactly once in **Allied Chaos Knights**.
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
10. `Allied Chaos Knights`

Category routing requirements:
- **Mortarion** and **Typhus** must be listed under `Epic Hero`.
- They must not also be listed under `Character`; `Epic Hero` is a distinct top-level category, not a subcategory or visual alias for `Character`.
- Preserve the source datasheet keywords/rules. The UI category takes precedence for display and must avoid duplicate entries.
- Keep `Allied Chaos Knights` as its own final top-level section. All 19 Chaos Knights ally datasheets, including those with the `Character` keyword, belong only there.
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



## On-device import verification — second screenshot set, 12 December 2026

The user successfully imported dataset `1.7.0.0` into WarOrgan 3.1 on iOS and supplied a new screenshot set. These are direct observations from the installed app, not converter-side simulations.

### Confirmed working

- The dataset imports successfully; the app opens the roster builder.
- A 2000-point roster can be created.
- The roster builder renders the Epic Hero, Character, Battleline, Infantry, Beast, Vehicle and Fortification accordions, plus an **Allies: Legiones Daemonica** accordion.
- Defiler can be added to the roster.
- The shown Defiler base cost is 300 points. The selected loadout has two Heavy Reaper Autocannons; the saved roster shows the selected option as 30 points and the total as 330. The displayed arithmetic is internally consistent: 300 + 30 = 330.

### Confirmed failures / regressions

1. **Chaos Knights are not isolated into their own ally section.** Chaos Acastus Knight Asterius, Porphyrion and Chaos Cerastus Knight entries appear in the ordinary **Character** list. Chaos Knight vehicles also appear under the ordinary **Vehicle** list (the screenshots show Chaos Land Raider, Chaos Predator Annihilator/Destructor). The dedicated **Allied Chaos Knights** accordion is absent. This is consistent with the client exposing cached ally candidates from the primary JSON as ordinary Death Guard entries instead of resolving ally provenance and the `IsIncludedInPrimaryRoster: false` contract.
2. **Dedicated Transport is absent as a top-level category.** The Chaos Rhino appears in **Vehicle** at 85 points. Its dataset record has the exact `Dedicated Transport` keyword, and `DataSetDefinition.CategoryKeywords` includes that category. This is a client category-routing/rendering failure, not a missing keyword in the JSON.
3. **Defiler finished-roster weapon presentation remains incorrect.** The unit detail screen shows literal `#` rows for weapon-set headings, including unselected/empty alternatives such as Heavy missile launcher, Hades lascannon, Ectoplasma destructor, Heavy baleflamer, Magma cutter and Electroscourge. The selected profiles visible for this loadout are two Heavy Reaper Autocannons, Hades Battle Cannon, Excruciator Cannon and Shearing Claws (strike and sweep). The saved roster summary correctly shows the two Heavy Reaper Autocannons and +30 points, but the detail card still leaks empty/unselected headings.
4. **Ranged/melee separation is not implemented.** The Defiler card displays the weapon sets in source grouping order, not as the required two sections with Ranged Weapons first and Melee Weapons second.
5. **Stat layout remains incorrect.** Defiler's main stat row is displayed as M, T, SV, W, LD, OC, INSV. Invulnerable Save is still on the main row instead of a secondary line beneath SV. This screenshot has no FNP value for Defiler, so it does not validate the FNP placement requirement.
6. **Category routing must preserve explicit overrides.** Epic Hero is present as a category but this screenshot set does not expand it, so it does not prove Mortarion/Typhus placement. Beast is present, but Chaos Spawn was not expanded; its exact placement is not yet verified by this screenshot set.
7. **Secondary Missions is not shown in these screenshots.** Its presence and read-only behaviour remain unverified on-device.

### Source payload cross-check against the screenshots

The exact imported 1.7.0.0 JSON was inspected:
- Chaos Rhino has `Vehicle`, `Transport` and `Dedicated Transport` keywords; `Dedicated Transport` is also in `DataSetDefinition.CategoryKeywords`.
- Chaos Knights units retain `FactionKeywords: ["Chaos Knights"]`. The Death Guard faction ally descriptor identifies Chaos Knights with `IsIncludedInPrimaryRoster: false` and an explicit 19-unit allowlist.
- The Death Guard primary JSON intentionally contains cached Chaos Knights candidates, while `Chaos Knights.json` is the separate ally roster alias. The app must use faction/ally provenance to keep these units out of ordinary Death Guard categories.
- Defiler weapon groups and profiles exist in the JSON; the visible empty `#` rows are not evidence of missing source profiles. They are a client rendering/filtering issue.
- Defiler's source statline includes an Invulnerable Save value; the client is placing it in the wrong row.

### Required next client test

Repeat the exact same screens after the client is updated:
- Chaos Knights appears only under a distinct **Allied Chaos Knights** group, with no Knight duplicates under Character or Vehicle.
- Chaos Rhino appears only under **Dedicated Transport**.
- Defiler shows only equipped profiles, no `#` markers or empty weapon headings, and two groups: **Ranged Weapons** then **Melee Weapons**.
- Defiler main stats are M, T, SV, W, LD, OC; InSv is directly below SV. For a unit with FNP (e.g. Lord of Contagion), FNP is shown on that same secondary line.
- Open a saved roster and confirm a separate read-only **Secondary Missions** entry with all 18 missions and complete descriptions; no tracking controls.

These issues remain client-side acceptance blockers. The converter repository and shared-model repository do not contain the WarOrgan iOS UI source, so no client fix is claimed here.


## Converter-side regression correction — 13 December 2026

The next dataset build now addresses two issues that can be corrected without changing the iOS app:

1. **Non-primary ally isolation:** explicitly imported allies with `IsIncludedInPrimaryRoster: false` are moved out of the primary faction roster after MFM pricing is applied and are emitted only through their dedicated ally roster JSON alias. The Death Guard primary roster therefore no longer contains the 19 Chaos Knights or the six Legiones Daemonica units. Their faction keywords and rules are preserved in the ally roster. This removes the source of the observed Knight/Daemon leakage into Death Guard Character/Vehicle categories, provided the app resolves the ally roster alias correctly.
2. **Dedicated Transport display routing:** the serialized top-level category order remains exactly as confirmed by the user (`Vehicle` before `Dedicated Transport`). The client must explicitly prioritize the exact `Dedicated Transport` keyword over the broader `Vehicle` keyword for the Rhino; relying on category-array order is insufficient.

Regression test `Explicit_non_primary_ally_units_are_moved_to_registered_ally_roster` now asserts the ally datasheet is absent from the primary roster and present exactly once in the separate ally roster.

These are converter/data-shape fixes, not a claim that the iOS rendering defects are all solved. The next on-device import must verify:
- [ ] None of the 19 Chaos Knights appear under Death Guard Character/Vehicle.
- [ ] All 19 appear under Allied Chaos Knights.
- [ ] Chaos Rhino appears under Dedicated Transport, not Vehicle.
- [ ] No allowed ally unit was lost from its ally selection.
- [ ] Existing roster editing and point totals still work.

Weapon heading cleanup, selected-wargear filtering, Ranged/Melee grouping and stat-cell placement still require iOS client code.


### Duplicate identical wargear selections — Chaos Rhino regression, 2026-12-13

The generated Death Guard datasheet for **Chaos Rhino** contains two independent wargear choice groups:

- Slot 1: choose either **Combi-bolter** or **Combi-weapon**.
- Slot 2: choose **Combi-bolter**.

Therefore the legal combined loadout **two Combi-bolters** must be selectable and preserved. The editor must not deduplicate identical weapon names across independent option slots, enforce a global “one copy per weapon name” rule, or treat the two slots as mutually exclusive with each other. Selection identity must preserve the option/slot being filled, even when both selected item IDs resolve to the same weapon profile.

The same general rule applies to any datasheet with repeated identical choices in distinct slots. An audit of the current generated files also found repeated option names across independent choice groups on Helbrute, Blightlord Terminators, Defiler and Knight Despoiler; those cases should be handled by slot identity rather than name-based deduplication.

Acceptance tests:
- [ ] Chaos Rhino allows Combi-bolter in slot 1 and Combi-bolter in slot 2 simultaneously.
- [ ] Chaos Rhino allows Combi-weapon in slot 1 while retaining the fixed Combi-bolter choice in slot 2.
- [ ] Chaos Rhino does not offer Combi-weapon in slot 2.
- [ ] The saved roster preserves both Combi-bolter selections and renders the selected profile correctly without dropping one as a duplicate.
- [ ] Other repeated choices in independent slots are not incorrectly collapsed by weapon-name deduplication.

This is a client-side selection/rendering acceptance case. The converter JSON already represents the two Rhino slots separately; no converter-side data rewrite should be used to conceal a client-side deduplication defect.


## Explicit roster category precedence — reconciled with converter output

The category order above is authoritative and matches the current converter's `CategoryOrder`:
`Epic Hero → Character → Battleline → Infantry → Swarm → Beast → Vehicle → Dedicated Transport → Fortification → Allied Chaos Knights`.

Routing precedence is not the same as keyword order: allied-roster provenance is evaluated first for Chaos Knights; otherwise Epic Hero takes precedence over Character; otherwise exact Dedicated Transport takes precedence over Vehicle. Preserve all original datasheet keywords while rendering each unit once only. Chaos Rhino remains in Dedicated Transport even though it also has Vehicle. Mortarion and Typhus remain in Epic Hero, not Character.

## Official mission-deck errata/FAQ cross-check — 2026-12-13

The current official Warhammer Event Companion v1.4 is an additional authoritative source for the Chapter Approved Mission Deck 2026-27. It includes mission-specific clarifications that are not present in the base Wahapedia mission-card text:

- **Plunder:** the phrase “not within your territory” refers to the terrain area, not the unit.
- **Beacon:** if the selected Beacon unit is destroyed before the mission is achieved, a replacement unit cannot be selected.

Official source: https://assets.warhammer-community.com/eng_09-12_warhammer40k_event_companion-nhuujbdwr1-bkjc4crzf4.pdf (Chapter Approved Mission Deck Errata and FAQs, page 4).

The dataset currently contains all 18 mission cards and their base descriptions/scoring with 2026-27 provenance, but the mission model has no dedicated FAQ/rules-note field. These two official clarifications are therefore a tracked data-model/content gap; do not claim the mission reference is fully reconciled with current official event FAQs until they can be represented in the shared model and displayed in the read-only reference. This does not add gameplay tracking or state.


### Secondary Mission official FAQ note presentation

- [ ] Render each `RuleNotes` entry within the corresponding expanded mission detail, after the base card description/scoring. Clearly label it as an official FAQ/erratum note and display its source version/date; preserve the distinction between event-only clarifications and generally applicable card text.
- [ ] Keep FAQ notes informational and read-only. They must not add mission completion, selection, progress, scoring input, or roster/game-state controls.
- [ ] If a client encounters a dataset with no `RuleNotes` property, render the mission normally; absence of notes must remain backward-compatible.
- [ ] If a note has an unavailable source URL or empty text, do not fabricate replacement text. Surface only valid note content and retain the base mission card.

The shared model now includes `SecondaryMission.RuleNotes` and `SecondaryMissionRuleNote`. The Death Guard mission deck populates official Warhammer Event Companion v1.4 clarifications for Plunder and Beacon. These fields are present in the successful 1.7.0.0 dataset build, but actual on-device rendering remains unverified until the iOS client source is available.


### Finished roster: hide faction Army Rule rows — user screenshot, 2026-12-13

The finished/saved roster viewer must not display the two faction Army Rule rows shown above the detachment/disposition sections:
- `Army Rule: Deadly Demise`
- `Army Rule: Nurgle's Gift (aura)`

This is a presentation-only exclusion. Do not delete the Army Rule definitions from the dataset or alter their rules text; they may remain available in the underlying rules data and other appropriate reference surfaces. Hide these rows in the finished-roster viewer so the roster begins with the detachment/disposition information, without the two Army Rule accordions.

Acceptance:
- [ ] Neither `Army Rule: Deadly Demise` nor `Army Rule: Nurgle's Gift (aura)` is displayed in the finished/saved roster view.
- [ ] No duplicate/empty Army Rule row is left behind after hiding them.
- [ ] The underlying Army Rule data remains intact; this is not a dataset deletion.
- [ ] Detachment, disposition and Stratagem sections remain visible and unchanged.

Implementation note: the shared `WarOrgan.Model.Settings.Settings` model currently exposes `ShowArmyRulesInViewer` (default `true`). Verify how the installed client applies this preference. If disabling that existing viewer setting hides exactly these rows without affecting other required content, use the existing mechanism; otherwise implement a roster-view-specific exclusion. Do not change the default for all factions/datasets without confirming the app-wide impact.

- [ ] On current WarOrgan 3.1 / 1.3.1.0, verify that custom dataset ID `40K 11th Death Guard` still activates the generic army-validation rules and `ArmyListLimits`: copy limits, Epic Hero uniqueness, enhancement limits/uniqueness, Warlord/leader legality and ally restrictions. Do not rely solely on the older Windows 1.3.0 reverse-engineering notes; do not switch to a built-in dataset ID without checking unrelated faction-specific validation side effects.

## Latest iOS screenshot confirmation — selectable-wargear marker and stat sub-row, 13 December 2026

The user reviewed the current wargear presentation and approved it. Keep the existing wargear layout and profile display unchanged except for the single marker correction below.

### Roster builder: remove the `#` weapon-count column heading only on units with selectable wargear

- In the roster-builder weapon table, hide the visible `#` header/marker for units that expose selectable/configurable wargear.
- This is a header-only correction: preserve the numeric weapon counts in the rows (for example, model/weapon quantities), all weapon profiles, options, costs, ordering and the approved wargear presentation.
- Units whose wargear is fixed/inherent and which do not offer a wargear choice already display correctly; do not change their appearance.
- Do not remove or rewrite legitimate characters in datasheet names, weapon names, stable IDs or game data to hide this UI header.
- Keep this requirement separate from the finished-roster weapon grouping/filtering acceptance cases above: it concerns the `#` count-column heading in the roster-builder selection flow, not the finished-roster Ranged/Melee headings.

Acceptance:
- [ ] A unit with selectable wargear has no visible `#` weapon-count column heading in the roster-builder.
- [ ] Numeric weapon counts remain visible and correct.
- [ ] A unit with fixed/inherent wargear retains its already-correct appearance.
- [ ] All wargear choices, ordering, costs and approved weapon presentation remain unchanged.

### Unit card: confirm Invulnerable Save and Feel No Pain placement

- Main stat row remains `M, T, Sv, W, LD, OC`.
- `InSv` and `FNP`, when present, appear on the secondary line directly beneath the ordinary `Sv` value.
- Do not place either defensive value after `OC`, in the primary row, or in a separate abilities section. Do not invent missing values.
- Preserve the existing prominent FNP callout at the top of the card where that established layout supports it.

Acceptance:
- [ ] Lord of Contagion (Invulnerable Save, no FNP) shows InSv below Sv.
- [ ] Poxwalkers (FNP, no Invulnerable Save) show FNP below Sv.
- [ ] Mortarion (both values) shows InSv and FNP on the defensive sub-row beneath Sv.
- [ ] The primary row remains `M, T, Sv, W, LD, OC`.

Implementation boundary:
The converter already serializes the primary characteristics followed by `InSv` and `FNP`; the 13 December static audit checked all 55 datasheets and found no primary-order failures. The shared model stores characteristics as generic ID/value pairs and does not define the visual marker or stat-cell layout. Therefore these remaining changes must be implemented and visually verified in the iOS client; do not claim them complete from a converter build or ZIP audit.

## Official Death Guard stratagem-source coverage cross-check — 13 December 2026

The generated 1.7.1.0 build report records 10 Core Stratagems and 45 Detachment Stratagems. Its provenance summary marks 19 records as official-verified and 36 as secondary-verified; the roster reconciliation also says the stratagem rules text is supplied by the external Wahapedia cache, not by the Munitorum Field Manual override.

A fresh check of the current public Games Workshop source found:

- The official Death Guard Faction Pack **version 1.4**, legal for matched play from **9 December 2026**, is the latest public pack linked from the Warhammer Community rules/downloads area checked for this build.
- Its contents list only three additional detachment sections: **Contagion Engines**, **Flyblown Host**, and **Paragons of Putrescence**, plus the Defiler datasheet and rules updates.
- The three pack detachments each publish three Stratagems (nine total): Fresh Vectors, Bloodrust Deluge, Soulrot Flux; Nauseating Paroxysms, Droning Horror, Eye of the Swarm; Territorial Infection, Agravus Spasms, Simultaneous Contamination.
- The other six detachment groups in the current dataset (Virulent Vectorium, Shamblerot Vectorium, Death Lord's Chosen, Mortarion's Hammer, Champions of Contagion, and Tallyband Summoners) each contain six Stratagems in the generated data. Their full text is not present in the public Faction Pack v1.4 inspected here; the current converter overlay therefore continues to classify these records as secondary-source verified unless independently checked against the official Codex source.

Primary source references:
- [Games Workshop: Death Guard Faction Pack v1.4 (9 December 2026)](https://assets.warhammer-community.com/eng_09-12_warhammer_40000_faction_pack_death_guard-htbogv6ded-qlv3ptlitn.pdf)
- [Warhammer Community: The Warhammer 40,000 Balance Update (9 December 2026)](https://www.warhammer-community.com/en-gb/articles/hinyh1uu/update-to-the-warhammer-40000-rules-site/)

Source-quality decision:
- Keep the 19 officially verified records distinguished from the 36 secondary-verified records in provenance.
- Do not silently relabel the 36 Wahapedia-cache records as official or claim that all 55 Stratagem records have been independently confirmed against primary Codex text.
- The current public Faction Pack confirms the latest three additional detachments and their nine Stratagems, but it does not replace the Codex as the primary source for the six older detachment groups.
- No email or support request is part of this workstream.

This is a provenance audit only; it does not change any Stratagem text, CP cost, detachment assignment or the already validated 10 Core / 45 Detachment record counts.

## Independent re-audit of exact 1.7.1.0 legacy artifact — 13 December 2026

Re-downloaded and inspected Actions artifact `16665153013` (`40K-11th-Death-Guard-build-1.7.1.0`, SHA-256 `8d7b87d9e5325510c56c0354190f4cf8c78f73d5d9f1f77287694562c987133c`). The outer archive and both byte-identical embedded dataset ZIPs pass CRC/integrity checks. Both embedded ZIPs have SHA-256 `4a8c64d7f2f1fd1da7d47669601540566fa7daff314d86b2210b5e8f1a4d2578`.

Direct JSON inspection confirms:
- Three separate roster files: Death Guard 30 units, Chaos Knights 19, Legiones Daemonica 6 (55 total).
- No Legends unit records and no `[Legends]` names in the three roster files.
- All weapon groups are named only `Ranged Weapons` or `Melee Weapons`; ranged precedes melee where both exist. No empty weapon groups were found.
- The 30 Death Guard units contain 131 weapon profiles, consistent with the structural audit.
- Statline records retain the data sequence `M, T, Sv, W, LD, OC`, followed by optional `InSv` and `FNP`. Across all three rosters, the current artifact contains 39 units with InSv values and two Death Guard units with FNP values.
- No `#` character is present in any unit display name or unit ID. The visible `#` issue is therefore a client table-header/rendering issue, not a bad unit name in the dataset.

Important exact legacy-mode omissions (verified from `DataSetDefinition.json` and all roster JSON files):
- `Features` is `Detachments, Stratagems, Enhancements, Dispositions`.
- `SecondaryMissions` is absent (zero missions serialized).
- `ArmyListLimits`, `Detachment.Color`, `Unit.CategoryOverride` and the `UnitCategoryOverrides` feature are absent.
- `CategoryKeywords` includes the nine ordinary categories in the requested order through `Fortification`, but does not include `Allied Chaos Knights`.
- Army Rule records remain in roster data; the optional ArmyRules viewer feature flag is disabled.

Interpretation:
- The legacy ZIP is structurally valid and preserves the verified 3-roster / weapon-group / datasheet data, but it does not deliver the read-only Secondary Missions data, Poxwalker list limits, detachment accent colours or explicit category routing.
- The absence of `Allied Chaos Knights` from the category list means the exact requested tenth category cannot be provided by this legacy package alone. Do not fake it by mutating the Knights' game keywords.
- The absence of `CategoryOverride` means Mortarion/Typhus, Chaos Spawn and Chaos Rhino still depend on client-side category logic or an extended-schema client.
- This is a more precise statement than the previous generic note that these features were merely "not confirmed": they are concretely absent from this exact legacy artifact. They must be generated in an extended-schema candidate and loaded only after confirming the installed iOS client accepts that schema.

This audit does not change the ZIP, publish a release or mark any iOS screenshot acceptance item complete.

## Shared-model dependency status — 13 December 2026

The 1.7.1.0 converter build pins `external/WarOrgan.Data` to commit `b492cfe1e1902bd1af62e496d151c24e58a1099d`. That exact commit is the head of **WarOrgan.Data PR #1**, titled `[Draft] Add Secondary Missions and army-list limit data contracts`; PR #1 is still Draft/open and has not been merged into the shared model's `master`.

The inspected model commit adds the C# properties for:
- `DataSetDefinition.SecondaryMissions`;
- `Unit.CategoryOverride`;
- the `UnitCategoryOverrides`, `SecondaryMissions` and `ArmyListLimits` feature flags;
- faction/detachment army-list limit data.

However:
- The installed iOS app source is not available in the connected repositories, so there is no evidence that the released WarOrgan 3.1 app embeds this shared-model commit.
- The converter's `1.7.1.0` build deliberately uses Legacy mode and strips those extended fields from the actual ZIP.
- Therefore the existence of these C# properties in an unmerged Draft shared-model PR is not proof that the released iOS client can deserialize or render them.

Release decision:
- Keep `1.7.1.0` classified as a structurally validated **Legacy compatibility build**, not as a package containing the complete requested category/mission/limit UI data.
- Keep the extended model PR and the converter's extended-mode tests as candidate work only.
- Do not switch the user's deliverable to extended mode until the app's dependency version is established or the user performs the explicit import/visual test on the installed client.
- Do not merge the shared-model PR or converter PR merely to make the extended fields appear in a generated ZIP; app-side deserialization and rendering are separate requirements.

### Weapon-profile reachability and paid-slot grant recheck on 1.7.1.0 — 13 December 2026

A fresh independent JSON audit of the exact 1.7.1.0 legacy archive applied the same selection reachability rule across all three roster files:
- Candidate selections include each model's `InitialWargear` and every selectable `WargearOption` choice.
- For paid/slot-specific selections, each `WargearDefinition.GrantsWeapons` profile is considered reachable through its own keyed definition; definitions are not collapsed by display name.
- Every serialized weapon profile must be reachable through one of those paths.

Result: 55/55 datasheets checked, 102 weapon groups (48 Ranged, 54 Melee), zero empty groups, zero profile IDs without a selection path, and eight paid slot-specific definitions (four Knight Despoiler, four Defiler). The two independent slot keys remain distinct even when they grant the same weapon profile name. The audit also confirms the exact group labels are only `Ranged Weapons` and `Melee Weapons`.

This verifies that the dataset exposes weapon profiles and paid-slot mappings to a client capable of filtering by saved selections. It does not verify the installed iOS viewer's selected-only rendering or persistence of the player's choices.

### Public WarOrgan 3.1 release-note cross-check — 13 December 2026

The public iOS App Store listing identifies War Organ version 3.1 (21 November) and describes a switch to a generic data format, dataset-management settings, UI updates for that format, and custom themes/faction colours. This is useful evidence that the released app moved beyond the old faction-specific import format.

The public release notes do **not** document support for this converter's draft-only `Unit.CategoryOverride`, dataset-level `SecondaryMissions`, per-detachment `Color`, or `ArmyListLimits` members. They also do not document the requested roster-view rendering changes. Therefore the 3.1 generic-format release note cannot be used as proof that the current app accepts the extended model commit `b492cfe1e1902bd1af62e496d151c24e58a1099d` or implements the user's screenshot requirements.

Reference checked: [War Organ — Apple App Store, version history](https://apps.apple.com/ru/app/war-organ/id6737458881).


## Independent build and audit of the separate extended-schema preview — 13 December 2026

PR #16 now produces two distinct outputs in one successful workflow. The legacy-compatible 1.7.1.0 artifact remains unchanged for the released WarOrgan 3.1 import test. A second ZIP is built only with the explicit `--enable-extended-feature-flags` option and uploaded as a separate diagnostic artifact. It is labelled **NOT FOR THE RELEASED WARORGAN 3.1 CLIENT**.

Successful GitHub Actions for PR #16 head `7e3231fbfa5bca823e6831df86a31889d68f9d89`:
- CI run `49127922367`: success; converter unit suite 174 passed, 39 unrelated integration tests skipped because they require the pinned BSData source, 0 failed.
- Death Guard build run `49127922601`: success. Pinned-BSData integration suite: 18 passed, 0 failed, 0 skipped. Python audit suite, deployment checks, MFM reconciliation, legacy ZIP build/audit and extended ZIP build/audit all passed.
- Official MFM roster reconciliation: 55/55 unit rows matched, 9 detachments and 30 enhancements reconciled, no mismatches.
- Extended artifact ID `16682390367`, name `40K-11th-Death-Guard-extended-schema-preview-1.7.1.0`, outer Actions ZIP SHA-256 `83b0755b4c0584088ebbde87cd7b1440766028ca14d372ba8ac975b77a8bb3c1`.
- Extracted dataset ZIP: 47,769 bytes, SHA-256 `f96f57a69e39343ba6d98226e9a4efb4d0086a3e9e75a6e1e3b9cff29745f8ee`. Both outer and inner ZIP integrity checks passed. The inner archive was independently opened and its JSON audited after download, not only accepted from the workflow log.

Independent extended-archive audit confirms:
- Dataset ID `40K 11th DG Extended`, version `1.7.1.0`; 55 units across three roster JSON files: Death Guard 30, Chaos Knights 19, Legiones Daemonica 6.
- The seven feature declarations include the four existing features plus `SecondaryMissions`, `ArmyListLimits`, and `UnitCategoryOverrides`.
- All 18 mission records are serialized with unique names, description and scoring text. They remain informational data; no completion/tracking state is added.
- Category list exactly matches the agreed ten-category order, ending in `Allied Chaos Knights`.
- Category routes: Mortarion and Typhus → Epic Hero; Chaos Spawn → Beast; Chaos Rhino → Dedicated Transport; all 19 separate Chaos Knights ally-roster units → Allied Chaos Knights. Their original `Chaos Knights` faction keyword remains intact.
- Poxwalkers limit: maximum three units by default and six in Shamblerot Vectorium.
- All nine Death Guard detachments have valid colour values.
- No Legends units are present. Both full Death Guard Army Rule records are retained while the optional ArmyRules viewer feature remains disabled.
- The extended ZIP build completed with zero converter warnings and zero errors.

This closes the **data-generation and archive-serialization** checks for the extended schema, but not the app compatibility or UI acceptance. The released client source is still not available in the connected repositories, and this extended schema is based on a Draft WarOrgan.Data model PR. **Do not import the extended preview into the currently released WarOrgan 3.1 app.** Use only the separate Legacy-compatible artifact for that client’s import/validation test. The extended ZIP is a diagnostic data package for a client build that has explicitly adopted the matching model and viewer behavior; it is not an app binary and not a final release.

No client-side UI item is marked done by this work: selectable-wargear `#` header only, InSv/FNP second-row rendering, Secondary Missions viewer display, category rendering, selected-detachment colour behavior and saved wargear choice persistence remain separate app-side acceptance checks. PR #16 and WarOrgan.Data PR #1 remain Draft/open; no PR was merged and `main` was not changed.


### Latest Legacy 1.7.1.0 import candidate from the dual-output workflow — 13 December 2026

The same successful build run `49127922601` uploaded the current Legacy artifact separately as artifact `16681717095` (`40K-11th-Death-Guard-build-1.7.1.0`). Its outer Actions ZIP SHA-256 is `03b589c6171cdb70d576c1d8c41c010f27ea2f87a3a4d0786ca532c537e5b627`. The extracted WarOrgan dataset ZIP is 44,565 bytes, SHA-256 `fa5a17afa434bfc8552f4a45cf5ed7f5ae27d550ea6c4620c93bb51309b71dae`.

The exact downloaded artifact was independently inspected:
- ZIP CRC passes; version is `1.7.1.0`, dataset ID remains `40K 11th Death Guard`.
- Legacy feature flags remain `Detachments, Stratagems, Enhancements, Dispositions`; the extended members are intentionally absent.
- Roster counts are Death Guard 30, Chaos Knights 19 and Legiones Daemonica 6; no Legends units found.
- Structural audit passed with zero errors: 131 Death Guard weapon profiles; 10 Core and 45 Detachment Stratagems; eight paid-wargear override mappings.
- Official MFM reconciliation in the archive reports 55/55 matched unit rows, 9/9 detachments and 30/30 enhancements, with no price, text or weapon-profile mismatches.
- Converter reports zero warnings and zero errors.

This latest Legacy ZIP is the correct candidate for the released WarOrgan 3.1 **import/validation diagnostic only**. The device must still establish whether 1.7.1.0 imports without `Failed validation` and whether the two Army Rule rows remain hidden while Detachments, Dispositions and Stratagems remain available. No result can be claimed before the installed app is tested.


## Restored InSv/FNP card-stat normalization — 13 December 2026

The December 10 implementation from `defiler-paid-wargear-regression` was restored into the current Legacy build branch after it was found missing from the newer branch. The normalizer is invoked after all primary and allied rosters have been materialized and after MFM overrides have been applied, so the final export retains the normalized statline sequence.

- Primary stats: `M, T, Sv, W, LD, OC`.
- Secondary card row: `InSv, FNP`, side by side as the 7th and 8th statline entries.
- Missing save values are represented as `—`, preserving a stable second row across unit cards.
- Conditional leader-only FNP is not copied to the whole unit.
- Five regression tests from the December 10 implementation were restored.
- The ZIP audit now requires both `InSv` and `FNP` fields and the exact statline ordering in every exported statline.

Verification on PR #16 head `fefeca6a924d3a0904bf16aeb4eb3a5ee08d96ed`:
- CI: 179 passed, 39 skipped, 0 failed.
- Pinned-BSData integration: 18 passed, 0 skipped, 0 failed.
- MFM reconciliation and both Legacy and extended archive audits passed.
- Converter: 0 warnings, 0 errors.
- Latest Legacy artifact: `16683226227`; extracted dataset ZIP SHA-256 `5a4d5493f525645b101ddf0047c162228f8e30be197c8f5739bcb4a80a7ea075`.
- Independent post-download check: all 55 statlines across Death Guard (30), Chaos Knights (19) and Legiones Daemonica (6) contain exactly `M,T,Sv,W,LD,OC,InSv,FNP`.

The archive data order and field presence are verified. Final visual confirmation of the card wrap on the user's installed app remains a device-side acceptance check; do not mark it as visually confirmed until checked there.
