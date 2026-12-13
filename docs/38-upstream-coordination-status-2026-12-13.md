# Upstream coordination status — 13 December 2026

## Why coordination is required

The official upstream shared-model repository is `zenchovey/WarOrgan.Data`. Its README explicitly says the model is tied to the WarOrgan app, changes can affect whether the app can read a dataset, and model changes should be discussed via an upstream issue or `warorgan@gmail.com` before submitting a model change.

The current working repository `6nm2j256c5-arch/WarOrgan.Data` is a fork of `zenchovey/WarOrgan.Data`. Its `master` branch is still exactly the upstream initial commit `45f934b8efcf4c988cd2cfd124458d78f09920c7`. The prototype work is isolated in the fork feature branch / Draft PR #1; no commit was made to upstream master.

## What has been proposed in the fork

- Optional `Unit.CategoryOverride`, validated against `DataSetDefinition.CategoryKeywords`.
- `DataSetFeatures.UnitCategoryOverrides` to gate client consumption.
- Presentation-only precedence: one display category per unit, without modifying `Keywords` or `FactionKeywords`.
- Death Guard routing examples: Mortarion/Typhus → Epic Hero; Chaos Spawn → Beast; Chaos Rhino → Dedicated Transport; all 19 roster-provenance Chaos Knights → Allied Chaos Knights.
- A separate optional Secondary Missions section with 18 read-only mission entries. The UI behavior remains a client responsibility.

The converter's pinned-source extended-mode test has passed, including a ZIP round-trip that verifies the category overrides and mission records survive serialization. This validates the prototype data contract; it does not mean the installed WarOrgan client supports it.

## Upstream contact attempt

A GitHub Issue was prepared for `zenchovey/WarOrgan.Data`, but the connected GitHub integration returned HTTP 403 `Resource not accessible by integration` when creating an issue in the upstream repository. Therefore:
- No upstream issue has been filed.
- No email has been sent.
- The model PR in the fork remains Draft and must not be merged as though the app developer had accepted the contract.

The published War Organ support email is `warorgan@gmail.com`. A copy-ready request is available at `docs/37-war-organ-ios-support-request-2026-12-13.md`; it should be reviewed and sent by the user or submitted by someone with the appropriate upstream GitHub permissions.

## Release gate

Do not produce an extended dataset ZIP for import into released WarOrgan 3.1 until the app/model maintainer confirms compatibility and the app implements the corresponding reader/UI. Continue to keep the legacy 1.7.1.0 package free of extended-only fields. Keep the final release blocked on device acceptance of the remaining UI requirements.
