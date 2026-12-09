# Official Warhammer 40,000 rules sources

This document records the official reference material supplied for the 11th-edition dataset work.
The repository is public, so **do not commit the supplied PDF files or extracted copyrighted rule text**.
Keep source PDFs in a local/private build cache; commit only source metadata, conversion code, and
non-infringing validation reports.

See also [the structured MFM integration notes](12-official-mfm-structured-integration.md) for the verified capture/parse/validate/diff approach and the boundary between publication metadata and actual faction point rows.

## Sources received

| Source | Version / status shown in the file | Intended use |
|---|---|---|
| Core Rules | PDF supplied 2026-12-08; no version label recorded here | Reference for universal rules and terminology; not a source for faction-specific datasheets or points |
| Death Guard Faction Pack | v1.3; legal for matched play from 2026-09-30 | Supplementary detachments, detachment rules, stratagems, enhancements, datasheets, FAQs/rules updates |
| Chaos Knights Faction Pack | v1.2; legal for matched play from 2026-08-26 | Supplementary detachments, detachment rules, stratagems, enhancements, Imperial Armour datasheets, FAQs/rules updates |
| Death Guard Munitorum Field Manual | v1.6 | Unit, wargear, enhancement and detachment point values; leader/support attachment information |
| Chaos Knights Munitorum Field Manual | v1.6 | Unit, wargear, enhancement and detachment point values; leader/support attachment information |
| Adeptus Custodes Munitorum Field Manual | v1.6 | Unit, wargear, enhancement and detachment point values; leader/support attachment information |
| Orks Munitorum Field Manual | v1.6 | Unit, wargear, enhancement and detachment point values; leader/support attachment information |

The supplied set therefore covers four factions for initial points-source checks. It contains two Faction
Packs (Death Guard and Chaos Knights), not four. Adeptus Custodes and Orks currently have MFM files only.

## Source precedence and data ownership

1. **Warhammer Community is the authoritative rules and points source.** Use its current Core Rules,
   Faction Packs, Munitorum Field Manual, FAQs, errata and balance-update publications for official
   rules wording, points, effective dates and corrections. Record the exact publication/version and
   source provenance; never infer numeric values from preview summaries.
2. **Wahapedia is the primary structured game-data export.** Use its 11th-edition CSV tables for
   datasheets, models, profiles, wargear, abilities, stratagems, enhancements, detachments and related
   relationships. The downloader retrieves all 21 export files, but only a subset is currently consumed;
   unmapped tables must be integrated and validated before claiming full coverage.
3. **BSData is a supporting catalogue/structure source**, used to help resolve unit composition,
   model and wargear relationships, stable catalogue identifiers and fields not yet available in the
   structured Wahapedia mapping. It does not override official Warhammer Community rules or points.
4. **Core Rules and Faction Packs** are parsed as official rules sources wherever their content is
   representable in the existing WarOrgan model. Unsupported clauses must be reported, not silently dropped.

If two sources disagree, retain source provenance and report the conflict. Do not silently overwrite
BSData fields with PDF text. Points from an older MFM must be marked with that source version/date and
must not be described as current without checking the latest official publication.

## Integration design

- Add a source registry for official downloads with faction, document type, version, effective date,
  official landing page, retrieval timestamp and SHA-256.
- Download PDFs into a cache outside the Git working tree (for example
  `$XDG_CACHE_HOME/bsdata-to-warorgan/official-pdfs` or a workflow temporary directory).
- Extract PDF text and page images in CI; preserve page numbers and extraction warnings.
- Parse the MFM into normalized point records (unit name, size/model-count tier, points, wargear cost,
  requisition threshold, leader/support text, detachment name and DP).
- Parse Faction Packs into normalized records for detachments, rules, stratagems, enhancements,
  datasheets and rules updates. Preserve source page references.
- Merge only fields that have a direct target-model mapping. Generate a conflict/unmapped report for
  anything ambiguous or unsupported.
