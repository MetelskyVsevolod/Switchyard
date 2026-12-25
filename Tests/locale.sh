#!/bin/bash
# Regenerate the committed pages in the C locale. Catches stale maps and lost Japanese text.
set -euo pipefail
cd "$(dirname "$0")/.."
export LC_ALL=C
for name in harbor freight breakwater
do
    bash Tests/preview.sh "$name" | cmp - "Docs/$name.svg"
done
bash Tests/preview.sh --interactive | cmp - Docs/index.html
bash Tests/editor.sh
echo "Maps, browser demo and editor are independent of the terminal locale"
