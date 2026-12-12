# Death Guard Stratagem coverage and release gate — 12 December 2026

## Scope

This document covers the Death Guard dataset only: 10 Core Stratagems plus 45 Death Guard detachment Stratagems across the nine current detachments.

The overlay applier validates the complete replacement before mutating the dataset: the exact 10 Core Stratagem names and CP costs, all 9 named Death Guard detachments, and the exact 45 detachment Stratagem names and CP costs in the 6/6/6/6/6/6/3/3/3 distribution. Duplicate, missing or unexpected names and incorrect CP costs are rejected, and an incomplete or malformed overlay is rejected without clearing existing data. An incomplete overlay must never be treated as a release dataset.

## Full-text source inventory

| Detachment | Stratagems | Full-text source and status |
|---|---:|---|
| Virulent Vectorium | 6 | Full text in the user's `Снимок экрана 2026—12—08 в 22.18.07.pdf` and current Wahapedia 11e Death Guard page. Six records are now structured as `secondary-verified` in `data/secondary/wahapedia-virulent-vectorium-2026-12-08.json`. |
| Mortarion's Hammer | 6 | Six entries individually transcribed from the current Wahapedia 11e Death Guard page into `data/secondary/wahapedia-mortarions-hammer-2026-12-12.json`; each record has a source test. Stinking Mire uses official v1.4 Target/Effect correction. |
| Champions of Contagion | 6 | Full text in the current Wahapedia 11e Death Guard page. Eligible for `secondary-verified`. |
| Tallyband Summoners | 6 | Full text in the current Wahapedia 11e Death Guard page. Eligible for `secondary-verified`. |
| Shamblerot Vectorium | 6 | Full text in the current Wahapedia 11e Death Guard page. Eligible for `secondary-verified`. |
| Death Lord's Chosen | 6 | Full text in the current Wahapedia 11e Death Guard page. Eligible for `secondary-verified`. |
| Contagion Engines | 3 | Official Death Guard Faction Pack v1.4 PDF; `official-verified`. |
| Flyblown Host | 3 | Official Death Guard Faction Pack v1.4 PDF; `official-verified`. |
| Paragons of Putrescence | 3 | Official Death Guard Faction Pack v1.4 PDF; `official-verified`. |

**Full-text source availability: 45/45.** The previous audit's statement that 30 full texts were unavailable is superseded: the current live Wahapedia 11e Death Guard page exposes the full text for all nine detachments. The remaining unstructured records were completed in this iteration: Champions of Contagion (6), Tallyband Summoners (6), Shamblerot Vectorium (6), and Death Lord's Chosen (6). Each is represented with full Phase/When/Target/Effect/CP fields and source provenance. The complete overlay now contains all 45 detachment records. Do not treat source availability as proof that records have already been structured.

**Structured detachment records: 45/45.** Nine official-verified records for Contagion Engines, Flyblown Host and Paragons of Putrescence are structured in `data/official/death-guard-faction-pack-v1.4-stratagems.json`. Six secondary-verified Virulent Vectorium records and six secondary-verified Mortarion's Hammer records are structured separately in their respective JSON files under `data/secondary/`. All 45 detachment records are now assembled in `data/official/death-guard-stratagem-overlay-2026-12-12.json` together with the 10 Core records.

A separate name-and-CP catalog records all 10 Core and 45 Death Guard detachment Stratagems. Its names and CP costs are cross-checked against the user's workbook inventory. The workbook itself explicitly says its descriptions are shortened; it is not used as a full-text source.

## Core Stratagems

All 10 Core Stratagems have now been structured in `data/official/core-rules-11e-stratagems-2026-06-01.json` from the user-provided 11th-edition Core Rules PDF, pages 56–57 (PDF pages 56–57 of 88), with the official Warhammer Community Core Rules announcement recorded as source provenance. The optional +1CP Into the Fray mode of Heroic Intervention is represented as a separate StratagemOption.

The source fragment contains exactly:
- Command Re-roll
- Explosives
- Epic Challenge
- Crushing Impact
- Insane Bravery
- Rapid Ingress
- Fire Overwatch
- Smokescreen
- Heroic Intervention
- Counteroffensive

Automated source checks were added in `tools/test_core_stratagem_source.py` for the ten names, CP costs, complete required fields, source provenance and special-cost/reference details. A separate `tools/test_virulent_vectorium_source.py` validates the six secondary-verified Virulent Vectorium records, their names/CP costs and provenance. This fragment is intentionally separate from the complete Death Guard overlay until all 45 detachment records are ready. Therefore the preview ZIP still contains zero Core Stratagems.

## Overlay verification rules

The overlay accepts two explicit provenance statuses:

- `official-verified`: full text checked against an official Warhammer Community/Core Rules source.
- `secondary-verified`: full text checked against the current Wahapedia 11e page where an official full-text source is not available.

`summary-only`, `official-partial`, and unknown statuses are rejected. Every record must cite a source ID, source version, effective date and complete Phase/When/Target/Effect/CP fields. The build report counts official and secondary records separately.

## Release gate

