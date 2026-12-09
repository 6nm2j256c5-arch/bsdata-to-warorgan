# Wahapedia datasheet abilities: mapping plan

## Status

Design only. No ability data is imported by this document or by the current converter.
The live 11th-edition export workbook and CSVs have not yet been downloaded and validated
inside the converter runtime. Treat the field names below as a schema hypothesis to verify
against that workbook and its linked CSV headers before enabling an importer.

Official export entry point:
https://wahapedia.ru/wh40k11ed/the-rules/data-export/

The export page describes linked pipe-delimited CSV tables for datasheets, abilities and
other game data. It says the files are refreshed as the site content is updated and recommends
attribution when publishing a tool. The actual workbook remains the schema authority for each
downloaded snapshot.

## Expected ability relationship

The currently published schema description indicates this relationship:

```text
Datasheets.id
    1 ─── * Datasheets_abilities.datasheet_id

Abilities.id
    1 ─── * Datasheets_abilities.ability_id
```

Expected fields to confirm at runtime:

- `Datasheets.csv`: `id`, `name`, `faction_id`
- `Datasheets_abilities.csv`: `datasheet_id`, `line`, `ability_id`, `model`,
  `name`, `description`, `type`, `parameter`
- `Abilities.csv`: `id`, `name`, `legend`, `faction_id`, `description`
- `Factions.csv`: `id`, `name`, `link`

The association table may contain a populated `ability_id`; where present, the schema
description says the canonical ability fields should be taken from `Abilities.csv`.
The association row still carries the datasheet, line and model context. When
`ability_id` is empty, the association row's own name/description/type/parameter fields
may be the only available representation. This fallback must be confirmed against real
rows before implementation.

## Target mapping into WarOrgan

The existing `WarOrgan.Model.Unit.Unit` already exposes
`List<UnitInfoSection> UnitAbilities`. Each section has `Title` and `Text`.
Therefore a basic ability import does not require changing the shared model.

Proposed mapping, subject to fixture validation:

1. Resolve a Wahapedia datasheet to a generated BSData unit only by an exact normalized
   unit name within the matching faction roster. Do not match globally by name alone.
2. Resolve `datasheet_id` to `Datasheets.id`; resolve a non-empty `ability_id` to
   `Abilities.id`. Missing parents and duplicate IDs are reported, never guessed.
3. Sort association rows by numeric `line` where possible, preserving source order for
   non-numeric or tied values.
4. Use the canonical ability name and description when `ability_id` resolves. Otherwise
   use the association row fields only if the live export confirms that fallback.
5. Preserve model-specific context in the section title (for example, `Model — Ability`)
   because `UnitInfoSection` has no separate model field.
6. Use the ability name as `Title`; use the description as `Text`. Do not append the
   legend, type or parameter to the rules text until examples show how those fields are
   represented and whether the description already includes them.
7. Do not automatically move entries into `CoreAbilities`. That property is a list of
   names consumed by the dataset's core-ability definitions; a Wahapedia ability is not
   a WarOrgan core ability merely because its source type says so.
8. Deduplicate only exact repeats for the same unit, model context and canonical ability
   identity. Do not collapse the same ability across different models when the source
   associates it with different model entries.

## Required validation before implementation

- [ ] Download the official workbook and all expected CSVs to the local ignored cache.
- [ ] Record workbook hash, export retrieval time, `Last_update.csv` value and every CSV hash.
- [ ] Compare actual headers against the fields listed above; fail closed on missing required
      columns or unexpected schema changes.
- [ ] Confirm relationship cardinalities and report orphan `datasheet_id` and `ability_id`
      references, duplicate IDs and blank IDs.
- [ ] Inspect representative rows for a unit with several abilities, a model-specific ability,
      an ability with a populated `ability_id`, and an inline ability with no ID.
- [ ] Confirm exact unit-name matching coverage against BSData for the four current review
      factions; produce a mismatch report rather than fuzzy-assigning units.
- [ ] Add synthetic tests for each verified row pattern, then a local-only real-export
      validation report. Never commit the CSVs or generated game data.

## Safety and source policy

The schema inspector is read-only. The eventual importer must also be deterministic and
read-only with respect to the source cache. Downloaded Wahapedia data and generated datasets
remain local; do not upload them as CI artifacts or commit them. Keep Wahapedia attribution
in the generated dataset documentation. Official Warhammer Community rules and points remain
a separate source stream and must not be overwritten by Wahapedia values.
