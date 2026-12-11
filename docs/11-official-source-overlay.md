# Official-source Death Guard data overlay

## Purpose

The generic BSData converter is not an authoritative Games Workshop data importer. It can extract model-compatible structures, but its current builder does not populate Core Stratagems and it cannot prove that community catalogue values match current official publications.

The Death Guard deliverable therefore needs a curated official-source overlay. This document defines its contract before implementation so unverified values cannot silently enter the release ZIP.

## Input layout

Keep the overlay outside the generic extractor's inferred BSData values. A future implementation should load a versioned JSON manifest with:

- `schemaVersion`: overlay format version;
- `faction`: exactly `Death Guard` for this phase;
- `rulesetVersion`: official edition/pack identifier;
- `effectiveDate`: date the data becomes legal;
- `sources[]`: official document title, URL, publication date, version and affected data categories;
- `records[]`: typed records with stable source identity, target entity identity, fields, and evidence status.

Every record must include `sourceId`, `sourceUrl`, `sourceVersion`, `effectiveDate`, and `verificationStatus`. Allowed statuses are `official-verified`, `official-partial`, and `unconfirmed`. Release validation must reject unconfirmed records for required gameplay fields.

## Supported record families

1. Datasheet/unit and model composition.
2. Unit/model points, model-count tiers and repeat-unit tiers.
3. Weapon profiles and weapon abilities.
4. Wargear options, replacement slots and paid upgrade costs.
5. Unit abilities and army rules.
6. Leader/Attached Unit eligibility.
7. Detachments, DP cost, Force Dispositions, tags and restrictions.
8. Detachment effects and Enhancements, including eligibility and cost.
9. Core and detachment Stratagems, including CP cost, Phase, When, Target, Effect, Restrictions and Options.
10. Secondary Missions, with full rules text and mission metadata.

## Current verified Death Guard v1.4 stratagem inventory

The checked-in overlay `data/official/death-guard-faction-pack-v1.4-stratagems.json` contains the nine detachment Stratagems published in the official v1.4 Faction Pack: three each for Contagion Engines, Flyblown Host and Paragons of Putrescence. Their names, 1CP costs, When, Target and Effect fields have been checked against the PDF text on pages 2–4 (PDF pages 1–3, zero-indexed). The Agravus Spasms detection-range wording was corrected to preserve the source's `+6\"` notation. It intentionally contains no Core Stratagems. The other six Death Guard detachments in the wider dataset do not receive guessed or legacy Stratagem entries from this source. Applying the official overlay clears pre-existing Core and detachment Stratagem lists before adding the verified records, so unverified third-party entries cannot leak into a build.

## Merge policy

- Official overlay values take precedence over BSData-derived values for the same field.
- BSData may supply a candidate structure only when the official source does not contradict it; the final field must still be marked unconfirmed until checked.
- Wahapedia is never a release authority. It may create a reconciliation warning, not a value override.
- Never merge by display name alone. Use stable IDs where available; otherwise require an explicit reviewed mapping key.
- Preserve distinct weapon slots even when two slots have the same displayed option name.
- Preserve unit-count and model-count dimensions independently in points tiers.
- Keep source provenance in the build report/README; the WarOrgan runtime model has no provenance property on individual records.

## Stratagem mapping

Map official Core Stratagems to `DataSetDefinition.CoreStratagems` with `Category = "Core"`.

Map detachment-owned Stratagems to the owning `Detachment.Stratagems` list and set `Category` to the exact detachment name. This is the available identity field in the pinned WarOrgan model; do not invent a `DetachmentName` property.

Preserve the complete official `When`, `Target`, `Effect` and `Restrictions` text. `Phase` is a normalized display field and must be generated from an explicit tested mapping table; it must never replace or rewrite `When`. Preserve option-level CP costs in `StratagemOption.CPCost`.

## Release gates

- Every included record has a source reference and effective date.
- Every required gameplay field is official-verified.
- No out-of-scope faction records are present.
- No unsupported/unknown points modifiers are silently applied.
- Wargear selection costs and repeat-unit tiers are tested independently.
- Core plus selected-detachment Stratagem counts match the official source inventory.
- Detachment DP and incompatibility checks pass for each battle size.
- Secondary Missions are present and complete.
- WarOrgan builder validation and actual in-app ZIP import are recorded separately; a successful CI build alone is not proof of client behaviour.
