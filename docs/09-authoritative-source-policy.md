# Authoritative source policy

This policy applies to every faction and every data category converted into WarOrgan.

## Source priority

1. **Warhammer Community / official Games Workshop rules and downloads** is authoritative.
2. **Wahapedia** is a secondary reference only: use it to locate missing details, understand relationships, or cross-check a transcription. It never overrides an official publication.
3. If official material is unavailable or ambiguous and Wahapedia is used to clarify it, mark the field in the conversion report as secondary/unconfirmed. Do not silently promote it to official data.
4. If sources conflict, use the latest applicable official publication and record the conflict in the report.

## Applies to all game data

The official-source requirement covers, without exception:

- Core Rules, FAQs, errata and rules updates;
- faction rules, datasheets, characteristics and abilities;
- weapon profiles, wargear options and wargear point costs;
- unit/model points, model-count tiers and repeat-copy surcharges;
- Detachments, Detachment Points (DP), Force Dispositions, restrictions and compatibility tags;
- Detachment rules/effects, Enhancements and their costs/eligibility;
- Core and detachment Stratagems, including CP costs, timing, targets, effects and restrictions;
- Leader/Attached Unit eligibility and other list-building restrictions;
- Secondary Missions and their complete rules text.

## Current project scope

- Current active scope: complete **Death Guard** only.
- **Chaos Knights** are explicitly deferred until the Death Guard dataset is complete and validated.
- Defer **Orks** and **Adeptus Custodes**; do not include them in the current deliverable.
- No automatic update feature in this phase. The dataset is updated manually after official publications, with AI-assisted reconciliation when requested.
- The deliverable is an importable WarOrgan 3.1 ZIP, accompanied by a conversion/validation report.

## Current official Death Guard references checked

- Warhammer Community 40,000 rules, updates and points landing page (shows the rules/points hub updated 09/12/2026): https://www.warhammer-community.com/en-gb/downloads/warhammer-40000/
- Official Death Guard Faction Pack v1.4, legal for matched play from 9 December 2026: https://assets.warhammer-community.com/eng_09-12_warhammer_40000_faction_pack_death_guard-htbogv6ded-qlv3ptlitn.pdf
- Official 9 December 2026 Chaos update article: https://www.warhammer-community.com/en-gb/articles/moqhz9rf/warhammer-40000-december-update-forces-of-chaos/

The official rules/points hub links to the current core rules, unit points, leader eligibility, Detachment Points and Force Dispositions. If its interactive/download endpoint cannot be retrieved by the converter, obtain the official document manually and record its version/date; do not substitute a third-party points table.

## Validation requirements

Before a faction ZIP is called complete:

1. Every unit, model-count tier, repeat-copy tier and paid wargear option is reconciled to the current official points publication.
2. Every datasheet, weapon profile, ability, leader eligibility and detachment restriction is reconciled to official faction material and applicable errata.
3. Every detachment's DP cost, disposition, mutual-exclusion rules and roster effects are checked.
4. Only selected detachments' rules, stratagems and enhancements are exposed in a roster.
5. The roster's selected detachments must satisfy the battle-size DP budget and all incompatibility restrictions.
6. All official Core and selected-detachment Stratagems are present with complete fields.
7. Secondary Missions are available from the roster view.
8. Wargear selection changes the roster points correctly; unselected wargear is hidden from the final unit card.
9. Unit cards show the two compact characteristic rows and show Invulnerable Save / Feel No Pain when present.
10. Leader attachment choices and attached leaders are represented correctly.
11. Builder validation, automated tests and an actual WarOrgan import are recorded in the final report.

No item is marked complete solely because a source file exists; it must pass the relevant validation.