- Keep Core Rules as a separately versioned reference input; only map universal rules that the
  WarOrgan dataset actually needs.
- Add regression fixtures based on small, manually transcribed examples with page references; do not
  check in complete official PDFs or large copied blocks of their text.

## Initial validation scope

Use the supplied sources to validate the four available faction MFM extracts:
Death Guard, Chaos Knights, Adeptus Custodes and Orks.
Use the Death Guard and Chaos Knights Faction Packs to test faction-rule extraction first.
Do not claim complete Faction Pack coverage for Adeptus Custodes or Orks until their packs are supplied
or downloaded from the official source.

## Official source portal

- [Warhammer 40,000 downloads](https://www.warhammer-community.com/en-gb/downloads/warhammer-40000/)
- [Live Munitorum Field Manual](https://mfm.warhammer-community.com/en)

**Important source-format change:** Warhammer Community moved the Munitorum Field Manual from a replaceable PDF to a live, interactive web manual. Games Workshop states that the online manual updates when the Warhammer 40,000 app updates. The downloads portal currently labels the MFM entry as updated 14/10/2026, while the December 2026 update was announced for 9 December. Therefore the supplied v1.6 screenshots are a historical input for the current review task; do not assume v1.6 remains the latest MFM after the December update is published.

The existing `official download --manifest` command downloads approved PDF assets only. It does **not** yet synchronize the live MFM web pages. Add a separate live-MFM source adapter that:
- discovers the current version/update metadata from the official Warhammer Community page;
- retrieves each faction's live MFM content from the official `mfm.warhammer-community.com` site;
- preserves faction, source URL, observed version/update date, retrieval timestamp and SHA-256;
- parses unit tiers, requisition thresholds, wargear costs, leader/support associations, detachment DP, Force Dispositions and enhancements;
- produces a read-only diff and BSData reconciliation report before any values can be used in a dataset.

Do not guess or hard-code undocumented API endpoints. First inspect the live site's public page/network structure and record the actual stable retrieval mechanism. Until this adapter is implemented and validated, the supplied PDF captures remain review inputs only and must not be labelled as the latest official points dataset.

The portal is the discovery point for the latest official files. Record the exact file version and
effective date from each downloaded document; do not rely on a hard-coded PDF URL remaining stable.



## Wahapedia CSV export cache

The Wahapedia downloader now reads the export workbook and downloads all 21 CSV files listed by the
11th-edition specification, including datasheets, abilities, keywords, models, options, wargear,
unit composition, model costs, stratagems, enhancements, detachment abilities, leaders and the
last-update marker. The files are cached locally with URL, retrieval time, SHA-256 and byte count in
`cache-index.json`. This expands the download stage only; it does not claim that every CSV table is
already mapped into the WarOrgan model. The current stratagem importer remains a partial consumer.

## Current downloader interface

The converter now has an `official` cache command. It accepts a small JSON manifest whose
`downloadUrl` values are copied from the current official Warhammer Community download portal.
This deliberately avoids hard-coding unstable asset URLs or scraping around the portal.

Example manifest entry (replace the empty `downloadUrl` with the exact current PDF asset URL):

```json
[
  {
    "id": "death-guard-mfm",
    "title": "Death Guard Munitorum Field Manual",
    "faction": "Death Guard",
    "documentType": "Munitorum Field Manual",
    "version": "1.6",
    "effectiveDate": null,
    "landingPage": "https://www.warhammer-community.com/en-gb/downloads/warhammer-40000/",
    "downloadUrl": ""
  }
]
```

Commands:

```bash
warorgan-converter official download --manifest official-sources.json
warorgan-converter official status
warorgan-converter official download --manifest official-sources.json --refresh
warorgan-converter official clear --yes
```

The downloader accepts HTTPS URLs only from `warhammer-community.com` subdomains, checks that
the response is actually a PDF, stores files outside the repository by default, and writes
`official-pdf-index.json` with version metadata, retrieval time, byte count and SHA-256.
The manifest and cache remain user-local; do not commit actual PDFs or the populated manifest
with direct asset URLs. Page-aware PDF text extraction and an initial MFM points-candidate parser
are now implemented as separate CLI stages. The MFM parser output remains review-only: it does not
yet update WarOrgan points, and faction-pack rule extraction is not implemented.


## Live online MFM retrieval (initial four-faction adapter)

The December 2026 preview articles are change summaries, not a complete points table. For example, the 8 December Forces of Chaos preview confirms increases for 20-model Poxwalker units, Mortarion, Typhus and Myphitic Blight-haulers, but does not state their exact new costs. Never infer numeric point values from these preview articles; obtain them from the live MFM and retain the article as explanatory provenance:
- [December update – Forces of Chaos (8 December 2026)](https://www.warhammer-community.com/en-gb/articles/moqhz9rf/warhammer-40000-december-update-forces-of-chaos/)
- [December update – Forces of the Imperium (8 December 2026)](https://www.warhammer-community.com/en-gb/articles/xtb6voup/warhammer-40000-december-update-forces-of-the-imperium/)

Official publication-state check (9 December 2026, refreshed search): the Warhammer Community downloads portal still labels its Munitorum Field Manual as updated **14 October 2026**. The official 7 December core-rules preview says the quarterly update would land on Wednesday 9 December and promises a comprehensive change log on the current MFM page; the 8 December faction previews still say the update drops the following day and do not provide numeric Death Guard costs. Thus the publisher's announced release date has arrived, but the official portal listing has not yet confirmed the new MFM revision in the latest indexed snapshot. Do not mark December points as imported or current until the live manual's displayed version/content or a dated official change log is verified. Sources: [7 December core-rules preview](https://www.warhammer-community.com/en-gb/articles/1hsti6ax/warhammer-40000-december-core-rules-updates-this-week/), [8 December Forces of Chaos preview](https://www.warhammer-community.com/en-gb/articles/moqhz9rf/warhammer-40000-december-update-forces-of-chaos/), [official downloads portal](https://www.warhammer-community.com/en-gb/downloads/warhammer-40000/). Games Workshop's [new app announcement](https://www.warhammer-community.com/en-gb/articles/dv1aslrr/new40k-new-app-for-a-new-edition/) says the online manual updates alongside the Warhammer 40,000 app.

The official online manual is a single interactive application at `https://mfm.warhammer-community.com/en`; faction selection is client-side. The converter fetches this official root page rather than guessing undocumented per-faction routes. It creates local review artifacts scoped to the requested factions, but the retrieved HTML may be only the application shell if the site renders its tables client-side. The first live fetch must confirm that actual points tables are present before the output is treated as usable source data.

A historical technical lead was identified: [BSData/wh40k-11e-mfm](https://github.com/BSData/wh40k-11e-mfm). Its indexed documentation describes a structured scraper with a pure Cheerio parser, polite HTTP fetch/retry, and optional Playwright capture for Legends and rules panels that are absent from server HTML. Its indexed changelog describes YAML faction snapshots, a points CSV, schema files and versioned change history.

**Current availability is unverified and the GitHub API now returns 404** for the repository, its README/source paths and raw file URLs. Search-engine caches still expose older documentation and changelog pages, but they are not a live source and cannot establish current data freshness. Secondary reporting ([Holywizy, 13 November 2026](https://holywizy.com/blog/bsdata-shut-down-games-workshop-dmca-list-builders/); [Spikey Bits, 13 November 2026](https://spikeybits.com/gw-hits-bsdata-with-dmca-notices-37-warhammer-repos-gone/)) attributes the disappearance of BSData repositories to a November 2026 Games Workshop DMCA request; these are not official legal notices and are recorded only as context, not as a verified legal finding.

Do not build a runtime dependency on this repository or copy its historical data. Its indexed architecture can inform our own implementation, but before any future reuse we would need to verify that the repository is restored or a legitimate successor exists, inspect the actual licence and current source, and review permitted use. No upstream code or game data has been copied into this repository.

The preferred path for this project is therefore to retrieve and validate the official live MFM directly, using a real browser only if the official page requires client-side rendering. Do not guess undocumented endpoints, and do not treat cached search snippets or historic YAML as current points.

The converter's current adapter is only a diagnostic HTML snapshot prototype for the four review factions:

```bash
warorgan-converter official live-download --faction "Death Guard" --faction "Chaos Knights" --faction "Adeptus Custodes" --faction "Orks"
```

The prototype:
- currently requests the same official root URL once per requested faction; it does not select faction content or prove that faction-specific point rows were retrieved;
- rejects redirects to hosts other than the official MFM host;
- saves raw HTML, a line-preserving text report, a detected version string and a SHA-256 digest in the local official cache;
- does not modify BSData or WarOrgan point values.

**Do not treat these prototype reports as point data.** The faction-name check can match navigation labels, and the HTML-to-text conversion cannot execute client-side rendering. Consequently, the current report may contain only the application shell. Although the CLI can pass a report to `official mfm-extract`, doing so before structured faction rows are verified is not a valid data update.

Use `--refresh` to fetch again rather than reuse a cached HTML/report pair. The next implementation should consume and validate structured faction data from a documented or carefully verified source. Version detection must be paired with actual data validation and source-date tracking; it does not independently prove the publication is newer than the downloads portal. The four-faction list is only the initial review scope, not a limit of the official manual.

## Page-aware PDF text extraction

The converter includes PdfPig (Apache-2.0) for local PDF text extraction. It preserves page numbers
and records pages with no extractable text so that scanned/image-only pages can be sent for OCR
review rather than silently treated as empty.

```bash
warorgan-converter official extract --file ./cache/official-pdfs/death-guard-faction-pack.pdf --output ./cache/official-pdfs/death-guard-faction-pack.text.json
```

The JSON output is a local intermediate artifact. It is not a dataset import and does not yet
interpret MFM point tables or Faction Pack rules. Those parsers must be validated against page
references before any extracted values are merged into WarOrgan.


**Pagination limitation:** the supplied MFM files are one-page screenshot PDFs containing the full document text.
The extractor therefore records PDF page 1 for these captures; that is not the original MFM printed page
number. Do not treat those page references as original-page provenance. For page-accurate audit trails,
the pipeline must use the official live MFM source or a genuinely paginated original document.

## Munitorum Field Manual candidate extraction

After page-aware text extraction, run the MFM candidate parser:

```bash
warorgan-converter official mfm-extract --input ./cache/official-pdfs/death-guard-mfm.text.json --output ./cache/official-pdfs/death-guard-mfm.candidates.json
```

The report keeps page numbers and raw matched snippets for unit model-count tiers, detachment DP,
and other point-like entries. Unit tiers also retain MFM requisition conditions such as first-only, second-plus, first-to-second,
and third-plus costs. These map to WarOrgan's `UnitCount` ceilings using the end of a stated range
or the starting index of a plus tier (for example, first-to-second = 2 and third-plus = 3).
Reconciliation compares both model count and unit-count ceiling. These are **review candidates**, not authoritative imported values:
PDF text order can vary by layout, and unit names/tiers must be matched to the BSData catalogue.
No candidate is merged into a WarOrgan roster automatically. Ambiguous or missing matches must be
reported for manual review before the points source can be treated as validated.


## Read-only MFM to BSData reconciliation

After creating the MFM candidate JSON, compare it with one BSData catalogue without changing
the catalogue or dataset:

```bash
warorgan-converter official mfm-reconcile --input ./cache/official-pdfs/death-guard-mfm.candidates.json --bsdata ./cache/bsdata --faction "Chaos - Death Guard" --output ./cache/official-pdfs/death-guard-mfm.reconciliation.json
```

Use the exact catalogue name reported by `survey`. The report distinguishes exact name matches,
ambiguous matches, missing names, missing model-count tiers, equal points and differing points.
Only exact normalized names are matched; no fuzzy guess is promoted to a match. The operation is
read-only and never overwrites BSData or WarOrgan point values. A differing value requires review
of source versions, page evidence and BSData modifiers before any later import is considered.


## Read-only comparison between MFM versions

When a new MFM arrives, extract it to a new page-text JSON and run the candidate parser as usual.
Keep the previous candidate JSON as the baseline, then compare the two reports:

```bash
warorgan-converter official mfm-diff --previous ./cache/official-pdfs/death-guard-mfm-v1.5.candidates.json --current ./cache/official-pdfs/death-guard-mfm-v1.6.candidates.json --output ./cache/official-pdfs/death-guard-mfm.diff.json
```

The report classifies unit model-count tiers and detachment DP as `added`, `removed`,
`changed`, `unchanged` or `ambiguous`, and preserves source page references and requisition
conditions, including the `UnitCount` ceiling. Duplicate normalized keys are marked ambiguous rather than guessed. This is a read-only
comparison only: it does not apply values to BSData or WarOrgan. The output must be reviewed against
the PDF before any import step is designed. Wargear costs are not yet covered by this comparison.


## First live Death Guard reconciliation

The focused live check uses the supplied Death Guard MFM v1.6 PDF and the current
`amis92/wh40k-11e` BSData catalogue. Early runs found missing BSData point tiers, zero extracted
point values and the singular/plural Myphitic Blight-hauler naming difference. The BSData catalogue
has since changed during this work, and some formerly differing entries now reconcile as equal.
Therefore the exact status counts are deliberately not hard-coded in the integration test.

The reconciler preserves each MFM candidate and reports `matched-equal`, `matched-different`,
`matched-no-tier`, `unmatched` or `ambiguous` as appropriate. It does not overwrite catalogue
values. The focused integration test checks that all selected Death Guard candidates resolve to a
single catalogue entry, that the MFM/BSData comparison completes, and that no BSData points are
mutated. Re-run the report against the current catalogue before treating the sources as synchronized.

## December 2026 balance update — preview status checked 9 December

The official Warhammer Community previews published on 7–8 December announce the quarterly update for 9 December. They are useful as a change-discovery index, but they are not the numeric points source and must not be used to overwrite MFM records.

For the Death Guard workstream, the official Forces of Chaos preview specifically flags:
- points increases for 20-model Poxwalker units, Mortarion, Typhus and Myphitic Blight-haulers;
- a lower cost for the Defiler's lascannon option;
- a points reduction for the Daemon Prince of Nurgle.

For Chaos Knights, the same preview flags changes to the army rule and the Despair, Darkness and Delirium dread abilities, plus updates to some units, detachments, Imperial Armour datasheets, weapons and rules.

The official downloads listing was checked on 9 December 2026 and still labels the Munitorum Field Manual entry as updated 14/10/2026. Therefore the preview is recorded as **announced / awaiting authoritative numeric confirmation**, not as a completed MFM import. Do not infer any exact point values from the preview article. Re-check the live MFM and its full change log before marking the December update current.

Official preview references:
- Forces of Chaos (8 December 2026): https://www.warhammer-community.com/en-gb/articles/moqhz9rf/warhammer-40000-december-update-forces-of-chaos/
- Forces of the Imperium (8 December 2026): https://www.warhammer-community.com/en-gb/articles/xtb6voup/warhammer-40000-december-update-forces-of-the-imperium/
- December Core Rules preview (7 December 2026): https://www.warhammer-community.com/en-gb/articles/1hsti6ax/warhammer-40000-december-core-rules-updates-this-week/
- Official downloads / MFM listing: https://www.warhammer-community.com/en-gb/downloads/warhammer-40000/
