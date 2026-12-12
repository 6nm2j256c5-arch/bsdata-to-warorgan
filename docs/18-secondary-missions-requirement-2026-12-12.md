# Secondary Missions — WarOrgan roster viewer requirement

## User-confirmed requirement

Secondary Missions are required and must not be omitted or deferred out of scope.

In the WarOrgan roster viewer, add a separate expandable section titled **Secondary Missions**. It must list every applicable secondary mission for the current 11th-edition rules/deck, with the complete mission description. The viewer must make the full text readable when a mission is expanded. Do not replace full descriptions with short summaries.

This is a viewer/content requirement; it is not a request to add a secondary-mission selector to the roster editor unless the app's actual design requires that.

## Deck structure confirmed

The Chapter Approved Mission Deck 2026–27 contains 18 Secondary Mission cards. A current 11th-edition reference lists 4 Fixed-eligible cards and 14 Tactical-only cards: https://www.11th.help/secondary_missions.html. Games Workshop's Chapter Approved explainer confirms that the current deck refreshed Secondary Mission cards: https://www.warhammer-community.com/en-gb/articles/p3i6aa3h/the-chapter-approved-deck-what-is-it-and-how-does-it-work/.

The shared-model contract therefore stores separate `FixedEligible` and `TacticalEligible` booleans rather than a single mutually exclusive mission type. All 18 cards can be used tactically; only the four marked cards can be selected as Fixed. The exact mission-card text still needs to be sourced and verified before the production dataset is populated.

## Source and correctness requirements

- The current edition source is the **Chapter Approved Mission Deck 2026-27** for Warhammer 40,000 11th edition. Warhammer Community describes this deck as containing the mission objectives and updated secondary missions; the deck is an 88-card product.
- Use the current official Games Workshop / Warhammer Community deck and its FAQs/errata as the primary source. The official Event Companion explains the Fixed/Tactical selection procedure, but it is not a substitute for the actual mission-card text.
- Record the exact source document, version/date and effective date.
- Wahapedia may be used only as a secondary cross-check; it cannot override official wording.
- Do not invent missing mission text or silently combine different mission-pack versions.
- If the active mission pack or its applicability cannot be established, leave the data unverified and block claims of completion.

## Source availability investigation (12 December 2026)

- Warhammer Community confirms the Chapter Approved Mission Deck 2026-27 is the current 11th-edition deck and that it contains updated Secondary Mission cards.
- The user's Library contains the 11th-edition Core Rules capture and Event Companion references, which explain how Fixed and Tactical Secondary Missions are selected and scored.
- The actual Secondary Mission card texts are not present in the currently retrieved Library files or the converter repository. Do not generate the list from summaries or older-edition cards.

## Integration investigation (12 December 2026)

- The converter repository produces WarOrgan datasets; it does not contain the WarOrgan desktop/iOS application UI.
- The connected shared-model repository `WarOrgan.Data` has no discoverable `SecondaryMission` or mission model/type in its current searchable source.
- The application-behaviour audit in `docs/07-app-behaviour.md` documents the roster viewer and dataset model, but does not establish a supported secondary-mission collection.
- The actual WarOrgan application source repository is not among the connected repositories currently available for this project.

Therefore, the expandable UI cannot honestly be marked implemented from this converter repository alone. Do not insert missions into an unrelated model field or fabricate a schema. The next implementation step is to obtain the app/UI source or confirm an existing app-side extension point, then implement the expandable viewer and its tests there.

## Acceptance checks

1. A distinct **Secondary Missions** section appears in roster view.
2. Every mission from the confirmed applicable official pack is present exactly once.
3. Expanding a mission displays its complete official description.
4. Collapsing/expanding one mission does not hide or alter other entries.
5. The section remains available when viewing a saved roster and does not depend on editing mode.
6. Source/version metadata is recorded and the mission list is revalidated when the official pack changes.
7. Verify rendering and scrolling on WarOrgan 3.1 for iPhone and iPad.

## Status

**Required; not implemented or verified.** This document preserves the requirement and the current repository boundary. It is not evidence that the viewer feature is complete.
