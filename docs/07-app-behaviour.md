# WarOrgan app behaviour (from the installed app)

How this was obtained: the installed app (`C:\Program Files\War Organ\War Organ.exe`, an Avalonia .NET
single-file build) was decompiled locally with `ilspycmd` (`dotnet tool install -g ilspycmd`;
`ilspycmd -p -o <dir> --bundle-entry <Assembly>.dll "War Organ.exe"`). Assemblies of interest inside the bundle:
`WarOrgan.dll` (UI, services, validation rules), `WarOrgan.Core.dll` (effective-unit logic),
`WarOrgan.Data.Model.dll` (the model). **The decompiled sources are not kept in this repo**; re-create them with the
commands above when needed. File and class names below refer to the decompiled output.

Version note: the exe reports file version **1.3.0**, while the WarOrgan.Data README says dataset import needs
"WarOrgan 3.0 or later". The version numbers are unexplained, but the app does import ZIP datasets
(`DataSetFile.LoadDataSetFile` reads `DataSetInfo.json`) and its embedded `WarOrgan.Data.Model` is **identical** to
the repo's model (same types and members, `CurrentDataSetFormatVersion = 1`, checked property by property and the
three flag enums by hand). The app accepts only `DataSetFormatVersion == 1`; anything else is "Unsupported".

## 1. The dataset ID is hard-wired (important for decision O7)

The app has built-in behaviour for two dataset IDs: two ids (one per supported edition), called the built-in ids below.

| Behaviour | Where | Any other dataset ID |
| --- | --- | --- |
| Army validation rules (`ArmyValidationService.GetValidationRules`) | returns an **empty rule list** unless the ID is one of the two | **No validation except the points cap** |
| TTS export, YellowScribe export | `ExportPageViewModel.GetSupportedExportTypes` | hidden |
| GW / WTC / WTC-compact text export | `ExportTextViewModel` | hidden (only WarOrgan, WarOrgan with categories, Simple) |
| Import army from text | `CreateNewArmyViewModel.CanImportFromText` (11th only) | hidden |
| `SupportCharacterRule` ("must be attached to a bodyguard") | checks ID == 11th | off |

Rules switched off for other IDs include: max duplicate datasheets, max one Epic Hero, unique enhancements,
warlord rule, required leader, solo leader, allies points limit, Damned units, and **~60 faction-specific rules**
(`WarOrgan.ArmyValidation.<Faction>` namespaces: Tactical Marines, Calgar, Kasrkin, Broadside Battlesuits,
`BloodLegions` ... ). Those faction rules are keyed on **unit IDs/names and detachment names** (for example
`Detachment 14`), so they would apply to any dataset that reuses a built-in ID, correctly or
spuriously depending on how closely our names match.

Everything else (list building, points, leaders, wargear, detachments, PDF/text/share-code export) works for any ID.

### Known per-unit copy-limit gap: Poxwalkers

- BSData sets a Poxwalkers copy limit of 2 in Incursion, and Shamblerot Vectorium grants Poxwalkers **Battleline** (which the app can represent as a detachment keyword effect and therefore gives the usual doubled copy limit in larger battle sizes).
- The current WarOrgan model exposes only a dataset-wide UnitLimit plus the generic Battleline multiplier; Unit and DetachmentEffect have no per-unit, per-battle-size copy-limit override.
- The converter preserves the Shamblerot Vectorium Battleline effect and reports the unsupported Incursion-only Poxwalkers cap instead of silently pretending it is enforced. Exact enforcement needs a WarOrgan validation/runtime change, not just another ZIP field.

## 2. Answers to the open questions

