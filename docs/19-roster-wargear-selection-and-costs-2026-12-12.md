# Death Guard roster wargear selection, display and cost rules — 12 December 2026

## User-visible requirement

The roster editor must expose the legal wargear choices for the selected unit and model composition. After the roster is saved, the roster-view card must show only the weapon profiles actually selected for that roster. It must not show alternative or replaced profiles as if the unit carried them.

The selected loadout must also be reflected in the army total whenever the official rules/model data assigns a cost to that upgrade or wargear choice. A weapon profile by itself does not create a surcharge: only an explicit, sourced cost attached to the selected option is charged.

## What the current WarOrgan data model already supports

The target model audit in [02-target-model.md](02-target-model.md) establishes these supported structures:

- `ModelWargear.InitialWargear`: the model's default selected weapon-set IDs.
- `ModelWargear.Options`: legal replacement/addition choices, including `Max`, `PerXModels`, `Replaces`, and choice item IDs.
- `WargearDefinition`: a selectable key with optional `Cost`, granted abilities/weapons, and stat/weapon/datasheet adjustments.
- `WeaponSet`: a selectable display grouping containing one or more weapon profiles.
- `ModelComposition.UpgradeCost`: an explicit per-model upgrade cost.
- `UnitUpgrade.Cost`: an explicit unit-level upgrade cost.

The builder validation requires every non-`NeverFilter` weapon profile to be selectable through initial wargear, an option, or a selectable definition. All referenced IDs must resolve. The validator also rejects unsupported multiple `ModelWargear` option groups on one model composition; keep mixed loadouts in one supported option group or split model compositions where required.

## Cost calculation contract

The installed-app behaviour audit in [07-app-behaviour.md](07-app-behaviour.md) confirms that the app adds:
1. `ModelComposition.UpgradeCost` per upgraded model (those models are removed from the ordinary model-count tier before base unit points are calculated);
2. `WargearDefinition.Cost` per model carrying that wargear key;
3. `UnitUpgrade.Cost`;
4. the selected enhancement's cost.

The ordinary datasheet points tier remains the base cost. The selected upgrade surcharge must be added exactly once and only for the selected option / affected model count. Do not add a second surcharge merely because a weapon profile is present in `WeaponSet.Weapons`.

MFM paid wargear is a separate source domain from the unit's base model-count tiers. Every paid choice needs an explicit mapping from the official MFM label to the correct selectable wargear key, including its model-count/per-model semantics and, where relevant, the weapon slot it replaces.

## Defiler regression requirement

Defiler has two independent weapon slots. Preserve separate option keys and separate replacement groups for those slots. Selecting a paid weapon in slot A must not:
- replace or charge slot B;
- unlock the same weapon in both slots unless the datasheet explicitly allows it;
- collapse both selections into one generic key;
- cause the final card to display the unselected alternative profile.

Existing slot-specific handling and tests from PR #2 are to be reused after review, not rewritten or flattened.

## Required verification before release

- [ ] For every Death Guard unit with selectable wargear, enumerate the default loadout and all legal option/replacement choices from the datasheet.
- [ ] Verify that each option has stable IDs and correct `Replaces` semantics.
- [ ] Verify that roster-view output contains only the default/selected weapon sets and granted weapon profiles; no unselected alternatives.
- [ ] Verify that editor options remain available even though unselected options are hidden in roster view.
- [ ] Verify official paid costs against the captured Games Workshop MFM, not Wahapedia-only values or inferred prices.
- [ ] Verify cost multiplication: per model, per unit, or per option as stated by the source.
- [ ] Verify selected options are charged once, unselected options zero times, and free options zero points.
- [ ] Add tests for changing a choice, removing a choice, multiple models, and Defiler's two independent slots.
- [ ] Add an end-to-end roster calculation test that checks base unit tier plus selected upgrade costs against the expected total.
- [ ] Confirm the rendered card in the installed WarOrgan app; the dataset schema alone cannot prove the UI's final filtering behaviour.

## Current evidence and limits

The recovered Death Guard candidate and official MFM v1.7 reconciliation already establish the base points for 30 Death Guard datasheets and all nine detachment DP values. The official capture exposes paid-price samples for Defiler's Heavy Reaper Autocannon (15 points) and Hades Lascannon (10 points), and the candidate has slot-specific Defiler options. This is not yet a complete paid-wargear audit for every Death Guard unit.

No points are changed by this document. No ZIP is built or published. Roster-view filtering and actual installed-app rendering remain explicit verification gates.


## Legends exclusion — mandatory roster filter

The user has explicitly required that **any Death Guard unit moved to Warhammer 40,000 Legends must not appear when building a roster**.

Apply this rule consistently:
- Exclude Legends datasheets from the selectable Death Guard unit catalogue in the roster editor.
- Do not show Legends units in search, add-unit lists, suggested units, or ordinary roster-building flows.
- Apply the exclusion at the data/import validation layer as well as the UI filtering layer, so an old cached/imported record cannot accidentally become selectable.
- Keep current, non-Legends Death Guard datasheets available according to the current official matched-play sources.
- Do not confuse a unit being absent from one current MFM capture with being a Legends unit. The exclusion status must be grounded in an official Warhammer Community / Games Workshop Legends publication or current official datasheet status.
- If a datasheet's Legends status is uncertain or conflicting, do not silently classify it; flag it for review and keep it out of the selectable roster until verified.

Required tests:
- [ ] Every Death Guard datasheet marked Legends is absent from the roster editor's selectable catalogue.
- [ ] Legends units cannot be added by search or stale cached records.
- [ ] Current non-Legends units remain selectable.
- [ ] A Legends status change is reflected after the next official-data refresh.
