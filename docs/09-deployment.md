# WarOrgan dataset hosting and updates

## Release identity

- Dataset ID: `40K 11th Four Armies`
- Current target version: `1.7.0.0`
- The ZIP served to WarOrgan must be the inner dataset archive, not the outer CI artifact bundle.
- Keep versioned ZIPs so a previous build can be restored. Publish a stable `/datasets/latest.zip` alias for the current version.

## Nginx files

- `deploy/nginx-warorgan-datasets.conf.example` serves versioned ZIPs, `latest.zip`, and an informational `manifest.json`.
- Replace `datasets.example.com` and TLS certificate paths before enabling it.
- Keep directory listing disabled. The ZIP endpoint supports GET/HEAD and exposes ETag and Last-Modified so clients can revalidate rather than keep stale copies.
- `deploy/publish-dataset.sh` validates the ZIP, checks its embedded DataSetInfo ID/version, refuses to replace an existing version with different bytes, publishes a versioned file, updates the latest symlink, and writes the SHA-256 manifest.

## Publish

After the strict Death Guard release audit succeeds, extract the inner dataset ZIP from the CI artifact and run:

```bash
sudo bash deploy/publish-dataset.sh "40K 11th Four Armies.zip" 1.7.0.0 /srv/warorgan
```

The direct dataset URL is:

```
https://datasets.example.com/datasets/latest.zip
```

The manifest is an administrator/update-monitor aid. It is **not** claimed to be the format of WarOrgan's `DataSets/config.json` `Sources` entries.

## Remaining integration check

The decompiled-app notes confirm that WarOrgan can check data sources and download ZIP datasets from URLs, but the exact `Sources` JSON schema and whether the client uses ETag/Last-Modified or a separate version manifest have not been recorded. Before deployment to a live account, inspect a real `%APPDATA%/WarOrgan/Data/DataSets/config.json` or the installed app's `DataSetSource` model and verify the exact source entry format. Do not invent that JSON shape.

## Validation performed (2026-12-11)

- `deploy/publish-dataset.sh` was run against the inner review ZIP: it verified the embedded dataset ID/version, published the versioned file, created `latest.zip`, and wrote a SHA-256 manifest.
- The Nginx server block passed `nginx -t` on Nginx 1.26.3. A local HTTPS smoke test returned HTTP 200 for `latest.zip` with `application/zip`, ETag, Last-Modified and revalidation headers; `manifest.json` was served as JSON.
- This was a local test only; no live host or domain has been configured.

## Current limitations

- The Nginx template is ready, but no server hostname, TLS certificate, or hosting account has been supplied; it has not been deployed.
- The Death Guard review ZIP is not a final release while 36 Codex-only stratagems are summaries and Secondary Missions card data/UI are still pending.
- The app-side roster-view panels, stat-card layout, weapon filtering, attachment editor, and detachment colours are runtime/UI requirements; a ZIP alone cannot implement them.