| # | Question | Answer (source) |
| --- | --- | --- |
| Q1 | How are per-unit copy limits computed? | `MaxUnitTypes`: limit = `BattleSizeDefinition.UnitLimit`; **Battleline** (keyword `Battleline`) = 2 x UnitLimit; **Dedicated Transport** = 6 (hard-coded); `MaxOneEpicHero` = 1 per unit id for keyword `Epic Hero`. Only active for the two built-in IDs. No per-unit exceptions exist. |
| Q2 | Does `EnhancementFeature.Upgrade` mean "up to N copies counting once"? | **Yes.** `UniqueEnhancements`: enhancements are grouped by name; the count of *unique* names (excluding those flagged `FreeEnhancementPointCost` = 8) must not exceed `EnhancementLimit`; an enhancement with `Upgrade` (4) may be on **up to 3 units**, others on 1; at most one enhancement per attached unit. This matches the BSData 11e pattern exactly (gap G2 solved, see below). |
| Q3 | What is `UnitLimit`? | Max copies of the same datasheet (default 3 for 11e), see Q1. **Use 3, not 0.** (0 would flag every unit) |
| Q4 | Would you accept model changes? | Not asked; with the findings below only G1 still needs one. |
| Q5 | `Detachment.RestrictedUnits` | **Deny-list** by unit `Id`: `WithDetachmentEffects` drops any unit whose Id appears in `RestrictedUnits` of a selected detachment. Units whose faction keywords are not in faction + detachment `AdditionalFactionKeywords` + allies are also dropped. |
| Q6 | Custom points limits | `GetDefinitionByPoints`: sorts battle sizes by `PointsTotal` and picks the **first with `PointsTotal >= army max points`**, else the last, else a default (2000 pts, 3 DP, 1 enhancement, 1 unit). So any limit works and maps to the tier at or above it. |
| Q7 | Legends roster naming | `FactionManager.LoadRoster`: reads `"<FactionInfo.Name>.json"`, then `"<Name with ' Allies' removed> Legends.json"` and marks those units `IsLegend`. |

## 3. Facts the converter must respect

### Points (`PointsCalculationExtensions.WithCalculatedPoints`)

- `ModelCount` is a **ceiling**: the app orders the unit's `Points` by `Cost` ascending and takes the **first entry whose
  `ModelCount >= models in unit`**; if none, the last. So a tier "9-10 Unit 10 = 85, 11-18 = 170" is written as
  `{ModelCount 10, Cost 85}, {ModelCount 18, Cost 170}`. Costs must be non-decreasing with model count.
- `UnitCount` is also a **ceiling per copy index**: with `n = min(copies already in the list + 1, max UnitCount)` it keeps
  entries with `UnitCount >= n`, then applies the model-count rule. "First two copies 100, later copies 110" is
  `{UnitCount 2, Cost 100}, {UnitCount 3, Cost 110}` (every model-count tier repeated for each UnitCount).
- Models that have `ModelComposition.UpgradeCost` are removed from the model count and charged separately
  (per model); `WargearDefinition.Cost` is charged per model that carries that wargear key; `UnitUpgrade.Cost`
  is added; the enhancement's `Cost` is added.
- A `DetachmentEffect.PointsOverride` replaces the unit's `Points` list.

### Detachments (`MultiDetachmentOptionsViewModel`, `DI.CreateDetachmentOptionsViewModel`)

- If the battle size's `DetachmentPoints < 2`, the user picks exactly one detachment (first in list by default).
  Otherwise multi-select: the **first** detachment can always be picked regardless of cost; further ones need
  `Cost <= remaining points` **and no shared `Tag` with any already selected detachment**. So `Tags` mean
  "mutually exclusive categories". Only tags that the 11e rules treat as exclusive may be emitted.
- `ForceDispositions` are display-only (`DetachmentInfoViewModel.DisplayForceDispositions`).
- Consequence for gap G3: a 3-point detachment can always be chosen first, so an Incursion cap of 2 behaves like the
  conditional 3 (it leaves no points either way). **G3 is not a real problem.**

### Keywords the app compares literally

`"Epic Hero"`, `"Battleline"`, `"Dedicated Transport"`, and a substring match on `"Character"`. They must be present
in `Unit.Keywords` with exactly this spelling and case, as must the god keywords used by the summoned allies rule
(`Khorne`, `Tzeentch`, `Nurgle`, `Slaanesh`).
`LeaderInfo.LeaderType` default is `"Leader"`; `"Support"` is recognised by `SupportCharacterRule`.

