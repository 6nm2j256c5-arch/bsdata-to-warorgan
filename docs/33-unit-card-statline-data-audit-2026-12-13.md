# Unit-card defensive characteristic audit — 14 December 2026

## Reference comparison

The ordinary WH40K 11th-edition rosters in the upstream `WarOrgan.Data` repository were inspected directly, including Death Guard and Chaos Knights, along with `WarOrgan.Data.BsdataImport/UnitImporter.cs`.

The upstream importer establishes the standard representation:

- Primary model values are written in order `M, T, Sv, W, LD, OC`.
- When the source profile includes `InSv`, the importer writes the corresponding WarOrgan characteristic as `Inv`, immediately after `Sv` in the same `StatLine`.
- `Feel No Pain N+` remains a `CoreAbilities` entry (and ability text where applicable), not a `FNP` characteristic in the statline. For card presentation, its numeric value must be shown beside `Inv` on the same lower defensive row.
- No second empty/anonymous statline is created to hold defensive characteristics.

## Defect found in internal dataset v1.7.2.0

Inspection of `WarOrgan_DeathGuard_Invul_FNP_v172.zip` found 55 unit records across:

- Death Guard: 30 units.
- Chaos Knights: 19 units.
- Legiones Daemonica: 6 units.

All 55 records contained a second, blank-named defensive StatLine. These anonymous lines were not how the ordinary WarOrgan data represented Inv or FNP. The experimental normalizer also emitted the nonstandard IDs `InSv` and `FNP`, which diverged from the upstream contract. The previous dataset audit incorrectly interpreted the existence of these lines as evidence of correct row handling; that conclusion is withdrawn.

## Converter changes in the dedicated fix branch

- Map BSData source characteristic `InSv` to standard WarOrgan ID `Inv`.
- Preserve the value in the same named model StatLine and place it immediately after `Sv`.
- Keep existing `Feel No Pain N+` CoreAbilities and ability text; remove the synthetic `FNP` statline value.
- Drop blank-named Unit profiles before creating StatLines.
- Never fabricate missing Inv/FNP values or copy model-specific saves to unrelated profiles.
- Add regression tests for migration of old InSv/FNP cells, standard Inv serialization, FNP CoreAbility retention, missing values, conditional leader FNP and blank profile filtering.

## Verification boundary

The branch's source files and test cases have been reviewed, but a successful CI/test run has not yet been observed. The required visual behavior is `Inv` and `FNP` side by side on the same lower defensive row. The installed WarOrgan iOS client has not been modified in this repository and visual device verification has not yet been performed. Do not release a replacement dataset until the branch tests pass, all three in-scope rosters are audited, and an imported sample card is visually checked.