- Exactly 10 Core Stratagems must be represented.
- All 45 Death Guard detachment Stratagems must be represented exactly once under the correct detachment.
- Full-text records must use `official-verified` or `secondary-verified`; shortened workbook summaries are not release records.
- Every record must pass source, version, effective-date, Phase, When, Target, Effect and CP validation.
- Apply current official errata, including Mortarion's Hammer / Stinking Mire.
- Do not apply a partial overlay to a release build: the applier rejects incomplete coverage before replacing legacy Core and detachment Stratagems.
- The current preview ZIP still contains zero Core and zero detachment Stratagems because no complete overlay is wired into the build; it is not the final release ZIP.

## Remaining work

1. Run the strict overlay validation and all source tests against the assembled 10 Core + 45 detachment overlay.
2. Build the Death Guard dataset with the committed overlay enabled; verify that the build report and ZIP audit both show 10 Core + 45 detachment Stratagems.
3. Confirm the Shambling Wall v1.4 FAQ wording against the official FAQ before marking that individual record final.
4. Complete remaining app/iOS acceptance checks, Secondary Missions data, and final deployment packaging before release.

## References

- Project workbook: `Death_Guard_11th_Edition_Detachments.xlsx` (inventory and shortened summaries; source URL recorded inside the workbook).
- Wahapedia 11e Death Guard page: https://www.wahapedia.ru/wh40k11ed/factions/death-guard/ (secondary reference; current page accessed 12 December 2026).
- Official Games Workshop Death Guard Faction Pack v1.4: https://assets.warhammer-community.com/eng_09-12_warhammer_40000_faction_pack_death_guard-htbogv6ded-qlv3ptlitn.pdf.
- Official Core Rules announcement: https://www.warhammer-community.com/en-gb/articles/nhqt9wx3/new40k-rules-download-the-free-core-rules-now/.
- User-provided 11th-edition Core Rules PDF: `Снимок экрана 2026—12—08 в 22.24.35.pdf`, pages 56–57.


## User-provided capture audit — 12 December 2026

The two Library captures dated 8 December 2026 (22:13.47 and 22:18.07) were re-opened during the continuation audit. They are partial one-page captures of the Death Guard Wahapedia page, not complete faction-page exports. The 22:18.07 capture contains the complete six Virulent Vectorium Stratagem entries, then proceeds into Mortarion's Hammer rules/Enhancements and ends part-way through the Tendrilous Emissions Enhancement. It does not contain the remaining Mortarion's Hammer Stratagems or the complete text for the other five 6-Stratagem detachments. The second capture exposes the same page content and does not close that gap.

Accordingly, these PDFs substantiate the six already-structured Virulent Vectorium entries only. They must not be described as a full-text source for the other 30 missing detachment Stratagems. The current live Wahapedia page remains a secondary reference for those entries; no additional records have been transcribed into the project during this audit. The 15/45 structured count is unchanged.


## User clarification — mandatory coverage in every detachment

The user explicitly confirms that Stratagems are required in **every one of the nine Death Guard detachments**, not only Virulent Vectorium and Mortarion's Hammer. This is a dataset-wide and roster-viewer acceptance requirement, not an optional subset.

For each of the nine detachments, the final dataset must contain its complete detachment-specific Stratagem set (the 6/6/6/6/6/6/3/3/3 distribution above), with full rules text and validated CP costs. The roster viewer must show the shared Core Stratagems plus the Stratagems belonging to the selected detachment(s), and must not omit a detachment or leak Stratagems from unselected detachments. Every detachment Stratagem must carry its owning detachment identity and the detachment's display color so the UI can label and color it consistently.

The current 15/45 structured count is an implementation gap, not an accepted scope reduction. The preview dataset with zero Stratagems remains non-final and cannot pass release acceptance. No detachment is considered complete merely because its name/CP inventory or source URL exists; all its individual full-text records must be structured, verified and included in the complete overlay.


## Source-page section audit — 12 December 2026

The current indexed 11th-edition Death Guard faction page was opened and its Stratagem sections were checked by line range. It exposes a Stratagem section for each of the nine detachments:
- Virulent Vectorium: lines 359–422 (six entries).
- Mortarion's Hammer: lines 449–514 (six entries).
- Champions of Contagion: lines 538–600 (six entries).
- Tallyband Summoners: lines 627–691 (six entries).
- Shamblerot Vectorium: lines 719–784 (six entries).
- Death Lord's Chosen: lines 803–868 (six entries).
- Contagion Engines: lines 888–925 (three entries).
- Flyblown Host: lines 944–981 (three entries).
- Paragons of Putrescence: lines 998–1032 (three entries).

This independently confirms the nine-section / 45-entry coverage inventory and that all nine detachments have Stratagem sections in the secondary source. It does **not** change the structured-project count: only 15/45 detachment records are presently represented in the source JSON files. The full-text source must still be individually reconciled against the correct current official Faction Pack revision and errata before release; the live secondary page is a verification aid, not a substitute for official sources where available.


## Official v1.4 errata cross-check — 12 December 2026

The current official Faction Pack v1.4 (legal for matched play from 9 December 2026) was checked against the Stratagem source inventory. Two existing/legacy detachment Stratagems require their v1.4 wording to supersede older page text before a complete overlay is accepted:

