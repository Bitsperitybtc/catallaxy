#!/usr/bin/env bash
# From the project root. Node and the same offline Cairo utility as the maps.
set -euo pipefail
export DOTNET_ROOT="$PWD/.tools/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
sheet="$(mktemp)"
trap 'rm -f -- "$sheet"' EXIT
node art/atlas/keepsakes.mjs "$sheet"
dotnet run -c Release --project art/seals -- game/emblem/Keepsakes.png --sheet "$sheet" 1600 1280
