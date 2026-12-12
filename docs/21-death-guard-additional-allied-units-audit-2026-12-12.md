# Death Guard additional allied units — official rules audit, 12 December 2026

## Confirmed allied categories

### 1. Legiones Daemonica / PLAGUE LEGIONS

Death Guard has a dedicated PLAGUE LEGIONS route in its army rules, represented in the Death Guard rules reference as a points-limited allied pool. The current faction rule must be taken from the current Death Guard Codex/rules source, not inferred from the Chaos Daemons pack alone. The current Chaos Daemons Faction Pack v1.3 (legal 9 December 2026) also contains DAEMONIC PACT: it permits LEGIONES DAEMONICA units in an army where every model has CHAOS KNIGHTS or HERETIC ASTARTES, with limits of Incursion 250 pts, Strike Force 500 pts, Onslaught 750 pts; allied daemon models cannot be Warlord or receive Enhancements, and non-BATTLELINE units of each god keyword cannot outnumber same-god BATTLELINE units. The exact interaction between the Death Guard-specific PLAGUE LEGIONS rule and the generic DAEMONIC PACT must be represented as one rules pathway, not double-counted as two separate ally allowances.

Source: current Chaos Daemons Faction Pack v1.3, legal from 9 December 2026:
https://assets.warhammer-community.com/eng_09-12_warhammer_40000_faction_pack_chaos_daemons-rvibmnb3g1-t9nu1ouxda.pdf

### 2. Renegades and Traitors — additional Astartes datasheets

The official Space Marines Faction Pack contains a section titled **RENEGADES AND TRAITORS**. It explicitly states that the following ADEPTUS ASTARTES datasheets can be included in **DEATH GUARD** armies. These are additional eligible datasheets, not a separate faction-wide ally pool:

- Kratos
- Deredeo Dreadnought
- Relic Contemptor Dreadnought
- Leviathan Dreadnought
- Land Raider Proteus
- Land Raider Achilles
- Sicaran Battle Tank
- Sicaran Venator
- Sicaran Punisher
- Rapier Carrier
- Whirlwind Scorpius
- Terrax-pattern Termite
- Xiphon Interceptor
- Storm Eagle Gunship
- Fire Raptor Gunship
- Typhon
- Cerberus
- Spartan
- Fellblade
- Falchion
- Mastodon
- Sokar-pattern Stormbird

For the Death Guard versions, the official instructions say to replace IMPERIUM with CHAOS, add NURGLE, replace the ADEPTUS ASTARTES Faction keyword with DEATH GUARD, and replace Oath of Moment with Nurgle's Gift (Aura). Use the points values for the ADEPTUS ASTARTES versions of these datasheets.

Official source: Space Marines Faction Pack, section RENEGADES AND TRAITORS (official PDF page 210 in the retrieved current pack):
https://assets.warhammer-community.com/eng_01-04_wh40k_faction_pack_space-marines-b8fac0bihg-2zqk9cllzj.pdf

Implementation: place these entries in a separate **Renegades and Traitors** subsection within the roster's allied/special units area, but do not mislabel them as Chaos Knights or Legiones Daemonica. Apply the Death Guard keyword/ability substitutions exactly as printed. Verify current datasheet status and points against the current official MFM before adding records.

### 3. Chaos Knights

Chaos Knights remain a requested separate allied category. The current Chaos Knights Faction Pack v1.3 confirms current faction content but the retrieved current pack excerpt does not establish the cross-faction Dreadblade allowance for Death Guard. An older official Chaos Knights Index described DREADBLADES as one TITANIC CHAOS KNIGHTS model or up to three WAR DOG models if every model in the army has CHAOS, with no Warlord or Enhancements. That older index is not sufficient evidence for the current 11th-edition allowance.

Do not implement a numerical Chaos Knights limit from that older index. Locate the current core/mustering or current Chaos Knights rules text first. Until confirmed, keep this category documented as pending official rule verification.

Older official source (historical only; not authority for current limit):
https://assets.warhammer-community.com/warhammer40000_indexes_chaos-knights_eng_24.09-9ui4ndlajm.pdf

## Categories not to add without a rule

- Imperial Agents: no current Death Guard ally permission has been established by the sources reviewed.
- Imperial Knights: no current Death Guard ally permission has been established by the sources reviewed.
- Other Chaos factions (Chaos Space Marines, Thousand Sons, World Eaters, Emperor's Children): no general permission to add their ordinary datasheets to Death Guard has been established by the sources reviewed.
- Do not infer ally permission merely from sharing CHAOS or HERETIC ASTARTES keywords.

## Required dataset/UI structure

Keep separate, clearly named sections:
1. Native Death Guard.
2. Legiones Daemonica / Nurgle Daemons.
3. Renegades and Traitors.
4. Chaos Knights (pending current-rule verification).

Only populate sections 1–3 with entries whose current official rules and points have been verified. Section 4 remains disabled until the current Dreadblades/ally rule is confirmed. Never make every datasheet from an allied faction selectable by default.

## Release gates

- [ ] Verify current Death Guard PLAGUE LEGIONS wording and its interaction with DAEMONIC PACT.
- [ ] Confirm current Chaos Knights Dreadblades permission and limits from current 11th-edition official rules.
- [ ] Import the 23 Renegades and Traitors datasheets with the Death Guard-specific substitutions.
- [ ] Reconcile their points to the current official MFM.
- [ ] Test all ally limits, exclusions, Warlord/Enhancement restrictions and roster totals.
- [ ] Confirm the separate subsections in the installed WarOrgan app.

No dataset, points or ZIP was changed by this audit.


## Explicit exclusions confirmed by user

The user confirms that **Imperial Agents** and **Imperial Knights** cannot be attached to Chaos armies and must not be offered as allied units for Death Guard. Keep both categories excluded from the Death Guard roster editor. This is a scope confirmation; it does not replace the requirement to verify every positive ally permission against current official rules.
