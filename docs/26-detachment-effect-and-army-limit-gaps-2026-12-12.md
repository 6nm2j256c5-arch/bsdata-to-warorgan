# Detachment-effect and army-limit conversion gaps — 12 December 2026

## Current build findings

The successful preview build converts the nine Death Guard Detachments and their 30 Enhancements, but the build report still contains these unsupported-rule warnings:

- 19 units have a detachment effect whose visibility/modifier conditions are more complex than the converter's currently supported 'this detachment is selected' condition.
- Poxwalkers has a list-building limit expressed through extra conditions that is not represented in the generated dataset.

The converter currently handles direct detachment-selected changes to weapon characteristics/keywords, unit characteristics, added ability profiles, and categories. It deliberately refuses to guess when a modifier depends on extra conditions, an unlocked option, or a more complex selection expression.

## Why this remains open

`DetachmentEffect` in the current WarOrgan.Data model supports affected unit IDs, stat adjustments, weapon adjustments, added abilities, datasheet adjustments, and points overrides. It does not expose a general condition expression that can preserve arbitrary BSData conditions. Flattening a conditional effect into an unconditional detachment effect could grant a rule to the wrong unit or model.

The Poxwalkers limit is an army-composition rule, not merely a display category. The converter repository does not contain the WarOrgan iOS army-validation implementation needed to enforce it safely.

## Required work before release

1. Keep the full list of affected units and the source condition details in build diagnostics; do not silently drop them.
2. For each conditional detachment effect, determine whether its condition can be represented by an existing WarOrgan model field. If not, extend the application/model contract rather than flattening the condition.
3. Implement and test the Poxwalkers list-building limit in the army validator, including its exact conditions and interactions.
4. Test that detachment-gated abilities appear only when the corresponding detachment is selected.
5. Keep the preview ZIP non-final until these gaps are resolved or explicitly accepted as unsupported.

## Related requirements

- Enhancements and detachment abilities must be available only from the selected detachment.
- Character is a category, not a 0/1 limit. Multiple Characters are allowed subject to actual army rules and Warlord constraints.
- Chaos Knights allies must obey Dreadblades selection limits in the application: one Titanic or up to three War Dogs, without mixing; no allied Warlord or Enhancements.
- The app must display only selected Wargear in a completed roster; all legal alternatives remain available in the editor.
