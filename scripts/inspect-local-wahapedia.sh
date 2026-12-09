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

if [[ -f "$CACHE_DIR/Export Data Specs.xlsx" ]]; then
  echo "Workbook: present"
else
  echo "Workbook: missing (CSV checks can still run; schema provenance is incomplete)"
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
