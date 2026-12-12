# Chaos Knights in the Death Guard Allies section — 12 December 2026

## User requirement

In the Death Guard roster editor, keep a distinct **Allied Units / Союзные юниты** subsection and add **Chaos Knights** there as an available allied faction. Do not mix Chaos Knights into the native Death Guard datasheet list, and do not hide them in the Nurgle daemon subsection.

## Data-model approach

The target WarOrgan model already supports allied factions through `DataSetDefinition.Factions[].Allies[]` (`FactionAlly`). The allied faction must also be registered as its own faction and have its own roster JSON. The Death Guard faction then references the Chaos Knights faction by its faction keyword.

Implementation requirements:
- Register the Chaos Knights faction and its own roster as a distinct faction entry.
- Add a `FactionAlly` entry to Death Guard for the Chaos Knights faction keyword.
- Keep the UI grouping explicit: native Death Guard units, Nurgle daemon allies, and Chaos Knights allies are separate subsections under Allied Units (or equivalent existing ally grouping).
- Do not make Chaos Knights units available as ordinary Death Guard datasheets.
- Do not expose Chaos Knights detachments, stratagems or enhancements as Death Guard detachment content. This ally entry only exposes eligible allied unit datasheets and their legal loadouts.
- Preserve the existing Nurgle daemon ally rule and data; adding Chaos Knights must not replace it.

## Rules gate — do not assume all Chaos Knights can be allied

The current official Chaos Knights Faction Pack is version 1.3, legal for matched play from 9 December 2026. The Death Guard Faction Pack is version 1.4, also legal from 9 December 2026. The official faction-pack PDFs confirm the current faction versions and current Chaos Knights datasheet/detachment updates, but the precise cross-faction allied-unit allowance must be taken from the current official army/mustering rules source before encoding a numeric limit.

Therefore:
- Do not enable every Chaos Knights datasheet without restriction.
- Do not hard-code a guessed points cap or a guessed number of Knights.
- Encode the exact current allied allowance, eligible unit classes, exclusions, Warlord restriction, Enhancement restriction and points treatment only after locating and verifying the official current rule text.
- If the rule permits a choice between one TITANIC CHAOS KNIGHTS unit and up to three WAR DOG units, implement that as a mutually exclusive choice group, not as a combined allowance. Verify the exact wording and any exceptions first.
- Add validation tests for the maximum allowance, mixed/over-limit selections, excluded units, Warlord assignment and enhancement eligibility.

## Current official reference versions

- Death Guard Faction Pack v1.4, legal from 9 December 2026: https://assets.warhammer-community.com/eng_09-12_warhammer_40000_faction_pack_death_guard-htbogv6ded-qlv3ptlitn.pdf
- Chaos Knights Faction Pack v1.3, legal from 9 December 2026: https://assets.warhammer-community.com/eng_09-12_warhammer_40000_faction_pack_chaos_knights-bhrr78q4tc-a8ipwgohad.pdf

These faction packs provide the current faction content/version context. They are not, by themselves, proof of the cross-faction ally rule.

## Release gates

- [ ] Find and cite the current official allied-unit rule text.
- [ ] Confirm the exact eligible Chaos Knights unit classes and limits.
- [ ] Add the Chaos Knights faction roster as a separate dataset faction.
- [ ] Add the Death Guard -> Chaos Knights ally relationship and explicit UI grouping.
- [ ] Ensure Chaos Knights units remain absent from the native Death Guard unit list.
- [ ] Test legal and illegal allied selections and army points calculation.
- [ ] Confirm the Allies subsection in the installed WarOrgan app.
- [ ] Run CI and inspect the final dataset before any ZIP release.

No points or roster data were changed by this document. No ZIP was built or published.
