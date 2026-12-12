# MFM implementation reuse audit — 12 December 2026

## Why this audit exists

Before implementing another MFM applier, inspect all existing branches and pull requests. This document records what is already implemented and what is not safe to reuse as-is. It is an engineering audit, not approval to apply points or publish a dataset.

## Existing implementations found

### PR #2 — `defiler-paid-wargear-regression`

PR: https://github.com/6nm2j256c5-arch/bsdata-to-warorgan/pull/2  
Inspected head: `c6517840f0a3abe46ff36f52bca51b4ef5bf1a69`

Contains:
- `tools/Converter/Emit/MfmOverrideApplier.cs`
- `tools/Converter/Overrides/MFM-2026-12-09-v1.7.json`
- `tests/Converter.Tests/MfmOverrideApplierTests.cs`
- `tools/Converter/Extract/PointsExtractor.cs`
- `tools/Converter/Extract/WargearExtractor.cs`
- paid wargear handling and regression tests for two separate Defiler weapon slots.

CI on the PR head previously passed (run `48503843573`). This is useful tested work and must be reviewed before any new implementation.

### PR #4 — `mfm-candidate-reconciliation`

PR: https://github.com/6nm2j256c5-arch/bsdata-to-warorgan/pull/4

Contains additional roster reconciliation and MFM audit work, including a candidate converter for four factions. It is not a Death Guard-only implementation and has unresolved roster mappings. It must not be merged wholesale for this task.

### Older `wahapedia-integration` branch

Contains read-only MFM extractors/reconcilers and a transactional applier. The applier is not safe to port unchanged: it warns and skips unmatched detachments and can remove catalogue detachments absent from the candidate snapshot. It also has a broader four-faction scope and belongs to a highly divergent branch.

## Critical review of PR #2 applier

The current PR #2 `MfmOverrideApplier.Apply` is not a transactional, fail-closed points importer:
- It enables points using a manually set `PointsValidation = verified-official-mfm` string.
- It updates matching detachment costs immediately and only warns when a detachment is missing.
- It updates matching unit points immediately and only warns when a unit is missing.
- It does not bind the approval flag to a specific captured source version, source URL, rendered-page hash or reviewed reconciliation report.
- It processes other overrides in the same pass; there is no all-record preflight that guarantees no mutation occurs if any required mapping is missing or ambiguous.

Therefore the PR #2 applier and its JSON must **not** be copied into main or used to change points without a safety layer. Its existing Defiler slot-specific wargear implementation and tests are valuable and should be retained for later integration review.

## Verified official capture evidence

The isolated PR #5 capture was validated against the rendered official Games Workshop Death Guard MFM page:
- MFM v1.7;
- 63/63 point rows parsed, zero unparsed;
- all nine detachment cards captured;
- source page SHA-256 and retrieval timestamp stored in the artifact.

The capture is an evidence snapshot only. It does not prove that the local override JSON is complete or that all candidates are reconciled to the current WarOrgan catalogue. In particular, the capture JSON has no paid-wargear price rows. Paid wargear must be audited separately against the official source.

## Required design before applying any MFM points

1. Preserve the existing capture artifact and its provenance.
2. Build a read-only reconciliation report for Death Guard units, every model/copy tier, all nine detachments, and paid wargear as a separate domain.
3. Require exact one-to-one mappings for every in-scope official candidate; unknown, missing, duplicate or ambiguous mappings block application.
4. Require the candidate snapshot to be complete and tied to the official source version, source URL, capture timestamp and SHA-256.
5. Preflight every proposed mutation before changing any in-memory roster object.
6. Apply only after the entire Death Guard preflight passes. Never delete units or detachments automatically because they are absent from a partial catalogue.
7. Add regression tests proving failed preflight leaves all points and detachments unchanged.
8. Keep official stratagem ingestion separate from MFM points application.

## Release and publication guardrails

- Death Guard remains the only immediate faction scope.
- Warhammer Community is the points/rules authority; third-party sources are secondary cross-checks only.
- Do not create or publish a user ZIP until explicitly approved and all gates pass.
- Do not run public artifact workflows that upload a dataset ZIP.
- No WarOrgan 3.1 iOS import has yet been confirmed.
- No MFM point changes are applied by this audit.


