#!/usr/bin/env bash
set -euo pipefail

if [[ $# -lt 1 || -z "$1" ]]; then
  echo "Usage: ./scripts/build-dataset.sh <dataset-id> [bsdata-folder]" >&2
  exit 2
fi

DATASET_ID="$1"
DATASET_VERSION="${DATASET_VERSION:-1.1.0.0}"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
BSDATA_DIR="${2:-${BSDATA_SRC:-$ROOT/../wh40k-11e}}"
OUTPUT_DIR="${WARORGAN_OUTPUT_DIR:-$ROOT/../warorgan-output}"
BSDATA_REPO="https://github.com/amis92/wh40k-11e.git"
OVERLAY="$ROOT/data/official/death-guard-faction-pack-v1.4-stratagems.json"
ZIP_PATH="$OUTPUT_DIR/$DATASET_ID.zip"

if ! command -v dotnet >/dev/null 2>&1; then
  echo ".NET 10 SDK is required." >&2
  exit 2
fi

DOTNET_MAJOR="$(dotnet --version | cut -d. -f1)"
if [[ "$DOTNET_MAJOR" != "10" ]]; then
  echo ".NET 10 SDK is required; found $(dotnet --version)." >&2
  exit 2
fi

if [[ ! -d "$BSDATA_DIR/.git" ]]; then
  if [[ -e "$BSDATA_DIR" ]]; then
    echo "BSData path exists but is not a git checkout: $BSDATA_DIR" >&2
    exit 2
  fi
  git clone "$BSDATA_REPO" "$BSDATA_DIR"
else
  git -C "$BSDATA_DIR" pull --ff-only
fi

BSDATA_SHA="$(git -C "$BSDATA_DIR" rev-parse HEAD)"
CONVERTER_SHA="$(git -C "$ROOT" rev-parse HEAD 2>/dev/null || echo github-checkout)"
echo "Converter revision: $CONVERTER_SHA"
echo "BSData repository: $BSDATA_REPO"
echo "BSData revision: $BSDATA_SHA"
echo "Dataset: $DATASET_ID ($DATASET_VERSION)"
echo "Included catalogues: Chaos - Death Guard; Chaos - Chaos Knights"

git -C "$ROOT" submodule update --init --recursive
mkdir -p "$OUTPUT_DIR"
rm -f "$ZIP_PATH"

dotnet test "$ROOT/bsdata-to-warorgan.slnx"
BSDATA_SRC="$BSDATA_DIR" dotnet test "$ROOT/tests/Converter.Tests/Converter.Tests.csproj" \
  --filter "FullyQualifiedName~Death_Guard_and_Chaos_Knights_are_separate_rosters_with_an_allied_category_only"

dotnet run --configuration Release --project "$ROOT/tools/Converter" -- convert \
  --bsdata "$BSDATA_DIR" \
  --output "$OUTPUT_DIR" \
  --dataset-id "$DATASET_ID" \
  --dataset-version "$DATASET_VERSION" \
  --faction "Chaos - Death Guard" \
  --faction "Chaos - Chaos Knights" \
  --official-stratagem-overlay "$OVERLAY"

test -s "$ZIP_PATH"
unzip -t "$ZIP_PATH"

python3 - "$ZIP_PATH" <<'PY'
import json
import sys
import zipfile

archive_path = sys.argv[1]
standard_roles = {
    "Epic Hero", "Character", "Battleline", "Infantry", "Mounted", "Beast",
    "Monster", "Swarm", "Dedicated Transport", "Vehicle", "Fortification",
}

def get(obj, name, default=None):
    if not isinstance(obj, dict):
        return default
    for key, value in obj.items():
        if key.lower() == name.lower():
            return value
    return default

with zipfile.ZipFile(archive_path) as archive:
    bad = archive.testzip()
    if bad:
        raise SystemExit(f"ZIP CRC check failed at {bad}")

    names = archive.namelist()
    required = {"DataSetDefinition.json", "DataSetInfo.json", "Death Guard.json", "Chaos Knights.json"}
    missing = required.difference(names)
    if missing:
        raise SystemExit(f"ZIP is missing required dataset files: {sorted(missing)}")

    definition = json.loads(archive.read("DataSetDefinition.json"))
    categories = get(definition, "CategoryKeywords", [])
    category_names = {get(item, "Keyword") for item in categories}
    if "Allied Chaos Knights" not in category_names:
        raise SystemExit("DataSetDefinition does not contain the Allied Chaos Knights category.")

    knights_roster = json.loads(archive.read("Chaos Knights.json"))
    knights_units = get(knights_roster, "Units", [])
    if not knights_units:
        raise SystemExit("Chaos Knights roster contains no units.")
    for unit in knights_units:
        unit_name = get(unit, "DisplayName", "<unnamed>")
        keywords = set(get(unit, "Keywords", []) or [])
        if "Allied Chaos Knights" not in keywords:
            raise SystemExit(f"{unit_name} is missing the Allied Chaos Knights category keyword.")
        wrong = sorted(role for role in standard_roles if role in keywords)
        if wrong:
            raise SystemExit(f"{unit_name} still has forbidden role categories: {wrong}")

    death_guard = next(
        (faction for faction in get(definition, "Factions", [])
         if get(faction, "Name") == "Death Guard"),
        None,
    )
    if death_guard is None:
        raise SystemExit("Death Guard is missing from DataSetDefinition.")
    allies = get(death_guard, "Allies", []) or []
    if not any(get(ally, "FactionKeyword") == "Chaos Knights" for ally in allies):
        raise SystemExit("Death Guard does not have a Chaos Knights ally entry.")

    death_guard_roster = json.loads(archive.read("Death Guard.json"))
    death_guard_units = get(death_guard_roster, "Units", []) or []
    for unit in death_guard_units:
        faction_keywords = set(get(unit, "FactionKeywords", []) or [])
        if "Chaos Knights" in faction_keywords:
            raise SystemExit(f"{get(unit, 'DisplayName', '<unnamed>')} is duplicated in the primary Death Guard roster.")

    for unit in knights_units:
        faction_keywords = set(get(unit, "FactionKeywords", []) or [])
        if "Chaos Daemons" in faction_keywords:
            raise SystemExit(f"{get(unit, 'DisplayName', '<unnamed>')} is a Daemon, not a Chaos Knight.")

    roster_files = {name for name in names if name.endswith(".json")
                    and name not in {"DataSetDefinition.json", "DataSetInfo.json"}}
    if roster_files != {"Death Guard.json", "Chaos Knights.json"}:
        raise SystemExit(f"Unexpected primary roster files: {sorted(roster_files)}")

    print(f"ZIP verified: {len(death_guard_units)} Death Guard units; "
          f"{len(knights_units)} Chaos Knights ally-source units.")
    print("No Chaos Knights are duplicated in Death Guard's primary roster.")
    print("Every Chaos Knights datasheet is categorized only as Allied Chaos Knights.")
    print("Death Guard ally link to Chaos Knights is present.")
PY

echo "Validated ZIP: $ZIP_PATH"
ls -lh "$ZIP_PATH"