### Rosters and allies (`FactionManager.CreateUnitCache`)

- A faction's units = its own roster (`<Name>.json` + legends) plus, for each `FactionAlly`, the allied faction's
  roster loaded **by faction keyword** and passed through `FilterAndCloneBySubFactionInfo` (the `UnitIncludeRule`s).
  Allied factions therefore must be registered in `DataSetDefinition.Factions` with their own roster file.
  `AllowedDetachments` restricts when those allied units are available.
- Allied points caps are enforced by `GeneralAlliesPointsLimit` (only for the built-in IDs) using
  `FactionAlly.ArmyPercentageRestriction`.
- `UnitIncludeRule` has no points effect (gap G1 stands).

## 4. Dataset import, identity and reversibility (`DataSetService`, `DataSetUtils`)

- Importing a ZIP copies it into `%APPDATA%\WarOrgan\Data\DataSets` as `<new guid>.zip`. Existing datasets are never
  overwritten, so several datasets with the same ID and/or version can coexist as separate files.
- A dataset is identified by `DataSetInfo.Id` + `Version`. Selecting by ID (`FindDataSetMatch`) uses the **exact
  requested version if present, otherwise the highest version** with that ID. Lists store the dataset ID they were
  created with (`CreatedWithDataSetId`) and unit IDs, so they need a dataset with that ID and compatible unit IDs.
- The app can also pull datasets from URLs (`CheckDataSourceAsync`, stored in `DataSets\config.json` `Sources`).
- A dataset can be deleted again from the Data Sets page (`DeleteDataSetAsync` by id, by version, or all versions).

Consequences for the dataset-ID choice (decision D7): reusing a built-in id with a **higher version** than any other
dataset of that ID makes ours the one selected for that ID, and it is undone by deleting it (or by importing something
with a higher version). Lists created while using it keep the ID but reference our unit IDs, which is the only truly
sticky part. Use a clearly high `datasetVersion` deliberately, and a different one when you do not want to override.

- Current Death Guard-only build reuses the project dataset ID **`40K 11th Four Armies`** at version **`1.7.0.0`** to keep the continuing four-faction dataset lineage. This ID is not confirmed as one of WarOrgan's built-in edition IDs, so its hard-wired 11th-edition validation and attachment enforcement must not be assumed to be active. Despite the historical ID text, this ZIP contains only the Death Guard faction; the other three faction rosters are not included.


### Current project ID decision (2026-12-11)

- The earlier four-faction dataset was generated as **`40K 11th Four Armies`**, version **`1.0.0.0`**; its import into WarOrgan is not confirmed. The Death Guard-only build retains this exact ID to continue the same dataset lineage and allow the remaining factions to be added later.
- The current Death Guard build version is **`1.7.0.0`**, higher than the earlier generated version. Later factions can be added under the same ID with a higher version.
- Do not use `DEATH-GUARD-11E` for the continuing four-faction project: it creates a separate dataset identity. The user explicitly rejected the old/incorrect `WH40K-11E.zip`; do not reuse that archive. The exact built-in 11th-edition ID remains unconfirmed.
- The exact built-in IDs for the app's two supported editions were not recorded in the decompilation notes. Do not guess them. The chosen custom ID preserves the user's existing lists, but the app's hard-wired edition-specific validation and attachment enforcement remain unavailable for custom IDs as described above.

## 5. What the data folder in `%APPDATA%\WarOrgan` is

A leftover from a previous installation: **old format**, incompatible with the current app and model
(`Dettachments`, `InitalWargear`, typed stat fields, `DataInfo.json` / `FactionInfoData.json`, version 1.2.21).
The user cannot load it in the current app. It is **not** a reference for the format and is not used as a content source.


### Duplicate paid weapons in independent slots

The app's points calculation charges `WargearDefinition.Cost` per model carrying that wargear key. Consequently, when one model has two independent slots that can each select the same paid weapon, the converter must preserve two distinct selectable keys for those slots. Each key should use `GrantsWeapons` to point back to the canonical weapon profile ID while retaining the same display name. Otherwise, selecting the same named weapon in both slots can collapse to one key and be undercharged. The Defiler regression fixture covers both mixed selections and two Hades Lascannons (10 points per slot).

