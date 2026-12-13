# Unit-card statline data audit — 13 December 2026

## Scope

Independent inspection of the three roster JSON members extracted from the internal WarOrgan dataset build 1.7.0.0:

- `Death Guard.json`: 30 datasheets / 30 statlines.
- `Chaos Knights.json`: 19 datasheets / 19 statlines.
- `Legiones Daemonica.json`: 6 datasheets / 6 statlines.

Total: 55 datasheets and 55 statlines.

## Results

Every statline begins with the exact six primary characteristic IDs in this order:

`M, T, Sv, W, LD, OC`

No statline failed this primary-order check. No unexpected characteristic IDs were found.

Defensive characteristics are present as optional values:
- `InSv`: 39 statlines.
- `FNP`: 2 statlines.

The two FNP-bearing Death Guard records are:
- Poxwalkers — FNP 5+.
- Mortarion — InSv 4+ and FNP 5+.

The data supports the agreed two-row presentation without inventing missing values. InSv and FNP are represented as separate characteristic IDs after the six primary stats.

## Rendering implication

The shared model's `StatLine.Stats` is a collection of generic `Characteristic` objects with `Id`, `Value`, and optional `Description`; it does not expose typed properties for each stat. The client should therefore resolve by `Characteristic.Id` and explicitly lay out the agreed cells. It must not depend on incidental array indexes as the only mapping rule, nor allow an unknown future characteristic to shift the six primary cells.

The agreed UI remains:
- Primary row: M, T, Sv, W, Ld, OC.
- Secondary defensive row directly beneath: InSv and FNP, omitting absent values.
- Preserve the prominent FNP callout at the top of the card where that established card layout supports it; the defensive-row value remains present as well.

## Latest CI verification

The latest converter PR head at this checkpoint is `fd4186a2b56bd4e5149a0cefb2b436aa6deb4fd8`. All four GitHub Actions workflows completed successfully for that exact commit:

- CI: run `49077341064`.
- Death Guard focused integration: run `49077341065`.
- BSData source integration: run `49077341066`.
- Build Death Guard WarOrgan dataset: run `49077341045`.

The dataset build job completed all listed steps successfully, including converter tests, pinned BSData integration tests, MFM audit scripts, Nginx deployment-package tests, official MFM reconciliation, dataset build, and artifact upload. The optional external stratagem-overlay download was skipped; the committed complete overlay path succeeded.

The shared-model PR head `7f533db48764cac0a31d5a8852ec769ae6765651` also has a successful model build workflow run `49030163944`.

These CI results validate the converter and shared-model repository builds. They do not execute or validate the installed WarOrgan iOS client.

## Client source availability check

A fresh listing of repositories visible to the linked GitHub account returned only the converter repository and the shared data-model repository. No WarOrgan iOS application repository was visible in that account listing. The app-side rendering and device acceptance gate therefore remains blocked on access to the actual iOS client source.

## Verification boundary

This is a static audit of the internal dataset artifact plus CI evidence, not a test of the installed WarOrgan iOS renderer. It does not prove that the app maps IDs correctly, positions the rows correctly, or displays the FNP callout. Those checks remain open until the iOS client source is available and the updated app is imported and visually checked on device.

The artifact remains an internal validation build, not the final user ZIP.
