#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
[[ $(uname -sm) == 'Linux x86_64' ]] || { echo "Setup requires Linux x86_64" >&2; exit 1; }
tmp=$(mktemp -d)
trap 'rm -rf -- "$tmp"' EXIT
mkdir -p .tools/{godot,dotnet}
curl -fLsS --retry 2 https://github.com/godotengine/godot-builds/releases/download/4.8-stable/Godot_v4.8-stable_mono_linux_x86_64.zip -o "$tmp/godot.zip"
echo "f470bda737ca82c46049b8a94886f56242652b3d65e3dae40606a34a53d60324  $tmp/godot.zip" | sha256sum --check
unzip -qo "$tmp/godot.zip" -d .tools/godot
curl -fLsS --retry 2 https://builds.dotnet.microsoft.com/dotnet/Sdk/10.0.405/dotnet-sdk-10.0.405-linux-x64.tar.gz -o "$tmp/sdk.tgz"
echo "04194d97c08e371b9a91fa0617ad23dc6b228d3f7c776201c01af1433d569f95f3f30c88c6617c3bbc70f54eb8b4c4333a8b02bdb3ec80fb684dce54e2a37da5  $tmp/sdk.tgz" | sha512sum --check
tar xzf "$tmp/sdk.tgz" -C .tools/dotnet
./catallaxy build
