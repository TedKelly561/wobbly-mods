#!/usr/bin/env bash
# Shared helpers for the Steam Deck updater scripts (wobbly-update, wobbly-approve, wobbly-restore).
# Installed by install-deck-updater.sh to ~/.local/lib/wobbly-mods/, OUTSIDE the clone of the mods, so a pull from
# GitHub can never change it. Sourced, never run. Plain bash, no root needed.

WOBBLY_DATA="${WOBBLY_DATA:-$HOME/.local/share/wobbly-mods}"
WOBBLY_REPO="$WOBBLY_DATA/repo"
WOBBLY_BUILD="$WOBBLY_DATA/build"
WOBBLY_APPROVED="$WOBBLY_DATA/approved-commit.txt"
WOBBLY_LOG="$WOBBLY_DATA/update.log"
WOBBLY_HISTORY="$WOBBLY_DATA/history.txt"
WOBBLY_BRANCH="${WOBBLY_BRANCH:-main}"
WOBBLY_REPO_URL="${WOBBLY_REPO_URL:-https://github.com/TedKelly561/wobbly-mods.git}"
# The only files that are ever installed.
WOBBLY_DLLS="WobblyMods.HouseMenu.dll WobblyMods.Core.dll WobblyMods.BuildMode.Core.dll WobblyMods.Visuals.dll"
# How many earlier installs are kept for wobbly-restore.
WOBBLY_KEEP=3

mkdir -p "$WOBBLY_DATA"
export GIT_TERMINAL_PROMPT=0

log() { printf '%s  %s\n' "$(date '+%Y-%m-%d %H:%M:%S')" "$*" | tee -a "$WOBBLY_LOG" >&2; }

# update-status.txt next to installed-commit.txt (read by the mod's menu). Needs WOBBLY_STATUS_FILE. Never fails.
status() {
    [ -n "${WOBBLY_STATUS_FILE:-}" ] || return 0
    local one; one="$(printf '%s' "$*" | tr '\n\r\t' '   ' | cut -c1-300)"
    { mkdir -p "$(dirname "$WOBBLY_STATUS_FILE")" && printf 'time=%s\nresult=%s\n' "$(date '+%Y-%m-%d %H:%M:%S')" "$one" > "$WOBBLY_STATUS_FILE"; } 2>/dev/null || true
}

die() { log "FAILED: $*"; status "FAILED: $*"; exit 1; }

is_commit() { printf '%s' "$1" | grep -Eq '^[0-9a-f]{40}$'; }

game_running() { pgrep -f 'Wobbly Life(_EOS)?\.exe' >/dev/null 2>&1; }

read_line() { [ -f "$1" ] && tr -d '\r\n ' < "$1" || true; }

# Wobbly Life folder: $GAME if set, else Steam's library list, the default Steam folder, then SD cards.
find_game() {
    if [ -n "${GAME:-}" ]; then printf '%s\n' "${GAME%/}"; return 0; fi
    local roots=() vdf line path root
    for vdf in "$HOME/.local/share/Steam/steamapps/libraryfolders.vdf" "$HOME/.steam/steam/steamapps/libraryfolders.vdf"; do
        [ -f "$vdf" ] || continue
        while IFS= read -r line; do
            path="$(printf '%s' "$line" | sed -n 's/^[[:space:]]*"path"[[:space:]]*"\(.*\)"[[:space:]]*$/\1/p')"
            [ -n "$path" ] && roots+=("$path")
        done < "$vdf"
    done
    roots+=("$HOME/.local/share/Steam" "$HOME/.steam/steam")
    for root in /run/media/*/ /run/media/*/*/; do [ -d "$root" ] && roots+=("${root%/}"); done
    for root in "${roots[@]}"; do
        if [ -d "$root/steamapps/common/Wobbly Life" ]; then printf '%s\n' "$root/steamapps/common/Wobbly Life"; return 0; fi
    done
    return 1
}

check_game() {
    [ -n "${1:-}" ] || return 1
    [ -f "$1/Wobbly Life.exe" ] || [ -f "$1/Wobbly Life_EOS.exe" ] || [ -d "$1/BepInEx/core" ]
}

dotnet_exe() {
    if [ -x "$HOME/.dotnet/dotnet" ]; then printf '%s\n' "$HOME/.dotnet/dotnet"; return 0; fi
    command -v dotnet
}

# Full commit id for a name in the updater's clone. Fails if it is not a commit there.
commit_of() { git -C "$WOBBLY_REPO" rev-parse --verify --quiet "$1^{commit}" 2>/dev/null; }

# True when $1 is the tip of the followed branch or one of its ancestors.
on_branch() { git -C "$WOBBLY_REPO" merge-base --is-ancestor "$1" "origin/$WOBBLY_BRANCH" 2>/dev/null; }

fetch_branch() {
    git -C "$WOBBLY_REPO" fetch --quiet --no-tags origin "+refs/heads/$WOBBLY_BRANCH:refs/remotes/origin/$WOBBLY_BRANCH"
}

# Write the approved commit in one step, so wobbly-update never reads a half-written file.
write_approved() {
    local tmp; tmp="$(mktemp "$WOBBLY_APPROVED.tmp.XXXXXX")" || return 1
    printf '%s\n' "$1" > "$tmp" && mv -f "$tmp" "$WOBBLY_APPROVED"
}

# Model files we accept: .obj .mtl .png and pack.txt. $1 = the name relative to models/.
model_ok() {
    case "$1" in /*|*..*) return 1 ;; esac
    case "$1" in *.obj|*.mtl|*.png|pack.txt|*/pack.txt) return 0 ;; esac
    return 1
}
