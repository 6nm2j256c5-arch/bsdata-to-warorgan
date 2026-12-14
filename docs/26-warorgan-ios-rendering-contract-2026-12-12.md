# WarOrgan iOS rendering contract — 12 December 2026

This document translates the user's three imported-app screenshots into an implementation contract for the WarOrgan iOS roster view. It is intentionally separate from converter correctness: passing dataset tests does not satisfy the visual acceptance checks below.

## Source model facts

The shared `WarOrgan.Data` model exposes the data required by the client:

- `Unit.Weapons` contains weapon sets and their profiles.
- `UnitComposition.ModelCompositions[].Wargear[].InitialWargear` and `Options` describe allowed starting equipment and choices.
- A saved `UnitRef.UnitCompositionRef[]` contains each model name, model count and the selected `Wargear` strings.
- `WargearDefinition.Key`, `GrantsWeapons`, and `GrantsAbilities` describe datasheet effects of selected wargear.
- `Weapon.Flags` includes `NeverFilter` for weapons granted by abilities that must not be hidden by normal equipped-wargear filtering.
- `Unit.Keywords` contains the exact `Dedicated Transport` keyword where applicable.
- An ally roster is represented separately when its `FactionAlly.IsIncludedInPrimaryRoster` is false. Do not infer the owning roster category from the unit's `Character` keyword.

## Required rendering rules

### 1. Finished-roster weapon filtering

For a saved roster card, derive equipped wargear from that unit instance's `UnitRef.UnitCompositionRef`, not from the full list of all legal datasheet options. Resolve selected wargear against the model composition's starting wargear and options, then against `WargearDefinition.Key` and `GrantsWeapons` where applicable.

Render a weapon profile only when at least one of these is true:
- it is granted by the selected/equipped wargear;
- it is a normal weapon inherent to the selected model composition;
- it has `WeaponFlags.NeverFilter` and is granted by a datasheet ability.

Do not render a weapon-set heading if it has no visible profiles after filtering. Do not render headings for unselected options. Preserve multiple copies/attacks where the weapon profile requires them; do not collapse distinct weapon profiles with different modes.

### 2. Weapon section order

Render two distinct groups:
1. **Ranged Weapons** — all profiles whose Range is not `Melee`.
2. **Melee Weapons** — profiles whose Range is `Melee`.

The Ranged Weapons group must be above the Melee Weapons group. Do not interleave the two groups. Within each group, preserve the source weapon-set order unless the user selects another sort.

Never display a literal `#` marker as a heading, prefix or placeholder in the roster UI.


### Mixed Range profiles within one source WeaponSet

Do not assume every `WeaponSet` is exclusively ranged or exclusively melee. The Chaos Cerastus Knight Atrapos **Atrapos lascutter** is a pinned counterexample: its single source set contains a Melee low-intensity profile and a 24" high-intensity profile. Filter and group at the individual `Weapon` profile level using each profile's own `Range` stat. This prevents one profile from appearing in the wrong section or the whole set being forced into a single section.

### 3. Stat card order and secondary saves

The main stat row order is:
`M, T, Sv, W, LD, OC`.

Place `InSv` (invulnerable save) and `FNP` (Feel No Pain), when present, directly below the ordinary Save value on a separate secondary line. They must not occupy the main stat row or displace the ordinary Save value.

### 4. Dedicated Transport

If a unit has the exact `Dedicated Transport` keyword, show it in the **Dedicated Transport** roster section, not in the ordinary unit/character sections. The Chaos Rhino screenshot is the regression example.

### 5. Allied Chaos Knights

Units originating from the separate Chaos Knights ally roster must appear in **Allied Chaos Knights**. This categorisation takes precedence over the `Character` keyword. A Chaos Knights Character datasheet must not also appear in the Death Guard Characters section. The faction/roster source is authoritative for the ally grouping.

## Screenshot-based acceptance cases

