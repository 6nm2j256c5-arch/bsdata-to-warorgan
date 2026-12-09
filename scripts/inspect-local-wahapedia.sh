#!/usr/bin/env bash
# Read-only inspection of an already staged Wahapedia export.
# This script never downloads, refreshes, deletes, or uploads source data.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
CACHE_DIR="${1:-$ROOT/data/wahapedia}"
PROJECT="$ROOT/tools/Converter"

if [[ ! -d "$CACHE_DIR" ]]; then
  echo "Local Wahapedia folder not found: $CACHE_DIR" >&2
  echo "Pass the existing folder as the first argument. No download was attempted." >&2
  exit 2
fi

if ! command -v dotnet >/dev/null 2>&1; then
  echo ".NET SDK is required to run the local cache checks." >&2
  exit 2
fi

echo "Read-only local Wahapedia inspection"
echo "Folder: $CACHE_DIR"
echo "No network requests will be made by this script."
echo

# Inventory first. Do not start validation until the actual contents have been
# compared with the converter's expected export set.
echo "CSV files currently present (size and SHA-256):"
while IFS= read -r -d '' file; do
  name="$(basename "$file")"
  bytes="$(wc -c < "$file" | tr -d ' ')"
  if command -v sha256sum >/dev/null 2>&1; then
    hash="$(sha256sum "$file" | awk '{print $1}')"
  else
    hash="sha256sum unavailable"
  fi
  printf '  %s | %s bytes | %s\\n' "$name" "$bytes" "$hash"
done < <(find "$CACHE_DIR" -maxdepth 1 -type f -iname '*.csv' -print0 | sort -z)
echo

EXPECTED_FILES=(
  "Factions.csv"
  "Datasheets.csv"
  "Datasheets_abilities.csv"
  "Datasheets_keywords.csv"
  "Datasheets_models.csv"
  "Datasheets_options.csv"
  "Datasheets_wargear.csv"
  "Datasheets_unit_composition.csv"
  "Datasheets_models_cost.csv"
  "Datasheets_stratagems.csv"
  "Datasheets_enhancements.csv"
  "Datasheets_detachment_abilities.csv"
  "Datasheets_leader.csv"
  "Stratagems.csv"
  "Abilities.csv"
  "Enhancements.csv"
  "Enhancements_wargear.csv"
  "Detachment_abilities.csv"
  "Detachments.csv"
  "Detachments_chapter_dp.csv"
  "Last_update.csv"
)

MISSING=()
for file in "${EXPECTED_FILES[@]}"; do
  [[ -f "$CACHE_DIR/$file" ]] || MISSING+=("$file")
done

EXTRAS=()
while IFS= read -r -d '' file; do
  name="$(basename "$file")"
  found=false
  for expected in "${EXPECTED_FILES[@]}"; do
    [[ "$name" == "$expected" ]] && found=true && break
  done
  [[ "$found" == true ]] || EXTRAS+=("$name")
done < <(find "$CACHE_DIR" -maxdepth 1 -type f -iname '*.csv' -print0)

if (( ${#MISSING[@]} )); then
  echo "Expected CSVs missing from the current folder:"
  printf '  %s\\n' "${MISSING[@]}"
  echo "Stopping before validation. No files were changed." >&2
  exit 3
fi

if (( ${#EXTRAS[@]} )); then
  echo "Additional CSVs found (not part of the converter's 21-file expected set):"
  printf '  %s\\n' "${EXTRAS[@]}"
fi

echo

WORKBOOK=""
for candidate in "Export Data Specs.xlsx" "wahapedia-export-spec.xlsx" "wahapedia_specs.xlsx"; do
  if [[ -f "$CACHE_DIR/$candidate" ]]; then
    WORKBOOK="$CACHE_DIR/$candidate"
    break
  fi
done
if [[ -n "$WORKBOOK" ]]; then
  echo "Workbook: $WORKBOOK"
  if command -v sha256sum >/dev/null 2>&1; then
    sha256sum "$WORKBOOK"
  fi
  wc -c < "$WORKBOOK" | awk '{print "Workbook bytes: " $1}'
else
  echo "Workbook: not found under known prior/current names (CSV checks can still run; schema provenance is incomplete)"
fi

if [[ -f "$CACHE_DIR/cache-index.json" ]]; then
  echo "Downloader index: present"
else
  echo "Downloader index: missing (manually staged CSVs are allowed; provenance must be recorded separately)"
fi

echo
echo "1/2 Structural validation of the 21 expected CSV files"
dotnet run --project "$PROJECT" -- cache validate --cache "$CACHE_DIR"

echo
echo "2/2 Read-only headers, IDs and candidate relationship inspection"
set +e
dotnet run --project "$PROJECT" -- cache inspect --cache "$CACHE_DIR"
INSPECT_STATUS=$?
set -e

if [[ $INSPECT_STATUS -ne 0 ]]; then
  echo
  echo "Inspector reported candidate orphan references or an inspection error."
  echo "These are diagnostics; review them against the workbook before treating them as data defects." >&2
  exit "$INSPECT_STATUS"
fi

echo
echo "Local inspection completed. No source files or dataset were modified."
