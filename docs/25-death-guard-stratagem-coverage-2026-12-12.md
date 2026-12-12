# Death Guard stratagem coverage and release gate — 12 December 2026

## Scope

The Death Guard 11th-edition workbook `Death_Guard_11th_Edition_Detachments.xlsx` inventories 45 detachment stratagems across the nine current detachments. The build also has a `coreStratagems` section. The overlay applier clears existing Core and detachment stratagems before applying a supplied overlay, so an incomplete overlay must never be treated as a release dataset.

## Inventory

| Detachment | Stratagems | Source coverage in project files |
|---|---|---|
| Virulent Vectorium | Putrid Detonation; Disgustingly Resilient; Plaguesurge; Leechspore Eruption; Overwhelming Generosity; Creeping Blight | Full text visible in the 8 December Wahapedia screenshot PDFs; secondary source |
| Mortarion’s Hammer | Blighted Land; Relentless Grind; Drawn to Despair; Font of Filth; Eyestinger Storm; Stinking Mire | Workbook contains shortened summaries only |
| Champions of Contagion | Blessings of Filth; Malignance Magnified; Grotesque Fortitude; Rabid Infusion; Mobile Vector; Death’s Heads | Workbook contains shortened summaries only |
| Tallyband Summoners | Persistent Pests; Clutching Corruption; All Is Rot; Fleshy Avalanche; Avatars of Decay; Mireslick | Workbook contains shortened summaries only |
| Shamblerot Vectorium | Grip of the Walking Pox; Smeared with Filth; Gnawing Hunger; Hidden Amongst the Dead; Shock and Horror; Shambling Wall | Workbook contains shortened summaries only |
| Death Lord’s Chosen | Blooming Pestilence; Grim Reapers; Undying Spite; Signal Pox; Mortarion’s Teachings; Sickening Impact | Workbook contains shortened summaries only |
| Contagion Engines | Fresh Vectors; Bloodrust Deluge; Soulrot Flux | Full text in official Death Guard Faction Pack v1.3 PDF |
| Flyblown Host | Nauseating Paroxysms; Droning Horror; Eye of the Swarm | Full text in official Death Guard Faction Pack v1.3 PDF |
| Paragons of Putrescence | Territorial Infection; Aggravus Spasms; Simultaneous Contamination | Full text in official Death Guard Faction Pack v1.3 PDF |

## Core Stratagems

The current project Library does not contain a complete 11th-edition Core Rules stratagem source. The overlay schema requires Core Stratagem records with Phase, When, Target, Effect, CP cost, and source provenance. Do not silently leave this section empty in a release build.

## Release gate

- 45 detachment stratagems must be represented exactly once under the correct detachment.
- Core Stratagems must be imported from a verified 11th-edition Core Rules source.
- Every record must pass the overlay's source, version, effective-date, Phase, When, Target, Effect, and CP validation.
- Records based only on shortened workbook summaries are not marked `official-verified`.
- The current preview ZIP intentionally contains zero Core and zero detachment Stratagems; it is not the final release ZIP.

## Required source decision

The project currently has the full-text sources for Virulent Vectorium and the three detachments in the official v1.3 Faction Pack, but not a complete full-text source for the other five Codex detachments or Core Stratagems. To finish without inventing or misrepresenting rules, obtain a permitted full-text source for those remaining sections or explicitly change the product requirement to concise, clearly labelled summaries with source links. Until then, keep the stratagem overlay and final ZIP blocked.

## References

- Project workbook: `Death_Guard_11th_Edition_Detachments.xlsx` (inventory and shortened summaries; source URL recorded inside the workbook).
- Wahapedia 11e Death Guard page: https://www.wahapedia.ru/wh40k11ed/factions/death-guard/ (secondary reference).
- Official Games Workshop Death Guard Faction Pack v1.3: https://assets.warhammer-community.com/eng_10-06_warhammer40000_faction_pack_death_guard-dgm6djcpoa-iiqvmsh0op.pdf.
