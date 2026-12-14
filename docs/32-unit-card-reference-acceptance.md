# WarOrgan unit-card reference and acceptance criteria

Date: 2026-12-14

## Reference

Use the saved Defiler unit-card image from 2026-12-11 as the visual reference for the finished roster viewer. The image is a layout and visual-hierarchy reference, not a source of game rules or values.

## Finished roster card

- Header: faction, unit name, category tags, and current total points.
- Main body: unit artwork on the left where available; datasheet content on the right.
- Primary characteristics row, in this order: M, T, Sv, W, Ld, OC.
- Defensive values are displayed on a separate row directly beneath the primary characteristics. The defensive row is populated from the standard WarOrgan data model:
  - Invulnerable Save is stored as characteristic ID `Inv` in the same `StatLine.Stats` collection, immediately after `Sv` in the serialized stat order. The WarOrgan client recognizes `Inv` as a defensive characteristic and renders it on the lower defensive row.
  - Feel No Pain is stored as a Core Ability label, for example `Feel No Pain 5+`; it is not a synthetic `FNP` statline characteristic. The client must read this Core Ability and display its value **beside `Inv` on the same lower defensive row**.
- Do not display placeholder dashes as real defensive values. Omit a defensive cell when that characteristic does not apply.
- Display `Inv` and `FNP` side by side on the same defensive row directly beneath the primary characteristics. When either value is absent, show only the value that exists; never substitute a dash or a fabricated value.
- Weapons section is clearly separated into Ranged Weapons followed by Melee Weapons. Show full selected weapon profiles, including range, attacks, BS/WS, strength, AP, damage, and weapon abilities where available.
- Finished roster view shows only weapon profiles actually selected for the saved roster, respecting model/slot selections and repeated identical weapon choices. It must not show every legal option.
- Do not render empty weapon groups, literal '#' heading artifacts, or unselected options.
- Abilities section follows weapons and remains readable/expandable.
- Preserve the dark Death Guard visual language and restrained green/olive accents shown in the reference.

## Standard WarOrgan data contract

The standard source representation was verified against `WarOrgan.Data`'s ordinary WH40K 11e Death Guard and Chaos Knights rosters and the official `UnitImporter.AddStatlines` implementation:

- BSData's source characteristic `InSv` maps to WarOrgan characteristic ID `Inv`.
- `Inv` belongs to the model's actual statline and is serialized immediately after `Sv`; do not create an extra `StatLine` for it.
- `Feel No Pain N+` remains in `CoreAbilities` as the ability label and relevant model/ability text. Do not write a separate `FNP` characteristic into `StatLine.Stats`.
- Do not create a blank-named `StatLine` or fill one with defensive placeholders.
- Keep a unit's actual model-specific profiles and values. Do not copy a save onto model profiles to which it does not apply.
- Base size is not a displayed characteristic cell.

## Editor versus viewer

- Roster editor: expose all legal options and preserve slot-aware choices, including multiple identical weapons in distinct slots.
- Saved/finished roster viewer: show only the selected loadout and include applicable paid wargear in the displayed unit cost.
- Changing an editor selection must update the saved roster representation; reopening the roster must reproduce the selected loadout.

## Regression/acceptance checks

1. Defiler card displays the six primary characteristics in the required order, resolved by characteristic ID.
2. A model with an invulnerable save has `Inv` after `Sv` in serialized statline data and the installed client displays it on the separate defensive row.
3. A model with Feel No Pain retains `Feel No Pain N+` in CoreAbilities and the installed client displays it **beside Inv on the same defensive row**.
4. No synthetic `InSv` or `FNP` characteristic and no blank-name placeholder StatLine is emitted. The client must compose the defensive row from `Inv` plus the `Feel No Pain N+` Core Ability.
5. Conditional leader-only FNP is not represented as a baseline unit defensive value.
6. Ranged Weapons precede Melee Weapons; neither section appears if it has no selected profiles.
7. A unit with multiple legal options displays only the selected profiles in the finished roster.
8. Repeated identical weapons in different model/slot positions remain independently selectable and are not incorrectly collapsed.
9. Weapon profile columns and weapon abilities remain legible on iPhone and iPad layouts.
10. No empty accordion, stray '#' or unselected weapon option appears in the finished roster.
11. The editor continues to show legal alternatives; the viewer does not.

## Status

The converter now targets the standard WarOrgan data representation in a dedicated fix branch. These source/data checks do not prove that the installed WarOrgan 3.1 renderer visually places Inv and FNP on the requested lower row. That final device acceptance check still requires importing the tested build and viewing representative cards on the iPhone/iPad.
