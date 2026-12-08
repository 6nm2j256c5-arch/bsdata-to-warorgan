# Stratagems

**Status: source and acquisition method chosen; a local CSV downloader and importer have been added, but the live export has not yet been validated end to end.** The first-target BSData catalogue set has no stratagem entries (only prose in abilities that mentions them). The current-edition Wahapedia Data Export page publishes a linked CSV export for datasheets, abilities and stratagems:

- Export page: https://wahapedia.ru/wh40k11ed/the-rules/data-export/
- Workbook: https://wahapedia.ru/wh40k11ed/Export%20Data%20Specs.xlsx
- The workbook links `Factions.csv`, `Stratagems.csv` and `Last_update.csv` among its exports. CSV records are pipe-delimited and the description field can contain line breaks.
- The export page says the data is updated as the site is updated and recommends mentioning Wahapedia when publishing a tool.

The importer reads a user-local folder containing `Factions.csv` and `Stratagems.csv`, matches faction and detachment names against generated BSData rosters, and writes core stratagems to `DataSetDefinition.CoreStratagems` and faction stratagems to `Detachment.Stratagems`. Downloaded data is not stored in this repository.

- Core stratagems: the site's core-rules page (core stratagems section) (they apply to every army and detachment).
- Detachment stratagems: on each faction page, each faction page of the site, in each detachment's section;
  they apply only when the army has selected that detachment.

## Target shape

`DataSetDefinition.CoreStratagems[]` and `Detachment.Stratagems[]`, using
`Stratagem{Name, Category, CPCost, Phase, When, Target, Effect, Restrictions, Options[StratagemOption{Title, Text, CPCost}]}`,
with `DataSetFeatures.Stratagems` enabled. In the app, `Stratagem` text is shown in the viewer; core stratagems are optional
in the viewer settings.

## What a first look at Wahapedia shows

Retrieved by a sub-agent through a fetch tool that returns **model-written summaries** for long pages, so everything marked
*(summary)* is unverified and must be re-checked against the real HTML before relying on it.

| Topic | Finding |
| --- | --- |
| Core stratagems | 10 *(summary)*: Rule 24, Rule 25, Rule 26, Rule 31, Rule 30, Rule 27, Rule 28, Rule 29, Rule 22, Rule 23; CP cost 1 except Rule 23 (2); one type label "Core Stratagem" (no Battle Tactic / Epic Deed ... labels) |
| Entry layout | Name; "NCP" line; type label; flavour sentence (not needed); bold **WHEN**, **TARGET**, **EFFECT**; **RESTRICTIONS** where present. Timing uses turn-timing icons explained in a "Stratagems Key" image |
| Variants | A "+1CP" line followed by alternative modes (core Rule 22; Unit 8 *Rule 16*), and EFFECT bullets with "Or:" alternatives (Faction AE *Rule 17*, *Rule 18*) -> `StratagemOption` |
| Detachment stratagems | 3 to 6 per detachment (verified for Faction AE: Detachment 3 6, Detachment 4 3, Unit 8 3, Detachment 5 3, Unit 7 3, Detachment 6 3; one Detachment 5 stratagem costs 2CP); type label is "<Detachment> Stratagem" |
| Detachment list | Faction AE: 15 detachments on Wahapedia **all match BSData names exactly**. BSData lists two more (`Detachment 1`, `Detachment 2`): these are Boarding Actions detachments and are out of scope |
| Same page also has | each detachment's rule and its enhancements with points (a useful cross-check for the BSData conversion, e.g. "Headwoppa's Killchoppa 15 pts") |
| Anchors | detachment sections are anchored by hyphenated name (`#War-Horde`, `#Green-Tide`); sub-anchors carry per-page numeric suffixes (`#Stratagems-12`) and are not stable |
| current-edition data export | not found: the site's current-edition root page answered **403** to the automated fetch; the **previous-edition** export page documents linked CSV files for datasheets, abilities and stratagems with a spec file; whether an current-edition export exists is unknown |
| robots.txt | allows the current- and previous-edition pages (no crawl delay; it disallows underscore-suffixed work directories, old editions and search); lists its sitemap |
| Terms | **No licence or reuse statement found** in the pages read (previous-edition Author page and footer: "(c) Vyacheslav Maltsev 2013-2026"). The previous-edition export page recommends mentioning Wahapedia. No current-edition terms page could be read |