- [ ] Defiler: only Excruciator Cannon, Hades Battle Cannon, 2 Heavy Reaper Autocannons and Shearing Claws appear for the shown equipped loadout; all unselected weapon headings disappear.
- [ ] Plague Marines: only selected weapon profiles appear; no empty headings.
- [ ] Lord of Contagion: ordinary Save remains on the main stat row; InSv and FNP, if present, appear below Save on a separate line.
- [ ] Ranged Weapons is a distinct section above Melee Weapons.
- [ ] No literal `#` markers appear anywhere in the finished-roster weapon UI.
- [ ] Chaos Rhino appears only in Dedicated Transport.
- [ ] Chaos Knights units, including datasheets with Character keyword, appear only in Allied Chaos Knights.
- [ ] Existing roster editing still offers all legal weapon choices; filtering applies to the finished roster view, not to the editing option picker.

## Secondary Missions: read-only reference

The saved-roster view exposes a distinct **Secondary Missions** entry as an information-only reference. Opening it shows the available cards; opening a card shows its full mission description, the actions required and the scoring conditions. Long text must remain readable and scrollable on iPhone/iPad.

This section does not track a game. It must not include completion checkboxes, status or progress indicators, mission assignment to a roster, saved active-mission state, or any other game-state mutation. The player simply looks up a mission that has appeared during play and reads what it requires. The entry remains available while viewing any saved roster.

The data source must identify the active deck/version and provide complete verified card text. Do not invent, abbreviate or silently substitute an older deck. If the correct deck text is unavailable, show an explicit unavailable-data state while retaining the reference entry.

## Shared-model integration dependency — verified 12 December 2026

The dataset ZIP contains `DataSetDefinition.SecondaryMissions`, but the current `master` branch of `6nm2j256c5-arch/WarOrgan.Data` does not declare that property on `DataSetDefinition`. The open Draft PR #1 on that repository adds:
- `DataSetDefinition.SecondaryMissions` as `List<SecondaryMission>`;
- `SecondaryMission` and its source/version/effective-date metadata;
- detachment `Color`;
- faction-roster and detachment-level `ArmyListLimits`.

The same `DataSetDefinition.cs` was inspected on PR #1 head `6a4eccf8d29ecd74faf5e3ea01c9ab3c05884f31`, where `SecondaryMissions` is present. PR #1 is still open, Draft and unmerged. The converter branch's `external/WarOrgan.Data` Git submodule is pinned to that exact commit (`6a4eccf8d29ecd74faf5e3ea01c9ab3c05884f31`), and the shared-model PR workflow completed successfully on the same head. The converter therefore builds against the extended model in CI without requiring the shared-model PR to be merged into `master`. The model project is a source project referenced by the converter, not a published NuGet package in this repository; no released package/version for the iOS app has been identified. Therefore:
- The WarOrgan iOS application must consume a shared-model package/build containing these fields before it can reliably deserialize and render Secondary Missions, detachment colours or army-list limits.
- A successful converter build and a populated JSON property do not prove app deserialization.
- App integration must verify the model package version/commit actually used by the app, then load the generated dataset and assert 18 mission cards are available.
- Until that dependency is integrated and tested, Secondary Missions, detachment colour rendering and roster-limit enforcement remain unaccepted on-device.

Client integration regression checks:
- [ ] The app's resolved WarOrgan.Data dependency includes `DataSetDefinition.SecondaryMissions`.
- [ ] Deserializing the 1.7.0.0 dataset yields 18 SecondaryMission model instances, not an empty or ignored field.
- [ ] Detachment `Color` and `ArmyListLimits` deserialize from the same package version.
- [ ] The app records the exact shared-model package version/commit used for the test.

## Verification boundary

The connected repositories contain the converter and shared data model, but not the WarOrgan iOS application source. The converter can preserve the fields and provide ordering/tests; only the iOS client can implement the visual grouping, selected-wargear filtering, removal of `#`, stat-cell placement and roster category routing. These cases must remain open until an updated app is imported and the same screenshots are rechecked.


### Ally roster provenance and duplicate cache entries — verified against build 1.7.0.0

The generated package intentionally contains the 19 eligible Chaos Knights in both the primary Death Guard JSON (for dataset/cache materialisation) and the separate `Chaos Knights.json` ally roster alias. The Death Guard `DataSetDefinition.Factions[].Allies` entry marks Chaos Knights with `IsIncludedInPrimaryRoster: false`; the separate alias is the selectable ally roster. Therefore, seeing the same UnitId in both JSON files is not permission to display two selectable copies.

