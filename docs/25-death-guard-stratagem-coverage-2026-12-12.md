# Death Guard stratagem coverage and release gate — 12 December 2026

## Scope

The Death Guard 11th-edition workbook `Death_Guard_11th_Edition_Detachments.xlsx` inventories 45 detachment stratagems across the nine current detachments. The build also has a `coreStratagems` section. The overlay applier clears existing Core and detachment stratagems before applying a supplied overlay, so an incomplete overlay must never be treated as a release dataset.

## Full-text source inventory

| Detachment | Stratagems | Full-text source coverage |
|---|---:|---|
| Virulent Vectorium | 6 | Full text in the user-provided 8 December Wahapedia screenshot PDF; secondary source, eligible for `secondary-verified` status. |
| Mortarion’s Hammer | 6 | Workbook contains shortened summaries only. |
| Champions of Contagion | 6 | Workbook contains shortened summaries only. |
| Tallyband Summoners | 6 | Workbook contains shortened summaries only. |
| Shamblerot Vectorium | 6 | Workbook contains shortened summaries only. |
| Death Lord’s Chosen | 6 | Workbook contains shortened summaries only. |
| Contagion Engines | 3 | Full text in official Death Guard Faction Pack v1.3 PDF. |
| Flyblown Host | 3 | Full text in official Death Guard Faction Pack v1.3 PDF. |
| Paragons of Putrescence | 3 | Full text in official Death Guard Faction Pack v1.3 PDF. |

Current full-text coverage: **15 of 45 Death Guard Stratagems**. The other 30 have names and shortened summaries in the workbook, but not verified full WHEN/TARGET/EFFECT text.

The 15 available full-text records are:

- Virulent Vectorium (secondary): Putrid Detonation, Disgustingly Resilient, Plaguesurge, Leechspore Eruption, Overwhelming Generosity, Creeping Blight.
- Contagion Engines (official): Fresh Vectors, Bloodrust Deluge, Soulrot Flux.
- Flyblown Host (official): Nauseating Paroxysms, Droning Horror, Eye of the Swarm.
- Paragons of Putrescence (official): Territorial Infection, Aggravus Spasms, Simultaneous Contamination.

## Core Stratagems

The user-provided 11th-edition Core Rules PDF `Снимок экрана 2026—12—08 в 22.24.35.pdf` contains all 10 Core Stratagems on pages 56–57 (PDF pages 56–57 of 88):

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

These can be imported as `official-verified` records. The Core Rules PDF source was previously missed in the inventory; it is available in the user's Library.

## Overlay verification rules

The overlay now accepts two explicit provenance statuses:

- `official-verified`: full text checked against an official Warhammer Community/Core Rules source.
- `secondary-verified`: full text checked against the captured Wahapedia 11e page where an official full-text source is not available.

`summary-only`, `official-partial`, and unknown statuses remain rejected. Every record must cite a source ID, source version, effective date, and complete Phase/When/Target/Effect/CP fields. The build report counts official and secondary records separately.

## Release gate

- Exactly 10 Core Stratagems must be represented.
- All 45 Death Guard detachment Stratagems must be represented exactly once under the correct detachment.
- Full-text records must use `official-verified` or `secondary-verified`; shortened workbook summaries are not release records.
- Every record must pass source, version, effective-date, Phase, When, Target, Effect, and CP validation.
- Do not apply a partial overlay to a release build: the applier intentionally clears legacy Core and detachment stratagems before loading the overlay.
- The current preview ZIP still contains zero Core and zero detachment Stratagems because no overlay has been wired into the build; it is not the final release ZIP.

## Remaining source requirement

Full text is still missing for 30 Death Guard Stratagems across Mortarion’s Hammer, Champions of Contagion, Tallyband Summoners, Shamblerot Vectorium, and Death Lord’s Chosen. Do not invent their descriptions or promote the workbook summaries to full rules text. Obtain a permitted full-text source for these sections before wiring the overlay into the release build.

## References

- Project workbook: `Death_Guard_11th_Edition_Detachments.xlsx` (inventory and shortened summaries; source URL recorded inside the workbook).
- Wahapedia 11e Death Guard page: https://www.wahapedia.ru/wh40k11ed/factions/death-guard/ (secondary reference; captured in the 8 December screenshot PDF).
- Official Games Workshop Death Guard Faction Pack v1.3: https://assets.warhammer-community.com/eng_10-06_warhammer40000_faction_pack_death_guard-dgm6djcpoa-iiqvmsh0op.pdf.
- User-provided 11th-edition Core Rules PDF: `Снимок экрана 2026—12—08 в 22.24.35.pdf`, pages 56–57.
