# Stratagems

**Status: schema and integration target defined; faction data is not yet complete.**

## Authoritative source

Use the latest applicable **official Warhammer Community / Games Workshop publication** for every stratagem field:

- Core Stratagems: current official Core Rules and their FAQs/errata.
- Death Guard Stratagems: current official Death Guard Faction Pack, plus any later official update that changes or replaces it.
- Chaos Knights Stratagems: current official Chaos Knights Faction Pack, plus applicable official updates.

Wahapedia may be consulted only as a secondary aid to locate or cross-check a rule. It must not be used as the authority for wording, CP cost, timing, target, effect, restrictions, or detachment assignment. If an official source cannot confirm a field, leave it explicitly unconfirmed in the conversion report; do not silently fill it from a secondary source. See [authoritative source policy](09-authoritative-source-policy.md).

## WarOrgan target shape

Populate `DataSetDefinition.CoreStratagems[]` and `Detachment.Stratagems[]`, using the existing model:

`Stratagem{Name, Category, CPCost, Phase, When, Target, Effect, Restrictions, Options[StratagemOption{Title, Text, CPCost}]}`

Enable `DataSetFeatures.Stratagems`. Preserve the complete rules text and all official modes/alternatives. Do not invent a Phase: derive it from official WHEN text using a tested normalisation table, while retaining the original WHEN wording.

## Roster behaviour

- Core Stratagems are available to the army as specified by the official rules and WarOrgan viewer settings.
- A detachment's Stratagems are available only when that detachment is selected in the roster.
- Every displayed detachment Stratagem must carry its detachment identity so the app can label and colour-code it.
- The roster must not expose Stratagems belonging only to unselected detachments.
- Preserve CP cost, timing, target, effect, restrictions and official alternative modes.

## Death Guard official baseline checked

The official Death Guard Faction Pack v1.4 (matched-play legal from 9 December 2026) contains the three detachments Contagion Engines, Flyblown Host and Paragons of Putrescence, with three Stratagems per detachment. This establishes nine official Stratagem entries in that pack. Check later official updates before treating this as the complete current faction list.

The faction pack is not a substitute for Core Stratagems. Obtain those from the current official Core Rules and verify all current entries and costs there.

## Implementation and validation tasks

- [ ] Extract the current official Core Stratagems and verify count, names, CP costs, timing, targets, effects and restrictions.
- [ ] Extract every Stratagem from the current official Death Guard Faction Pack and later updates.
- [ ] Extract every Stratagem from the current official Chaos Knights Faction Pack and later updates.
- [ ] Implement/confirm the model mapping and Phase normalisation against official WHEN text.
- [ ] Preserve official options and alternate modes without losing their CP surcharge.
- [ ] Add tests for complete required fields, valid CP costs, detachment ownership and option costs.
- [ ] Verify roster filtering: core plus selected-detachment Stratagems only.
- [ ] Verify detachment labels/colour metadata in the actual WarOrgan client.
- [ ] Record source document, version/date and any unresolved discrepancy in the conversion report.

## Copyright and source handling

Do not copy Wahapedia page text into this repository. Prefer the official Games Workshop rules text for the dataset. Store only source references, version metadata, mapping logic and validation results in the repository. Never bypass access restrictions on any source.