The serialized ownership fields in the verified 1.7.0.0 package are:
- `DataSetDefinition.Factions[Death Guard].Allies[]` contains two ally descriptors.
- The Chaos Knights descriptor has `FactionKeyword: "Chaos Knights"`, `IsIncludedInPrimaryRoster: false` and an explicit `UnitIncludeRules[].AffectedUnitsFilter` listing the 19 eligible unit IDs.
- The Legiones Daemonica descriptor has `FactionKeyword: "Legiones Daemonica"`, `IsIncludedInPrimaryRoster: false`, `AllowedDetachments: ["Tallyband Summoners"]` and its six-unit include filter.
- Each unit record retains its own `FactionKeywords`; for example, Knight Abominant has `["Chaos Knights"]`, while Typhus has `["Death Guard"]`.
- The main Death Guard JSON intentionally contains the 19 Knight records as cached candidate data. The separate Chaos Knights JSON is the ally roster alias. Use the `DataSetDefinition.Factions[].Allies` descriptor plus the active roster selection as the authoritative relationship; never rely on the filename alone or on `Keywords: Character` to infer ownership.

The 19-unit ally alias contains 13 datasheets with the `Character` keyword. The client must use the active roster/ally provenance and `IsIncludedInPrimaryRoster` contract to resolve ownership, then render the unit once in `Allied Chaos Knights`. Do not infer the section from `Character`, and do not expose the cached primary-roster copy as a second Death Guard choice.

The six Legiones Daemonica units are also a separate ally alias with `IsIncludedInPrimaryRoster: false` and `AllowedDetachments: [Tallyband Summoners]`. They must not be offered for other Death Guard detachments.

Client regression checks:
- [ ] A Chaos Knight UnitId present in the primary JSON cache and ally alias is exposed as one selectable ally entry, not two.
- [ ] All 19 Chaos Knights are rendered once in `Allied Chaos Knights`; 13 Character-keyword examples are not routed to Character.
- [ ] The six Legiones Daemonica units are selectable only while Tallyband Summoners is active.

### Category routing precedence: allied faction before datasheet role

Resolve the owning roster/faction before applying category keywords. For a unit originating from the separate **Chaos Knights** ally roster, route it directly to **Allied Chaos Knights** and stop ordinary Death Guard category classification. This rule applies to all 19 Chaos Knights allies, including any with the `Character` keyword. Do not show an allied Knight in Death Guard **Character**, do not duplicate it in another standard category, and do not strip or rewrite its `Character` keyword in the underlying data. The keyword remains available for rules; it simply does not determine the UI section when ally provenance identifies a different owning group.

Regression assertions for the client:
- [ ] All 19 Chaos Knights ally datasheets appear exactly once in **Allied Chaos Knights**.
- [ ] No Chaos Knights ally datasheet appears in Death Guard **Character**.
- [ ] Ally/faction provenance is evaluated before `Character`, `Vehicle` or other role keywords.


## Final top-level roster category layout (user-confirmed screenshot, 2026-12-12)

Render the main roster accordion in this exact top-to-bottom order:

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

Resolve display ownership/category before rendering the accordion:
- Route **Mortarion** and **Typhus** to `Epic Hero` only. Do not duplicate either in `Character`.
- `Epic Hero` is an independent top-level category. Do not merge it into, nest it under, or rename it to `Character`.
- Retain all original datasheet keywords; this is a display-routing rule, not a data mutation.
- Route Chaos Knights by ally-roster provenance to `Allied Chaos Knights` before applying Character/Vehicle/etc. categories. No Chaos Knights ally may appear in ordinary Death Guard categories.
- Keep `Beast` as a separate category and `Dedicated Transport` as a separate category.

Client regression checks:
- [ ] Assert exact category order and labels as listed above.
- [ ] Mortarion and Typhus each appear once under Epic Hero and never under Character.
- [ ] All 19 Chaos Knights allies appear once under Allied Chaos Knights, including Character-keyword units.
- [ ] No changes to source keywords are made to achieve the display grouping.


### Explicit Beast and Dedicated Transport assignments (user-confirmed)

- Route **Chaos Spawn** to the top-level `Beast` section.
- Route **Chaos Rhino** to the top-level `Dedicated Transport` section.
- Treat these as explicit display-routing assignments. Preserve the underlying datasheet keywords/rules, and prevent duplicate display in any other category.

