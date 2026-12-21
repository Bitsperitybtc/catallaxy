#!/usr/bin/env bash
# Four independent renderers, four players, one isolated server.
set -euo pipefail
cd "$(dirname "$0")/.."
export DOTNET_ROOT="$PWD/.tools/dotnet" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
export PATH="$DOTNET_ROOT:$PATH" DOTNET_CLI_HOME="$PWD/.tools/home" NUGET_PACKAGES="$PWD/.tools/packages"
godot="$PWD/.tools/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64"
dotnet build game -v:q
dotnet build server -c Release -v:q
out=$(mktemp -d)
route=(--party-test)
if [[ "${1:-}" = --choir ]]; then
    shift
    route=(--choir-windows --delay)
    dotnet run -c Release --project tests -- --mill-fixture "$out"
elif [[ "${1:-}" = --foundry ]]; then
    shift
    route=(--foundry-test --people 4)
    dotnet run -c Release --project tests -- --lift-fixture "$out"
fi
printf 'VIER %s\n' "$out"
timeout 200 dotnet server/bin/Release/net10.0/Server.dll --port 0 --save "$out/scene.db" --startup-idle 60 --idle 6 > "$out/server.log" 2>&1 &
server=$!
for _ in {1..125}; do
    if grep -q '^CATALLAXY_WORLD_READY' "$out/server.log"; then break; fi
    sleep .05
done
port=$(awk '/^CATALLAXY_WORLD_READY/ {print $2}' "$out/server.log")
if [[ -z "$port" ]]; then cat "$out/server.log"; exit 1; fi
pids=()
n=0
for hero in Kael Iven Liora Sera; do
    XDG_DATA_HOME="$out/profiles/$hero" timeout 170 "$godot" --path game --audio-driver Dummy --max-fps 75 --position "$((n%2*960)),$((n/2*540))" --resolution 960x540 "$@" -- --join --port "$port" \
        --hero "$hero" --profile Test --trace "$out" "${route[@]}" > "$out/$hero.log" 2>&1 &
    pids+=("$!"); n=$((n+1))
done
failed=0
for pid in "${pids[@]}" "$server"; do wait "$pid" || failed=1; done
for hero in Kael Iven Liora Sera; do
    if [[ "${route[0]}" = --choir-windows ]]; then
        grep "^UFER_OK $hero .*parts=7 visible=7 muted=1 left=5 stopped=0" "$out/$hero.log" || failed=1
    elif [[ "${route[0]}" = --foundry-test ]]; then
        grep "^FORGE_CLIENT_OK $hero .*phases=255 retries=0" "$out/$hero.log" || failed=1
    else
        grep "^GROUP_OK $hero .*guild=Schwalbennest letters=2 entries=4 home=Town deaths=0" "$out/$hero.log" || failed=1
    fi
done
if [[ "${route[0]}" = --choir-windows ]]; then
    # Compare independently received song clocks. The bass joins later.
    awk '/^UFER .*phase=0 / {
        split($9,k,"=")
        split(k[2],beat,"-")
        if (n==0) first=k[2]
        if (k[2]!=first || beat[1]+0>beat[2]+0 || beat[2]+0>=beat[3]+0) bad=1
        n++
    } END {print "Takte",first,"auf",n,"Seiten";exit (bad || n!=4)}' "$out"/*.log || failed=1
fi
if grep -E '^ERROR:|^Unhandled exception' "$out"/*.log; then failed=1; fi
if (( failed )); then tail -n 16 "$out"/*.log; exit 1; fi
