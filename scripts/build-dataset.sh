#!/usr/bin/env bash
set -euo pipefail

if [[ $# -lt 1 || -z "$1" ]]; then
  echo "Usage: ./scripts/build-dataset.sh <dataset-id> [bsdata-folder]" >&2
  echo "Example: ./scripts/build-dataset.sh WH40K-11E" >&2
  exit 2
fi

DATASET_ID="$1"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
BSDATA_DIR="${2:-$ROOT/../wh40k-11e}"
OUTPUT_DIR="${WARORGAN_OUTPUT_DIR:-$ROOT/../warorgan-output}"
CACHE_DIR="${WAHAPEDIA_CACHE_DIR:-${XDG_DATA_HOME:-$HOME/.local/share}/bsdata-to-warorgan/cache/wahapedia}"

if ! command -v dotnet >/dev/null 2>&1; then
  echo ".NET 10 SDK is required. Open this repository in GitHub Codespaces or install the .NET 10 SDK." >&2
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
    echo "Pass a different folder as the second argument." >&2
    exit 2
  fi
  git clone https://github.com/amis92/wh40k-11e.git "$BSDATA_DIR"
else
  git -C "$BSDATA_DIR" pull --ff-only
fi

git -C "$ROOT" submodule update --init --recursive
mkdir -p "$OUTPUT_DIR"

echo "BSData revision: $(git -C "$BSDATA_DIR" rev-parse HEAD)"
echo "Wahapedia cache: $CACHE_DIR"
dotnet test "$ROOT/bsdata-to-warorgan.slnx" --no-restore || dotnet test "$ROOT/bsdata-to-warorgan.slnx"
dotnet run --project "$ROOT/tools/Converter" -- cache download --cache "$CACHE_DIR"
BSDATA_SRC="$BSDATA_DIR" dotnet test "$ROOT/tests/Converter.Tests/Converter.Tests.csproj" --filter FullyQualifiedName~MfmDeathGuardIntegrationTests
dotnet run --project "$ROOT/tools/Converter" -- convert \
  --bsdata "$BSDATA_DIR" \
  --output "$OUTPUT_DIR" \
  --dataset-id "$DATASET_ID" \
  --wahapedia-csv "$CACHE_DIR"

# No --faction filters: DatasetBuilder discovers and converts every supported catalogue
# in the BSData checkout (excluding only explicitly unsupported separate-game catalogues).

echo
echo "Dataset ZIP files:"
find "$OUTPUT_DIR" -maxdepth 1 -type f -name '*.zip' -print
