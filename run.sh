#!/usr/bin/env bash
# Replays a recorded stream through src/Dedup and prints a report.
#   ./run.sh                    replays data/sample.tsv
#   ./run.sh path/to/other.tsv  replays another file in the same format
set -euo pipefail
cd "$(dirname "$0")"
exec dotnet run -c Release --project src/Replay -- "${1:-data/sample.tsv}"
