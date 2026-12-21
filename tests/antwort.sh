#!/usr/bin/env bash
# Run from the project root on a local GPU with a fresh output directory.
set -euo pipefail
cd "$(dirname "$0")/.."
dest=${1:?Bitte einen neuen Ordner als Ziel angeben}
hz=${2:-60}
case "$hz" in 20|60) ;; *) echo "20 oder 60 Hz wählen" >&2;exit 2;; esac
mkdir "$dest"
dest=$(realpath "$dest")
root="$PWD/.tools"
export DOTNET_ROOT="$root/dotnet" DOTNET_CLI_HOME="$root/home" NUGET_PACKAGES="$root/packages"
export PATH="$DOTNET_ROOT:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1
godot="$root/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64"
dotnet build server -c Release -v:q
dotnet build game -v:q
for trial in 1 2 3;do
    here="$dest/$trial"
    mkdir "$here"
    export XDG_DATA_HOME="$here"
    timeout 115 dotnet server/bin/Release/net10.0/Server.dll --port 0 --save "$here/world.db" --idle 2 \
        --startup-idle 35 --snapshots "$hz" > "$here/server.log" 2>&1 &
    pid=$!
    for _ in {1..500};do
        if grep -q '^CATALLAXY_WORLD_READY ' "$here/server.log";then break;fi
        if ! kill -0 "$pid" 2>/dev/null;then cat "$here/server.log";exit 1;fi
        sleep .03
    done
    port=$(awk '/^CATALLAXY_WORLD_READY /{print $2}' "$here/server.log")
    [[ -n "$port" ]] || { cat "$here/server.log";exit 1; }
    timeout 70 "$godot" --path game --rendering-method mobile --rendering-driver vulkan --audio-driver Dummy \
        --max-fps 120 --disable-vsync --resolution 1920x1080 -- --join --port "$port" --hero Liora \
        --name Tir --mouse --direct --quality 1 --latency-check --series-size 40 \
        --frame-log "$here/frames.csv" > "$here/test.log" 2>&1 || { tail "$here/test.log";exit 1; }
    wait "$pid"
    grep '^REACTION_END pass' "$here/test.log"
done
