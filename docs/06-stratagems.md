# Stratagems

**Status: overlay loader, schema validation and roster integration are implemented; no complete verified stratagem overlay has been supplied. The current build preview therefore contains 0 Core and 0 detachment Stratagems.**

## Authoritative source

Use the latest applicable **official Warhammer Community / Games Workshop publication** for every stratagem field:

- Core Stratagems: current official Core Rules and their FAQs/errata.
- Death Guard Stratagems: current official Death Guard Faction Pack, plus any later official update that changes or replaces it.

Wahapedia may be consulted only as a secondary aid to locate or cross-check a rule. It must not be used as the authority for wording, CP cost, timing, target, effect, restrictions, or detachment assignment. If an official source cannot confirm a field, leave it explicitly unconfirmed in the conversion report; do not silently fill it from a secondary source. See [authoritative source policy](09-authoritative-source-policy.md).

## WarOrgan target shape

Populate `DataSetDefinition.CoreStratagems[]` and `Detachment.Stratagems[]`, using the existing model:

`Stratagem{Name, Category, CPCost, Phase, When, Target, Effect, Restrictions, Options[StratagemOption{Title, Text, CPCost}]}` (confirmed against the pinned `WarOrgan.Data` model commit `45f934b8efcf4c988cd2cfd124458d78f09920c7`).

Enable `DataSetFeatures.Stratagems`. Preserve the complete rules text and all official modes/alternatives. Do not invent a Phase: derive it from official WHEN text using a tested normalisation table, while retaining the original WHEN wording.

## Roster behaviour

- Core Stratagems are available to the army as specified by the official rules and WarOrgan viewer settings.
- A detachment's Stratagems are available only when that detachment is selected in the roster.
- The pinned WarOrgan model has no dedicated `DetachmentName` field on `Stratagem`. For detachment-owned entries, use `Category` as the detachment identity (not a generic label such as `Faction`) so the app can label and colour-code them. For `CoreStratagems`, use the stable category `Core`.
- The roster must not expose Stratagems belonging only to unselected detachments.
- Preserve CP cost, timing, target, effect, restrictions and official alternative modes.

## Death Guard official baseline checked

The official Death Guard Faction Pack v1.4 is matched-play legal from 9 December 2026. It adds three detachments: Contagion Engines, Flyblown Host and Paragons of Putrescence. It is an update pack, not a complete replacement for the Death Guard Codex; the six existing detachments remain relevant.

The project's current structural audit expects **45 Death Guard detachment Stratagems across nine detachments** (the exact per-detachment counts are recorded in `EXPECTED_DG_STRATAGEM_COUNTS` in `tools/audit_warorgan_zip.py`) and **10 Core Stratagems**. These are build acceptance targets, not a claim that every rule has already been re-verified against the source PDFs.

