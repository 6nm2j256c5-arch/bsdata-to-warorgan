# MFM applier integration gap — 2026-12-12

## Status

This is a code-path audit, not a claim that the importer is transactional.

The read-only `MfmImportPreflight.Validate` implementation is currently a standalone validator. The existing `MfmOverrideApplier.Apply` path does not call it and does not receive its provenance/plan. Therefore a passing preflight test does not gate the real dataset mutation path.

## Confirmed failure modes in the existing applier

Inspection of `tools/Converter/Emit/MfmOverrideApplier.cs` on `defiler-paid-wargear-regression` confirms:

- Missing faction roster: warning, then continue.
- Missing detachment for detachment points: warning, then continue.
- Missing unit for unit points: warning, then continue.
- Missing enhancement: warning, then continue.
- Missing paid wargear option/slot: warning, then continue.
- Missing weapon profile/stat: warning, then continue.
- Missing army rule, unit ability, or detachment rule: warning, then continue.
- Text replacements that do not match are warnings; other replacements and mutations continue.
- Missing enhancement removal target is a warning after other changes may already have occurred.
- Point application is enabled by the JSON string `PointsValidation == "verified-official-mfm"`; this is not cryptographically or structurally bound to the captured official page.

The method mutates the supplied roster objects as it iterates. A later failure cannot roll back earlier point, enhancement, wargear, profile, statline, keyword, or rule changes.

## Required integration design

Do not simply call the current preflight and then call the current applier: the current preflight only reconciles point-tier, detachment, and paid-wargear key/cost lists. It does not validate all mutation targets listed above.

Before any mutation, construct a complete immutable application plan from:
1. the exact official capture artifact and its provenance (version, official URL, UTC capture time, rendered-page SHA-256);
2. the exact candidate override file;
3. the target catalogue roster.

The plan must validate every operation the applier intends to perform:
- unique faction, unit, detachment, enhancement, army-rule, ability, weapon-profile, statline, and wargear-slot targets;
- all text replacement source strings and all removal/rename targets;
- exact unit point tiers, detachment costs, and paid wargear costs against the official capture;
- independent Defiler weapon slots, preserving each slot key and charging each selected paid upgrade exactly once;
- no unexpected candidate rows or silently ignored required rows.

Only after the entire plan passes may the importer mutate a private copy and publish/replace the target dataset. If the model layer cannot safely clone/replace the roster graph, use a validated mutation plan with a guaranteed no-fail commit phase and prove that guarantee in tests. Do not describe a pre-validation pass alone as transactional.

## Required regression tests

1. Late missing target (e.g. final enhancement removal) leaves the entire input dataset structurally identical.
2. Missing Defiler slot leaves both Defiler slots and every other unit unchanged.
3. One mismatched official cost prevents all point and non-point changes.
4. A text replacement mismatch prevents all changes, rather than applying the remaining replacements.
5. Duplicate/ambiguous targets prevent all changes.
6. Exact successful import updates both independent Defiler slots and sums their selected costs once each.
7. A manually edited `PointsValidation` string without matching capture provenance cannot enable points.
8. The real Death Guard candidate and captured official MFM artifact pass the same production validator used by the importer.

## Release gate

Keep the MFM point flag pending and do not produce/release the final database ZIP until the production applier consumes the official capture provenance and the failure-atomicity tests pass.
