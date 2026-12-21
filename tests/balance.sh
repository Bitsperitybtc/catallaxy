#!/usr/bin/env bash
# Called through ./catallaxy balance. A run never replaces an existing record.
set -euo pipefail
out=${1:-"captures/mvp/M06/balance/wiederholung-$(date -u +%Y%m%dT%H%M%SZ)"}
series=${2:-0}
[[ "$series" =~ ^[0-9]+$ && $series -le 899 ]] || { echo "Startserie 0 bis 899 erwartet." >&2; exit 2; }
if [[ -e "$out" ]]; then echo "Ziel existiert bereits. Bitte einen neuen Ordner verwenden." >&2; exit 2; fi
mkdir -p "$out/zweite"
dotnet build tests -c Release -v:q
testcmd=(dotnet tests/bin/Release/net10.0/Tests.dll)
{
    printf "Serie %s und %s\n" "$series" "$((series+100))"
    dotnet --version
    date -u
    find sim tests/Balance -name '*.cs' -type f | LC_ALL=C sort | xargs sha256sum
} > "$out/stand.txt"
for suite in rivals competition bridge trek; do
    "${testcmd[@]}" "--$suite" > "$out/check-$suite.log"
    tail -1 "$out/check-$suite.log"
done
for task in ref:50 mirror:50 pairs:24 focus:50 reserve:50 bridge:840 pick:840 draft:420 stack:280 formation:840; do
    mode=${task%:*}
    "${testcmd[@]}" --balance "$out" "$series" "${task#*:}" "$mode" > "$out/$mode.log"
    tail -1 "$out/$mode.log"
done
"${testcmd[@]}" --balance "$out/zweite" "$((series+100))" 200 ref > "$out/zweite/ref.log"
tail -1 "$out/zweite/ref.log"
python3 tests/balance_report.py --complete "$out"
python3 tests/balance_report.py "$out/zweite"
