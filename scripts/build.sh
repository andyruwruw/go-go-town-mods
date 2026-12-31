#!/usr/bin/env bash
# Builds a mod in Release and zips it as BepInEx/plugins/<AssemblyName>/ for Nexus.
#
#   scripts/build.sh SaveData
#   scripts/build.sh path/to/folder   a mod outside this repo, by its folder; the zip still goes to dist/ in this one
set -euo pipefail

mod="${1:?Usage: scripts/build.sh <Mod>}"
folder="andyruwruw.$mod"
if [[ "$mod" == */* ]]; then
    folder="$(cd "$mod" && pwd)"
    mod="$(basename "$folder")"
    mod="${mod#andyruwruw.}"
fi
cd "$(dirname "${BASH_SOURCE[0]}")/.."

project="$folder/$mod.csproj"
if [[ ! -f "$project" ]]; then
    echo "No project at $project" >&2
    exit 1
fi

# DebugType: without it the DLL holds the path of this folder, user name included.
dotnet build "$project" -c Release -p:SkipDeploy=true -p:DebugType=none --no-incremental

assembly="$(dotnet msbuild "$project" -getProperty:AssemblyName | tr -d '\r')"
version="$(dotnet msbuild "$project" -getProperty:Version | tr -d '\r')"

staging='dist/staging'
plugin="$staging/BepInEx/plugins/$assembly"
rm -rf "$staging"
mkdir -p "$plugin"

cp "$folder/bin/Release/$assembly.dll" "$plugin/"
for doc in README.txt CHANGELOG.md; do
    if [[ -f "$folder/$doc" ]]; then
        cp "$folder/$doc" "$plugin/"
    fi
done
cp LICENSE "$plugin/LICENSE.txt"

# Git Bash has no zip, and its own tar can't write one. The tar that comes with Windows can.
zip="dist/$assembly-$version.zip"
rm -f "$zip"
"$(cygpath -u "$SYSTEMROOT")/System32/tar.exe" -a -c -f "$zip" -C "$staging" BepInEx
rm -rf "$staging"

echo "Packaged $zip"
