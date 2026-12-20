#!/usr/bin/env bash
# Puts the Wobbly mods on a Steam Deck from a zip made by tools/deck/Pack-WobblyDeck.ps1.
#
# Run it in Desktop Mode (Konsole), with Wobbly Life closed, after downloading the zip to Downloads:
#
#     unzip -p ~/Downloads/WobblyMods-deck-*.zip install-wobbly-deck.sh | bash
#
# or, with the script saved as a file:
#
#     bash install-wobbly-deck.sh [--zip FILE] [--game "FOLDER"]
#
# What it does:
#   - finds the Wobbly Life folder (internal drive or SD card)
#   - copies in the BepInEx 5 loader and our mods (BepInEx/plugins/WobblyMods)
#   - keeps the mods that were there before in BepInEx/WobblyMods-previous
#   - never touches BepInEx/config: that is where settings and saved houses live on the Deck
#   - tells you the one line to paste into Steam so the mods load
#
# It needs no password and no internet. Run it again with a newer zip to update.
# To switch the mods off: clear the launch option in Steam. Nothing has to be deleted.

set -euo pipefail

ZIP=""
GAME=""
while [ $# -gt 0 ]; do
    case "$1" in
        --zip)  ZIP="${2:-}"; shift 2 ;;
        --game) GAME="${2:-}"; shift 2 ;;
        -h|--help) sed -n '2,22p' "$0" 2>/dev/null || true; exit 0 ;;
        *) echo "Unknown option: $1" >&2; exit 2 ;;
    esac
done

say()  { printf '%s\n' "$*"; }
fail() { printf '\nSTOPPED: %s\n' "$*" >&2; exit 1; }

# ---- the zip ---------------------------------------------------------------------------------------------------
if [ -z "$ZIP" ]; then
    # Newest pack in Downloads (a browser may have added " (1)" to the name).
    ZIP="$(ls -t "$HOME"/Downloads/WobblyMods-deck-*.zip 2>/dev/null | head -n 1 || true)"
fi
[ -n "$ZIP" ] || fail "No WobblyMods-deck-*.zip in $HOME/Downloads. Download it first, or pass --zip FILE."
[ -f "$ZIP" ] || fail "Zip not found: $ZIP"

# ---- the game folder -------------------------------------------------------------------------------------------
find_game() {
    local roots=() vdf line path root
    for vdf in "$HOME/.local/share/Steam/steamapps/libraryfolders.vdf" "$HOME/.steam/steam/steamapps/libraryfolders.vdf"; do
        [ -f "$vdf" ] || continue
        while IFS= read -r line; do
            path="$(printf '%s' "$line" | sed -n 's/^[[:space:]]*"path"[[:space:]]*"\(.*\)"[[:space:]]*$/\1/p')"
            [ -n "$path" ] && roots+=("$path")
        done < "$vdf"
    done
    roots+=("$HOME/.local/share/Steam" "$HOME/.steam/steam")
    for root in /run/media/*/ /run/media/*/*/; do
        [ -d "$root" ] && roots+=("${root%/}")
    done
    for root in "${roots[@]}"; do
        if [ -d "$root/steamapps/common/Wobbly Life" ]; then
            printf '%s\n' "$root/steamapps/common/Wobbly Life"
            return 0
        fi
    done
    return 1
}

if [ -z "$GAME" ]; then
    GAME="$(find_game || true)"
fi
[ -n "$GAME" ] || fail "Wobbly Life folder not found. Install the game from Steam first, or pass --game \"FOLDER\"."
GAME="${GAME%/}"
if [ ! -f "$GAME/Wobbly Life.exe" ] && [ ! -f "$GAME/Wobbly Life_EOS.exe" ]; then
    fail "'$GAME' does not look like the Wobbly Life folder (no Wobbly Life.exe in it)."
fi

if pgrep -f 'Wobbly Life(_EOS)?\.exe' >/dev/null 2>&1; then
    fail "Wobbly Life is running. Close the game, then run this again."
