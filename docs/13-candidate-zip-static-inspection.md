# Candidate ZIP inspection — 2026-12-11 archive

**Artifact inspected:** `WarOrgan-Death-Guard-2026-12-11.zip` (4 entries; generated 2026-12-10; candidate only).  
**Inspection date:** 2026-12-11  
**Status:** NOT RELEASE-READY. This is a static inspection of the existing archive, not an in-app WarOrgan import test.

## Structural findings

- 36 unit records and 9 detachment records.
- `DataSetDefinition.Features` is `All`, but `CoreStratagems` is empty.
- The faction definition still declares a Chaos Knights ally and a long list of eligible allied units, contrary to the current Death Guard-only deliverable scope.
- Detachment stratagem counts in this archive: Flyblown Host 3; Virulent Vectorium 0; Shamblerot Vectorium 1; Death Lord's Chosen 0; Mortarion's Hammer 1; Champions of Contagion 0; Tallyband Summoners 0; Contagion Engines 3; Paragons of Putrescence 3. Four detachments have no stratagem records and two have only one. This is incomplete, not evidence that the official detachments have no stratagems.

## Confirmed data defects / release blockers

1. **Daemon Prince of Nurgle — obsolete duplicate ability.** The unit contains both `Tactical Leader (Once per battle round, per army)` and the old `Fevered Strategist` entry whose text repeats Tactical Leader. Remove the obsolete Fevered Strategist record; retain the new Tactical Leader and Strategic Commander.
2. **Tallyband Summoners — Beckoning Blight enhancement distance is wrong.** Candidate text says the unit can be set up more than 6 inches away “instead of more than 6 inches”, so the replacement has no effect. The v1.4 update requires the normal distance to be more than 8 inches and the enhanced distance to be more than 6 inches, while wholly within 12 inches of the bearer. Correct the text to “instead of more than 8 inches”.
3. **Worldblight not found.** A scan of the candidate's detachment names, abilities/effects, enhancements and stratagems found no Worldblight record. Verify the Virulent Vectorium detachment rule against the current official source and add the updated rule in the appropriate model field.
4. **Chaos Knights ally leakage.** Remove the Chaos Knights ally entry from the Death Guard-only dataset definition unless the active scope is explicitly changed by the user.
5. **Core Stratagems absent.** The candidate has zero Core Stratagems. Do not mark the Stratagems feature complete while this is unresolved.
6. **Detachment stratagem coverage incomplete.** The official v1.4 overlay currently covers the three new detachments (nine entries). The candidate still has partial legacy stratagem records for older detachments and zero entries for several. Reconcile all currently legal Death Guard detachments against official sources; do not infer that missing entries mean none exist.
7. **Strategic Commander distribution.** The seven Death Guard character datasheets identified by the v1.4 update do contain Strategic Commander in this candidate (Daemon Prince of Nurgle, Daemon Prince with wings, Typhus, Lord of Virulence, Lord of Contagion, Mortarion, Lord of Poxes). Preserve these when correcting the overlay.

## Items that appear updated in this candidate

- Mortarion's Diseased Influence and Inflamed Reprisal entries are present.
- Typhus's Eater Plague text is present.
- Lord of Contagion's Unholy Resilience is present.
- Deathshroud Terminators' Death Approaches text is present.
- Shambling Wall and Stinking Mire records are present, but require a complete line-by-line official wording and FAQ validation before being accepted.

## Validation boundary

No edits were made to the ZIP or to the live app. The ZIP is not a final release. Correct the source JSON/overlay and rebuild from the repository, then run automated checks and a real WarOrgan 3.1 import before release.
