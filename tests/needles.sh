#!/usr/bin/env bash
# Project and hit-test the individual targets in the actual exercise.
set -euo pipefail
cd "$(dirname "$0")/.."
godot="$PWD/.tools/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64"
dir="${1:?Verzeichnis für die Messung angeben}"
mkdir -p "$dir"
if [[ -n $(ls -A "$dir") ]];then echo "Neues Verzeichnis wählen" >&2;exit 2;fi
for profile in mouse wasd; do
  for layout in direct shift click; do
    case "$layout" in
      click) flags=(--reference);;
      *) flags=("--$layout" --key-test);;
    esac
    for hero in Kael Iven Liora Sera Orren Nyra Fenna Tamo;do
      file="$dir/$hero-$profile-$layout.log"
      timeout 34 "$godot" --headless --path game --fixed-fps 60 --quit-after 465 -- \
          --train --signature --hero "$hero" --counter --aim-test --cues --reel "--$profile" "${flags[@]}" > "$file" 2>&1 || { tail -n8 "$file";exit 1; }
      grep -q '^NEEDLE_AIM ' "$file" && grep -q '^TAKE_OK .* stop=[1-9]' "$file" || { tail -n6 "$file";exit 1; }
      if grep -q 'ERROR:' "$file";then exit 1;fi
    done
    echo "$profile $layout 8/8"
  done
done
echo "NEEDLES_OK 48 Einschläge"