fi

# ---- unpack to a temporary folder ------------------------------------------------------------------------------
TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

if command -v unzip >/dev/null 2>&1; then
    unzip -q "$ZIP" -d "$TMP" || fail "Could not unpack $ZIP (is the download complete?)."
elif command -v python3 >/dev/null 2>&1; then
    python3 -m zipfile -e "$ZIP" "$TMP" || fail "Could not unpack $ZIP (is the download complete?)."
else
    fail "Neither unzip nor python3 is on this computer."
fi

SRC="$TMP/game"
[ -f "$TMP/wobbly-deck-pack.txt" ] || fail "$ZIP is not a Wobbly mods pack (made by Pack-WobblyDeck.ps1)."
for need in "$SRC/winhttp.dll" "$SRC/doorstop_config.ini" "$SRC/BepInEx/core/BepInEx.dll" \
            "$SRC/BepInEx/plugins/WobblyMods/WobblyMods.HouseMenu.dll"; do
    [ -f "$need" ] || fail "The pack is incomplete: ${need#"$TMP"/} is missing. Make the zip again."
done
COMMIT="$(sed -n 's/^commit=//p' "$TMP/wobbly-deck-pack.txt" | head -n 1)"
[ -n "$COMMIT" ] || COMMIT="unknown"

# ---- copy in ---------------------------------------------------------------------------------------------------
say "Game folder: $GAME"
say "Pack:        $ZIP (mods $COMMIT)"

PLUGINS="$GAME/BepInEx/plugins"
TARGET="$PLUGINS/WobblyMods"
PREVIOUS="$GAME/BepInEx/WobblyMods-previous"
mkdir -p "$PLUGINS" "$GAME/BepInEx/core"

# The loader: these files are the same for every version of our mods.
cp -f "$SRC/winhttp.dll" "$SRC/doorstop_config.ini" "$GAME/"
[ -f "$SRC/.doorstop_version" ] && cp -f "$SRC/.doorstop_version" "$GAME/"
cp -rf "$SRC/BepInEx/core/." "$GAME/BepInEx/core/"

# Our mods: the whole folder is swapped, so a file dropped from a newer version does not linger.
# The old folder is kept as WobblyMods-previous (one step back).
NEW="$PLUGINS/.WobblyMods-new"
rm -rf "$NEW"
cp -r "$SRC/BepInEx/plugins/WobblyMods" "$NEW"
printf 'time=%s\nresult=installed %s (Steam Deck pack)\n' "$(date '+%Y-%m-%d %H:%M:%S')" "$COMMIT" > "$NEW/update-status.txt"
if [ -d "$TARGET" ]; then
    rm -rf "$PREVIOUS"
    mv "$TARGET" "$PREVIOUS"
fi
mv "$NEW" "$TARGET"

MODELS="$(find "$TARGET/models" -type f 2>/dev/null | wc -l | tr -d ' ')"
DLLS="$(find "$TARGET" -maxdepth 1 -name 'WobblyMods.*.dll' | wc -l | tr -d ' ')"

say ""
say "Done: mods $COMMIT are in place ($DLLS mod files, $MODELS model files)."
if [ -d "$GAME/BepInEx/config" ]; then
    say "Settings and saved houses in BepInEx/config were left as they were."
fi
say ""
say "ONE STEP LEFT, once only (skip it if you did it before):"
say "  1. In Steam: Wobbly Life > the gear > Properties > General > Launch Options"
say "  2. Paste this line exactly:"
say ""
say '       WINEDLLOVERRIDES="winhttp=n,b" %command%'
say ""
say "  3. Start the game (Play Crossplay). In the world, hold LB+RB for one second: the picture menu opens."
say ""
say "If the menu does not open, send this file to the laptop session:"
say "  $GAME/BepInEx/LogOutput.log"
say "(If that file does not exist after a game start, the launch option did not take.)"
