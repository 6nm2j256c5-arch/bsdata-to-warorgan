# Death Guard roster scope: Chaos Knights allies and Tallyband Summoners — 12 December 2026

## Explicit user decisions

The Death Guard army roster must support **both** of these distinct mechanisms:

1. **Tallyband Summoners detachment:** retain access to the Nurgle daemon units permitted by the Death Guard **PLAGUE LEGIONS** rule. These units are part of the Death Guard army-building experience when this detachment is selected. They must not be removed or hidden globally.
2. **Separate Allied Units subsection:** Chaos Knights are the only additional allied faction currently requested for this subsection.

Do not confuse “Chaos Knights are the only faction in the separate Allied Units subsection” with “Death Guard cannot use Nurgle daemons”. That would incorrectly break Tallyband Summoners.

Imperial Agents and Imperial Knights are explicitly excluded. Renegades and Traitors are not to be added at this stage.

## Tallyband Summoners / PLAGUE LEGIONS

- Preserve the Tallyband Summoners detachment and its PLAGUE LEGIONS unit access.
- Make the relevant Nurgle daemon datasheets selectable in the Death Guard army builder when Tallyband Summoners is selected, subject to the exact current detachment rules and points.
- Do not expose those daemon units as unrestricted choices for every Death Guard detachment unless the current official rules explicitly permit that.
- Keep the daemon datasheets and their faction identity distinct; do not merge their profiles into native Death Guard datasheets.
- Preserve the detachment's rules and interactions, including Reverberant Rancidity, as defined by the current official rules.
- Do not alter daemon points or eligibility without current official source verification.

## Chaos Knights — separate Allied Units subsection

In the Death Guard roster editor:
- Provide a distinct subsection named **Союзные юниты / Allied Units**.
- Offer **Chaos Knights only** in that subsection.
- Keep Chaos Knights datasheets in their own faction dataset and roster JSON; do not merge them into native Death Guard datasheets or into PLAGUE LEGIONS.
- The Death Guard faction should reference the Chaos Knights faction through the existing ally relationship model (`DataSetDefinition.Factions[].Allies[]` / `FactionAlly`).
- Do not expose Chaos Knights detachments, stratagems or enhancements as Death Guard detachment content.
- Do not add Imperial Agents, Imperial Knights or Renegades and Traitors to this subsection.

## Chaos Knights rules gate

The current official Chaos Knights Faction Pack is version 1.3 and the Death Guard Faction Pack is version 1.4, both legal for matched play from 9 December 2026. The precise current cross-faction allowance must still be verified from the current official army/mustering rules before enabling unit choices or limits.

Therefore:
- Do not enable every Chaos Knights datasheet without restriction.
- Do not hard-code a guessed points cap or a guessed number of Knights.
- Encode the exact current allied allowance, eligible unit classes, exclusions, Warlord restriction, Enhancement restriction and points treatment only after locating and verifying the official current rule text.
- Add validation tests for maximum allowance, mixed/over-limit selections, excluded units, Warlord assignment, Enhancement eligibility and army points calculation.

## Current official references

- Death Guard Faction Pack v1.4, legal from 9 December 2026: https://assets.warhammer-community.com/eng_09-12_warhammer_40000_faction_pack_death_guard-htbogv6ded-qlv3ptlitn.pdf
- Chaos Knights Faction Pack v1.3, legal from 9 December 2026: https://assets.warhammer-community.com/eng_09-12_warhammer_40000_faction_pack_chaos_knights-bhrr78q4tc-a8ipwgohad.pdf
- Warhammer Community article describing Tallyband Summoners and PLAGUE LEGIONS: https://www.warhammer-community.com/en-gb/articles/d5edwgha/bloodshed-and-buboes-how-daemon-detachments-work-for-the-world-eaters-and-death-guard/

## Release gates

- [ ] Preserve and test Tallyband Summoners access to PLAGUE LEGIONS units.
- [ ] Verify exact current daemon eligibility and points against official sources.
- [ ] Find and cite the current official Chaos Knights allied-unit rule text.
- [ ] Confirm exact eligible Chaos Knights unit classes and limits.
- [ ] Add the Chaos Knights faction roster as a separate dataset faction.
- [ ] Add the Death Guard -> Chaos Knights ally relationship and explicit UI grouping.
- [ ] Ensure Chaos Knights units remain absent from the native Death Guard unit list and PLAGUE LEGIONS list.
- [ ] Ensure no Imperial Agents, Imperial Knights or Renegades and Traitors are exposed.
- [ ] Test legal and illegal selections and army points calculation.
- [ ] Confirm both Tallyband Summoners and the Allies subsection in the installed WarOrgan app.
- [ ] Run CI and inspect the final dataset before any ZIP release.

No points or roster data were changed by this specification update. No ZIP was built or published.
