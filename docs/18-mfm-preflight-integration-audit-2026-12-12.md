# MFM preflight integration audit — 12 December 2026

## Purpose

Record the exact safety boundary before connecting PR #6's read-only validator to PR #2's existing MFM applier. This is an audit only: it does not apply points, change dataset JSON, merge PRs, or create a release archive.

## Verified repository state

- PR #2, branch `defiler-paid-wargear-regression`, head `c6517840f0a3abe46ff36f52bca51b4ef5bf1a69`: contains `MfmOverrideApplier`, point tiers, detachment points, paid wargear and two distinct Defiler weapon-slot keys.
- PR #5, branch `work/death-guard-official-mfm-capture`, head `00510ffa0e0a144d27a23784f664e8dcc19cd380`: official MFM capture stage; remains draft/open.
- PR #6, branch `work/death-guard-mfm-preflight`, head `e891a35ce05fed630cde06f632d18797f78af4be`: read-only preflight and real-candidate reconciliation report; remains draft/open. Its PR description records 145 passed and 17 skipped tests. The skipped tests require the external BSData catalogue.

## Findings from direct source inspection

### 1. PR #6 validator is not yet an artifact-bound approval

`MfmImportPreflight.Validate` currently checks:
- that the source URL is HTTPS on the rendered Games Workshop host;
- that the timestamp has zero UTC offset;
- that the supplied hash has 64 hexadecimal characters;
- that caller-supplied key collections match each other;
- that supplied candidate costs equal supplied `OfficialCost` values.

It does not open or hash the captured artifact, parse the captured MFM JSON, or independently derive the expected keys and official costs from that artifact. A syntactically valid but unrelated 64-character hash passes the provenance-shape check. The test fixture demonstrates this: it uses a fabricated hash and only three unit-tier keys, three detachments and two wargear slot keys. The passing unit tests therefore establish validator behaviour for synthetic inputs, not full-catalogue evidence binding.

### 2. PR #2 applier mutates while it validates targets

`MfmOverrideApplier.Apply` loops through the overrides and mutates detachment and unit points immediately. Missing units or detachments are warnings followed by `continue`; they do not abort the operation. Other override sections can also produce warnings after earlier point mutations have already happened. Its `PointsValidation == verified-official-mfm` switch is a manually supplied string, not a cryptographic link to a specific capture and reconciliation manifest.

Therefore, simply calling the current preflight and then the current applier is not yet a proven atomic import boundary. The applier must first build and validate a complete immutable application plan against the actual roster and official snapshot, then apply the plan only after every required check succeeds. Missing, duplicate or unexpected in-scope targets must fail before the first mutation. Existing unrelated faction records must not be deleted as a side effect.

### 3. Scope count must distinguish faction datasheets from allies

The official MFM capture reports 36 datasheet names in its Death Guard page: 30 Death Guard datasheets plus six Plague Legions allied datasheets. The Death Guard-only WarOrgan deliverable must retain the 30 faction datasheets and explicitly exclude the six allies. Do not describe all 36 as Death Guard roster entries.

### 4. Paid wargear is a separate gate

The capture artifact audit says it has no structured paid-wargear price rows. The reconciliation notes record visible official price samples, including Defiler Hades Lascannon and Heavy Reaper Autocannon, and the existing applier has four slot-specific Defiler entries. These observations do not yet prove that every paid option in the candidate is covered by a parsed, artifact-bound official price manifest. Keep paid-wargear approval independent and fail closed when a required option has no verified official price.

## Required implementation sequence

1. Add a checked-in fixture derived from the exact captured official MFM artifact, retaining its source URL, version, capture timestamp, rendered-page hash and archive hash. The fixture must contain all 30 in-scope Death Guard datasheets and all model/unit-count price tiers, all nine detachments and their DP, and only those paid-wargear rows that are actually supported by official evidence. Keep the six allies explicitly excluded.
2. Generate the required-key manifest from the recovered immutable BSData snapshot (source commit `ad3ad6ca2a664455e8380ef67aa708089a47adc9`) and the official fixture; do not hand-author a shortened list.
3. Compare candidate values and official values from the fixture itself, not from caller-provided duplicate values. Include exact unit-count/model-count tier matching and all nine DP values.
4. Introduce a validation/planning phase that resolves every target against the actual roster and records the exact mutation set without changing any model.
5. Apply only the fully validated plan. Add regression tests proving a missing, duplicate, unexpected or mismatched target leaves every original points list, detachment cost and paid-wargear definition unchanged.
6. Keep non-point rules, stratagem overlays and release packaging outside this points-import approval unless they receive their own source-specific validation.
7. Run full CI and the real catalogue integration tests. Do not claim the 17 skipped tests passed.
8. Only after all release gates pass, build and inspect the Death Guard-only ZIP; actual WarOrgan 3.1 iOS import remains a separate manual verification.

## Current release status

- No point values were changed by this audit.
- No PR was merged.
- No release ZIP was built.
- PR #6 remains a foundation, not a production-ready import gate.
- Next coding step is artifact-bound fixture/manifest generation, followed by a two-phase plan/apply integration. Do not wire the existing preflight directly to the current mutating applier.
