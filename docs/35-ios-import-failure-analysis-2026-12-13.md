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
