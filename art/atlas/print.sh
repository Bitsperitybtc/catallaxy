#!/usr/bin/env bash
# From the project root. Regenerates both plates from the live simulation.
set -euo pipefail
export DOTNET_ROOT="$PWD/.tools/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
tmpdir="$(mktemp -d)"
trap 'rm -f -- "$tmpdir/survey.json" "$tmpdir/chart.svg" && rmdir "$tmpdir"' EXIT
dotnet run -c Release --project tests -- --vale-data "$tmpdir/survey.json"
mkdir -p captures/mvp/M09/region
for version in paper field
do
    node art/atlas/bellvale.mjs "$tmpdir/survey.json" "$tmpdir/chart.svg" "$version"
    plate=game/emblem/Bellvale.png
    if [[ "$version" = paper ]]; then plate=captures/mvp/M09/region/Glockenauen.png; fi
    dotnet run -c Release --project art/seals -- "$plate" --sheet "$tmpdir/chart.svg" 2560 1792
done
