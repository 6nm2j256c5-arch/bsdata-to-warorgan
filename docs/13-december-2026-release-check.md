# December 2026 official release verification

Checked: 9 December 2026 (UTC)

## Publisher announcement

Games Workshop published **The Warhammer 40,000 Balance Update** on 9 December 2026 and announced that the Munitorum Field Manual section of the website had been updated. The announcement also describes a new searchable Rules, Updates and Points area with a month-organised update log:

- https://www.warhammer-community.com/en-gb/articles/hinyh1uu/update-to-the-warhammer-40000-rules-site/

The Warhammer Community downloads listing still displayed the MFM metadata date as **14 October 2026** when checked:

- https://www.warhammer-community.com/en-gb/downloads/warhammer-40000/

These are two different publication signals. Do not treat the downloads-listing date alone as proof that the live faction tables are current, and do not infer faction points from preview articles.

## Fresh live-browser capture

The existing official MFM browser-probe job was rerun against the same branch commit without changing source code or building a WarOrgan dataset:

- Branch: `wahapedia-integration`
- Commit: `6ffdd02473c496a96bc4418aaf68406359e92539`
- Workflow run: `48281073219`
- Artifact: `official-mfm-point-rows-48281073219`
- Artifact ID: `16271452692`
- Artifact SHA-256: `fb5951a1086ec92ac17a780d58bc45ac025a77961bf002c6c985b69ae32c286e`
- Retention: 7 days

The probe completed successfully and captured all four faction pages:

| Faction | Unit-tier rows | Detachment cards | Unparsed unit rows |
|---|---:|---:|---:|
| Death Guard | 60 | 9 | 0 |
| Chaos Knights | 35 | 8 | 0 |
| Orks | 113 | 15 | 0 |
| Adeptus Custodes | 67 | 13 | 0 |
| **Total** | **275** | **45** | **0** |

All four pages still displayed **MFM v1.6**.

## Comparison with the earlier same-day capture

The new artifact was compared row-by-row with the earlier successful capture:

- Previous run: `48279795621`, artifact `16269694446`.
- Unit-tier keys compared: all 275 rows across the four factions.
- Unit point-value changes: **0**.
- Added or removed unit-tier rows: **0**.
- Detachment-card changes in names, DP costs or Force Disposition labels: **0**.
- The rendered-page SHA-256 was unchanged for Death Guard, Chaos Knights and Orks. Adeptus Custodes' rendered-page hash differed, but its extracted unit tiers and detachment cards were identical.

Therefore this second probe does **not** yet provide evidence of the December faction-point changes in the four captured tables. It confirms the currently visible v1.6 data is still being served by the tested browser path. This may be a publication propagation delay or a version/display issue; do not guess which.

## Safe next steps

1. Recheck the official live MFM pages and the new monthly update log after publication propagation.
2. Capture again only when a changed displayed version, dated change log or changed faction rows can be verified.
3. Compare every changed unit tier, copy-count condition, detachment DP and Force Disposition with the prior accepted snapshot.
4. Keep candidate capture and reconciliation read-only. Do not apply December points/rules or create a dataset ZIP until the user explicitly authorizes that stage.
5. Keep the PR in Draft and do not merge it into `main` while release gates remain open.

This note records publication and extraction evidence only. It contains no copied rules text and does not change any WarOrgan dataset values.

## Follow-up live capture — MFM v1.7 observed later on 9 December

A subsequent run of the same official browser probe reached **MFM v1.7**. This supersedes the earlier v1.6 observation above; the earlier section remains as a timestamped record of what the page showed during that first check.

- Branch: `wahapedia-integration`
- Commit containing the parser correction: `3bcbe92a872a836f0d67102b9260e330d4b448f4`
- Workflow run: `48287113558` (success)
- Artifact: `official-mfm-point-rows-48287113558`
- Artifact ID: `16275235693`

The v1.7 capture contained 279 unit-tier rows and 45 detachment cards. The first parser attempt had missed rows marked with a downward delta arrow; the browser extractor was corrected to read both positive and negative displayed deltas. A fresh run then parsed every visible unit row:

| Faction | v1.7 unit-tier rows | Parsed | Unparsed | Detachment cards |
|---|---:|---:|---:|---:|
| Adeptus Custodes | 68 | 68 | 0 | 13 |
| Chaos Knights | 35 | 35 | 0 | 8 |
| Death Guard | 63 | 63 | 0 | 9 |
| Orks | 113 | 113 | 0 | 15 |
| **Total** | **279** | **279** | **0** | **45** |

A structured comparison with the prior v1.6 artifact detects changed point tiers across all four factions. It also detects additions/removals of tier definitions where the new MFM changed copy-count bands. The 45 detachment cards retain the same names, DP costs and Force Disposition labels as the v1.6 capture.

**Important:** this is a complete *DOM parse*, not yet proof that every row maps correctly to the selected BSData catalogues. No points have been applied. The C# applier now requires the capture's row count, parsed count and unparsed-row list to prove completeness; partial captures are rejected before any in-memory point mutation.

A new CI workflow step is being added to reconcile all four v1.7 faction reports against their live BSData catalogues and fail on ambiguous unit matches or mismatched tier counts. Until that four-faction reconciliation succeeds and the results are reviewed, v1.7 remains a read-only candidate snapshot. The user has not authorized applying the December update or generating a release ZIP.
