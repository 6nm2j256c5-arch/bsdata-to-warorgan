# Death Guard Faction Pack v1.4 — official rules update audit

**Source:** Games Workshop, Death Guard Faction Pack v1.4, legal for matched play from 9 December 2026.  
**Official PDF:** https://assets.warhammer-community.com/eng_09-12_warhammer_40000_faction_pack_death_guard-htbogv6ded-qlv3ptlitn.pdf  
**Review date:** 11 December 2026

This audit is a transcription and implementation checklist. It does not certify the current ZIP as release-ready.

## Confirmed official update text and scope

### Army rules
- Add **Strategic Commander**: at the start of the battle round, if a model with this ability is the WARLORD, gain 1CP.
- Nurgle's Gift: Contagion Range cannot exceed 12 inches after modifiers.
- Skullsquirm Blight: each time a model in the affected unit makes a ranged attack, enemy units have the Benefit of Cover against that attack; each time it makes a melee attack, subtract 1 from the Hit roll. The FAQ confirms this affects Afflicted enemy units, not Death Guard units.

### Detachment-specific corrections
- **Shamblerot Vectorium — Shambling Wall:** the updated effect resolves one allocated wound at a time; the opponent selects a wound, ends that wound's attack sequence, and destroys a number of Poxwalkers equal to that attack's Damage. Repeat until no wounds remain or the Poxwalkers unit is destroyed. Once destroyed, remaining attack sequences continue against the original target.
- **Mortarion's Hammer — Stinking Mire:** target is one friendly unengaged DEATH GUARD VEHICLE unit. Select one visible enemy unit within 12 inches; when it declares a charge, it has -1 to Charge rolls.
- **Tallyband Summoners — Beckoning Blight:** the qualifying PLAGUE LEGIONS unit may be set up more than 6 inches horizontally from enemy models instead of more than 8, if wholly within 12 inches of the DEATH GUARD bearer.
- **Virulent Vectorium — Worldblight:** at the end of the Command phase, if a friendly DEATH GUARD unit controls an objective, that objective is secured; until you lose control of that objective, enemy units within range of it are Afflicted.

### Datasheet and weapon updates
- Bolt Pistol: Strength 5, AP -1 for Plague Marines, Plague Surgeon and Malignant Plaguecaster.
- Boltgun: Strength 5, AP -1 for Icon Bearer and Plague Marines.
- Combi-bolter: Strength 5, AP -1 for Blightlord Terminators, Chaos Land Raider, Chaos Predator Annihilator/Destructor, Chaos Rhino and Helbrute.
- Combi-weapon: Strength 5, AP -1 for Blightlord Terminators, Chaos Land Raider, Chaos Predator Annihilator/Destructor and Chaos Rhino.
- Close Combat Weapon: Strength 5 for Blightlord Terminators, Foul Blightspawn and Tallyman.
- Plague Knife: Strength 5, AP -1 for Icon Bearer.
- Plague Knives: Strength 5, AP -1 for Biologus Putrifier and Plague Marines.
- Chaos Predator Destructor Predator Autocannon: Strength 9.
- Add FRAME keyword to Chaos Land Raider, Chaos Predator Annihilator/Destructor, Chaos Rhino, Miasmic Malignifier and Plagueburst Crawler. These non-Death-Guard catalogue rows must not be added to the active Death Guard-only roster unless already present as required allied data.

### Character ability updates
- Add Strategic Commander to Daemon Prince of Nurgle (both variants), Lord of Contagion, Lord of Poxes, Lord of Virulence, Mortarion and Typhus.
- Daemon Prince of Nurgle — Fevered Strategist becomes Tactical Leader (once per battle round, per army): when targeted with a Core Stratagem, that use costs 1 fewer CP.
- Deathshroud Terminators — Death Approaches: in your Movement phase, when set up using Deep Strike, set up more than 6 inches horizontally from Afflicted enemy units and more than 8 inches horizontally from all other enemy units.
- Lord of Contagion — Unholy Resilience: once per battle, per unit, when a friendly model with this ability is destroyed, roll at the end of the phase; on 2+, set that model back up as close as possible to where it was destroyed, unengaged, with 3 wounds remaining. The v1.4 text removes the former once-per-model restriction.
- Mortarion — Diseased Influence: after an enemy ends a Normal, Advance or Fall Back move within 8 inches of a friendly DEATH GUARD unit within 6 inches of Mortarion, if that friendly unit is not engaged, it can make a Normal move up to 5 inches.
- Mortarion — Inflamed Reprisal: in your opponent’s Shooting phase, when a friendly DEATH GUARD unit within 6 inches of Mortarion is selected as the target of an attack, Mortarion can use this ability; after the attacking unit finishes its attacks, the friendly unit can shoot as in your Shooting phase, with the BS characteristic of those attacks worsened by 1 and targeting only that enemy unit if eligible.
- Typhus — Eater Plague: in the Shooting phase, select a visible enemy unit within 18 inches (with the stated Lone Operative exclusion) and roll D6; on 1 Typhus's PSYKER unit suffers D3 mortal wounds; on 2–5 the enemy suffers D6 mortal wounds; on 6 it suffers D3+3 mortal wounds.

### Faction Pack FAQ
- Shambling Wall: Devastating Wounds critical wounds end their attack sequence and are not part of the wound pool that can be redirected to Poxwalkers; resulting mortal wounds are still suffered by the original target.
- Shambling Wall: excess damage from an attack that destroys the last Poxwalker does not spill over.
- Chaos Spawn Lethal Ichor still resolves for melee attacks that destroyed the unit.
- Skullsquirm Blight affects Afflicted enemy units, not Death Guard units.
- Poxwalkers destroyed while Fight-on-Death models remain: return destroyed models before removing Fight-on-Death models; account for resulting coherency. If a model would be returned while also awaiting removal, do not remove that model.

## Implementation and validation status

The official PDF text is available and the above changes are confirmed against its Rules Updates and FAQ section (PDF pages 7–8; extracted document lines 330–470).

**Not yet implemented/validated in the candidate dataset:**
- Verify every affected Death Guard unit ability and weapon profile in the emitted JSON against the v1.4 update list.
- Add Strategic Commander to all seven listed Death Guard character datasheets, not just as an unstructured note.
- Replace the old Fevered Strategist ability with Tactical Leader exactly once.
- Update Mortarion, Typhus, Lord of Contagion and Deathshroud abilities.
- Apply the updated Shambling Wall, Stinking Mire, Beckoning Blight and Worldblight text to their owning rules records.
- Add/verify all relevant FAQ clarifications in the appropriate rules reference location.
- Do not apply changes to out-of-scope faction datasheets merely because they are named in the faction pack's cross-faction update table.

## Release gate

A release build must fail if any applicable v1.4 update above is missing or if an older text remains active alongside the replacement. The audit document is evidence of review, not proof that the dataset has already been updated.
