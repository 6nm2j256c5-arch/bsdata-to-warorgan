# Chaos Knights official MFM capture audit — 12 December 2026

## Source provenance

- Source: Games Workshop, Munitorum Field Manual v1.7 — Chaos Knights.
- Official URL: https://40k-rules.warhammer-community.com/en/chaos-knights
- Captured: 2026-12-12T11:57:33.571Z
- Rendered source SHA-256: `2876061e96a024dc2399bc51efc16a5f73e7ab5b67123716572daa773be7ea4d`
- GitHub Actions workflow: Chaos Knights official MFM capture, run 48971333977.
- Artifact: `chaos-knights-official-mfm-v1.7` (artifact 16616270312).

## Capture results

| Data | Captured |
|---|---:|
| Unit price tiers | 35 |
| Detachments | 8 |
| Enhancement price rows | 28 |
| Paid Wargear option cards | 1 |
| Paid Wargear price rows | 2 |
| Unparsed point rows | 0 |
| Unparsed Wargear rows | 0 |
| Unparsed Enhancement rows | 0 |

Paid Wargear options captured for Knight Despoiler:

- Despoiler gatling cannon — 25 points per cannon.
- Despoiler battle cannon — 10 points per cannon.

The BSData model exposes two independent replacement slots (`Reaper chainsword` and `Warpstrike claw`), each with both paid alternatives. The generic MFM applier therefore needs four slot-specific mappings, not two unit-wide prices. PR #8 adds a regression test that checks both alternatives in both slots and the official first/second unit price tiers (360/390 points).

## Official prices for the 19 Death Guard-eligible candidates

The captured MFM has 35 point rows for 20 unique datasheets. The pinned BSData Death Guard catalogue exposes 19 Chaos Knights datasheets. It includes Knight Ruinator (325 points for the first two units; 345 points for the third+) and excludes Chaos Questoris Knight Magaera, whose library entry has no `Faction: Chaos Knights` category link. Removing Magaera's two MFM rows leaves 33 point tiers for the 19 datasheets exposed to Death Guard:

| Datasheet | Official MFM price tiers |
|---|---:|
| Chaos Acastus Knight Asterius | 785 first; 860 second+ |
| Chaos Acastus Knight Porphyrion | 725 first; 800 second+ |
| Chaos Cerastus Knight Acheron | 370 first; 385 second+ |
| Chaos Cerastus Knight Atrapos | 385 first; 415 second+ |
| Chaos Cerastus Knight Castigator | 370 first; 385 second+ |
| Chaos Cerastus Knight Lancer | 385 first; 415 second+ |
| Knight Ruinator | 325 first–second; 345 third+ |
| Chaos Questoris Knight Styrix | 365 first; 380 second+ |
| Knight Abominant | 350 first–second; 370 third+ |
| Knight Desecrator | 350 first–second; 370 third+ |
| Knight Despoiler | 360 first; 390 second+ |
| Knight Rampager | 350 first–second; 370 third+ |
| Knight Tyrant | 400 first; 420 second+ |
| War Dog Brigand | 135 |
| War Dog Executioner | 130 |
| War Dog Huntsman | 135 |
| War Dog Karnivore | 145 |
| War Dog Moirax | 150 first–second; 160 third+ |
| War Dog Stalker | 135 |

All prices are points per one-model unit. The `first`, `second+`, `first–second`, and `third+` labels must be mapped to WarOrgan's `UnitCount` tiers, not treated as model-count tiers.
## Death Guard ally integration status

The Death Guard BSData catalogue imports 19 Chaos Knights ally candidates. The official Chaos Knights MFM capture contains 20 unique datasheets; Chaos Questoris Knight Magaera is not exposed as a Death Guard ally because its BSData library entry lacks the `Faction: Chaos Knights` category link, while Knight Ruinator is included. PR #8 pins this 19-candidate mapping in an integration test. `RosterExtractor` stores WarOrgan's internal unit identifiers in `ImportedByFaction`; these are uppercase datasheet names, matching `Unit.Id`, not BSData entry GUIDs. The previous diagnostic attempted to resolve those internal IDs as BSData GUIDs and therefore printed no names. PR #8 fixes the diagnostic to report the stored identifiers and adds an integration test proving all 19 candidate identifiers match units in the Chaos Knights roster.

PR #8 adds a dedicated Chaos Knights ally override manifest with all 33 point tiers for the 19 eligible datasheets and four slot-specific Despoiler paid-wargear mappings. The manifest also imports those 19 units from the pinned Chaos Knights library and registers them as a non-detachment-restricted Death Guard ally. The build applies these official prices to the imported units before creating the `Chaos Knights.json` ally roster alias. The dedicated ally manifest is now integrated into the Death Guard build and its full CI validation passes; only app-side Dreadblades legality checks remain outside this converter repository. The 8 Chaos Knights detachment prices and 28 Enhancement prices are intentionally not imported into the Death Guard ally roster; those belong to a future full Chaos Knights faction dataset.

The roster UI also needs to enforce the agreed Dreadblades selection constraints (one Titanic Knight or up to three War Dogs, not a mixture) and prevent Warlord/Enhancement selection for allied Knights. These are app-side army-building rules; the converter repository alone does not establish that the iOS client enforces them.

## Release status

**Capture and Death Guard ally-roster integration complete and validated; app-side Dreadblades legality checks remain outstanding.**


## Correction and expanded Death Guard ally eligibility — 14 December 2026

A follow-up review reconciled the official Chaos Knights Faction Pack v1.3 with the official MFM v1.7 capture and the pinned Chaos Knights Library. The prior 12 December conclusion that Chaos Questoris Knight Magaera should be excluded was too restrictive: its library entry lacks the `Faction: Chaos Knights` category link, but the official datasheet lists `Chaos Knights` as its Faction Keyword and `Titanic` among its keywords. This is a source-catalogue relationship omission, not an official faction-eligibility exclusion.

Magaera is therefore explicitly imported into the Death Guard Dreadblades ally roster from `Chaos - Chaos Knights Library.json`. Its faction keyword is normalized to the official value `Chaos Knights`; it is not changed to `Death Guard`. The current official MFM v1.7 capture records 375 points for the first one-model unit and 390 points for the second and subsequent one-model units.

The corrected allowlist contains **20 Chaos Knights allies and 35 official point tiers**. The build preflight, integration test and independent ZIP audit now require Magaera, its explicit faction keyword, and both MFM price tiers. The earlier 19-unit totals in this dated report describe the previous candidate only and are superseded for the current candidate by this correction.

Official source references:
- Chaos Knights Faction Pack v1.3 (effective 9 December 2026): https://assets.warhammer-community.com/eng_09-12_warhammer_40000_faction_pack_chaos_knights-bhrr78q4tc-a8ipwgohad.pdf
- Official Chaos Knights MFM v1.7 page: https://40k-rules.warhammer-community.com/en/chaos-knights
- Captured MFM source evidence: `mfm-captures/chaos-knights.json`, captured 12 December 2026; source SHA-256 `5ac2828eafa5be5cfc8a30ce054ea0636d229aabc712af04278631a9b03d9d53`.
