# WarOrgan 3.1 data and client checkpoint — 13 December 2026

This checkpoint records the exact latest converter/model integration and an independent inspection of the resulting CI artifact. It does not replace the screenshot-driven iOS acceptance contract in docs/25 and docs/26.

## Exact source and CI

- Converter repository: `6nm2j256c5-arch/bsdata-to-warorgan`.
- Branch: `work/bsdata-source-integration-2026-12-12`.
- Converter branch head inspected: `186168a5fdc9e920885269fda1c824f0b018d850`.
- The converter submodule `external/WarOrgan.Data` is pinned to shared-model PR #1 head `7f533db48764cac0a31d5a8852ec769ae6765651`.
- Four workflows completed successfully for the converter head: CI `49076334898`, Death Guard focused integration `49076334911`, BSData source integration `49076334906`, and dataset build `49076334892`.
- Build artifact `16660222662`, dataset version `1.7.0.0`, was downloaded and inspected. Outer ZIP SHA-256: `17f079dce716304cc12eddc4de6026f6e13cd17d84e826d6b38507947c85a40e`. Outer ZIP integrity check passed. The two embedded dataset ZIPs are byte-identical (47,631 bytes each; SHA-256 `5045a1ddd03786fb68743c4de933bae4e76cad8248a6e889a75ff5b534b77470`). The embedded dataset is a personal-use artifact; its README explicitly prohibits redistribution. Do not publish or provide this CI artifact as a public release.
- Converter PR #7 remains Draft/open against `main`; shared-model PR #1 remains Draft/open against `master`. No PR was merged and no deployment was performed.

## Independent artifact inspection

The embedded dataset contains `Death Guard.json`, `Chaos Knights.json`, `Legiones Daemonica.json`, `DataSetDefinition.json`, `DataSetInfo.json`, and README. It contains no Legends roster file or Legends unit.

- Death Guard primary roster: 30 units.
- Separate Chaos Knights ally roster: 19 units.
- Separate Legiones Daemonica ally roster: 6 units.
- The Death Guard ally descriptors set both allied rosters to `IsIncludedInPrimaryRoster=false`; Chaos Knights has 19 explicit permitted IDs. Legiones Daemonica has six explicit IDs and is restricted to `Tallyband Summoners`.
- The primary roster retains the category keywords needed by the client: Mortarion and Typhus include `Epic Hero`; Chaos Spawn includes `Beast`; Chaos Rhino includes `Dedicated Transport`. The client must still route the Chaos Knights ally roster into its dedicated Allied Chaos Knights category.
- All nine Death Guard detachments have non-null, valid `#RRGGBB` accent colours. These are project UI accents, not official Games Workshop colour assignments.
- Death Guard roster default Poxwalkers limit is 3; Shamblerot Vectorium overrides it to 6. This confirms serialized data only, not client-side enforcement.
- Dataset definition contains exactly 18 unique Secondary Mission records. All 18 have non-empty names, descriptions, source IDs, HTTPS source URLs, source versions and effective dates. Four are Fixed-eligible and all 18 are Tactical-eligible. Ten have a separate When Drawn field, all 18 have scoring text, two have Objective Actions, and two carry RuleNotes. This is a structural completeness check, not a fresh word-for-word verification against every official card source. The UI requirement remains read-only: no assignment, checkboxes, status or progress tracking.
- Stratagem coverage is 10 Core and 45 Death Guard detachment Stratagems. Source provenance in the build report is 19 official-verified and 36 secondary-verified records; do not describe all 55 as official-source verified.
- Structural audit reports 30 Death Guard units, 30 statlines, 131 Death Guard weapon profiles, nine detachments, 30 Enhancements, eight paid-wargear override mappings, and zero audit errors. MFM reconciliation matched 55/55 official unit rows, 9/9 detachments and 30/30 Enhancements with no reported pricing or rules-text mismatches.
- An independent pass across all three roster files checked 55 units and 251 weapon-profile entries: no empty weapon groups, no unexpected group names/order, no invalid statline ordering, and no Legends unit. Every profile entry is in Ranged Weapons or Melee Weapons; Ranged precedes Melee. Stat arrays follow M, T, Sv, W, LD, OC, then optional InSv and FNP.
- A separate weapon reachability check found no unreachable weapon-profile IDs across the three roster files. This checks data paths from initial/selectable wargear and selected paid-wargear definitions; it does not prove that the iOS viewer filters to the player's selected loadout.
- Rhino retains independent source option groups: slot 1 combi-bolter/combi-weapon, slot 2 combi-bolter, slot 3 havoc launcher. Duplicate combi-bolter selections must remain independently selectable.

## Still open — client and release gates

The connected GitHub account exposes only the converter and shared-model repositories; repository searches did not locate the WarOrgan iOS application source. The shared-model contract is now pinned in the converter branch, but this does not update the model package compiled into the installed iOS app.

The following remain unimplemented or unverified in the installed WarOrgan 3.1 client:

1. Finished roster view must show only selected weapon profiles; editor must continue to expose all legal options. It must preserve per-model/per-slot selections and repeated identical choices.
2. Show exactly Ranged Weapons above Melee Weapons, remove literal `#` headings, and omit empty weapon groups.
3. Render stats as M, T, Save, W, LD, OC, with Invul and FNP below Save; FNP should be prominent where supported.
4. Route Mortarion and Typhus to Epic Hero, Chaos Spawn to Beast, Rhino to Dedicated Transport, and all 19 eligible Chaos Knights exactly once to Allied Chaos Knights rather than Character.
5. In finished roster view hide exactly `Army Rule: Deadly Demise` and `Army Rule: Nurgle's Gift (aura)`, without blank accordion spaces; preserve the rule data and the other roster sections. The shared setting `ShowArmyRulesInViewer` is app-wide, so changing it is not an acceptable targeted substitute without user approval.
6. Render a separate, scrollable, expandable, read-only Secondary Missions reference section.
7. Apply selected-detachment filtering and detachment accent colours in the app, and enforce roster/detachment/ally limits in the current client. Dataset fields alone do not enforce these rules.
8. Verify actual import, roster editing, points, saved wargear selections and screenshots on the current iOS 3.1 app. Current custom-dataset validation behavior is also unverified.

Do not mark the UI complete, merge the Draft PRs as a finished product, deploy, or issue a final ZIP until the client acceptance gates are resolved.