#!/bin/bash
set -eu
root=$(cd "$(dirname "$0")/.." && pwd)
out=$(mktemp -d)
trap 'rm -f "$out/pack.exe" && rmdir "$out"' EXIT
mcs -r:System.Runtime.Serialization -warnaserror+ -out:"$out/pack.exe" \
    "$root"/Assets/Switchyard/Core/*.cs "$root/Tools/PackBuilder.cs"
mono "$out/pack.exe" "$@"
