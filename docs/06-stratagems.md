# Stratagems

**Status: schema and integration target defined; faction data is not yet complete.**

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

The official Death Guard Faction Pack v1.4 (matched-play legal from 9 December 2026) contains the three detachments Contagion Engines, Flyblown Host and Paragons of Putrescence, with three Stratagems per detachment. This establishes nine official Stratagem entries in that pack. Check later official updates before treating this as the complete current faction list.

The faction pack is not a substitute for Core Stratagems. Obtain those from the current official Core Rules and verify all current entries and costs there.

## Model compatibility findings

The pinned model confirms `Stratagem` has `Name`, `Category`, `CPCost`, `Phase`, `When`, `Target`, `Effect`, `Restrictions` and optional `Options`. `StratagemOption` has `Title`, `Text` and `CPCost`. `DataSetDefinition.CoreStratagems` is a list of the same `Stratagem` type. `Detachment.Stratagems` is also a list of that type. There is no separate source/version field and no dedicated detachment-name property; source provenance therefore belongs in the build report/README, while `Category` must retain the owning detachment label.

The current converter's `DatasetBuilder` does not populate `CoreStratagems` and its README still describes third-party stratagem download as a future optional feature. The official-source workflow must therefore be implemented as a separate curated input/overlay and integrated into the builder; it must not be presented as already supported by the generic BSData extraction pipeline.

## Implementation and validation tasks

- [ ] Extract the current official Core Stratagems and verify count, names, CP costs, timing, targets, effects and restrictions.
- [ ] Extract every Stratagem from the current official Death Guard Faction Pack and later updates.
- [ ] Implement/confirm the model mapping and Phase normalisation against official WHEN text.
- [ ] Preserve official options and alternate modes without losing their CP surcharge.
- [ ] Add tests for complete required fields, valid CP costs, detachment ownership and option costs.
- [ ] Verify roster filtering: core plus selected-detachment Stratagems only.
- [ ] Verify detachment labels/colour metadata in the actual WarOrgan client.
- [ ] Record source document, version/date and any unresolved discrepancy in the conversion report.

## Copyright and source handling

Do not copy Wahapedia page text into this repository. Prefer the official Games Workshop rules text for the dataset. Store only source references, version metadata, mapping logic and validation results in the repository. Never bypass access restrictions on any source.
