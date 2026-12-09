#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
STATE_DIR="${SOURCE_MONITOR_STATE_DIR:-$ROOT/.source-monitor-state}"
STATE_FILE="$STATE_DIR/last-seen.txt"
mkdir -p "$STATE_DIR"

OUTPUT="$(dotnet run --project "$ROOT/tools/Converter" -- update check --online 2>&1)" || {
  printf '%s\n' "$OUTPUT"
  exit 1
}
printf '%s\n' "$OUTPUT"

WAHAPEDIA="$(printf '%s\n' "$OUTPUT" | sed -n 's/^[[:space:]]*Remote Last_update.csv: //p' | tail -n 1)"
MFM_DATE="$(printf '%s\n' "$OUTPUT" | sed -n 's/^[[:space:]]*Official downloads page MFM update date: //p' | tail -n 1)"

if [[ -z "$WAHAPEDIA" || -z "$MFM_DATE" ]]; then
  echo "Could not read both publisher update markers; refusing to update monitor state." >&2
  exit 1
fi

CURRENT="$(printf 'wahapedia=%s\nmfm=%s\n' "$WAHAPEDIA" "$MFM_DATE")"
if [[ -f "$STATE_FILE" ]]; then
  PREVIOUS="$(cat "$STATE_FILE")"
  if [[ "$CURRENT" != "$PREVIOUS" ]]; then
    {
      echo "SOURCE_UPDATE_DETECTED=true"
      echo
      echo "A publisher update marker changed."
      echo
      echo "Previous markers:"
      printf '%s\n' "$PREVIOUS"
      echo
      echo "Current markers:"
      printf '%s\n' "$CURRENT"
      echo
      echo "This is a discovery signal only. No game data was downloaded, imported, or activated."
      echo "To build a candidate dataset, open:"
      echo "https://github.com/6nm2j256c5-arch/bsdata-to-warorgan/actions/workflows/build-personal-dataset.yml"
      echo "Use source_ref=wahapedia-integration and dataset_id=WH40K-11E."
      echo "The workflow uploads a ZIP artifact for 1 day. This repository is public, so repository readers may be able to download it during that period."
      echo "Review the source and reconciliation report before importing the ZIP into WarOrgan."
    } | tee /tmp/source-update-report.txt
    if [[ -n "${GITHUB_STEP_SUMMARY:-}" ]]; then
      cat /tmp/source-update-report.txt >> "$GITHUB_STEP_SUMMARY"
    fi
    if [[ -n "${GITHUB_OUTPUT:-}" ]]; then
      echo "changed=true" >> "$GITHUB_OUTPUT"
    fi
  else
    echo "No publisher marker changes detected."
    if [[ -n "${GITHUB_OUTPUT:-}" ]]; then
      echo "changed=false" >> "$GITHUB_OUTPUT"
    fi
  fi
else
  echo "No previous monitor state; recording the current publisher markers as the initial baseline."
  if [[ -n "${GITHUB_OUTPUT:-}" ]]; then
    echo "changed=false" >> "$GITHUB_OUTPUT"
  fi
fi

printf '%s\n' "$CURRENT" > "$STATE_FILE"