## Mapping to the WarOrgan model

| Wahapedia | WarOrgan | Notes |
| --- | --- | --- |
| Name | `Stratagem.Name` | keep case as the site shows it (uppercase on faction pages; normalise to title case if the app does so, check) |
| "NCP" | `CPCost` | |
| Type label | `Category` | "Core Stratagem" / "<Detachment> Stratagem" |
| WHEN text | `When`; `Phase` derived from it | `Phase` is required by the model: derive from the WHEN wording ("your Shooting phase", "end of your opponent's Movement phase", ...) and keep a small normalisation table |
| TARGET / EFFECT / RESTRICTIONS | `Target` / `Effect` / `Restrictions` | keep Markdown emphasis; strip icon images and flavour |
| "+1CP" and "Or:" variants | `Options[]` | `Title` from the mode name, `CPCost` the extra cost |
| Detachment section | `Detachment.Stratagems` of the BSData detachment with the same name | detachments only on Wahapedia (or only in BSData, e.g. Boarding Actions) are reported, not guessed |

## Constraints that follow from the project decisions

- **D5:** no text from Wahapedia goes into this repo or onto GitHub. The cache and the stratagems stay on the local machine.
- Wahapedia states no licence, so treat the content as copyrighted: acquire it only for the user's own local use and credit Wahapedia in
  the dataset README. Do not circumvent blocks: the site answered 403 to an automated fetch of one page, so the downloader must
  stop and report on a block instead of trying to get around it (see D13).
- The data must be re-checked against the real HTML; summaries are not a basis for a parser.

## Decision D13 - built-in downloader with a persistent local cache

The converter downloads the Wahapedia pages it needs **once**, stores them **on the file system**, and reuses them on every
later run (no network access needed after the first successful download). Specification:

| Aspect | Design |
| --- | --- |
| Location | a folder on disk, outside any git repo; setting `wahapediaCacheDir`, default under the user's local application data (for example `%LOCALAPPDATA%\bsdata-to-warorgan\cache\wahapedia\` on Windows) |
| Persistence | files stay between runs and between tool versions; a run with a populated cache makes **no** requests |
| Contents | the export workbook's linked `Factions.csv`, `Stratagems.csv` and `Last_update.csv`, plus `cache-index.json` (URLs, fetch time, SHA-256 and sizes) |
| Commands | `cache status`; `cache download` (download missing files); `cache download --refresh` (re-download); `cache clear --yes` (delete the cache) |
| Which files | only the three required CSV files linked by the published 11th-edition export workbook; never a crawl of the site |
| Manners | honour `robots.txt` (re-read at each download), a fixed two-second delay between requests, one connection at a time, an honest descriptive `User-Agent`; do not retry or work around 403/429 |
| Blocks | **never work around a block.** On 403/429 the tool stops fetching and reports the URL; users may supply the published CSV files manually in the cache folder |
| Offline | if a page is missing and the network or site refuses, the converter still builds the dataset **without** that faction's stratagems and lists the gaps in the report |
| Privacy / licence | cache never committed (`.gitignore` entry for the default folder name, and the folder is outside the repo anyway); the dataset README credits Wahapedia; the tool prints a short notice on first download that the content belongs to its author and is for personal use |
| Parsing | the importer reads cached pipe-delimited CSV only; downloading and parsing are separate stages so parsing can be tested with synthetic fixtures (no real site text in the repo, D5) |

## Tasks

- [x] Decided (D13): built-in downloader with a persistent file-system cache.
- [x] Locate the current-edition Data Export page and verify that it links the current CSV export workbook.
- [ ] Obtain the workbook and real CSV files in a permitted runtime; verify exact current 11e row categories and replace every remaining *(summary)* row above with verified facts.
- [x] Map imported stratagems into the existing WarOrgan `Stratagem` model (core and detachment collections).
- [ ] Add structured `StratagemOption` extraction for optional +CP modes and confirm phase/category normalisation against the real export.
- [x] Match Wahapedia faction and detachment names against BSData output and report unmatched names.
- [ ] Verify all faction and detachment name variants against the live export.
- [ ] Verify the current core stratagem count and CP costs from the downloaded CSV; older HTML-summary counts are not authoritative.
- [x] Confirm that the current-edition export CSVs exist via the Data Export page and workbook link.
- [x] Add Wahapedia attribution to the generated dataset README.
