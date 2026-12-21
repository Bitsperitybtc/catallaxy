#!/usr/bin/env bash
# From the project root. Regenerate both plates of the hanging lake.
set -euo pipefail
export DOTNET_ROOT="$PWD/.tools/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
tmpdir="$(mktemp -d)"
trap 'rm -f -- "$tmpdir/survey.json" "$tmpdir/chart.svg" && rmdir "$tmpdir"' EXIT
dotnet run -c Release --project tests -- --lake-data "$tmpdir/survey.json"
mkdir -p captures/mvp/M09/region/see
for version in paper field
do
    node art/atlas/lake.mjs "$tmpdir/survey.json" "$tmpdir/chart.svg" "$version"
    plate=game/emblem/HangingLake.png
    if [[ "$version" = paper ]]; then plate=captures/mvp/M09/region/see/Wasserkarte.png; fi
    dotnet run -c Release --project art/seals -- "$plate" --sheet "$tmpdir/chart.svg" 2760 2352
done
