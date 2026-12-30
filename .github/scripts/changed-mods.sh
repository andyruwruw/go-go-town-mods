#!/usr/bin/env bash
# Prints the mods CI has to check as a JSON list, such as ["CustomPlaceablesApi","SaveData"].
#
#   .github/scripts/changed-mods.sh <commit>   those that changed since a commit, all of them if it doesn't exist
set -euo pipefail

if git cat-file -e "$1^{commit}" 2>/dev/null; then
    files="$(git diff --name-only --no-renames "$1" HEAD -- . ':!*.md' ':!*.txt')"
else
    files="$(git ls-files)"
fi
changed="$(cut -d/ -f1 <<< "$files" | sort -u)"

mods=''
for tests in andyruwruw.*/Tests; do
    folder="${tests%/Tests}"
    # Besides its own files, what every mod uses, and other mods whose code its tests compile.
    uses="$(printf '%s\n' "$folder" shared tools .github .editorconfig; grep -rohE 'andyruwruw\.[A-Za-z]+' "$tests" --include='*.csproj' || true)"
    if grep -qxF "$uses" <<< "$changed"; then
        mods+="${mods:+,}\"${folder#andyruwruw.}\""
    fi
done
echo "[$mods]"
