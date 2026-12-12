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

---

## Update — implementation and official capture status, 12 December 2026

### What the current official MFM v1.7 capture actually contains

The latest official rendered-page capture (run 48962206857, artifact 16611008429, source SHA-256 `49fff431c1222500659a44ea1a4754c2815bb96b0a0bedada7c70a1f8ff5419c`) found:
- two paid rows in the Death Guard WARGEAR OPTIONS section, both for Defiler:
  - Heavy Reaper Autocannon — 15 points per option;
  - Hades Lascannon — 10 points per option (a 5-point reduction).
- zero unparsed WARGEAR OPTIONS rows.

The two options are legal replacements in two independent Defiler slots (heavy baleflamer and heavy missile launcher). The converter manifest therefore represents four unit/slot/weapon mappings. The 15-point Parasitic Woe-reaper sample is an Enhancement price, not a third WARGEAR OPTIONS row.

No other paid Death Guard WARGEAR OPTIONS row was observed in this v1.7 capture. Do not invent additional paid options. The generic mechanism is retained so any later official MFM paid option on another unit can be added without a Defiler-specific code path.

### Verified generic implementation tests

The current tested branch exercises the generic slot-aware applier with:
- Plague Marines using two separately priced slots;
- the same paid weapon selected in both slots and charged independently;
- multiple models selecting that paid option;
- Foetid Bloat-Drone as a second non-Defiler unit with its own paid option and price;
- Defiler's two official options mapped to both independent slots;
- a pending paid-pricing flag rejected before any roster mutation.

The pinned-BSData Death Guard integration also verifies the four Defiler slot definitions against the official MFM manifest. Standard CI passed (142 passed, 20 skipped, zero failures), and the Death Guard focused integration passed.

### Remaining acceptance gap

The converter tests verify the slot-specific cost data and a test-side sum of selected costs. They do **not** yet prove the final total in the actual WarOrgan 3.1 iOS client. The following remain mandatory before release:
- verify that the client adds each selected slot's `WargearDefinition.Cost` to the unit/roster total exactly once;
- verify unselected paid options add zero in the actual client;
- verify multiple models carrying a paid option are charged according to the MFM basis in the actual client;
- complete the all-record preflight so an unresolved paid mapping cannot leave any partially mutated in-memory roster;
- re-run the capture and reconciliation whenever the official MFM version/hash changes.

**Release status:** generic paid-wargear handling has passed converter-level tests across multiple units and slots. Actual WarOrgan 3.1 iOS roster-total verification is still outstanding; no final ZIP has been published.

### Capture hash stability

The rendered Warhammer Community page's raw SHA-256 changed between two captures even though all structured MFM price rows remained the same. Raw page hash is retained for provenance; the release gate now pins the normalized structured data instead. This prevents a cookie/UI markup change from being mistaken for a points change while still failing on any changed unit tier, detachment DP/disposition, Enhancement price or paid WARGEAR OPTIONS price.

Latest normalized data SHA-256: `e86cba8b97f83344f26296188e8cbe9c3678330bdc1536ab614c6e27d999a91f`. The automated rerun is pending.

### All-record price preflight added

The MFM price applier now validates all unit point tiers, detachment costs, Enhancement prices and paid-wargear slot mappings before mutating any price data. This includes verifying that each paid weapon is actually present as an option in the declared slot, and rejecting duplicate/conflicting unit-slot-weapon keys.

The new regression test deliberately places a valid Plague Marines point update before an invalid later Foetid Bloat-Drone slot. The applier rejects the manifest before applying the earlier point update. This closes the previous partial-price-mutation gap at converter level.

Latest standard CI: **143 passed, 20 skipped, zero failures**. The Death Guard focused integration and in-scope BSData integration passed as well. The actual WarOrgan 3.1 client-side final roster total and iOS import are still unverified.
