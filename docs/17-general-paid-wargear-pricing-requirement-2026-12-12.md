# General paid-wargear pricing requirement — 12 December 2026

## User requirement

Paid weapon options are not a Defiler-only exception. The Death Guard dataset and roster total must account for every paid weapon/wargear option listed in the current official Munitorum Field Manual for every in-scope unit.

For each unit, import every official MFM WARGEAR OPTIONS row with its exact unit, option/weapon name, replacement slot (where applicable), price and charging basis. The roster total must add the cost of the selected paid option(s), and only those selected options. Free options add zero.

The pricing implementation must support:
- any Death Guard unit with paid MFM options, not a hard-coded Defiler list;
- one or multiple independently priced slots on the same unit;
- the same paid weapon selected in two distinct slots, charged twice when the MFM price is per option;
- distinct options and different prices in each slot;
- multiple models carrying the paid option, using the MFM's stated per-model/per-option basis;
- no charge for an unselected option and no duplicate charge from both a slot definition and its granted weapon profile.

## Existing implementation findings

- PR #2 (defiler-paid-wargear-regression) contains a generic ApplyWargear method that resolves an override by unit + replacement slot + weapon, then creates a slot-specific WargearDefinition with a cost.
- The PR #2 regression fixture currently covers only Defiler: four override rows (two weapon choices in each of two slots).
- The PR #2 preflight/build workflow hard-codes Wargear.Count == 4 and describes those rows as Defiler-only. This must be replaced by complete, source-derived reconciliation for all paid options.
- The official MFM browser capture audit (docs/14) verified 63 unit-price rows and nine detachment cards, but explicitly states paid-wargear rows were not captured. The capture workflow must be extended to collect and validate every WARGEAR OPTIONS section.
- PR #2 is draft and must not be merged wholesale. Its generic slot-aware implementation is a candidate for isolated review/porting; the current main branch does not yet establish complete paid-wargear support.

## Required implementation and acceptance tests

1. Capture all official Death Guard MFM WARGEAR OPTIONS rows from the rendered official GW page, preserving source URL, version, capture time and page hash.
2. Reconcile every captured row against the Death Guard catalogue. Missing, duplicate, ambiguous or unmapped unit/slot/option rows fail closed before any points are changed.
3. Store the price on a slot-specific selectable option, not merely on a shared weapon profile. The selected roster composition must retain the slot identity.
4. Calculate the final unit/roster points from the base unit cost plus the sum of selected paid options, multiplied only according to the official MFM charging basis.
5. Test at least: a unit with one paid option; a unit with two paid slots; the same paid weapon selected in both slots; different paid options/prices in the slots; multiple models; unselected paid options; and failed reconciliation with no partial mutation.
6. Remove the hard-coded expectation of exactly four Defiler rows. Release gates must compare the complete captured MFM paid-wargear set to the complete override set.
7. Do not apply or publish prices from a partial capture. Re-run capture and reconciliation whenever the official MFM version changes.

## Release status

This document records the user's requirement and the verified engineering gap. It does not claim that general paid-wargear pricing has been implemented or that any MFM prices have been applied.