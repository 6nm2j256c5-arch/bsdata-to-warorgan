# iOS import failure analysis — 13 December 2026

## Evidence from the user's saved-roster screenshot

The user imported dataset ZIP `WarOrgan-3.1-Death-Guard-import-test-2026-12-13.zip` into WarOrgan 3.1 and supplied a screenshot of the saved-roster viewer.

Observed on-device:
- The saved-roster header visibly contains `Army Rule: Deadly Demise`.
- The saved-roster header visibly contains `Army Rule: Nurgle's Gift (aura)`.
- Mortarion is grouped under Epic Hero.
- Plague Marines are grouped under Battleline.
- Defiler is grouped under Vehicle.

The two Army Rule rows are a confirmed acceptance failure. The requirement is to suppress exactly those two rows in the saved-roster viewer while retaining their rules data and all other roster sections.

## Reinspection of the exact imported ZIP

The ZIP was reopened and its JSON inspected; no new archive was generated.

- `Death Guard.json`: 30 units; `ArmyRules` contains exactly two entries, titled `Deadly Demise` and `Nurgle's Gift (Aura)`.
- `Chaos Knights.json`: 19 units; it is a separate roster file, not embedded in `Death Guard.json`.
- `Legiones Daemonica.json`: 6 units.
- Death Guard roster contains Chaos Spawn with the `Beast` keyword.
- Chaos Rhino has both `Vehicle` and `Dedicated Transport` keywords.
- Mortarion has both `Character` and `Epic Hero` keywords.
- Chaos Knights datasheets retain their source `Character` keywords and `Chaos Knights` faction keyword.

This means the observed category behavior is not explained by Chaos Knights datasheets being copied into the Death Guard roster JSON: the exact ZIP has them in a separate `Chaos Knights.json` roster. The iOS client still presents those datasheets within a Character group in the ally selection flow. The current converter cannot change the client's category precedence while preserving the rules-critical `Character` keyword.

## Why the two Army Rule rows cannot be hidden safely by the current dataset contract

The exact ZIP's `Death Guard.json` has two top-level `FactionRoster.ArmyRules` entries. The app displays this collection in the saved-roster viewer.

The inspected client behavior exposes a global `ShowArmyRulesInViewer` preference, not per-entry visibility. Disabling it would hide every Army Rule, not just the two requested entries.

Removing the two entries from `FactionRoster.ArmyRules` would stop the rows from appearing, but would also remove their full rule text from the roster data. No verified per-entry hidden/display flag exists in the shared model or dataset format. Therefore this is a client-side rendering requirement, not a safe converter-only transformation.

## Category audit of the exact ZIP

- `Chaos Spawn`: `Beast` keyword present.
- `Chaos Rhino`: `Dedicated Transport` keyword present (also `Vehicle`).
- `Mortarion`: `Epic Hero` keyword present (also `Character`).
- Chaos Knights: 19 datasheets are isolated in `Chaos Knights.json`; their rules-relevant `Character` keywords are retained.

The screenshot proves the client does not present the requested special ally category. The dataset model's current category keyword contract is keyword-based and does not provide a verified per-unit category override or category-precedence rule. Adding a new category keyword while retaining `Character` could produce duplicate category placement; deleting `Character` would corrupt rules targeting Character units. Neither is an acceptable untested workaround.

## Release decision

- Do not regenerate or resend the same ZIP as a purported fix.
- Do not change the global Army Rules viewer preference.
- Do not strip the `Character` keyword from Chaos Knights.
- Keep the dataset PR draft and `main` unchanged.
- The next ZIP must be gated on a concrete dataset-side correction with a regression test; UI-only requirements remain blocked until the WarOrgan iOS client supports per-entry Army Rule visibility and ally category precedence.
- User visual acceptance remains required after any genuinely changed build.

## Next technical work

1. Locate and document the app's actual iOS category grouping and saved-roster Army Rule rendering contract if an inspectable iOS binary or source becomes available.
2. Keep the converter's exact-archive regression audit for roster separation, keywords and Army Rule preservation.
3. Do not treat successful converter CI or JSON structural validation as proof of iOS UI acceptance.


## Additional screenshot findings — points and unit-card presentation

The user's three earlier screenshots plus the saved-roster screenshot from 13 December provide these more precise results.

### Point and paid-wargear values — visually confirmed against the committed official MFM v1.7 capture

The official MFM override file `tools/Converter/Overrides/MFM-2026-12-09-v1.7.json` contains:
- Mortarion: 390 points.
- Plague Marines: 5 models = 100 points.
- Chaos Rhino: 85 points for the first three copies (95 for the fourth).
- Defiler: 300 points for the first copy (350 for the second).
- Foetid Bloat-Drone: 100 points for the first two copies.
- Foetid Bloat-Drone with Heavy Blight Launcher: 125 points for the first two copies.
- Myphitic Blight-hauler: 105 points per single model for the first two copies (two-model tier 190).
The screenshots show those matching values. The saved-roster screenshot further shows Defiler at 300, plus the selected `2 Heavy Reaper Autocannons` paid-wargear option at 30, producing 330. This is a positive on-device confirmation that at least this paid-wargear cost is included in the unit total.

### Statline layout — confirmed failure

The Mortarion card screenshot places all eight values on one line:
`M, T, SV, W, LD, OC, INSV, FNP`.
The accepted presentation contract requires `M, T, Sv, W, LD, OC` on the main line and InSv/FNP on a separate secondary line beneath Save. The iOS client does not meet that requirement in the tested view.

### Weapon grouping — not accepted on-device

The Mortarion card shows separate source headings `Rotwind`, `Lantern`, and `Silence`. It does not show two distinct section headings `Ranged Weapons` and `Melee Weapons`. The current converter groups profiles into two WeaponSets, but the client renders per-source-set headings in the supplied screenshot. Therefore converter-level grouping is not sufficient to satisfy the requested on-screen grouping.

### Category routing — confirmed failures and positives

- Chaos Knights are visible inside the `Character` group in the unit-selection screen, not under the requested exclusive `Allied Chaos Knights` category.
- The Chaos Rhino appears in `Vehicle`, not in `Dedicated Transport`.
- Mortarion is correctly listed in `Epic Hero`.
- Plague Marines are correctly listed in `Battleline`.
- Defiler is correctly listed in `Vehicle`.
- The screenshots show a `Beast` category header, but do not show whether Chaos Spawn is inside it; that item remains unverified on-device.

The screenshot evidence indicates that category presentation depends on client-side routing/precedence. The converter's current category-keyword list is generic and cannot safely express a faction-specific ally override while retaining rules keywords without possible duplicate placement. Do not remove the `Character` or `Vehicle` keywords as a visual workaround.
