#!/usr/bin/env bash
# Copies Go-Go Town! saves into a timestamped backup folder.
#
#   scripts/backup.sh                       to Documents/GoGoTown_SaveBackups
#   scripts/backup.sh /d/Backups/GoGoTown   to another folder
set -euo pipefail

source="$(cygpath -u "$USERPROFILE")/AppData/LocalLow/Prideful Sloth/Go-Go Town!/Saves"
destination="${1:-$(cygpath -u --mydocs)/GoGoTown_SaveBackups}"

if [[ ! -d "$source" ]]; then
    echo "Save folder not found: $source" >&2
    exit 1
fi

if tasklist //FI "IMAGENAME eq GGT.exe" //NH | grep -qi 'GGT\.exe'; then
    echo 'Warning: Go-Go Town! is running; a save being written right now may be copied half-finished.' >&2
fi

target="$destination/$(date +%Y-%m-%d_%H-%M-%S)"
mkdir -p "$target"
cp -rp "$source" "$target/"

count="$(find "$target/Saves" -type f | wc -l)"
size="$(du -sh "$target/Saves" | cut -f1)"
echo "Backed up $count files ($size) to $target"
