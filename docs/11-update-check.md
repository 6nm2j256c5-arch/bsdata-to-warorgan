# Update check

The converter's update check is read-only. It never downloads a replacement dataset, changes the accepted cache, or applies source data.

## Local inspection

```sh
warorgan-converter update check
```

This validates the local Wahapedia CSV snapshot and the integrity of the official PDF cache. It reports cache timestamps and any version/effective-date metadata recorded in the official PDF manifest.

A missing local cache is not evidence that the upstream publisher has no newer release.

## Remote Wahapedia publication check

```sh
warorgan-converter update check --online
```

The optional online check:
1. Reads Wahapedia's robots.txt and stops if the required paths are disallowed.
2. Opens the 11th-edition export page and follows the current workbook link.
3. Reads the workbook relationships to locate Last_update.csv.
4. Reads only Last_update.csv and compares its timestamp with the local cached copy.

It does not download the 21-table export, write cache files, or activate data. Requests are spaced by two seconds. HTTP 403/429 responses are not retried or bypassed.

The Last_update timestamp is a publisher-provided export timestamp, not a row-by-row content diff and not proof that all four configured faction datasets have been imported. A changed timestamp should lead to a separate download, validation, diff and approval workflow.

## Official Warhammer Community publication listing

The same `--online` command reads the official Warhammer 40,000 downloads page and extracts the displayed Munitorum Field Manual update date. It checks robots.txt, spaces requests, and does not download the MFM PDF or parse faction point rows.

This date is a discovery signal only. It must not be treated as a verified MFM faction dataset or as proof that any Death Guard, Chaos Knights, Orks or Adeptus Custodes point values have been imported. The live MFM is an interactive application; faction data still requires a separate verified structured-data adapter and validation before import.

The local PDF cache check verifies only documents explicitly listed in the user's local manifest.

## Privacy and repository policy

Source exports, populated manifests, official PDFs and generated game datasets remain in local/private caches. They must not be committed to this repository or uploaded as public CI artifacts.


## Scheduled publisher marker monitor

The `Source update monitor` GitHub Actions workflow runs daily at 06:17 UTC and can also be started manually. It checks the Wahapedia `Last_update.csv` timestamp and the MFM date displayed on the official Warhammer Community downloads listing. It remembers only those two publication markers in the Actions cache.

If either marker changes after the initial baseline, the workflow opens a GitHub issue asking for review. It does not store source CSVs, PDFs, points rows, or generated datasets in the public repository or CI artifacts. It does not automatically import or activate changed game data.

Scheduled workflows run from the repository's default branch. While this work remains on the draft `wahapedia-integration` branch, the monitor can be tested with `workflow_dispatch`; daily scheduling becomes active only after the workflow is merged into the default branch.

This is the safe first automation layer. Full automatic dataset refresh still requires:
- a complete, validated Wahapedia importer for the tables that contribute to the WarOrgan dataset (currently only stratagem import is implemented);
- a verified structured capture/parser for faction rows from the interactive official MFM (the current browser probe is diagnostic only);
- a private delivery/approval path for generated game-data ZIPs.

Until those parts are complete, an alert is a signal to review and build, not a claim that the WarOrgan database has already been updated.
