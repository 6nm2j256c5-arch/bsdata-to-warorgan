#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

bash -n "$ROOT/deploy/publish-dataset.sh"
python3 -m json.tool "$ROOT/deploy/manifest.json.example" >/dev/null
grep -q 'Access-Control-Allow-Methods "GET, HEAD, OPTIONS"' "$ROOT/deploy/nginx-warorgan-datasets.conf.example"
grep -q 'limit_except GET HEAD OPTIONS' "$ROOT/deploy/nginx-warorgan-datasets.conf.example"

# Build a tiny synthetic WarOrgan archive with the expected identity.
python3 - "$TMP/input.zip" <<'PY'
import json, sys, zipfile
with zipfile.ZipFile(sys.argv[1], "w", zipfile.ZIP_DEFLATED) as z:
    z.writestr("DataSetInfo.json", json.dumps({
        "Id": "40K 11th Four Armies",
        "Version": "1.7.0.0"
    }))
PY

bash "$ROOT/deploy/publish-dataset.sh" "$TMP/input.zip" 1.7.0.0 "$TMP/webroot"
DEST="$TMP/webroot/datasets"
test -s "$DEST/40K-11th-Four-Armies-1.7.0.0.zip"
test -L "$DEST/latest.zip"
test "$(readlink "$DEST/latest.zip")" = "40K-11th-Four-Armies-1.7.0.0.zip"

python3 - "$DEST/manifest.json" "$TMP/input.zip" <<'PY'
import hashlib, json, sys
manifest = json.load(open(sys.argv[1], encoding="utf-8"))
expected = hashlib.sha256(open(sys.argv[2], "rb").read()).hexdigest()
assert manifest["id"] == "40K 11th Four Armies"
assert manifest["version"] == "1.7.0.0"
assert manifest["sha256"] == expected
assert manifest["latest"] == "latest.zip"
PY

# Re-publishing identical bytes is idempotent.
bash "$ROOT/deploy/publish-dataset.sh" "$TMP/input.zip" 1.7.0.0 "$TMP/webroot" >/dev/null

# A different ZIP must not silently overwrite an already published version.
python3 - "$TMP/changed.zip" <<'PY'
import json, sys, zipfile
with zipfile.ZipFile(sys.argv[1], "w", zipfile.ZIP_DEFLATED) as z:
    z.writestr("DataSetInfo.json", json.dumps({
        "Id": "40K 11th Four Armies",
        "Version": "1.7.0.0"
    }))
    z.writestr("different-content.txt", "changed")
PY
if bash "$ROOT/deploy/publish-dataset.sh" "$TMP/changed.zip" 1.7.0.0 "$TMP/webroot" >/dev/null 2>&1; then
    echo "Publisher unexpectedly overwrote an existing version with different bytes." >&2
    exit 1
fi

echo "Deployment publisher tests passed."