---

## Update — implementation review on 12 December 2026

The latest working branch is `work/bsdata-source-integration-2026-12-12`. It must be reviewed independently of the older PR #2 branch; neither branch has been merged.

### Latest verified MFM capture

The official MFM v1.7 capture now includes:
- 63 unit-price tiers across 36 datasheets;
- nine detachment DP/disposition cards;
- 30 Enhancement prices;
- two paid Defiler WARGEAR OPTIONS price rows (15 pts Heavy Reaper Autocannon; 10 pts Hades Lascannon);
- zero unparsed point, Enhancement or WARGEAR OPTIONS rows.

Source SHA-256: `49fff431c1222500659a44ea1a4754c2815bb96b0a0bedada7c70a1f8ff5419c`. Capture run 48962206857, artifact 16611008429.

The six Nurgle Daemon datasheets are included as PLAGUE LEGIONS allies. The current manifest imports them from the Chaos Daemons library, preserves LEGIONES DAEMONICA, adds PLAGUE LEGIONS, and grants LEGIONES DAEMONICA through Tallyband Summoners only.

### Current branch implementation

The current branch has a separate `MfmRosterImportApplier` for the six ally imports and detachment keyword gate, followed by `MfmOverrideApplier` for MFM points, detachment costs, enhancements and paid wargear. This separation avoids duplicating import work in the price applier.

The `DetachmentExtractor` now scans the global Enhancements group and nested detachment-specific `... Upgrades` groups, while leaving datasheet-embedded enhancement groups to their existing unit-specific path. This fixed six previously unresolved upgrade mappings without regressing the unit-embedded enhancement test.

The generic paid-wargear regression now covers:
- Plague Marines with two independent paid slots;
- the same paid weapon in both slots;
- multiple models selecting the paid option;
- a second non-Defiler unit, Foetid Bloat-Drone, with its own paid option and price;
- Defiler's two official paid options mapped independently to both slots;
- pending paid-pricing validation rejected before roster mutation.

### Latest CI evidence

On the latest tested source branch:
- Standard CI: **success**, 142 passed, 20 skipped, 0 failed.
- Death Guard focused integration: **success**.
- In-scope BSData source integration: **success**.
- Official MFM capture: **success**.

The broad all-catalogue integration suite previously reported failures in unrelated factions. The current source-integration workflow is explicitly scoped to Death Guard and approved allies, plus a catalogue-load smoke test; it is not evidence that unrelated factions are ready.

### Remaining safety gap

The roster import pass performs a preflight for all requested library imports before mutation. The MFM price applier is fail-closed and rejects unverified point/paid-pricing snapshots or unresolved mappings, and the build stops before ZIP publication. However, the price applier still needs a full all-record preflight that proves every unit, detachment, Enhancement, paid option and slot mapping before changing any in-memory roster object. A thrown exception currently prevents publication, but this is not yet the same guarantee as a completely transactional price apply.

### Release status

- No final ZIP has been created or published.
- No Nginx deployment package has been certified.
- No import into WarOrgan 3.1 on iPhone/iPad has been confirmed.
- Official Stratagem ingestion, Legends filtering, Secondary Missions, UI/card review, dataset update/history validation and the final integrity audit remain open.
- Chaos Knights are not imported as a separate roster; any allowed allied Knight datasheets still require official rule/source reconciliation.

**Decision:** keep PR #2 and PR #7 as drafts. Do not merge either wholesale. Continue from the current source branch, complete the transactional price preflight and remaining product checks, then prepare a dated release candidate only after all gates pass.

### Normalized MFM source pin

The first automated comparison correctly exposed that raw rendered-page SHA-256 can change while the extracted MFM data remains identical. Capture run 48962639763 passed the inline checks (63 tiers, nine detachments, 30 Enhancements, two paid wargear rows) but failed the first reconciliation attempt only because its raw page hash differed from the prior capture.

