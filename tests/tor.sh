#!/usr/bin/env bash
# Two independent visible clients. No access to existing profiles or world saves.
set -euo pipefail
cd "$(dirname "$0")/.."
export DOTNET_ROOT="$PWD/.tools/dotnet" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
export PATH="$DOTNET_ROOT:$PATH" DOTNET_CLI_HOME="$PWD/.tools/home" NUGET_PACKAGES="$PWD/.tools/packages"
godot="$PWD/.tools/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64"
dotnet build game -v:q
dotnet build server -c Release -v:q
out=$(mktemp -d)
printf 'GRAUWACHT %s\n' "$out"
route=(--siege-test --paired)
people=32
if [[ "${1:-}" = --practice ]];then
    shift
    route+=(--practice)
    people=8
fi
timeout 1360 dotnet server/bin/Release/net10.0/Server.dll --port 0 --save "$out/scene.db" --parent "$$" \
    --lobby 6 --assault 1 --guard 0 --match-seed 85 --startup-idle 60 --idle 3 > "$out/world.log" 2>&1 &
server=$!
for _ in {1..300}; do
    if grep -q '^CATALLAXY_WORLD_READY' "$out/world.log"; then break; fi
    sleep .05
done
port=$(awk '/^CATALLAXY_WORLD_READY/ {print $2}' "$out/world.log")
if [[ -z "$port" ]]; then cat "$out/world.log"; exit 1; fi
pids=()
x=0
for hero in Kael Iven; do
    XDG_DATA_HOME="$out/profiles/$hero" timeout 1330 "$godot" --path game --audio-driver Dummy --max-fps 75 \
        --position "$x,0" --resolution 960x540 "$@" -- --join --port "$port" --hero "$hero" \
        --profile Test --trace "$out" "${route[@]}" > "$out/$hero.log" 2>&1 &
    pids+=("$!"); x=960
done
failed=0
for pid in "${pids[@]}" "$server"; do wait "$pid" || failed=1; done
for hero in Kael Iven;do
    grep "^SIEGE_RESULT $hero .*fighters=$people bots=$((people-2)) " "$out/$hero.log" || failed=1
done
if grep -E '^ERROR:|^Unhandled exception' "$out"/*.log; then failed=1; fi
if [[ $(grep -h '^SIEGE_RESULT' "$out"/{Kael,Iven}.log | cut -d' ' -f3- | sort -u | wc -l) != 1 ]]; then failed=1; fi
if (( failed )); then tail -n 16 "$out"/*.log; exit 1; fi
