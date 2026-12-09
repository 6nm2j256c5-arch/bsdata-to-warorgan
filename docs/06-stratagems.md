# Stratagems

## Current status

The first-target BSData catalogues do not contain stratagem entries. Wahapedia's current-edition 11th-edition Data Export page provides a CSV export for datasheets, abilities and stratagems:

- Export page: https://wahapedia.ru/wh40k11ed/the-rules/data-export/
- Export workbook: https://wahapedia.ru/wh40k11ed/Export%20Data%20Specs.xlsx
- The workbook links the CSV files by identifier. The downloader follows the workbook relationships and fetches the complete 21-file export set, not just the three files consumed by the current stratagem importer.
- The export page says the files are updated as the site is updated and recommends mentioning Wahapedia when publishing a tool.

The local downloader and CSV importer have been added to the converter. They have synthetic tests, but the live workbook and CSVs have not yet been downloaded and validated from the converter runtime. Do not treat the integration as complete until that check and a full WarOrgan dataset build pass.

## Target mapping

The existing WarOrgan model already supports:

- Core stratagems in `DataSetDefinition.CoreStratagems`.
- Faction/detachment stratagems in `Detachment.Stratagems`.
- `Stratagem{Name, Category, CPCost, Phase, When, Target, Effect, Restrictions, Options}`.
- `DataSetFeatures.Stratagems` to enable the viewer.

The importer reads the pipe-delimited CSV export, maps `faction_id` through `Factions.csv`, and matches faction and detachment names against the BSData rosters. Unmatched factions or detachments are reported; they are not guessed. Current implementation extracts the WHEN, TARGET, EFFECT and RESTRICTIONS sections as plain text and maps labelled +CP blocks to `StratagemOption`. The shape is covered by synthetic tests; validation against the live export and any other option patterns remain open.

## Local cache and acquisition

Decision D13: use a persistent cache outside the repository and outside the generated dataset output folder.

Default location: `%LOCALAPPDATA%/bsdata-to-warorgan/cache/wahapedia` on Windows, or the platform's local application-data folder.

Files:

- All 21 CSVs listed by the current 11th-edition workbook: `Factions.csv`, `Datasheets.csv`, `Datasheets_abilities.csv`, `Datasheets_keywords.csv`, `Datasheets_models.csv`, `Datasheets_options.csv`, `Datasheets_wargear.csv`, `Datasheets_unit_composition.csv`, `Datasheets_models_cost.csv`, `Datasheets_stratagems.csv`, `Datasheets_enhancements.csv`, `Datasheets_detachment_abilities.csv`, `Datasheets_leader.csv`, `Stratagems.csv`, `Abilities.csv`, `Enhancements.csv`, `Enhancements_wargear.csv`, `Detachment_abilities.csv`, `Detachments.csv`, `Detachments_chapter_dp.csv` and `Last_update.csv`.
- `cache-index.json` with the workbook URL, per-file source URLs, download timestamps, SHA-256 hashes and byte counts.

Only `Factions.csv` and `Stratagems.csv` are currently consumed by the stratagem importer. Downloading the other 19 files does not mean they have been mapped into WarOrgan yet.

Commands:

```
warorgan-converter cache download
warorgan-converter cache status
warorgan-converter cache download --refresh
warorgan-converter cache clear --yes
```

To build a dataset with the cached stratagems:

```
warorgan-converter convert --bsdata <BSData-folder> --output <output-folder> --dataset-id <your-id> --wahapedia-csv <cache-folder>
```

Acquisition rules:

- Read `robots.txt` before each download and stop if a requested path is disallowed.
- Use one connection at a time and wait at least two seconds between requests.
- Use a descriptive User-Agent identifying this project.
- Never bypass a 403 or 429 response; stop and report the blocked URL. A user may place the published CSV files into the cache folder manually.
- A populated cache is reused without network requests unless `--refresh` is supplied.
- A refresh is downloaded into a separate staging directory and structurally validated before it replaces the active cache. If acquisition or validation fails, the previous known-good cache remains in place.
- No downloaded Wahapedia data, generated dataset, or ZIP is committed to this repository.