- **Shambling Wall** (Shamblerot Vectorium): replace the Effect section with the v1.4 sequence that resolves at the end of the Wound Rolls step, cancels wounds one at a time, destroys the corresponding number of Poxwalkers, and resumes remaining attack sequences when that unit is destroyed.
- **Stinking Mire** (Mortarion's Hammer): replace Target and Effect with v1.4 wording. Target is one friendly unengaged DEATH GUARD VEHICLE unit; select one visible enemy unit within 12"; when that enemy declares a charge, it has -1 to charge rolls.

These are not new Stratagem records and do not alter the 45-record inventory. They are mandatory text corrections to the two records when those records are transcribed into the remaining overlay. The source version/effective date for those corrected fields must cite Death Guard Faction Pack v1.4, effective 2026-12-09. The current preview remains blocked until all 30 missing records, including these two corrected records, are structured and the full 10+45 overlay passes validation.

Official source: https://assets.warhammer-community.com/eng_09-12_warhammer_40000_faction_pack_death_guard-htbogv6ded-qlv3ptlitn.pdf (Rules Updates, page 7).


## Official v1.4 FAQ implications — 12 December 2026

The official v1.4 PDF contains two Shambling Wall FAQ clarifications in addition to the updated Stratagem Effect text:

- An attack that scores a **Critical Wound** and triggers **Devastating Wounds** ends its attack sequence immediately. Its resulting mortal wounds are still suffered by the original target; they are not included in the pool that can be redirected to Poxwalkers.
- If an attack with Damage greater than 1 destroys the final Poxwalker model while resolving Shambling Wall, remaining damage is lost; it does not spill over to the protected Death Guard unit.

These FAQ answers are not additional Stratagem records. They must be retained as linked rules clarification metadata/help text wherever the WarOrgan client supports FAQ display, and at minimum included in the source/provenance audit for Shambling Wall. The official v1.4 source is authoritative and takes precedence over any older secondary wording.

Official source: https://assets.warhammer-community.com/eng_09-12_warhammer_40000_faction_pack_death_guard-htbogv6ded-qlv3ptlitn.pdf (Rules Updates and FAQs, pages 7–8).


## Secondary-source consistency warning — 12 December 2026

A fresh retrieval of the current Wahapedia Death Guard page confirms all six Mortarion's Hammer entries and reproduces the v1.4 Stinking Mire correction. However, the same page extraction also exposes apparent cross-section contamination / inconsistent detachment labels in other snippets (for example, Stratagem headings naming detachments that do not match the surrounding section, and Paragons content carrying legacy detachment labels). Therefore, page-level presence alone is not sufficient evidence to transcribe a record.

Before adding any of the remaining 30 records, each entry must be checked against its own detachment heading, CP, Phase/When, Target, Effect and Restrictions; anomalous records must be independently cross-checked against the correct faction-pack version or another reliable capture. Do not copy a neighboring section's stratagem into the wrong detachment merely because the search extraction concatenates them. This is a source-quality gate, not a change to the 45-record target.

The v1.4 official PDF explicitly corrects Shambling Wall and Stinking Mire and provides FAQ answers for Shambling Wall. The corrected rules and FAQ must be treated as authoritative over older page text.


## Mortarion's Hammer transcription audit — 12 December 2026

Six Mortarion's Hammer Stratagems have now been transcribed into `data/secondary/wahapedia-mortarions-hammer-2026-12-12.json`: Blighted Land (2CP), Relentless Grind (1CP), Drawn to Despair (1CP), Font of Filth (1CP), Eyestinger Storm (1CP) and Stinking Mire (1CP). The source test `tools/test_mortarions_hammer_source.py` checks the exact six-name/CP inventory, full required fields, detachment identity and provenance. Stinking Mire's Target and Effect are taken from the official v1.4 correction (effective 2026-12-09), not the older secondary wording. This raises structured detachment coverage from 15/45 to **21/45**; the complete overlay is still blocked with 24 records outstanding.

The current CI, Death Guard focused integration, BSData integration and dataset-build workflows have been triggered for the new branch head and are pending at the time of this update. Do not treat them as passed until their results are complete.


## Complete overlay assembly — 12 December 2026

The complete overlay has been assembled at `data/official/death-guard-stratagem-overlay-2026-12-12.json`: 10 Core records and 45 detachment records across all nine detachments (6/6/6/6/6/6/3/3/3). The four previously missing six-record detachments were transcribed and each has a focused Python source test. Tallyband Summoners' Mireslick was cross-checked against the current 11th-edition rules text and a second rules reference. The build workflow now copies the committed overlay by default when no external overlay URL is supplied and passes it through the converter's `--official-stratagem-overlay` option. Workflow path filters include the new source files and tests.

This completes source assembly, not release acceptance. The overlay has not yet been confirmed by the converter build and structural ZIP audit. Shambling Wall's official v1.4 FAQ interaction still requires exact text reconciliation before the release gate is closed; do not describe the ZIP as final until the build and audit pass and the remaining app/iOS/Secondary Missions requirements are satisfied.
