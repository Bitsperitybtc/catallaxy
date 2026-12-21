#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
blender=.tools/blender/blender
if [[ ! -x "$blender" ]]; then
    tmp=$(mktemp -d)
    trap 'rm -rf -- "$tmp"' EXIT
    curl -fsSL --retry 3 https://download.blender.org/release/Blender4.5/blender-4.5.18-linux-x64.tar.xz -o "$tmp/blender.tar.xz"
    echo "1109ac2261edee8d1074283ddefc6f150a7590e1d6c73ac00144ce64cc81ffad  $tmp/blender.tar.xz" | sha256sum --check
    mkdir -p .tools/blender
    tar -xf "$tmp/blender.tar.xz" --strip-components=1 -C .tools/blender
fi
"$blender" -b --factory-startup --python-exit-code 1 --python art/kael/bake.py