The validator now computes a canonical SHA-256 over the actual structured data (unit tiers, detachment DP/dispositions, Enhancement prices and WARGEAR OPTIONS prices). The latest canonical data hash is `e86cba8b97f83344f26296188e8cbe9c3678330bdc1536ab614c6e27d999a91f`; the manifest stores this separately from the raw source hash. The rerun must pass before this reconciliation is considered complete.

### Price preflight closed — 12 December 2026

The current branch now performs a complete price-mapping preflight before applying any MFM price changes. It validates every target unit, point tier, detachment DP row, Enhancement price, paid-wargear unit/slot/weapon mapping, duplicate key and positive cost. A missing late paid slot rejects the entire pricing pass before an earlier valid unit-price row can mutate the roster.

Regression test: `Pricing_preflight_rejects_a_late_missing_paid_slot_before_any_price_mutation`. It asserts that the earlier Plague Marines point value remains unchanged and no Bloat-Drone wargear definition is written when the later slot mapping is invalid.

Latest standard CI after this change: **success**, 143 passed, 20 skipped, zero failures. Death Guard focused integration and in-scope BSData integration also passed.

The remaining release checks are no longer blocked by a partial price-apply design. They are blocked by the remaining data/UI/source tasks and actual WarOrgan 3.1 import verification. The live-capture-to-manifest normalized-data reconciliation has been added and is awaiting its latest workflow result.


---

## Update — ally roster validation and generalized paid-wargear capture — 12 December 2026

### Official Death Guard MFM v1.7 recapture

The latest live capture workflow now validates paid WARGEAR OPTIONS generically. It no longer hard-codes two rows or a Defiler-only card. The current official Death Guard page yields:
- 63 unit-price tiers across 36 datasheets;
- nine detachments;
- 30 Enhancement prices;
- two paid WARGEAR OPTIONS rows, both currently shown under Defiler;
- zero unparsed price or WARGEAR OPTIONS rows.

The manifest expands those two official options into four independent Defiler slot mappings. The converter also has a generic regression test using Plague Marines and Foetid Bloat-Drone, including repeated paid selections across distinct slots and multiple models. This establishes that the mechanism is not Defiler-only; the current official MFM capture simply has no other Death Guard paid-wargear rows.

### Current build failure — Plague Legions ally roster

The latest build workflow still fails before ZIP creation with:

`Unknown allied faction: 'Legiones Daemonica'.`

This is not a points mismatch. The shared WarOrgan.Data validator resolves each `FactionAlly.FactionKeyword` to a registered faction roster using `DataSetDefinition.GetRosterName`. The app-behaviour audit (section 3, Rosters and allies) confirms that every ally must have its own registered `FactionInfo` and roster file, loaded by faction keyword and filtered through `UnitIncludeRules`.

The current import pass places the six daemon datasheets directly into the Death Guard roster, then declares `Legiones Daemonica` as an ally. That does not satisfy the WarOrgan model contract: no separate roster is registered for the `Legiones Daemonica` keyword. The correct next step is to create a dedicated, restricted allied roster containing only the six approved Nurgle daemon datasheets, register its matching `FactionInfo`, and point the Death Guard ally entry to that roster. Their official MFM points must be applied to that ally roster. Do not solve this by making the daemon datasheets ordinary Death Guard units or by removing the ally gate.

### Chaos Knights ally scope

A separate official Chaos Knights MFM v1.7 capture workflow now passes. The Death Guard build still reports 19 Chaos Knights ally candidates as excluded because the Chaos Knights roster is not yet integrated. The approved scope remains allied units only, not a full Chaos Knights primary-faction dataset. Before importing them, preserve the official Dreadblades restriction (either one TITANIC CHAOS KNIGHTS model or up to three WAR DOG models, not both) and establish how WarOrgan 3.1 can enforce it; the current custom-dataset validation audit says ordinary ally unit-count restrictions are not enforced for a non-built-in dataset ID.

### Current verification snapshot

- Standard CI: success.
- Death Guard focused integration: success.
- BSData source integration: success.
- Death Guard official MFM capture: success.
- Chaos Knights official MFM capture: success.
- Death Guard dataset build: failed at ally roster validation; no ZIP or Nginx package was emitted.

No branch was merged and no final dataset artifact was published.
