#!/usr/bin/env bash
# Two independent Godot processes and an isolated, temporary player profile.
set -euo pipefail
cd "$(dirname "$0")/.."
export DOTNET_ROOT="$PWD/.tools/dotnet" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
export PATH="$DOTNET_ROOT:$PATH" DOTNET_CLI_HOME="$PWD/.tools/home" NUGET_PACKAGES="$PWD/.tools/packages"
godot="$PWD/.tools/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64"
dotnet build game -v:q
dotnet build server -c Release -v:q
out=$(mktemp -d)
printf 'Szenenprotokoll und Testwelt in %s\n' "$out"
export XDG_DATA_HOME="$out/profiles"
timeout 90 dotnet server/bin/Release/net10.0/Server.dll --port 0 --save "$out/world.db" --idle 9 > "$out/server.log" 2>&1 &
server=$!
for i in {1..120}; do
    if grep -q '^CATALLAXY_WORLD_READY' "$out/server.log"; then break; fi
    sleep .05
done
port=$(awk '/^CATALLAXY_WORLD_READY/ {print $2}' "$out/server.log")
if [[ -z "$port" ]]; then cat "$out/server.log"; exit 1; fi
pids=()
for hero in Kael Iven; do
    XDG_DATA_HOME="$out/profiles/$hero" timeout 68 "$godot" --path game --audio-driver Dummy --max-fps 75 "$@" -- --join --port "$port" \
      --hero "$hero" --profile Test --pair-test --trace "$out" > "$out/$hero.log" 2>&1 &
    pids+=("$!")
done
failed=0
for pid in "${pids[@]}" "$server"; do wait "$pid" || failed=1; done
cat "$out"/{Kael,Iven,server}.log
for hero in Kael Iven; do
    grep -q "^PAIR_OK $hero " "$out/$hero.log" || failed=1
    if grep -q '^ERROR:' "$out/$hero.log"; then failed=1; fi
done
exit "$failed"
