# WarOrgan dataset hosting (Nginx)

This directory contains an example static host for WarOrgan dataset ZIPs. It does not deploy to a server by itself.

## 1. Prepare the host

- Install Nginx and enable TLS (for example, with Let's Encrypt).
- Create the web root: `sudo mkdir -p /srv/warorgan/datasets`.
- Copy `nginx-warorgan-datasets.conf.example` to `/etc/nginx/conf.d/warorgan-datasets.conf`.
- Replace `datasets.example.com` and the certificate paths with your real hostname and TLS paths.
- Test and reload Nginx: `sudo nginx -t && sudo systemctl reload nginx`.

The example serves:
- `/datasets/latest.zip` — stable URL for the current dataset.
- `/datasets/manifest.json` — informational version and SHA-256 manifest.
- `/datasets/<versioned-file>.zip` — immutable versioned archive for rollback.

The manifest is informational; it is not assumed to be WarOrgan's private `config.json` source schema.

## 2. Publish a dataset

Run the publisher on the server (or on a machine with write access to the web root):

```bash
sudo bash publish-dataset.sh /path/to/40K-11th-Death-Guard.zip 1.7.0.0 /srv/warorgan
```

The script verifies the ZIP, checks `DataSetInfo.json` for the built-in 11th-edition ID and requested version, writes an immutable versioned ZIP, updates `latest.zip`, and regenerates `manifest.json`. It refuses to overwrite an existing version with different bytes.

## 3. Connect WarOrgan

Use the stable HTTPS URL `https://datasets.example.com/datasets/latest.zip` as the dataset source if the installed WarOrgan version accepts direct ZIP URLs. Import and update behaviour should be verified in the installed app; the manifest is not a substitute for WarOrgan's own source configuration.

## 4. Security and cache behaviour

- Serve only static GET/HEAD/OPTIONS requests; no upload endpoint is exposed by Nginx.
- The example allows CORS for cross-origin dataset downloads and handles preflight requests.
- `latest.zip` uses revalidation headers so clients can discover a new version; versioned archives are cacheable for five minutes and remain available for rollback.
- Replace the example hostname and TLS paths before enabling the server block.
