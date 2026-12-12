# Death Guard Stratagem coverage and release gate — 12 December 2026

## Scope

This document covers the Death Guard dataset only: 10 Core Stratagems plus 45 Death Guard detachment Stratagems across the nine current detachments.

The overlay applier now validates the complete replacement before mutating the dataset: the exact 10 Core Stratagem names and CP costs, all 9 named Death Guard detachments, and the exact 45 detachment Stratagem names and CP costs in the 6/6/6/6/6/6/3/3/3 distribution. Duplicate, missing or unexpected names and incorrect CP costs are rejected, and an incomplete or malformed overlay is rejected without clearing existing data. An incomplete overlay must never be treated as a release dataset.

## Full-text source inventory

| Detachment | Stratagems | Full-text source coverage |
|---|---:|---|
| Virulent Vectorium | 6 | Full text in the user's 8 December Wahapedia capture PDFs; secondary source, eligible for `secondary-verified` status. |
| Mortarion's Hammer | 6 | Workbook contains shortened summaries only. |
| Champions of Contagion | 6 | Workbook contains shortened summaries only. |
| Tallyband Summoners | 6 | Workbook contains shortened summaries only. |
| Shamblerot Vectorium | 6 | Workbook contains shortened summaries only. |
| Death Lord's Chosen | 6 | Workbook contains shortened summaries only. |
| Contagion Engines | 3 | Full text in official Death Guard Faction Pack v1.4 PDF. |
| Flyblown Host | 3 | Full text in official Death Guard Faction Pack v1.4 PDF. |
| Paragons of Putrescence | 3 | Full text in official Death Guard Faction Pack v1.4 PDF. |

Current full-text source coverage: **15 of 45 Death Guard detachment Stratagems**. Nine official-verified records are already structured in `data/official/death-guard-faction-pack-v1.4-stratagems.json`; the six Virulent Vectorium records remain in the user's captured source files and have not yet been structured in the overlay.

A separate name-and-CP catalog now records all 10 Core and 45 Death Guard detachment Stratagems. Its Death Guard names and CP costs are cross-checked against the user's workbook inventory; the workbook itself explicitly says its descriptions are shortened. The catalog is used only to reject missing, duplicate or unexpected names and incorrect CP costs. It does not convert summaries into full rules text and does not change the full-text source coverage above.

## Core Stratagems

The user's 11th-edition Core Rules PDF `Снимок экрана 2026—12—08 в 22.24.35.pdf` contains all 10 Core Stratagems on pages 56–57 (PDF pages 56–57 of 88):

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

These source records are available for transcription/verification into the project format, but the current overlay JSON still has an empty `coreStratagems` array. The preview ZIP therefore contains zero Core Stratagems.

## Overlay verification rules

The overlay accepts two explicit provenance statuses:

- `official-verified`: full text checked against an official Warhammer Community/Core Rules source.
- `secondary-verified`: full text checked against the captured Wahapedia 11e page where an official full-text source is not available.

`summary-only`, `official-partial`, and unknown statuses are rejected. Every record must cite a source ID, source version, effective date and complete Phase/When/Target/Effect/CP fields. The build report counts official and secondary records separately.

## Release gate

- Exactly 10 Core Stratagems must be represented.
- All 45 Death Guard detachment Stratagems must be represented exactly once under the correct detachment.
- Full-text records must use `official-verified` or `secondary-verified`; shortened workbook summaries are not release records.
- Every record must pass source, version, effective-date, Phase, When, Target, Effect and CP validation.
- Do not apply a partial overlay to a release build: the applier rejects incomplete coverage before replacing legacy Core and detachment Stratagems.
- The current preview ZIP still contains zero Core and zero detachment Stratagems because no complete overlay is wired into the build; it is not the final release ZIP.

## Remaining source requirement

Full text is still missing for 30 Death Guard Stratagems across Mortarion's Hammer, Champions of Contagion, Tallyband Summoners, Shamblerot Vectorium and Death Lord's Chosen. Do not invent their descriptions or promote workbook summaries to full rules text. Obtain a permitted full-text source for these sections before wiring the overlay into the release build.

## References

- Project workbook: `Death_Guard_11th_Edition_Detachments.xlsx` (inventory and shortened summaries; source URL recorded inside the workbook).
- Wahapedia 11e Death Guard page: https://www.wahapedia.ru/wh40k11ed/factions/death-guard/ (secondary reference; captured in the user's 8 December screenshot PDFs).
- Official Games Workshop Death Guard Faction Pack v1.4: https://assets.warhammer-community.com/eng_09-12_warhammer_40000_faction_pack_death_guard-htbogv6ded-qlv3ptlitn.pdf.
- User-provided 11th-edition Core Rules PDF: `Снимок экрана 2026—12—08 в 22.24.35.pdf`, pages 56–57.
