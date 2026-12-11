# Stratagems

## Current source priority (updated 2026-12-10)

1. **Warhammer Community is authoritative**: use the current Rules, Updates and Points download, the matching faction pack, official datasheets, FAQs and the current Munitorum Field Manual.
2. **Wahapedia is secondary only**: use it only when its page explicitly matches the same edition and rules version. A 10th-edition page must not be used to fill gaps in an 11th-edition dataset.
3. If the sources conflict, keep the Warhammer Community version and record the discrepancy; do not silently blend editions.

The current official source is Death Guard Faction Pack v1.4, legal for matched play from 9 December 2026. Its contents list three public detachments — Contagion Engines, Flyblown Host and Paragons of Putrescence — and their nine stratagems. The other six Death Guard detachments and their 36 stratagems are Codex-only and are not reproduced in this public Faction Pack. The current 11th-edition Wahapedia page at `https://wahapedia.ru/wh40k11ed/factions/death-guard/` is a secondary cross-check only; the separate `/wh40k10ed/` page is excluded. Boarding Actions detachments are outside the standard 11th-edition roster data.

**Implementation status (checked 2026-12-11):** the repository intentionally contains **no Wahapedia stratagem rules text** (D5). The reproducible CI preview therefore still builds with **zero stratagem entries** unless an external local-cache overlay is supplied. The manual `build-death-guard.yml` workflow accepts an optional HTTPS `stratagem_overlay_url`; when supplied, it validates a Death Guard-only overlay with exactly 10 Core and 45 detachment entries, requires an explicit `Detachment` on every entry, rejects any `SUMMARY ONLY` marker, passes it through `--stratagem-overrides`, and runs the strict ZIP audit. If the URL is blank, the workflow remains explicitly in no-stratagem preview mode.

For local review, the user's Library contains a Death Guard 11e workbook (Wahapedia app 2.8.1, October 2026) with summaries for all **45 detachment stratagems**, a Wahapedia page screenshot containing the full **6 Virulent Vectorium** entries, the June 2026 Core Rules PDF with all **10 Core Stratagems**, and a Games Workshop Faction Pack v1.3 PDF with the **9 public** entries for Contagion Engines, Flyblown Host and Paragons of Putrescence. A local-only preview ZIP was assembled from those user-supplied files: 10 Core + 45 detachment entries. The nine public Faction Pack entries were cross-checked against Games Workshop Faction Pack v1.4 (9 December 2026); the current v1.4 wording for **Shambling Wall** and **Stinking Mire** was applied. The six Virulent Vectorium entries are full text from the user-supplied October 2026 Wahapedia screenshot and should be rechecked against the current page. The remaining **28 Codex-only entries are summaries**, explicitly marked `SUMMARY ONLY` in the preview's Restrictions field; they are not full rules text and still need full current wording verification. The local preview is not committed to GitHub. Detachment-name prefixes and category labels are implemented in the importer; detachment colours remain a WarOrgan UI/runtime requirement.

**Official v1.4 rules-data corrections now pinned in the converter:** the Defiler's Heavy missile launcher - krak attack characteristic is D6+3; the Chaos Predator Destructor's Predator autocannon Strength is 9; the official weapon-profile overrides are audited against the built ZIP. Beckoning Blight uses a full replacement summary of the v1.4 6-inch Deep Strike wording. Host of the Hybridised Pox now has a full v1.4 text override correcting the missing plural in “Plagues” and restoring the explicit Codex reference. The local review overlay now uses the updated Shambling Wall wound-redirection effect and the unengaged Vehicle target for Stinking Mire.

**Historical implementation notes:** the first-target BSData catalogue set has no stratagem entries (only prose in abilities that mentions them). Earlier project notes proposed Wahapedia as a source, but the current source-of-truth decision is Warhammer Community. Wahapedia remains a secondary cross-check only:

- Core stratagems: the site's core-rules page (core stratagems section) (they apply to every army and detachment).
- Detachment stratagems: on each faction page, each faction page of the site, in each detachment's section;
  they apply only when the army has selected that detachment.

## Target shape

`DataSetDefinition.CoreStratagems[]` and `Detachment.Stratagems[]`, using
`Stratagem{Name, Category, CPCost, Phase, When, Target, Effect, Restrictions, Options[StratagemOption{Title, Text, CPCost}]}`,
with `DataSetFeatures.Stratagems` enabled. In the app, `Stratagem` text is shown in the viewer; core stratagems are optional
in the viewer settings.

