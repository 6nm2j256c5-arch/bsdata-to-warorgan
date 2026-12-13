# War Organ iOS 3.1 — developer support request

**To:** warorgan@gmail.com  
**Subject:** War Organ 3.1 iOS — request for client-side fixes and data-model integration

Hello,

I use War Organ 3.1 on iOS (iPhone/iPad) and maintain a Death Guard dataset for my rosters. The dataset converter and legacy import package have been tested, but several issues are in the client renderer/editor and cannot be fixed by changing the dataset alone.

Could you confirm whether the iOS app source or a developer workflow is available for implementing and testing these changes?

## Required client changes

1. **Saved-roster viewer — hide exactly two Army Rule rows for Death Guard:** `Army Rule: Deadly Demise` and `Army Rule: Nurgle's Gift (aura)`. Do not delete the rule records or globally disable Army Rules; suppress only these two rows in the Death Guard saved-roster viewer. No blank accordion or spacer should remain.

2. **Category routing:** show all 19 units from the separate Chaos Knights allied roster exactly once under `Allied Chaos Knights`, never under Character/Vehicle. Route Chaos Rhino only to `Dedicated Transport`, Mortarion and Typhus to `Epic Hero`, and Chaos Spawn to `Beast`. Preserve the original game keywords; category placement must be presentation-only.

3. **Unit statline layout:** keep the primary row as `M, T, Sv, W, Ld, OC`. Move `InSv` and `FNP`, when present, together to a second line directly below the primary row near Save. Keep the existing FNP callout visible.

4. **Selectable wargear table:** hide the visible `#` column heading only on units whose weapons are selected through wargear options. Preserve the numeric weapon counts and data. Units with inherent/fixed wargear already display correctly and must not be changed.

5. **Rhino second Combi-bolter slot:** the dataset already contains three independent option groups: (a) Combi-bolter OR Combi-weapon, (b) an additional Combi-bolter, and (c) Havoc launcher. The editor displays the second slot, but we need to verify it can be selected independently and that two Combi-bolter selections survive save, close, and reopen without collapsing into one.

6. **Secondary Missions reference:** add a read-only section immediately below Stratagems. Show all 18 missions with expandable instructions and scoring text. No mission selection, assignment, checkboxes, status or progress tracking.

## Already working — please preserve

The current saved-roster display of selected wargear is correct: weapons are separated into Ranged Weapons and Melee Weapons, and only selected/equipped profiles are shown. Please do not regress this behavior.

## Data and test status

The dataset/converter side has been tested:
- pinned-source integration suite: 18/18 tests passed;
- 55/55 MFM unit rows matched, 9/9 detachments and 30/30 Enhancements reconciled;
- legacy 1.7.1.0 ZIP passes structural validation and remains compatible with the released client schema;
- an extended model contract has been tested for category overrides and all 18 Secondary Missions, including ZIP serialization round-trip.

The current legacy package deliberately omits extended-only fields because the released War Organ 3.1 client rejects unknown JSON members. The app needs to adopt the extended model contract before those features can be consumed.

I can provide the iOS screenshots and a reproducible dataset/roster for device testing. Please let me know whether you can accept a detailed issue report or provide access to the relevant client-development process.

Thank you.
