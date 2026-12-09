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

## Official Warhammer Community sources

The local PDF cache check verifies only documents explicitly listed in the user's local manifest. The online Wahapedia check does not claim to discover current Warhammer Community publications or live MFM faction data. Official MFM discovery remains a separate implementation task; the live MFM page is an interactive application and must not be treated as parsed point data until structured faction rows and their version are validated.

## Privacy and repository policy

Source exports, populated manifests, official PDFs and generated game datasets remain in local/private caches. They must not be committed to this repository or uploaded as public CI artifacts.
