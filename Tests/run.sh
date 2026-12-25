#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
out=$(mktemp -d)
trap 'rm -f "$out/check.exe" && rmdir "$out"' EXIT
mcs -r:System.Runtime.Serialization -warnaserror+ -out:"$out/check.exe" Assets/Switchyard/Core/*.cs Tests/Check.cs Tests/PackCheck.cs Tests/StoreCheck.cs
mono "$out/check.exe"
