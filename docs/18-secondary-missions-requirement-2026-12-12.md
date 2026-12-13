# Secondary Missions — WarOrgan roster viewer requirement

## User-confirmed requirement

The saved-roster viewer must contain a separate expandable **Secondary Missions** section, independent of whether the user has selected any mission. It must list the complete current Chapter Approved 2026–27 card set and make each card's full rules and scoring conditions readable. The section must work in saved-roster view and scroll correctly on iPhone/iPad.

## Verified deck inventory

The current 11th-edition Wahapedia page and the user's screenshots identify 18 unique card names:

1. No Prisoners
2. Overwhelming Force
3. Plunder
4. Defend Stronghold
5. Engage on All Fronts
6. Secure No Man's Land
7. Display of Might
8. Forward Position
9. Outflank
10. Centre Ground
11. Assassination
12. Beacon
13. A Tempting Target
14. Cleanse
15. Behind Enemy Lines
16. A Grievous Blow
17. Bring It Down
18. Burden of Trust

These are 18 shared card definitions, not 36 separate records. Each record is marked available to both Attacker and Defender.

**Fixed eligibility:** Assassination, A Grievous Blow, Engage on All Fronts, and Bring It Down. The other 14 cards are Tactical-only. All 18 are Tactical-eligible.

## New source transcription — 12 December 2026

Added `data/secondary/mission-deck-2026-27.json` on the converter development branch. It contains 18 unique records with:
- introductory card text;
- When Drawn instructions where present;
- Plunder and Cleanse Objective Action procedures;
- scoring timing, conditions, VP values and caps;
- Fixed/Tactical and Attacker/Defender eligibility;
- source URL, deck version and effective date.

The records are transcribed from the user's supplied current-page screenshots and checked against the current 2026–27 page material available in the conversation. They are **source transcription records**, not yet wired into `DataSetDefinition.SecondaryMissions` by the converter.

**Important limitations:** no stable card-image URLs were visible in the supplied screenshots, so all 18 `CardImageUrl` values are null rather than fabricated. The transcription still requires a final card-by-card comparison against the live source/FAQ before release; treat punctuation and scoring wording as provisional until that review is complete.

## Source

- User's supplied anchor: https://wahapedia.ru/wh40k11ed/the-rules/mission-deck-2026-27/#Secondary-Mission-deck
- Current reference: https://wahapedia.ru/wh40k11ed/the-rules/warhammer-teams/ (Chapter Approved 2026–27 Mission Deck section).
- Do not use the 2025–26 deck to fill missing text. Recheck the current 2026–27 page and applicable FAQs whenever a card is updated.
- Plunder FAQ clarification: “not within your territory” refers to the terrain area, not the unit.
- Beacon FAQ clarification: if the selected Beacon unit is destroyed, a replacement Beacon unit cannot be selected; use the stated discard/CP resolution from the current FAQ.

## Data contract requirements

The shared-model PR #1 includes Name, FixedEligible, TacticalEligible, AttackerEligible, DefenderEligible, CardImageUrl, Description, WhenDrawn, ObjectiveActions, Scoring and source metadata. The converter branch pins the extended model commit and its CI previously compiled against that model.

## Application boundary

The connected repositories contain the converter and shared dataset model, not the WarOrgan iOS application's source. The converter must still load this source JSON into `DataSetDefinition.SecondaryMissions`, validate it, and emit the cards in the final dataset. The app must consume the property, render all 18 entries, support expand/collapse, and be tested in WarOrgan 3.1 on iPhone and iPad.

## Acceptance checks

1. Exactly 18 unique cards, with Attacker/Defender availability.
2. Fixed eligibility matches the four marked cards above; all cards Tactical-eligible.
3. Full rules and all Objective Action/scoring details preserved without mixing editions.
4. Card image shown where a verified image asset is available; no fabricated image URLs.
5. Separate section visible in saved-roster view even when no secondary mission is selected.
6. Expand/collapse works independently for each card; scrolling works on iPhone and iPad.
7. App import and roster-editing tests pass in WarOrgan 3.1.

## Status

**18 source records and a structural source audit are now committed. Not yet integrated into the emitted WarOrgan dataset. Image asset mapping, final source QA, converter integration, saved-roster UI and iOS acceptance tests remain outstanding.**


## Status correction — converter integration verified on 12 December 2026

The earlier status paragraph above is superseded. The converter now accepts `--secondary-missions <json>`, loads the approved deck through `SecondaryMissionDeckLoader.Load`, sets `DataSetFeatures.SecondaryMissions`, and assigns all 18 validated records to `DataSetDefinition.SecondaryMissions`. The loader enforces deck ID/version/effective date, exactly 18 unique names, Fixed/Tactical eligibility, Attacker/Defender availability, non-empty Description and Scoring, and HTTPS source provenance. `EmitTests.The_2026_27_secondary_mission_deck_is_embedded_in_the_dataset_definition` verifies that the final model includes all 18 records and the expected four Fixed cards.

This means **the source data and converter-to-dataset integration are implemented**. Remaining work is final card-by-card source/FAQ QA and client rendering in WarOrgan 3.1: separate saved-roster section, full text, per-card expand/collapse, and iPhone/iPad scrolling. The app source is not in the connected repositories, so no client implementation or on-device acceptance is claimed.
