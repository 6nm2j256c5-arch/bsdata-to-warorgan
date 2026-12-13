# Army Rules feature-gate candidate — 13 December 2026

## Finding

The original assumption that only the global `ShowArmyRulesInViewer` preference could affect the Army Rules section was incomplete.

The shared model also exposes `DataSetDefinition.Features`. Its documented purpose is to hide optional app sections for features the dataset does not declare as supported. `DataSetFeatures.ArmyRules` is a distinct bit. The current import-test ZIP set `Features: All`, which advertised the Army Rules section as supported.

The current Death Guard dataset contains:
- `Death Guard.json`: exactly two top-level Army Rule records, `Deadly Demise` and `Nurgle's Gift (Aura)`.
- `Chaos Knights.json`: no Army Rule records.
- `Legiones Daemonica.json`: no Army Rule records.

Therefore, removing the *feature declaration* (not the rule records) is a plausible data-side way to make the app hide the Army Rules section in this dataset while preserving both full rule texts in the roster JSON. It does not change the global user preference and does not delete or rewrite the rules.

## Implementation

Added optional `BuildSettings.IncludeArmyRulesFeature` (defaults to `true` for compatibility) and converter CLI option:

```text
--hide-army-rules-section
```

The Death Guard build workflow passes this switch. The output definition retains every other applicable feature flag.

A regression test verifies:
- `DataSetFeatures.ArmyRules` is absent;
- the faction roster's full Army Rule record and text remain after JSON serialization/deserialization;
- normal dataset validation still succeeds.

The build workflow has an additional ZIP-level assertion requiring both expected Death Guard rule titles and non-empty text while rejecting the ArmyRules feature bit. It also checks that the Chaos Knights and Legiones Daemonica ally rosters have no Army Rules.

## CI/build result

Source head: `f95296d8012497512de45d390f2d3e900be7932e`.

All four workflows passed:
- CI: `49080340551`
- Death Guard focused integration: `49080340548`
- BSData source integration: `49080340569`
- Build Death Guard WarOrgan dataset: `49080340631`

The completed build reported 55 units across 3 rosters, zero warnings and zero errors. The structural audit passed. Official MFM reconciliation reported 55/55 unit rows, 9/9 detachments and 30/30 enhancements matched.

## Candidate ZIP

The inner WarOrgan import ZIP produced by the successful build is:

- File: `WarOrgan-3.1-ArmyRulesFeatureGate-test-2026-12-13.zip`
- Size: 47,666 bytes
- SHA-256: `e2dc646818f9963d3955c2bc11f35a75ea2aa1458779cc402d983e1140e94dfa`
- ZIP integrity: passed
- `DataSetDefinition.Features`: `Detachments, Stratagems, Enhancements, Dispositions, SecondaryMissions, ArmyListLimits` (ArmyRules deliberately absent)
- Both Army Rule records remain in `Death Guard.json`, with text lengths 767 and 1,399 characters.

This is a focused **test candidate**, not final client acceptance.

## Remaining device check

The model documentation establishes that unsupported features are intended to hide their optional app sections, but that is not direct proof of the current iOS 3.1 viewer behavior. The user must import this candidate and confirm that:
1. both Army Rule accordions disappear from the saved-roster viewer;
2. both rule records remain in the dataset (already independently verified in ZIP);
3. Detachments, Stratagems, Enhancements, Dispositions and Secondary Missions continue to appear and work.

Do not change the global `ShowArmyRulesInViewer` preference. Do not remove the two `ArmyRules` records. Do not describe the iOS visual result as fixed until it is confirmed on-device.