- **Separate Defiler constraint still needs runtime verification:** the official v1.4 datasheet says a model cannot be equipped with more than one Electroscourge, while the two launcher/flamer replacement slots are intentionally represented independently so paid Hades Lascannon and Heavy Reaper Autocannon choices are charged per slot. The current WarOrgan data model has no shared max across two separate WargearOption groups. Unless the app runtime already prevents duplicate Electroscourge selections across those groups, the editor may allow an illegal double-Electroscourge loadout. Acceptance test: try selecting Electroscourge in both slots. If the app allows it, either add runtime validation or replace the two independent groups with one combined list of legal weapon pairs (which changes the editor interaction).

## 6. Datasheet card presentation requirements (user review, 2026-12-10)

- The unit datasheet card must show only weapon profiles granted by the roster's current selected wargear. Available-but-unselected alternatives remain visible in the roster editor, but their profile headings and weapon rows must be omitted from the read-only unit card. Do not remove those alternatives from the dataset: the editor needs them to make or change selections.
- The current converter/data model can represent the available choices and their grants, but this filtering is a **WarOrgan UI/runtime responsibility**. A dataset-only change cannot safely implement it without making legal options unavailable in the editor.
- Unit characteristic display order must be: Primary stat row: Movement, Toughness, Armour Save, Wounds, Leadership, Objective Control (M, T, Sv, W, LD, OC). A second row directly below the Armour Save column shows Invulnerable Save and Feel No Pain side by side (InSv | FNP). The converter emits the primary-row fields first, then InSv and FNP; the UI must render the two defensive saves together on the secondary row.
- Defensive-save cells are conditional: show InSv and/or FNP only when that unit/model has a real value. A missing save represented by the converter's em-dash placeholder must not render as an empty box, a dash tile, or a gap that shifts the other stats. If a Character has FNP (including Mortarion), it must be visible on that Character's card in the FNP position beside InSv, directly beneath Sv; do not hide it because other units lack FNP.
- Acceptance checks from the supplied Death Guard screenshots: a Plague Marine card shows only the chosen weapons; the Defiler card shows only the chosen cannon/launcher profiles; Mortarion's primary row follows M, T, Sv, W, LD, OC; directly below Sv, Mortarion shows InSv 4+ and FNP 5+ side by side; Poxwalkers show FNP 5+ without an empty InSv tile; Plague Marines show neither defensive-save tile when neither value exists.


## 7. Character attachment selection in roster editing (user requirement, 2026-12-11)

- When editing a roster, the user must be able to choose which eligible friendly unit each attachable Character joins.
- The editor must show only legal attachment targets for that Character, using the datasheet's LeaderInfo restrictions (including required unit keywords, exclusions, and leader/support type where applicable). Do not offer arbitrary units.
- The selected attachment must be saved with the roster and remain visible when reopening/editing it.
- The roster/card view should make the attachment relationship clear: which Character is leading which unit. A Character with no selected attachment remains unattached.
- Where the rules permit multiple Characters to join the same bodyguard unit, the editor must allow the legal combination; where the rules prohibit it, prevent that combination.
- Acceptance checks for Death Guard: test Characters with different eligible bodyguard lists, verify invalid targets cannot be selected, verify a legal attachment persists after save/reopen, and verify the roster view clearly groups or labels the attached Character and bodyguard unit.
- This is an app roster-editor/runtime requirement as well as a dataset requirement: the converter must preserve complete LeaderInfo eligibility data, while WarOrgan must expose and persist the user's chosen attachment.


## 8. Secondary Missions panel in roster view (user requirement, 2026-12-11)

