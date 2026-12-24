#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
out=$(mktemp -d)
file="$out/new yard.json"
trap 'rm -f "$file" "$out/log" "$out/errors" "$out/broken.json" && rmdir "$out"' EXIT

# Diagnose several problems, keep editing after errors, then save the repaired board.
if bash Tools/edit.sh --new 5 3 >"$out/log" 2>"$out/errors" <<COMMANDS
place 港 0 1
place fork 2 1
place shed 4 0
ends 港 pier
link 港 fork
link fork shed pier
check
save $out/broken.json
place pier 4 2
check
run
run fork
save $file
COMMANDS
then exit 1; fi
test ! -e "$out/broken.json"
grep -Fq 'fork.second points to missing track pier' "$out/errors"
grep -Fq 'Valid board' "$out/log"
grep -Fq 'WrongTerminal  港 -> fork -> shed' "$out/log"
grep -Fq 'Delivered  港 -> fork -> pier' "$out/log"

# Refuse to replace an existing file, even with another valid board.
if printf 'save %s\n' "$file" | bash Tools/edit.sh Assets/Switchyard/Levels/harbor.json >"$out/log" 2>"$out/errors"
then exit 1; fi
printf 'run fork\nremove shed\nlink fork pier\nrun\n' | bash Tools/edit.sh "$file" >"$out/log"
test "$(grep -Fc 'Delivered  港 -> fork -> pier' "$out/log")" = 2
echo "Editor creation, repair, preview, write protection and reimport passed"
