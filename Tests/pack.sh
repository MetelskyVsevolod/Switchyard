#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
out=$(mktemp -d)
trap 'rm -f "$out/tour.json" "$out/bad.json" "$out/cut.json" "$out/log" "$out/built" "$out/errors" && rmdir "$out"' EXIT
levels=Assets/Switchyard/Levels

refuse()
{
    local reason=$1
    shift
    if bash Tools/pack.sh "$@" >"$out/log" 2>"$out/errors"
    then
        echo "Expected failure: $reason" >&2
        exit 1
    fi
    grep -Fq "$reason" "$out/errors"
}

# The listing must match after a round trip, in the order given on the command line.
bash Tools/pack.sh build harbor-tour 3 "$out/tour.json" "$levels/harbor.json" "$levels/freight.json" \
    "$levels/breakwater.json" >"$out/built"
bash Tools/pack.sh check "$out/tour.json" | cmp - "$out/built"
grep -Fxq 'harbor-tour  revision 3' "$out/built"
test "$(tail -n +2 "$out/built" | cut -d' ' -f1 | tr '\n' ' ')" = 'harbor freight breakwater '
grep -Fq 'harbor  11x5  4 tracks  1 switches  crane -> pier' "$out/built"

# Bad input names the broken level file and never leaves an output file behind.
sed 's/"id": "pier"/"id": "dock"/' "$levels/harbor.json" >"$out/bad.json"
refuse "$out/bad.json: " build tour 1 "$out/cut.json" "$levels/freight.json" "$out/bad.json"
refuse 'Duplicate level harbor' build tour 1 "$out/cut.json" "$levels/harbor.json" "$levels/harbor.json"
refuse 'Invalid pack revision 0' build tour 0 "$out/cut.json" "$levels/harbor.json"
refuse 'Usage' build tour 1 "$out/cut.json"
test ! -e "$out/cut.json"

# Published packs are never overwritten, and a truncated pack is reported.
cp "$out/tour.json" "$out/bad.json"
refuse 'tour.json' build harbor-tour 4 "$out/tour.json" "$levels/harbor.json"
cmp "$out/tour.json" "$out/bad.json"
head -c 400 "$out/tour.json" >"$out/cut.json"
refuse 'Invalid pack JSON' check "$out/cut.json"
echo "Pack build, check, write protection and error reports passed"
