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

## Model compatibility findings

The pinned model confirms `Stratagem` has `Name`, `Category`, `CPCost`, `Phase`, `When`, `Target`, `Effect`, `Restrictions` and optional `Options`. `StratagemOption` has `Title`, `Text` and `CPCost`. `DataSetDefinition.CoreStratagems` is a list of the same `Stratagem` type. `Detachment.Stratagems` is also a list of that type. There is no separate source/version field and no dedicated detachment-name property; source provenance therefore belongs in the build report/README, while `Category` must retain the owning detachment label.

The converter now integrates `OfficialStratagemOverlay` as a separate curated input. The loader validates source provenance, verification status, required fields, CP costs, options and detachment ownership; the builder applies it after the MFM overrides. The build workflow accepts a complete external overlay and the structural audit rejects missing or unexpected Stratagems. The remaining blocker is the data itself: no complete overlay with all 10 Core and 45 Death Guard entries, verified against official sources, is currently supplied.

## Implementation and validation tasks

- [ ] Verify all 10 Core Stratagems against the current official Core Rules and current updates.
- [ ] Verify the 45 Death Guard Stratagems across all nine detachments: the three new detachments in Faction Pack v1.4 and the six Codex detachments.
- [ ] Implement/confirm the model mapping and Phase normalisation against official WHEN text.
- [ ] Preserve official options and alternate modes without losing their CP surcharge.
- [ ] Add tests for complete required fields, valid CP costs, detachment ownership and option costs.
- [ ] Verify roster filtering: core plus selected-detachment Stratagems only.
- [ ] Verify detachment labels/colour metadata in the actual WarOrgan client.
- [ ] Record source document, version/date and any unresolved discrepancy in the conversion report.

## Copyright and source handling

Do not copy Wahapedia page text into this repository. Prefer the official Games Workshop rules text for the dataset. Store only source references, version metadata, mapping logic and validation results in the repository. Never bypass access restrictions on any source.
