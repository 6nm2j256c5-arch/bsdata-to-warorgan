# Death Guard MFM v1.7 — real-candidate reconciliation (2026-12-12)

## Result

The exact catalogue snapshot missing from the prior review was recovered from the 10 December PR #4 workflow artifact. It is tied to immutable BSData source commit `ad3ad6ca2a664455e8380ef67aa708089a47adc9`. No new full conversion was run.

The recovered four-faction candidate contains the Death Guard roster JSON and all nine Death Guard detachments. The latest official Games Workshop rendered MFM capture from 12 December was downloaded separately and compared against the recovered Death Guard JSON.

- Official source: https://40k-rules.warhammer-community.com/en/death-guard
- Official version: **v1.7**
- Capture time: `2026-12-12T06:33:19.478Z`
- Rendered page SHA-256: `c2630458dd032e03b8400ef67ad507eca1e6ce44ce519d45b718951dade507eca`
- Official capture archive SHA-256: `2119b02c437449881b12809627d236d6a2799af016acf7cd43ebe2b587ad1650`
- BSData source commit: `ad3ad6ca2a664455e8380ef67aa708089a47adc9`
- Recovered candidate archive SHA-256: `1b1379b8ee139c742dc6a141d8ae847af06dc57c11d0df0cd7c261be2e0515b8`
- Candidate dataset ZIP SHA-256: `dca529bfa9979e36fda6f13a364541d2d7d6e7c3967980d710cf48194cf29597`

## Unit point reconciliation

The latest official capture contains **63/63 parsed point tiers**, zero unparsed rows and 36 distinct unit names. This is not 36 Death Guard faction datasheets: the 36 comprise 30 Death Guard datasheets plus six allied daemon datasheets. For the Death Guard-only deliverable, the six allies must be explicitly excluded: Beasts of Nurgle, Great Unclean One, Nurglings, Plague Drones, Plaguebearers and Rotigus. The remaining 30 Death Guard datasheets reconcile to the faction-only candidate after applying one explicit singular/plural display-name alias:

- Official MFM: `MYPHITIC BLIGHT-HAULERS`
- BSData/WarOrgan candidate: `Myphitic Blight-hauler`

The alias is a display-name difference only. The candidate entry's point tiers and model counts match the official row set exactly. No similarly named datasheet substitution is used.

The following official unit rows were checked against the candidate's point-tier arrays, including model-count and unit-count bands: Beasts of Nurgle; Biologus Putrifier; Blightlord Terminators; Chaos Land Raider; Chaos Predator Annihilator; Chaos Predator Destructor; Chaos Rhino; Chaos Spawn; Daemon Prince of Nurgle; Daemon Prince of Nurgle with Wings; Deathshroud Terminators; Defiler; Foetid Bloat-Drone; Foetid Bloat-Drone with Heavy Blight Launcher; Foul Blightspawn; Great Unclean One; Helbrute; Icon Bearer; Lord of Contagion; Lord of Poxes; Lord of Virulence; Malignant Plaguecaster; Miasmic Malignifier; Mortarion; Myphitic Blight-haulers; Noxious Blightbringer; Nurglings; Plague Drones; Plague Marines; Plague Surgeon; Plaguebearers; Plagueburst Crawler; Poxwalkers; Rotigus; Tallyman; Typhus.

**Observed result:** the official tier keys and costs for the 30 Death Guard faction datasheets match the Death Guard-only candidate after applying only the explicit Myphitic singular/plural alias. The six allied daemon entries are outside the faction-only deliverable. The recovered candidate already contains the current official values; this report does not apply or mutate prices.

## Detachments

All **9/9** official Death Guard detachment names and Detachment Points values match the candidate:

| Detachment | Official DP | Candidate DP |
|---|---:|---:|
| Champions of Contagion | 2 | 2 |
| Contagion Engines | 1 | 1 |
| Death Lord's Chosen | 2 | 2 |
| Flyblown Host | 1 | 1 |
| Mortarion's Hammer | 2 | 2 |
| Paragons of Putrescence | 1 | 1 |
| Shamblerot Vectorium | 2 | 2 |
| Tallyband Summoners | 2 | 2 |
| Virulent Vectorium | 3 | 3 |

## Paid wargear and enhancement observations

The 12 December official page capture exposes these paid-price samples:

- Heavy Reaper Autocannon: 15 points.
- Hades Lascannon: 10 points (the page also displays the 5-point reduction).
- Parasitic Woe-reaper (Upgrade): 15 points.

The candidate override contains the Defiler's two separate weapon slots and assigns the matching weapon cost to each slot-specific option. The slot identity must remain intact; do not collapse the two Defiler slots into one generic weapon key. Parasitic Woe-reaper is a detachment enhancement, not Defiler wargear.

This confirms the official price values visible in the capture. It does **not** by itself prove every app-level selection path or the iOS display; those remain separate integration checks.

## Scope and release gate

- This is a real-data reconciliation, not merely a synthetic test.
- The captured MFM and the candidate data were read-only inputs; no source dataset or points file was changed during this check.
- The earlier override file still has `PointsValidation: pending-roster-reconciliation`. Do not change that status or release a ZIP on the strength of this report alone.
- Next engineering step: encode the captured 63 tiers, nine detachments and paid-price rows as a checked-in real fixture; extend preflight to compare candidate **cost values**, not only key presence; then wire preflight ahead of all mutation in the applier.
- Still required after that: verify the official paid-wargear mapping end-to-end, run full converter CI, inspect the final ZIP, and test import/display in WarOrgan 3.1 on iOS.

## Reproducible artifact locations

Source workflow artifacts:
- PR #4 candidate artifact: workflow run `48540442864`, artifact `16402003555`.
- PR #4 official snapshot artifact: workflow run `48540442864`, artifact `16401759060`.
- Latest 12 December Death Guard official capture: workflow run `48942110730`, artifact `16602624687`.

The temporary GitHub Actions artifacts expire; retain the hashes and immutable source commit above when reproducing this check.