- Add a read-only, expandable section to the **roster viewing screen**, alongside the existing Stratagems section. Its exact visible title must be **"Secondary Missions"**.
- This is not a roster-editor field and must not be placed in the unit editor or roster editing flow.
- When expanded, show the complete list of secondary missions available for the selected game/mission pack, with each mission's full rules description, including its scoring conditions and any timing or restrictions. Do not silently truncate descriptions.
- Keep each mission as a distinct entry with its name clearly separated from its description. The list must be scrollable for long content and remain readable on iPhone and iPad.
- The section is collapsed by default so it does not make the roster view excessively long. Expanding/collapsing it must not change roster contents, points, or selections.
- Mission content must be tied to an identifiable rules/mission-pack version and source. Prefer official Warhammer Community / Games Workshop publications; use Wahapedia only as a secondary cross-check. Do not mix missions from different packs or editions in one unlabelled list.
- Default current pack to identify explicitly: **Chapter Approved Mission Deck 2026-27 (11th edition)**. Its global secondary-card procedure draws two new cards during each Command phase; players may hold cards and choose not to score them, with a 15VP per-turn cap. These global rules do not replace each card’s own timing and scoring conditions. Older 10th-edition cards must not be mixed into this list.
- As of 2026-12-11, the repository does not contain a complete, verified official card-by-card Secondary Mission text source. The official public article describes the updated system but not the complete card text. Until the actual 2026-27 deck content is supplied or otherwise verified from an official Games Workshop source, show the unavailable/not-yet-imported state rather than copying an unverified third-party list.
- Current target pack: **Chapter Approved Mission Deck 2026-27**. Games Workshop's public announcement says it contains 25 missions and updated Secondary Missions, but the public announcement/download page does not publish the individual Secondary Mission card text. Do not substitute an older mission deck or infer missing card descriptions. Until the official card text is available to import and verify, the panel must identify this pack and show an explicit not-yet-imported state rather than inventing or presenting an incomplete list as complete.
- Acceptance checks: the section appears in roster view (not editor); the title is exactly "Secondary Missions"; it expands/collapses like Stratagems; every mission in the selected pack appears once; each entry exposes its full description without truncation; the correct pack/version is identified; long lists are usable on iPhone and iPad.
- This is primarily a WarOrgan app UI/runtime feature plus a data-import requirement. The converter must preserve mission names, descriptions, scoring text, timing, restrictions, and source/version metadata; a ZIP-only data change cannot create the expandable UI if the app does not support it.


## 9. Detachment-specific stratagem presentation (user requirement, 2026-12-11)

- In the roster viewer's Stratagems section, each detachment's stratagems must be visually distinguished with a consistent colour associated with that detachment.
- The detachment name must be visible on each stratagem entry (the dataset already prefixes the detachment name in `Category`). Do not rely on colour alone; keep the label readable and accessible.
- Stratagem entries must remain grouped under their matching detachment, and the colour/label must survive roster save, reopen, and export where the viewer displays stratagems.
- Core Stratagems, when added, must be visually separate from detachment-specific stratagems and must not inherit a detachment colour.
- Acceptance checks: all nine Death Guard detachments have stable distinct visual identifiers; each of the 45 detachment stratagems displays the correct detachment label and colour; no core stratagem is shown as belonging to a detachment.
- This is a WarOrgan UI/runtime requirement. The converter supplies the detachment category and text, but cannot change the viewer's rendering by itself.


## 10. Conditional datasheet copy limits (known Death Guard gap, 2026-12-11)

- The current Death Guard BSData catalogue applies conditional Poxwalkers selection limits: a maximum of 2 Poxwalkers units in Incursion, and a maximum of 6 when Shamblerot Vectorium is selected (the catalogue also has a Crusade-force condition).
- The current WarOrgan dataset model exposes a general `BattleSizeDefinition.UnitLimit` and detachment deny-lists, but no per-unit maximum that varies by battle size and selected detachment. The converter therefore reports this as an unsupported detachment effect instead of silently inventing a rule.
- This is a roster-validation/runtime gap, not a points gap. Poxwalkers points (including the 20-model 140-point tier) are still imported from the official MFM.
- Acceptance checks: enforce the Incursion Poxwalkers limit; enforce the Shamblerot Vectorium-specific maximum; preserve normal limits in other detachments and battle sizes; keep Crusade-specific behavior separate from matched play.
