#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
out=$(mktemp -d)
trap 'rm -f "$out/preview.exe" && rmdir "$out"' EXIT
mcs -r:System.Runtime.Serialization -warnaserror+ -out:"$out/preview.exe" Assets/Switchyard/Core/*.cs Tests/BoardPreview.cs
mono "$out/preview.exe" "$@"