## Scope and attribution

Only the standard 11th-edition core and faction detachment stratagems are intended for import. Boarding Actions, Combat Patrol, Crusade and other out-of-scope modes are excluded. The current importer includes exact `Core Stratagem` rows and faction rows with a detachment association; real-export verification must confirm the complete category mapping.

Wahapedia's export page recommends attribution. Generated dataset README files must identify Wahapedia as the stratagem source. The export contains copyrighted game content and is for the user's personal local use; do not publish or redistribute generated datasets.

## Remaining work

- [ ] Run the downloader against the live 11th-edition workbook and all 21 CSVs; verify actual row counts, headers, workbook relationships and `Last_update.csv` from the local cache.
- [ ] Verify current core stratagem count, faction coverage, CP costs, categories and phases against the live export.
- [x] Implement and synthetically test labelled optional +CP blocks as `StratagemOption` entries.
- [ ] Validate option extraction against all real export patterns, including unlabelled “Or” alternatives.
- [ ] Check all faction and detachment name variants against the BSData catalogues; resolve only documented aliases and report all other mismatches.
- [ ] Run the complete converter on the full BSData 11th-edition catalogue set and pass WarOrgan builder validation.
- [ ] Import the generated ZIP into WarOrgan and spot-check core and detachment stratagems in the app.


## Read-only schema and relationship inspection

After the cache passes the structural integrity check, run:

```bash
dotnet run --project tools/Converter -- cache inspect
```

The inspector prints the observed headers and logical row count for each cached table, counts empty and duplicate primary `id` values, and checks candidate `*_id` references when the column name corresponds to another exported table. It reports matched and orphan references without changing the cache or the generated dataset. Candidate relationships are diagnostic: a reported orphan must be checked against the actual workbook schema and source semantics before treating it as a data defect.

This command is a local read-only diagnostic; it does not import datasheets or abilities. The live workbook and CSVs must still be downloaded and inspected before deciding on a production mapping.

## Local export integrity check

After downloading the 21 published CSV files, run:

```bash
dotnet run --project tools/Converter -- cache validate
```

Use `--cache <folder>` to validate a non-default cache. The validator checks every expected file for presence, strict UTF-8 decoding, a non-empty and non-duplicated header, consistent field counts, and at least one data record in `Last_update.csv`. It counts logical records rather than physical lines, so quoted descriptions containing pipes or line breaks do not inflate row counts. A terminal delimiter and an optional UTF-8 BOM are tolerated.

The command is read-only and exits non-zero if any file fails. It reports per-file row and column counts; it does not claim the content is current or semantically correct, and it does not import any additional CSV tables. Live export validation and schema-by-schema mapping remain separate tasks.


The downloader also keeps the exact `Export Data Specs.xlsx` workbook in the ignored local cache and records its URL, SHA-256 and byte size in `cache-index.json`. A cache without this workbook is no longer considered complete, so a normal download fills the missing schema snapshot. This lets later validation compare actual CSV headers with the schema version that accompanied the export.

## Inspect an already staged export without downloading

If the CSVs were copied into the existing workspace manually (for example, under `data/wahapedia`), do not run `cache download` merely to inspect them. Use the offline helper:

```bash
bash scripts/inspect-local-wahapedia.sh
```

Or pass the existing folder explicitly:

```bash
bash scripts/inspect-local-wahapedia.sh /path/to/existing/wahapedia-folder
```

The helper runs only `cache validate` and `cache inspect` against that folder. It makes no network requests and does not change or upload the CSVs. It reports whether the export workbook and downloader index are present; manually staged CSVs can still be structurally inspected without those two metadata files, but their provenance must be confirmed separately.
