# Death Guard release gaps — 12 December 2026

## Scope

The requested release is **Death Guard only**. The Death Guard roster includes its permitted allied units: six Nurgle Daemons (Plague Legions) and 19 Death Guard-eligible Chaos Knights. Orks and Adeptus Custodes are outside this release and are not blockers.

## Latest verified Death Guard preview

Latest build run: `48989150255`  
Artifact: `16623120755` — `40K-11th-Death-Guard-preview-no-stratagems-1.7.0.0`  
Build commit: `11f1f36cb66994d0dd02fc8bd8824f7dd93365cc`

The build and structural audit succeeded. The preview contains:

- 55 units in the primary Death Guard roster: 30 Death Guard datasheets, 6 Plague Legions allies, and 19 Chaos Knights allies.
- 9 Death Guard detachments and all 30 Enhancements.
- 251 weapon profiles.
- 8 paid-wargear override mappings.
- Separate Legends output and allied roster aliases.

Official MFM v1.7 reconciliation: 55/55 unit rows matched; all 9 detachments and 30 Enhancements matched; no points, detachment, Enhancement, army-rule, detachment-rule, unit-ability or weapon-profile text mismatches. The structural audit reports no errors.

A separate unit-card data audit of the same ZIP also passed: all 55 units have statlines, weapon data and points; all 251 weapon profiles include Range, Attacks, Strength, AP, Damage and the appropriate BS/WS value; every weapon profile is reachable through starting wargear, a selectable option or a paid-wargear definition. The dataset contains 25 units with selectable wargear options and 14 paid/ability-granting WargearDefinitions across 6 units. This verifies the data payload, not the app's visual layout or selected-only roster display.

The previous 19 false-positive conditional-effect warnings have been eliminated by excluding detachment Enhancement/Upgrades wrappers from datasheet-effect extraction. The only remaining build warning is the Poxwalkers unit-count limit, which is currently informational and not enforced by WarOrgan.

## Poxwalkers army-list limit

Verified rule to represent:

- Default Death Guard limit: maximum 3 Poxwalkers units.
- Shamblerot Vectorium: maximum 6 Poxwalkers units.

The current preview adds an informational note to Shamblerot Vectorium. That note is visible content only; it does not prevent an illegal fourth or seventh selection.

A separate shared-model change is now proposed in [WarOrgan.Data PR #1](https://github.com/6nm2j256c5-arch/WarOrgan.Data/pull/1). It adds optional `FactionRoster.ArmyListLimits` defaults and `Detachment.ArmyListLimits` overrides, with builder validation. The converter has not yet been switched to that model contract, and the WarOrgan application must still enforce the effective limit when building/editing a roster. Do not mark the rule enforced until the app-side validator is implemented and tested.

The same shared-model PR also adds optional `Detachment.Color` metadata. The converter must assign a stable colour to each of the nine Death Guard detachments, and WarOrgan 3.1 must use the parent detachment's colour when displaying its Stratagems. The Stratagem `Category` field must continue to include the detachment name. Neither the colour values nor the iOS display have been integrated/tested yet.

## Stratagems

The latest preview still imports **0 Core Stratagems and 0 Death Guard detachment Stratagems**.

Current source coverage:

- 9 official-verified detachment Stratagems are structured in `data/official/death-guard-faction-pack-v1.4-stratagems.json` for Contagion Engines, Flyblown Host and Paragons of Putrescence.
- 6 Virulent Vectorium Stratagems have full text in the user's Wahapedia capture files; they are not yet structured in the overlay.
- The 10 Core Stratagems are present in the user's 11th-edition Core Rules capture, pages 56–57; they are not yet structured in the overlay.
- Full detachment rules text is still missing for 30 Stratagems across Mortarion's Hammer, Champions of Contagion, Tallyband Summoners, Shamblerot Vectorium and Death Lord's Chosen.

The overlay applier clears existing Core and detachment Stratagems before applying an overlay. Therefore, do not wire a partial overlay into the release build. Do not invent missing descriptions or treat workbook summaries as full rules text.

## Secondary Missions

Secondary Missions remain required. The current converter build does not include them.

The official Chapter Approved Mission Deck 2026–27 is the applicable 11th-edition deck. It contains 18 Secondary Mission cards; 4 are Fixed-eligible and 14 are Tactical-only (secondary cross-check: https://www.11th.help/secondary_missions.html). The user's Library contains the Core Rules and Event Companion references, but the actual Secondary Mission card text has not yet been located. The official Event Companion explains Fixed/Tactical selection; it is not a substitute for the mission-card descriptions.

A shared-model contract is now proposed in [WarOrgan.Data PR #1](https://github.com/6nm2j256c5-arch/WarOrgan.Data/pull/1): `DataSetDefinition.SecondaryMissions` with Name, Type, full Description and source metadata. This only provides a place to store mission content. The WarOrgan app must still implement the separate expandable **Secondary Missions** section in roster view, including expand/collapse, saved-roster viewing, scrolling and iPhone/iPad layout.

Do not populate the production list from summaries or older mission decks. Add entries only after the actual current deck cards and applicable errata are verified.

## Client validation identity limitation (Windows evidence; iOS 3.1 unverified)

The app-behaviour audit in `docs/07-app-behaviour.md` is based on a decompiled installed **Windows** client (file version 1.3.0). That client enables army-validation rules only for its two built-in dataset IDs; a custom dataset ID receives no army validation beyond the points cap. Reusing the built-in 11th-edition ID is not a safe workaround because it also activates hard-coded faction-specific rules keyed to unit and detachment names.

This finding is not yet verified against the user's **WarOrgan 3.1 iOS app**. The iOS app source and a runnable test environment are not present in the connected repositories. Do not assume the Windows behavior is identical on iOS: final iOS import and roster-validation testing must establish whether the new `ArmyListLimits` contract is consumed. If it is not, the iOS app must be updated to consume it for the custom Death Guard dataset ID.

The App Store's 3.1 release notes describe the generic data format, dataset management, UI updates, custom themes and faction colours, but do not document Secondary Missions or dataset-defined army-list limits. That absence is not proof that the app lacks support; it means we need an actual 3.1 iOS import/validation test rather than assuming either outcome: https://apps.apple.com/ru/app/war-organ/id6737458881.

## Application and final ZIP gates

The converter repository can generate the dataset ZIP, but it does not contain the WarOrgan iOS application. The connected GitHub repositories currently include the converter and the shared data-model fork; the application UI/army-validator source has not been located.

Before calling the Death Guard ZIP final:

1. Finish and validate all 10 Core and 45 Death Guard detachment Stratagem records; do not apply an incomplete overlay.
2. Integrate and enforce Poxwalkers 3/6 unit-count limits through the shared model and app validator.
3. Obtain and verify the actual 2026–27 Secondary Mission card text, populate the new model field, and implement the expandable app section.
4. Verify selected-detachment-only Enhancements/abilities, selected-only Wargear display, allied unit rules and Legends exclusion in WarOrgan 3.1.
5. Run the final MFM reconciliation and structural audit, then test import and roster editing on iOS.
6. Only then create the dated final Death Guard ZIP and Nginx deployment package.

The existing ZIP is a successful **preview build**, not the final rules-complete release.
