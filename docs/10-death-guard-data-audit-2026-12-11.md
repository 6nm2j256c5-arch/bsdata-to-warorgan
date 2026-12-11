# Death Guard dataset audit — 11 December 2026

## Scope and evidence standard

This audit inspects the existing `WarOrgan-Death-Guard-2026-12-11.zip` candidate package. It does not certify the package as release-ready.

Authoritative references checked:
- Warhammer Community downloads hub, updated 9 December 2026: https://www.warhammer-community.com/en-gb/downloads/warhammer-40000/
- Official Death Guard Faction Pack v1.4, matched-play legal from 9 December 2026: https://assets.warhammer-community.com/eng_09-12_warhammer_40000_faction_pack_death_guard-htbogv6ded-qlv3ptlitn.pdf
- Official December 2026 Forces of Chaos update (8 December 2026): https://www.warhammer-community.com/en-gb/articles/moqhz9rf/warhammer-40000-december-update-forces-of-chaos/

The current official points/rules hub identifies unit points, upgrade points, Leader eligibility, Detachment Points and Force Dispositions as published data. The interactive MFM endpoint was not retrievable in this audit environment. Therefore no exact point value in the candidate archive is marked as independently verified against the live official MFM here.

## Package inventory

Candidate ZIP contains:
- `Death Guard.json`
- `DataSetDefinition.json`
- `DataSetInfo.json`
- `README.md`

Parsed counts:
- 36 unit records
- 9 detachment records
- 2 ArmyRules records
- 16 CoreAbilities
- 25 WeaponAbilities
- 0 CoreStratagems
- 3 battle-size definitions

## Stratagem completeness — release blocker

The 9 detachment records contain 11 stratagem entries in total. Distribution:
- Flyblown Host: 3
- Contagion Engines: 3
- Paragons of Putrescence: 3
- Shamblerot Vectorium: 1
- Mortarion's Hammer: 1
- Virulent Vectorium: 0
- Death Lord's Chosen: 0
- Champions of Contagion: 0
- Tallyband Summoners: 0

The official Death Guard Faction Pack v1.4 confirms the three current additional detachments Contagion Engines, Flyblown Host and Paragons of Putrescence, with three Stratagems each. The archive's 9 entries for those detachments align with that pack's count. The other four zero-entry detachments and two one-entry detachments are not proven complete by the public Faction Pack. Their current official source text must be checked before release.

The package has zero CoreStratagems. This is a definite structural gap: Core Stratagems must be sourced from the current official Core Rules and represented in `DataSetDefinition.CoreStratagems`.

## Points and paid wargear

The official 8 December 2026 Forces of Chaos article confirms these Death Guard changes at headline level:
- Daemon Prince of Nurgle receives a points reduction.
- Defiler Hades Lascannon option becomes cheaper.
- 20-model Poxwalkers, Mortarion, Typhus and Myphitic Blight-haulers receive points increases.
- Nurgle Daemon allies also have points changes.

The candidate archive contains, among other values:
- Mortarion: 390
- Typhus: 105
- Poxwalkers: 10 models 65; 20 models 140
- Myphitic Blight-hauler: 105 for one model in the first two-unit tier; 190 for two models in that tier
- Daemon Prince of Nurgle: 170
- Defiler: first unit 300; second unit 350
- Defiler Hades Lascannon: +10 per paid option
- Defiler Heavy Reaper Autocannon: +15 per paid option

These are candidate-package values, not independently confirmed exact official MFM values in this audit. In particular, verify unit-count tiering and whether the second Defiler uses the correct repeat-unit cost; verify each separately priced weapon slot and the total cost calculation against the current official MFM before release.

## Other required validation

- [ ] Compare every one of the 36 unit point rows and all repeat-unit tiers against current official MFM.
- [ ] Compare all paid wargear/upgrade values against current official MFM, including each Defiler weapon slot.
- [ ] Verify all Detachment Points and Force Dispositions against the official MFM.
- [ ] Verify unique tags and mutually exclusive detachment combinations against current official rules.
- [ ] Verify Leader eligibility against the official MFM and faction rules.
- [ ] Verify every enhancement and its cost against its current official source.
- [ ] Extract Core Stratagems from the current official Core Rules, including FAQ/errata.
- [ ] Reconcile all faction Stratagems and detachment ownership against current official source text.
- [ ] Validate that only selected-detachment enhancements and Stratagems appear in a roster.
- [ ] Verify unit card display and selected-wargear filtering in the actual WarOrgan client.
- [ ] Verify attached characters are displayed with their selected bodyguard units.
- [ ] Verify Secondary Missions list and expand/collapse behaviour in the actual client.
- [ ] Rebuild ZIP and run the WarOrgan dataset validator/import test after all data corrections.

## Release decision

**Not release-ready.** The current candidate is a useful starting package, but zero Core Stratagems, incomplete/uncorroborated detachment Stratagem coverage, and pending official MFM verification prevent certification as a complete Death Guard dataset.
