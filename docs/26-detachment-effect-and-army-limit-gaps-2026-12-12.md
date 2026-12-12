# Detachment-effect and army-limit conversion gaps — 12 December 2026

## Current verified build findings

The latest successful preview build (converter source commit `729ec8349a8cbe74e4e971b81c960552f8f528d4`, branch head `9e72fcc7b4811cea0bfa3dcc14c050a092bd9932`) converts the nine Death Guard Detachments and all 30 Enhancements.

The previous 19-unit warning was traced to hidden/visibility modifiers inside detachment Enhancement and Upgrades wrappers. Those options are already emitted through `Detachment.Enhancements`; they are not datasheet effects. The extractor now skips those wrappers, and the latest build no longer reports the 19 false-positive hidden-effect warnings.

The latest verified artifact is run `48987823848`, artifact `16622104347`, created 12 December 2026 at 14:52 UTC (converter merge commit `03d664e93914f1f8b68ddf05960fed801dfaf421`; branch head `1e879f77f0b30787013db79e1f30872ffe658e1a`). Its structural audit passes: 55/55 official Death Guard unit rows, all 9 detachments, all 30 enhancements, 251 weapon profiles, and no MFM text/points mismatches. The build report now contains exactly one remaining rule warning:


- Poxwalkers: the normal army limit is 3 units; Shamblerot Vectorium changes the limit to 6. BSData expresses this as a conditional max-selection constraint, not as a unit characteristic or ordinary detachment effect.

The Beasts of Nurgle point warning was also resolved. Explicit allied-unit imports now receive the target roster's primary-catalogue ID, so Chaos Daemons catalogue prices are not evaluated as if the allied unit were in a Chaos Daemons primary army. The Death Guard MFM override is then applied and the six Plague Legions allies reconcile to the official prices.

## Why the Poxwalkers limit remains open

`DetachmentEffect` in the current WarOrgan.Data model supports affected unit IDs, stat adjustments, weapon adjustments, added abilities/info sections, datasheet adjustments, and points overrides. It does not expose a unit-count/list-building limit override. `Unit` and `FactionRoster` also have no such field.

The converter now writes an `AddedInfoSections` note onto the Poxwalkers effect for Shamblerot Vectorium: the limit rises from 3 to 6, and the same increase also applies to Crusade Force armies. The latest ZIP contains this note under `Shamblerot Vectorium.Effects`. The converter repository does not contain the WarOrgan iOS army-validation implementation needed to enforce the limit; the note does not prevent an illegal seventh unit and must not be presented as enforcement.

## Other release blockers

1. **Stratagems:** the preview currently imports 0 Core and 0 Death Guard Stratagems. The workflow requires 10 Core and 45 Death Guard detachment Stratagems with complete WHEN/TARGET/EFFECT fields and detachment labels. The available workbook contains shortened summaries, and the uploaded Wahapedia screenshot material only covers part of Virulent Vectorium; neither is a complete overlay.
2. **Secondary Missions:** the current WarOrgan.Data model has no SecondaryMission type/property. The linked GitHub account exposes the converter and data-model repositories, but not the WarOrgan iOS application/army-builder source. A Secondary Missions screen cannot be implemented or validated from this converter repository alone.
3. **Faction coverage:** this preview contains Death Guard, six Nurgle Daemon allies, and 19 Chaos Knights allies. Orks and Adeptus Custodes are not yet in the package, but their official MFM v1.7 captures are committed at `mfm-captures/orks.json` and `mfm-captures/adeptus-custodes.json`: 15 Orks detachments / 55 unique unit names and 13 Custodes detachments / 29 unique unit names, with no unparsed point, enhancement, or paid-wargear rows. A full Chaos Knights MFM v1.7 capture is also committed at `mfm-captures/chaos-knights.json` (20 unique units, 8 detachments, 28 enhancements, 2 paid wargear rows, no unparsed rows); the existing ally-specific overlay remains separate. Catalogue extraction, name reconciliation, and full-faction MFM override integration remain.
4. **Final packaging:** the ZIP and Nginx deployment files in the latest artifact are still preview outputs. They are not the requested four-faction final release.

## Required work before release

1. Extend the WarOrgan data/application contract and army validator to enforce the Poxwalkers 3-to-6 unit limit only for Shamblerot Vectorium.
2. Supply/prepare a complete, validated Stratagem overlay; do not replace missing rules text with summaries or invented descriptions.
3. Add a Secondary Missions data model and app UI in the application repository, then test expand/collapse descriptions.
4. Add and reconcile Orks and Adeptus Custodes against the same pinned BSData source and official MFM v1.7 data.
5. Run the full four-faction structural audit, test all unit cards/weapons/selected wargear, then produce the dated ZIP and Nginx package.
6. Keep the PR open and the preview ZIP non-final until the above release gates pass.

## Related requirements

- Enhancements and detachment abilities must be available only from the selected detachment.
- Character is a category, not a 0/1 limit. Multiple Characters are allowed subject to actual army rules and Warlord constraints.
- Chaos Knights allies must obey Dreadblades selection limits in the application: one Titanic or up to three War Dogs, without mixing; no allied Warlord or Enhancements.
- The app must display only selected Wargear in a completed roster; all legal alternatives remain available in the editor.