## Verified Core Stratagem index (user-supplied Core Rules, June 2026)

The user-supplied 11th-edition Core Rules PDF, printed pages 54–57, confirms these ten entries and CP costs:

| Core Stratagem | CP |
| --- | ---: |
| Command Re-roll | 1 |
| Epic Challenge | 1 |
| Insane Bravery | 1 |
| Explosives | 1 |
| Crushing Impact | 1 |
| Rapid Ingress | 1 |
| Fire Overwatch | 1 |
| Smokescreen | 1 |
| Heroic Intervention | 1 |
| Counteroffensive | 2 |

Heroic Intervention has an optional **Into the Fray** mode for an additional +1CP; this must be represented as a StratagemOption, not folded into the base CP cost. Rapid Ingress is restricted during the first battle round. Insane Bravery is limited to once per battle. These are source/index checks only; full rule text remains in the user's PDF and is not copied into the repository.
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
- The data must be re-checked against the authoritative current rules source; model-written summaries are not a basis for a parser.

## Decision D13 - built-in downloader with a persistent local cache

The converter downloads the Wahapedia pages it needs **once**, stores them **on the file system**, and reuses them on every
later run (no network access needed after the first successful download). Specification:

| Aspect | Design |
| --- | --- |
| Location | a folder on disk, outside any git repo; setting `wahapediaCacheDir`, default under the user's local application data (for example `%LOCALAPPDATA%\bsdata-to-warorgan\cache\wahapedia\` on Windows) |
| Persistence | files stay between runs and between tool versions; a run with a populated cache makes **no** requests |
| Contents | the raw HTML of the core-rules page and one page per faction, plus a small index file (URL, fetch date/time, HTTP status, ETag / Last-Modified, content hash) so staleness is visible |
| Commands | `cache status` (what is cached, when, size), `cache rebuild` (re-download everything; conditional requests where the server supports ETag / If-Modified-Since), `cache refresh <faction>` (one page), `cache clear` (delete all cached files and the index, asking for confirmation unless `--yes`) |
| Which pages | only the core-rules page and the faction pages for the factions being converted, derived from the dataset's faction list; never a crawl of the site |
| Manners | honour `robots.txt` (re-read at each rebuild), a fixed delay between requests (at least a couple of seconds), one connection at a time, an honest descriptive `User-Agent` with a project contact, retry with back-off only on 5xx/timeouts |
| Blocks | **never work around a block.** On 403/429 the tool stops fetching, says which page failed, and tells the user they may place the saved page into the cache folder by hand (the parser treats cache files uniformly, however they got there) |
| Offline | if a page is missing and the network or site refuses, the converter still builds the dataset **without** that faction's stratagems and lists the gaps in the report |
| Privacy / licence | cache never committed (`.gitignore` entry for the default folder name, and the folder is outside the repo anyway); the dataset README credits Wahapedia; the tool prints a short notice on first download that the content belongs to its author and is for personal use |
| Parsing | the parser reads the cached HTML only; downloading and parsing are separate stages so the parser can be tested on small synthetic HTML fixtures (no real site text in the repo, D5) |

## Tasks

- [x] Decided (D13): built-in downloader with a persistent file-system cache.
- [ ] Obtain real HTML for the core-rules page and the Faction AE page (one real example of each) and write the parser against it;
      replace every *(summary)* row above with verified facts.
- [x] Define the structured stratagem schema in the converter and support local JSON import into detachment stratagem lists.
- [ ] Import the nine public Death Guard faction-pack stratagems from the external cache after official-source cross-check; do not commit their text.
- [ ] Independently verify the 36 Codex-detachment stratagems against an official source before marking them fully verified.
- [ ] Import the ten Core Stratagems from the external cache, including Heroic Intervention's +1CP mode; do not commit their text.
- [ ] Add verified official-source data for Codex-only Death Guard detachments and core stratagems; do not fill gaps from 10th-edition pages.
- [ ] Define and test a phase-normalisation table against the current 11th-edition official rules.
- [ ] Name matching: Wahapedia detachment name -> BSData detachment name, with a report for mismatches; check faction page
      names against `FactionInfo.Name`.
- [ ] Verify the 10 core stratagems and their costs (the summary reported "Rule 23 2CP", all others 1CP).
- [ ] Check whether the current-edition export CSVs exist (possible later via the site's export page; not found yet).
- [ ] Attribution text for the dataset README.
