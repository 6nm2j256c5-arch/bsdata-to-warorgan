# Official Warhammer 40,000 rules sources

This document records the official reference material supplied for the 11th-edition dataset work.
The repository is public, so **do not commit the supplied PDF files or extracted copyrighted rule text**.
Keep source PDFs in a local/private build cache; commit only source metadata, conversion code, and
non-infringing validation reports.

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

1. **BSData remains the primary structured source** for unit composition, models, wargear options,
   profiles, keywords, leader associations and catalogue relationships.
2. **Wahapedia CSV remains a supplementary structured source**. The downloader now retrieves the full
   21-file 11th-edition export set; current import logic still consumes only a subset, so the remaining
   datasheet, ability, wargear, enhancement and detachment tables are not yet integrated.
3. **Munitorum Field Manual is the official points cross-check/source** for the point values and detachment
   point costs it explicitly lists. It must not be treated as a complete datasheet source.
4. **Faction Packs supplement faction rules** that are absent from BSData, including detachments,
   stratagems, enhancements, additional datasheets and rules updates. They must be parsed into the
   existing WarOrgan model where representable; unsupported clauses must be reported, not silently dropped.
5. **Core Rules are a reference source** for universal rules. Do not duplicate the whole rulebook into
   each faction dataset. Add only the structured universal rule definitions needed by the target model.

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

The first focused live check uses the supplied Death Guard MFM v1.6 PDF and the current
`amis92/wh40k-11e` BSData catalogue. It is intentionally a discrepancy report, not a pass/fail
claim that the two sources agree. The current converter output shows:

- Mortarion, Plague Surgeon, Tallyman and Typhus have zero extracted BSData point values.
- Myphitic Blight-hauler is named singular in BSData; the reconciler now recognizes the MFM plural
  spelling. The BSData one-model value currently differs from the MFM value, and the two-model tier
  is absent from the extracted BSData unit.
- Plague Marines and Poxwalkers match by name, but the expected MFM model-count tiers are absent
  from the extracted BSData points.

These results indicate that the current BSData points/composition extraction is not yet a reliable
source for the official MFM values. The reconciler preserves each MFM candidate and flags
`matched-different`, `matched-no-tier` or `unmatched`; it does not overwrite catalogue values.
Do not treat the current catalogue as synchronized until the underlying BSData points extraction
and the MFM report have been reviewed together. The focused integration test locks these observed
discrepancies against the live Death Guard catalogue so that changes upstream are visible.
