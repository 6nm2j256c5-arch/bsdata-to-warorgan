# Secondary Missions — WarOrgan roster viewer requirement

## User-confirmed requirement

The saved-roster viewer must contain a separate expandable **Secondary Missions** section, independent of whether the user has selected any mission. It must list the complete current Chapter Approved 2026–27 card set and make each card's full rules and scoring conditions readable. The section must work in saved-roster view and scroll correctly on iPhone/iPad.

## Verified deck inventory

The current 11th-edition Wahapedia page identifies the Chapter Approved 2026–27 Mission Deck and exposes the Secondary Mission cards. The 18 unique card names are:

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

These are 18 shared card definitions, not 36 separate records. The current source labels the set for both Attacker and Defender.

**Fixed eligibility verified from the card markers:** Assassination, A Grievous Blow, Engage on All Fronts, and Bring It Down. The other 14 cards are Tactical-only. All 18 are available in the Tactical deck.

## Source and verification

- Working current reference: https://wahapedia.ru/wh40k11ed/the-rules/warhammer-teams/ (Chapter Approved 2026–27: Mission Deck section).
- User's supplied anchor: https://wahapedia.ru/wh40k11ed/the-rules/mission-deck-2026-27/#Secondary-Mission-deck
- Current page was successfully indexed and searched on 12 December 2026. Its extracted content includes all 18 card names and rules passages, including the Objective Actions for Plunder and Cleanse and the guard-unit procedure for Burden of Trust.
- Screenshot evidence in the conversation independently confirms full visible text for several cards, including Display of Might, Forward Position, Outflank, Centre Ground, Beacon, Assassination, Cleanse, A Tempting Target, Behind Enemy Lines, A Grievous Blow, Bring It Down and Burden of Trust.
- Plunder FAQ clarification: “not within your territory” refers to the terrain area, not the unit.
- Beacon FAQ clarification: if the selected Beacon unit is destroyed, a replacement Beacon unit cannot be selected; use the stated discard/CP resolution from the current FAQ.
- Do not use the 2025–26 deck to fill missing text. Recheck the current 2026–27 page and applicable FAQs whenever a card is updated.

## Data contract requirements

A single mission record should preserve:
- Name and stable source ID.
- Availability to Attacker and Defender (or one shared-deck scope).
- Fixed and Tactical eligibility.
- Card image reference/URL, when a verified image asset is available.
- Intro/flavour text and complete rules text.
- When Drawn instruction.
- Any Objective Action: name, start, eligible units, use limit, completion condition and effect.
- Scoring timing, scoring conditions, VP values, caps and cumulative modifiers.
- Source URL, deck/version and effective date.

The shared-model PR #1 now includes Name, FixedEligible, TacticalEligible, AttackerEligible, DefenderEligible, CardImageUrl, Description, WhenDrawn, ObjectiveActions, Scoring and source metadata. The converter development branch now points its WarOrgan.Data submodule at the user's fork and pins the extended model commit. The Death Guard build and integration CI successfully compiled against this model. The PR remains draft/open; no mission card records have yet been populated.

## Application boundary

The connected repositories contain the converter and shared dataset model, not the WarOrgan iOS application's source. Therefore the dataset contract alone cannot implement the expandable saved-roster UI. The app must consume the new dataset property, render all 18 entries, support expand/collapse, and be tested in WarOrgan 3.1 on iPhone and iPad.

## Acceptance checks

1. Exactly 18 unique cards, with Attacker/Defender availability.
2. Fixed eligibility matches the four marked cards above; all cards Tactical-eligible.
3. Full rules and all Objective Action/scoring details preserved without mixing editions.
4. Card image shown where a verified image asset is available; no fabricated image URLs.
5. Separate section visible in saved-roster view even when no secondary mission is selected.
6. Expand/collapse works independently for each card; scrolling works on iPhone and iPad.
7. App import and roster-editing tests pass in WarOrgan 3.1.

## Status

**Source inventory and Fixed/Tactical classification verified. Extended model is now pinned in the converter development branch and the converter build/CI has passed against it. Image asset mapping, population of the 18 complete mission records, saved-roster UI and iOS acceptance tests remain outstanding.**
