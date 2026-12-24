#!/bin/bash
set -eu
root=$(cd "$(dirname "$0")/.." && pwd)
out=$(mktemp -d)
trap 'rm -f "$out/editor.exe" && rmdir "$out"' EXIT
mcs -r:System.Runtime.Serialization -warnaserror+ -out:"$out/editor.exe" \
    "$root"/Assets/Switchyard/Core/*.cs "$root/Tools/YardEditor.cs"
mono "$out/editor.exe" "$@"