Client regression checks:
- [ ] Chaos Spawn is displayed exactly once in `Beast`.
- [ ] Chaos Rhino is displayed exactly once in `Dedicated Transport`.


## Correction: allied cache vs emitted roster files — 13 December 2026

A prior paragraph above says the primary `Death Guard.json` contains 19 Chaos Knights as cached candidate data. That statement is incorrect for the verified generated artifact and is superseded by this correction. Direct inspection of the ZIP's actual roster members shows:

- `Death Guard.json`: 30 units, each with `FactionKeywords: ["Death Guard"]`; no Chaos Knights or Legiones Daemonica units.
- `Chaos Knights.json`: 19 units, each with `FactionKeywords: ["Chaos Knights"]`.
- `Legiones Daemonica.json`: six units, each with `FactionKeywords: ["Legiones Daemonica"]`.

The dataset-level `Factions[].Allies` descriptors and separate roster aliases are the relationship contract. The client must expose the separate ally choices according to those descriptors and must not merge them into Death Guard standard categories. Do not rely on the superseded claim that Knight records are duplicated in the primary roster JSON.

### Duplicate option-slot selection remains a client-only blocker

The Chaos Rhino option structure has two independent slots: slot 1 allows Combi-bolter or Combi-weapon; slot 2 is Combi-bolter. The valid two-Combi-bolter loadout must remain selectable and be preserved in the saved roster. Selection identity must be slot/option-instance based, not globally deduplicated by display name or weapon profile. Combi-weapon is not a slot-2 choice. The same rule applies to other datasheets with repeated choices across independent groups. See the exact regression cases in `docs/25-warorgan-roster-ui-acceptance.md`; these remain unaccepted until tested in the iOS app.


## 6. Hide faction Army Rule rows in the finished-roster viewer — user screenshot, 13 December 2026

The saved/finished roster viewer must suppress the two faction Army Rule accordions visible at the top of the supplied screenshot:
- `Army Rule: Deadly Demise`
- `Army Rule: Nurgle's Gift (aura)`

This is a client presentation rule only. Preserve the Army Rule records and their full text in the dataset; do not strip them from source data or rewrite their effects. The viewer should omit these two rows without leaving empty accordion space, while keeping the detachment/disposition and Stratagem sections intact.

The shared settings model has a `ShowArmyRulesInViewer` boolean, defaulting to `true`. Inspect the client's use of this setting before deciding whether it is sufficient. Do not globally change its default for every faction or dataset unless the side effects are understood. If it is a global toggle, a targeted finished-roster display exclusion is preferable to deleting the rules from the data.

Client acceptance checks:
- [ ] `Army Rule: Deadly Demise` is absent from the finished roster.
- [ ] `Army Rule: Nurgle's Gift (aura)` is absent from the finished roster.
- [ ] Army Rule data remains present in the dataset and is not modified.
- [ ] Detachment, disposition and Stratagem rows remain visible and correctly ordered.
- [ ] No blank spacer/empty accordion remains where the hidden Army Rule rows were.


## Defensive statline serialization correction — 2026-12-14

The accepted data representation is now explicitly aligned with the standard WH40K 11e WarOrgan dataset:

- Source `InSv` is mapped to `Inv` in the model's normal StatLine, immediately after `Sv`. The client renders the recognized `Inv` characteristic on the defensive row.
- `Feel No Pain N+` remains in `CoreAbilities`; it is not an `FNP` StatLine characteristic.
- Blank-named Unit profiles must be excluded; do not create an anonymous StatLine to carry defensive values.
- This serialization rule applies across Death Guard, Chaos Knights and Legiones Daemonica allies.

The converter branch includes regression tests for these cases. A passing build and on-device confirmation remain release gates.


## Defensive row composition clarification — 2026-12-14

The user's explicit card requirement is that **Inv and FNP appear side by side on the same lower defensive row**, directly beneath the primary characteristics. Data must remain in standard WarOrgan form: `Inv` is a StatLine characteristic; `Feel No Pain N+` remains in `CoreAbilities`. The client must compose the single defensive row from these two sources. Do not write an `FNP` statline field and do not render FNP as a separate row.
