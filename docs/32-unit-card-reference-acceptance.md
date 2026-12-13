# WarOrgan unit card reference and acceptance criteria

Date: 2026-12-13

## Reference

Use the saved Defiler unit-card image from 2026-12-11 as the visual reference for the finished roster viewer. It is a layout and visual-hierarchy reference, not a source of game rules or unit values.

## Finished roster card

- Header: faction, unit name, category tags, and current total points.
- Main body: unit artwork on the left where available; datasheet content on the right.
- Primary characteristics row, in this order: M, T, Sv, W, Ld, OC.
- Defensive characteristics are displayed in a separate, immediately adjacent row below the primary characteristics: InSv and FNP. Do not fabricate a value when a characteristic is absent.
- Keep FNP especially noticeable when present: retain the existing/top-of-card FNP callout where that card layout supports it, while also showing the value in the defensive row beneath the primary stats. Do not move FNP into the primary stat row or replace ordinary Save with it.
- Weapons section is clearly separated into Ranged Weapons followed by Melee Weapons. Show full selected weapon profiles, including range, attacks, BS/WS, strength, AP, damage, and weapon abilities where available.
- Finished roster view shows only the weapon profiles actually selected for the saved roster, respecting model/slot selections and repeated identical weapon choices. It must not show every legal option.
- Do not render empty weapon groups, literal '#' heading artifacts, or unselected options.
- Abilities section follows weapons and remains readable/expandable.
- Preserve the dark Death Guard visual language and restrained green/olive accents shown in the reference; the image itself is not a requirement to duplicate pixel-for-pixel.

## Stat characteristic resolution

The shared model represents a statline as a collection of `Characteristic` records with `Id`, `Value`, and optional `Description`; it does not expose separate typed properties for Move, Toughness, Save, Wounds, Leadership, Objective Control, Invulnerable Save, or Feel No Pain.

Therefore the client must resolve values by the characteristic `Id`, then render them in the agreed presentation order. Do not assume that the source collection's current array position is the UI position, and do not infer a missing characteristic from another value. The primary row is ordered by the IDs `M`, `T`, `Sv`, `W`, `LD`, `OC`; the secondary defensive row uses `InSv` and `FNP`. Unknown future IDs must not shift or replace these named cells.

## Editor versus viewer

- Roster editor: expose all legal options and preserve slot-aware choices, including multiple identical weapons in distinct slots.
- Saved/finished roster viewer: show only the selected loadout and include applicable paid wargear in the displayed unit cost.
- Changing an editor selection must update the saved roster representation; reopening the roster must reproduce the selected loadout.

## Regression/acceptance checks

1. Defiler card displays the six primary characteristics in the required order, resolved by characteristic ID.
2. If present, InSv and FNP appear in the defensive row below the primary row; missing values are omitted cleanly.
3. If FNP is present, its existing prominent top-of-card callout is retained where supported, in addition to the defensive row.
4. Ranged Weapons precede Melee Weapons; neither section appears if it has no selected profiles.
5. A unit with multiple legal options displays only the selected profiles in the finished roster.
6. Repeated identical weapons in different model/slot positions remain independently selectable and are not incorrectly collapsed.
7. Weapon profile columns and weapon abilities remain legible on iPhone and iPad layouts.
8. No empty accordion, stray '#' or unselected weapon option appears in the finished roster.
9. The editor continues to show legal alternatives; the viewer does not.

## Status

This document records the agreed client behavior and visual reference. It does not claim that the installed WarOrgan 3.1 client has been changed or that these UI checks have passed. Client source access and on-device verification remain release gates.
