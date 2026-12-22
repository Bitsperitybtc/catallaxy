#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
if [[ $# == 0 ]]; then set -- Kael Iven Liora Sera Orren Nyra Fenna Tamo Thessa; fi
for hero in "$@"; do
  script=animate
  if [[ $hero == Kael ]]; then script=kael_extra; fi
  .tools/blender/blender -b -t 6 --factory-startup --python-exit-code 1 --python art/heroes/"$script".py -- "$hero"
done
