#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
if [[ $# == 0 ]]; then set -- Tessa Tilo Yuna Anis May Jorik Kiyo Finn; fi
for resident in "$@"; do
  .tools/blender/blender -b -t 5 --factory-startup --python-exit-code 1 --python art/homes/hosts.py -- "$resident"
done
