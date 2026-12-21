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
engine=("$@")
run_stage() {
    local step="$1" test="$2" marker="$3" team="$4" run="$out/$1"
    shift 4
    local actors=(Kael) companion=(--companion) pos=0
    if [[ $team == pair ]]; then actors+=(Iven); companion=(); fi
    mkdir "$run"
    timeout 440 dotnet server/bin/Release/net10.0/Server.dll --port 0 --save "$out/$test.db" --idle 8 --lobby 5 "${companion[@]}" > "$run/server.log" 2>&1 &
    local server=$!
    for _ in {1..125}; do
        if grep -q '^CATALLAXY_WORLD_READY' "$run/server.log"; then break; fi
        sleep .05
    done
    local port
    port=$(awk '/^CATALLAXY_WORLD_READY/ {print $2}' "$run/server.log")
    if [[ -z "$port" ]]; then cat "$run/server.log"; exit 1; fi
    local pids=() failed=0
    for hero in "${actors[@]}"; do
        XDG_DATA_HOME="$out/profiles/$hero" timeout 405 "$godot" --path game --audio-driver Dummy --max-fps 75 --position "$pos,0" --resolution 960x540 "${engine[@]}" -- --join --port "$port" \
            --hero "$hero" --profile "$test" --trace "$run" "$@" > "$run/$hero.log" 2>&1 &
        pids+=("$!"); pos=960
    done
    for pid in "${pids[@]}" "$server"; do wait "$pid" || failed=1; done
    for hero in "${actors[@]}"; do
        grep "^$marker $hero " "$run/$hero.log" || failed=1
    done
    if grep -E '^ERROR:|^Unhandled exception' "$run"/*.log; then failed=1; fi
    if (( failed )); then tail -n 25 "$run"/*.log; exit 1; fi
}
run_stage gemeinsam Weg TOUR_OK pair --journey --paired
run_stage kampf Weg ARENA_RESULT pair --arena-test
run_stage neustart Weg RETURN_OK pair --return-trip
run_stage schrein Schrein TOUR_OK pair --journey --paired --shrine
run_stage begleiter Solo TOUR_OK solo --journey
run_stage mitbots Solo ARENA_RESULT solo --arena-test
run_stage solostart Solo RETURN_OK solo --return-trip
run_stage ruhe Rast TOUR_OK solo --journey --shrine
