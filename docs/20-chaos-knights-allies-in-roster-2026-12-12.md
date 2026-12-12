# Death Guard allied units — active scope: Chaos Knights only — 12 December 2026

## Explicit user decision

For the current WarOrgan Death Guard dataset, the **only allied faction to include is Chaos Knights**.

Do not add, import, expose, or enable any other allied category at this stage. In particular, leave Legiones Daemonica / Nurgle Daemons and Renegades and Traitors out of the active Death Guard ally selection. Their prior rules research is retained as background only and is not authorization to populate the database.

Imperial Agents and Imperial Knights are explicitly excluded.

## UI and data-model requirements

In the Death Guard roster editor:
- Provide one distinct subsection named **Союзные юниты / Allied Units**.
- Within it, offer **Chaos Knights only**.
- Keep Chaos Knights datasheets in their own faction dataset and roster JSON; do not merge them into native Death Guard datasheets.
- The Death Guard faction should reference the Chaos Knights faction through the existing ally relationship model (`DataSetDefinition.Factions[].Allies[]` / `FactionAlly`).
- Do not expose Chaos Knights detachments, stratagems or enhancements as Death Guard detachment content. The ally subsection is for eligible allied unit datasheets and legal loadouts only.
- Do not display Nurgle Daemons, Renegades and Traitors, Imperial Agents, Imperial Knights, or other factions in this ally subsection.

## Rules gate — Chaos Knights only

The current official Chaos Knights Faction Pack is version 1.3 and the Death Guard Faction Pack is version 1.4, both legal for matched play from 9 December 2026. The precise current cross-faction allowance must still be verified from the current official army/mustering rules before enabling unit choices or limits.

Therefore:
- Do not enable every Chaos Knights datasheet without restriction.
- Do not hard-code a guessed points cap or a guessed number of Knights.
- Encode the exact current allied allowance, eligible unit classes, exclusions, Warlord restriction, Enhancement restriction and points treatment only after locating and verifying the official current rule text.
- If the current rule offers a choice between one TITANIC CHAOS KNIGHTS unit and up to three WAR DOG units, implement it as a mutually exclusive choice group only after confirming the exact wording and exceptions.
- Add validation tests for maximum allowance, mixed/over-limit selections, excluded units, Warlord assignment, Enhancement eligibility and army points calculation.

## Current official faction-pack references

- Death Guard Faction Pack v1.4, legal from 9 December 2026: https://assets.warhammer-community.com/eng_09-12_warhammer_40000_faction_pack_death_guard-htbogv6ded-qlv3ptlitn.pdf
- Chaos Knights Faction Pack v1.3, legal from 9 December 2026: https://assets.warhammer-community.com/eng_09-12_warhammer_40000_faction_pack_chaos_knights-bhrr78q4tc-a8ipwgohad.pdf

These faction packs provide current faction content/version context; they are not, by themselves, proof of the cross-faction ally rule.

## Release gates

- [ ] Find and cite the current official Chaos Knights allied-unit rule text.
- [ ] Confirm exact eligible Chaos Knights unit classes and limits.
- [ ] Add the Chaos Knights faction roster as a separate dataset faction.
- [ ] Add the Death Guard -> Chaos Knights ally relationship and explicit UI grouping.
- [ ] Ensure Chaos Knights units remain absent from the native Death Guard unit list.
- [ ] Ensure no other allied category is exposed for Death Guard.
- [ ] Test legal and illegal allied selections and army points calculation.
- [ ] Confirm the Allies subsection in the installed WarOrgan app.
- [ ] Run CI and inspect the final dataset before any ZIP release.

No points or roster data were changed by this scope update. No ZIP was built or published.


## Important distinction: Tallyband Summoners and Nurgle daemons

The Death Guard army has a separate **Tallyband Summoners** detachment whose rules explicitly use **PLAGUE LEGIONS** units. This is not the same thing as the generic **Союзные юниты / Allied Units** subsection used for Chaos Knights.

For the current project scope:
- Keep **Chaos Knights** as the only faction in the separate Death Guard **Союзные юниты** subsection.
- Do **not** remove, suppress or break the Death Guard **Tallyband Summoners** detachment or its PLAGUE LEGIONS unit access.
- Do not reclassify PLAGUE LEGIONS as Chaos Knights or as a generic ally entry. Their availability is controlled by the Tallyband Summoners detachment rules and must remain connected to that detachment.
- Do not expand the PLAGUE LEGIONS catalogue or change its points during this Chaos Knights task unless the user separately asks.

Rules evidence:
- Warhammer Community's Death Guard detachment article describes Tallyband Summoners as pairing Death Guard with Nurgle daemons and names Beasts of Nurgle, Nurglings, Plaguebearers, Plague Drones, Great Unclean Ones and Rotigus: https://www.warhammer-community.com/en-gb/articles/d5edwgha/bloodshed-and-buboes-how-daemon-detachments-work-for-the-world-eaters-and-death-guard/
- The same article prints the Tallyband Summoners rule **Reverberant Rancidity**: PLAGUE LEGIONS units within 7" of Death Guard gain Nurgle's Gift; Death Guard units within 7" of PLAGUE LEGIONS gain +3" Contagion Range.
- The current Death Guard Faction Pack v1.4 (legal from 9 December 2026) is a supplement to the Codex, not a replacement of all Codex detachments: https://assets.warhammer-community.com/eng_09-12_warhammer_40000_faction_pack_death_guard-htbogv6ded-qlv3ptlitn.pdf

The current active implementation scope remains Chaos Knights only in the separate allies subsection; Tallyband Summoners remains a separate Death Guard detachment feature.
