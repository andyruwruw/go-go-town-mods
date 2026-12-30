#!/usr/bin/env bash
# Checks (or fixes) code style against .editorconfig (dotnet format) and the repo's own rules (tools/StyleCheck), one mod
# (with its tests) at a time. The repo's own rules only fail mods whose csproj sets
# <StrictStyle>true</StrictStyle>, and <StrictOrder> for the order of members; for the others the number of places is
# printed. Without a mod, every mod is linted separately, so one mod's problems never hide or block another's.
#
#   scripts/lint.sh SaveData         verify one mod, non-zero exit on violations
#   scripts/lint.sh SaveData --fix   apply fixes to one mod
#   scripts/lint.sh path/to/folder   the same for a mod outside this repo, by its folder
#   scripts/lint.sh                  verify every mod, report each
set -euo pipefail
shopt -s nullglob

mod=''
style_options=()
format_options=(--verify-no-changes)
for argument in "$@"; do
    case "$argument" in
        --fix)
            style_options=(--fix)
            format_options=()
            ;;
        -*)
            echo "Unknown option: $argument" >&2
            exit 2
            ;;
        *)
            mod="$argument"
            ;;
    esac
done

folder="andyruwruw.$mod"
if [[ "$mod" == */* ]]; then
    folder="$(cd "$mod" && pwd)"
    mod="$(basename "$folder")"
    mod="${mod#andyruwruw.}"
fi
cd "$(dirname "${BASH_SOURCE[0]}")/.."

if [[ -n "$mod" ]]; then
    projects=("$folder/$mod.csproj")
    if [[ ! -f "${projects[0]}" ]]; then
        echo "No project at ${projects[0]}" >&2
        exit 1
    fi
else
    projects=(andyruwruw.*/*.csproj)
fi

failed=()
for project in "${projects[@]}"; do
    name="$(basename "$project" .csproj)"
    clean=true
    dotnet run --project tools/StyleCheck -- "$(dirname "$project")" "${style_options[@]}" || clean=false
    for part in "$project" "$(dirname "$project")"/Tests/{,*/}*.csproj; do
        dotnet format "$part" --severity warn "${format_options[@]}" || clean=false
    done

    if [[ "$clean" == true ]]; then
        echo "$name: lint clean."
    else
        echo "$name: style violations or errors."
        failed+=("$name")
    fi
done

if (( ${#failed[@]} > 0 )); then
    echo "Lint failed for: ${failed[*]}. Run scripts/lint.sh <Mod> --fix." >&2
    exit 1
fi

echo 'Lint clean.'
