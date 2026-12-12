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