The Faction Pack v1.4 establishes the three new detachment rules and their updated text. The six Codex detachments still require verification against the current official Codex / Warhammer 40,000 app. Core Stratagems must be verified against the current official Core Rules and any later updates. The official Core Rules download announcement is [Warhammer Community, 1 June 2026](https://www.warhammer-community.com/en-gb/articles/nhqt9wx3/new40k-rules-download-the-free-core-rules-now/); the current Death Guard Faction Pack is [official PDF v1.4](https://assets.warhammer-community.com/eng_09-12_warhammer_40000_faction_pack_death_guard-htbogv6ded-qlv3ptlitn.pdf).

## Source coverage inventory — 12 December 2026

The prior Library files were re-opened rather than relying on earlier summaries:

- The user-provided 11th Edition Core Rules PDF (June 2026), pages 56–57, contains all 10 Core Stratagems. Names and costs are verified: Command Re-roll (1CP), Epic Challenge (1CP), Insane Bravery (1CP), Explosives (1CP), Crushing Impact (1CP), Rapid Ingress (1CP), Fire Overwatch (1CP), Smokescreen (1CP), Heroic Intervention (1CP, with Into the Fray at +1CP), Counteroffensive (2CP).
- The user-provided Warhammer 40,000 app capture (app version 2.8.1, October 2026) contains the full six-stratagem Virulent Vectorium section: Putrid Detonation (1CP), Disgustingly Resilient (2CP), Plaguesurge (2CP), Leechspore Eruption (1CP), Overwhelming Generosity (1CP), Creeping Blight (1CP).
- The official Death Guard Faction Pack v1.4 (9 December 2026) contains the full nine new-detachment Stratagems: Fresh Vectors, Bloodrust Deluge, Soulrot Flux; Nauseating Paroxysms, Droning Horror, Eye of the Swarm; Territorial Infection, Aggravus Spasms, Simultaneous Contamination (all 1CP).

That is 10 Core + 15 Death Guard Stratagems with full source text available. The Library workbook `Death_Guard_11th_Edition_Detachments.xlsx` lists all 45 Death Guard Stratagem names, CP costs and short summaries, but explicitly says its descriptions are shortened and points back to Wahapedia as its secondary source. It is an index/checklist only, not a substitute for the official full wording.

**Still missing full official source text for 30 Codex Stratagems across five detachments:**

- Mortarion’s Hammer: Blighted Land (2CP), Relentless Grind, Drawn to Despair, Font of Filth, Eyestinger Storm, Stinking Mire.
- Champions of Contagion: Blessings of Filth, Malignance Magnified (2CP), Grotesque Fortitude, Rabid Infusion, Mobile Vector, Death’s Heads.
- Tallyband Summoners: Persistent Pests, Clutching Corruption, All Is Rot, Fleshy Avalanche, Avatars of Decay, Mireslick.
- Shamblerot Vectorium: Grip of the Walking Pox, Smeared with Filth, Gnawing Hunger, Hidden Amongst the Dead, Shock and Horror, Shambling Wall.
- Death Lord’s Chosen: Blooming Pestilence, Grim Reapers, Undying Spite, Signal Pox, Mortarion’s Teachings, Sickening Impact.

The 30 short summaries in the workbook are not promoted to official rules text. The overlay loader deliberately clears legacy stratagem entries and the release audit requires exactly 10 Core and 45 Death Guard entries, so a partial overlay is not published as a complete roster. Until the five Codex detachment sections are available from the official Codex / current official app, the build remains explicitly no-stratagems preview.

## Model compatibility findings

The pinned model confirms `Stratagem` has `Name`, `Category`, `CPCost`, `Phase`, `When`, `Target`, `Effect`, `Restrictions` and optional `Options`. `StratagemOption` has `Title`, `Text` and `CPCost`. `DataSetDefinition.CoreStratagems` is a list of the same `Stratagem` type. `Detachment.Stratagems` is also a list of that type. There is no separate source/version field and no dedicated detachment-name property; source provenance therefore belongs in the build report/README, while `Category` must retain the owning detachment label.

The converter now integrates `OfficialStratagemOverlay` as a separate curated input. The loader validates source provenance, verification status, required fields, CP costs, options and detachment ownership; the builder applies it after the MFM overrides. The build workflow accepts a complete external overlay and the structural audit rejects missing or unexpected Stratagems. The remaining blocker is the data itself: no complete overlay with all 10 Core and 45 Death Guard entries, verified against official sources, is currently supplied.

## Implementation and validation tasks

- [x] Verify all 10 Core Stratagem names, costs and full text against the user-provided official Core Rules PDF (June 2026).
- [x] Verify the six Virulent Vectorium Stratagems against the user-provided official Warhammer 40,000 app capture (2.8.1, October 2026).
- [x] Verify the nine new-detachment Stratagems against the official Death Guard Faction Pack v1.4.
- [ ] Obtain and verify the full official Codex/app text for the remaining 30 Stratagems across the five listed Codex detachments.
- [ ] Implement/confirm the model mapping and Phase normalisation against official WHEN text.
- [ ] Preserve official options and alternate modes without losing their CP surcharge.
- [ ] Add tests for complete required fields, valid CP costs, detachment ownership and option costs.
- [ ] Verify roster filtering: core plus selected-detachment Stratagems only.
- [ ] Verify detachment labels/colour metadata in the actual WarOrgan client.
- [ ] Record source document, version/date and any unresolved discrepancy in the conversion report.

## Copyright and source handling

Do not copy Wahapedia page text into this repository. Prefer the official Games Workshop rules text for the dataset. Store only source references, version metadata, mapping logic and validation results in the repository. Never bypass access restrictions on any source.
