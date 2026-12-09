# Wahapedia datasheet abilities: mapping plan

## Status

Design only. No datasheet ability data is imported by the current converter.
The live 11th-edition export workbook and CSVs have not yet been downloaded and validated
inside this converter's local runtime. All field names and joins below are hypotheses until
confirmed against the actual workbook and CSV headers.

Official export entry point:
https://wahapedia.ru/wh40k11ed/the-rules/data-export/

The export page confirms that it provides linked CSV files for datasheets, abilities and
stratagems, and that the files are updated as site content changes. It recommends attribution
when publishing a tool. The workbook linked from that page is the schema authority for each
downloaded snapshot.

An independent public card-generator project also documents downloading the workbook and
following its CSV links. Its 11th-edition updater reads `Factions.csv`, `Stratagems.csv` and
`Last_update.csv`, and handles structured HTML sections in stratagem/ability descriptions.
That corroborates the workbook-driven acquisition method and the need to preserve structured
markup. It does **not** validate the datasheet-to-ability relationship or the columns listed
below; its updater does not consume `Datasheets_abilities.csv` or `Abilities.csv`.
No third-party game-data files or generated data are copied into this repository.

## Hypothesis to verify: ability relationships

The intended relationship to investigate is:

```text
Datasheets.id
    1 ─── * Datasheets_abilities.datasheet_id

Abilities.id
    1 ─── * Datasheets_abilities.ability_id
```

These are candidate fields only, not confirmed live headers:

- `Datasheets.csv`: `id`, `name`, `faction_id`
- `Datasheets_abilities.csv`: `datasheet_id`, `line`, `ability_id`, `model`,
  `name`, `description`, `type`, `parameter`
- `Abilities.csv`: `id`, `name`, `legend`, `faction_id`, `description`
- `Factions.csv`: `id`, `name`, `link`

Do not implement joins or field fallbacks from this hypothesis. First inspect the actual
workbook's linked filenames, each CSV header and representative rows. In particular, verify
whether association rows carry their own text, whether `ability_id` can be empty, and which
table contains canonical ability text.

## Target mapping into WarOrgan

The existing `WarOrgan.Model.Unit.Unit` exposes
`List<UnitInfoSection> UnitAbilities`. Each section has `Title` and `Text`.
Therefore a basic ability import likely does not require changing the shared model.

Proposed mapping, subject to fixture validation:

1. Resolve a Wahapedia datasheet to a generated BSData unit only by an exact normalized
   unit name within the matching faction roster. Do not match globally by name alone.
2. Resolve datasheet and ability identifiers only after their actual column names and
   parent/child cardinalities are verified. Missing parents and duplicate IDs are reported,
   never guessed.
3. Preserve source ordering using a verified sequence/line field if one exists.
4. Use canonical ability text only after confirming which source table owns it. Do not assume
   an association-row fallback exists.
5. Preserve model-specific context in the section title (for example, `Model — Ability`)
   only if the actual export associates abilities with individual models; the target model
   has no separate model field in `UnitInfoSection`.
6. Use the ability name as `Title` and rules text as `Text`, after inspecting real examples.
   Do not append legends, type labels or parameters until their semantics are established.
7. Do not automatically move entries into `CoreAbilities`. That property is a list of names
   consumed by the dataset's core-ability definitions; a Wahapedia ability is not a WarOrgan
   core ability merely because its source type says so.
8. Deduplicate only exact repeats for the same unit, model context and verified ability
   identity. Do not collapse distinct model associations.

## Required validation before implementation

- [ ] Obtain the export workbook and linked CSVs through the documented local-cache process.
- [ ] Record workbook hash, retrieval time, `Last_update.csv` value and every CSV hash.
- [ ] Compare actual headers against the candidate fields above; fail closed on missing required
      columns or unexpected schema changes.
- [ ] Confirm relationship cardinalities and report orphan references, duplicate IDs and blanks.
- [ ] Inspect representative rows for a unit with several abilities, model-specific abilities,
      referenced abilities and any inline/unreferenced entries.
- [ ] Confirm exact unit-name matching coverage against BSData for the four review factions;
      produce a mismatch report rather than fuzzy-assigning units.
- [ ] Add synthetic tests for each verified row pattern, then a local-only real-export
      validation report. Never commit the CSVs or generated game data.

## Safety and source policy

The schema inspector is read-only. The eventual importer must also be deterministic and
read-only with respect to the source cache. Downloaded Wahapedia data and generated datasets
remain local; do not upload them as CI artifacts or commit them. Keep Wahapedia attribution
in the generated dataset documentation. Official Warhammer Community rules and points remain
a separate source stream and must not be overwritten by Wahapedia values.
