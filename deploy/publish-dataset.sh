#!/usr/bin/env bash
set -euo pipefail

if [[ $# -lt 2 || $# -gt 3 ]]; then
  echo "Usage: $0 <WarOrgan-dataset.zip> <version> [web-root]" >&2
  exit 2
fi

ZIP_PATH="$1"
VERSION="$2"
WEB_ROOT="${3:-/srv/warorgan}"
DATASET_ID="40K 11th Four Armies"
SLUG="40K-11th-Four-Armies"
DEST_DIR="$WEB_ROOT/datasets"
FILENAME="$SLUG-$VERSION.zip"
DEST="$DEST_DIR/$FILENAME"

[[ -s "$ZIP_PATH" ]] || { echo "Dataset ZIP not found or empty: $ZIP_PATH" >&2; exit 2; }
[[ "$VERSION" =~ ^[0-9]+\.[0-9]+\.[0-9]+\.[0-9]+$ ]] || { echo "Version must be a.b.c.d" >&2; exit 2; }

unzip -t "$ZIP_PATH" >/dev/null

python3 - "$ZIP_PATH" "$DATASET_ID" "$VERSION" <<'PY'
import json, sys, zipfile
path, expected_id, expected_version = sys.argv[1:]
with zipfile.ZipFile(path) as z:
    info = json.loads(z.read("DataSetInfo.json"))
if info.get("Id") != expected_id:
    raise SystemExit(f"Wrong dataset ID: {info.get('Id')!r}; expected {expected_id!r}")
if info.get("Version") != expected_version:
    raise SystemExit(f"Wrong dataset version: {info.get('Version')!r}; expected {expected_version!r}")
PY

mkdir -p "$DEST_DIR"
NEW_SHA="$(sha256sum "$ZIP_PATH" | awk '{print $1}')"
if [[ -e "$DEST" ]]; then
  OLD_SHA="$(sha256sum "$DEST" | awk '{print $1}')"
  if [[ "$OLD_SHA" != "$NEW_SHA" ]]; then
    echo "Refusing to overwrite an existing version with different bytes: $DEST" >&2
    exit 3
  fi
else
  install -m 0644 "$ZIP_PATH" "$DEST"
fi

ln -sfn "$FILENAME" "$DEST_DIR/latest.zip"
TMP_MANIFEST="$DEST_DIR/manifest.json.tmp"
python3 - "$DATASET_ID" "$VERSION" "$FILENAME" "$NEW_SHA" > "$TMP_MANIFEST" <<'PY'
import json, sys
dataset_id, version, filename, sha256 = sys.argv[1:]
print(json.dumps({
    "id": dataset_id,
    "version": version,
    "file": filename,
    "latest": "latest.zip",
    "sha256": sha256
}, indent=2))
PY
mv "$TMP_MANIFEST" "$DEST_DIR/manifest.json"

echo "Published: $DEST"
echo "Latest URL path: /datasets/latest.zip"
echo "SHA256: $NEW_SHA"
