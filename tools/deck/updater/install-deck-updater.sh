#!/usr/bin/env bash
# One-time setup of approved-only mod updates on the Steam Deck (replaces the old hourly wobbly-update).
#
# Run it yourself in Konsole, from a checkout of main that you have looked at (it copies the scripts from there):
#     bash tools/deck/updater/install-deck-updater.sh
# What it does (no root, nothing outside your home folder):
#   1. copies wobbly-update, wobbly-approve, wobbly-restore to ~/.local/bin and the helper to ~/.local/lib/wobbly-mods
#      (OUTSIDE the clone, so a pull can't change them; the old ~/.local/bin/wobbly-update is saved first)
#   2. logs the SHA-256 of each copied script
#   3. makes sure the clone ~/.local/share/wobbly-mods/repo follows main (clones it if missing)
#   4. writes the user timer: hourly wobbly-update, 3 minutes after boot
# It installs no mods. Then run `wobbly-approve`, and the timer (or `systemctl --user start wobbly-update.service`) installs.
set -euo pipefail
SRC="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
for f in wobbly-deck-common.sh wobbly-update wobbly-approve wobbly-restore wobbly-tap; do [ -f "$SRC/$f" ] || { echo "Missing $f next to this installer."; exit 1; }; done
command -v git >/dev/null || { echo "git is not installed."; exit 1; }
[ -x "$HOME/.dotnet/dotnet" ] || command -v dotnet >/dev/null || echo "Note: no .NET SDK found (~/.dotnet or path). Builds will fail until it is installed."

BIN="$HOME/.local/bin"; LIBDIR="$HOME/.local/lib/wobbly-mods"; UNITS="$HOME/.config/systemd/user"
DATA="${WOBBLY_DATA:-$HOME/.local/share/wobbly-mods}"
mkdir -p "$BIN" "$LIBDIR" "$UNITS" "$DATA/old-scripts"
if [ -f "$BIN/wobbly-update" ] && ! grep -q 'approved-commit' "$BIN/wobbly-update"; then
    cp -f "$BIN/wobbly-update" "$DATA/old-scripts/wobbly-update.$(date +%Y%m%d-%H%M%S)"; echo "Saved the old wobbly-update to $DATA/old-scripts."
fi
install -m 0644 "$SRC/wobbly-deck-common.sh" "$LIBDIR/wobbly-deck-common.sh"
for f in wobbly-update wobbly-approve wobbly-restore wobbly-tap; do install -m 0755 "$SRC/$f" "$BIN/$f"; done
{ echo "$(date '+%Y-%m-%d %H:%M:%S')  Installer put the Deck updater in $BIN and $LIBDIR (from $SRC)."
  for f in "$LIBDIR/wobbly-deck-common.sh" "$BIN/wobbly-update" "$BIN/wobbly-approve" "$BIN/wobbly-restore" "$BIN/wobbly-tap"; do echo "  sha256 $(sha256sum "$f" | cut -d' ' -f1)  $(basename "$f")"; done; } | tee -a "$DATA/update.log"

REPO="$DATA/repo"; URL="${WOBBLY_REPO_URL:-https://github.com/TedKelly561/wobbly-mods.git}"
if [ -d "$REPO/.git" ]; then git -C "$REPO" fetch --quiet --no-tags origin "+refs/heads/main:refs/remotes/origin/main"
else git clone --quiet -b main "$URL" "$REPO"; fi

cat > "$UNITS/wobbly-update.service" <<UNIT
[Unit]
Description=Install the approved Wobbly Life mods (skips while the game runs)

[Service]
Type=oneshot
ExecStart=$BIN/wobbly-update
UNIT
cat > "$UNITS/wobbly-update.timer" <<'UNIT'
[Unit]
Description=Hourly check for an approved Wobbly Life mod update

[Timer]
OnBootSec=3min
OnUnitActiveSec=1h

[Install]
WantedBy=timers.target
UNIT
# Desktop Mode icons (tap with the touchscreen): the applications menu and the Desktop folder.
APPS="$HOME/.local/share/applications"; DESK="$HOME/Desktop"; mkdir -p "$APPS" "$DESK"
icon() { # id, title, tap-step
    for d in "$APPS" "$DESK"; do
        printf '[Desktop Entry]\nType=Application\nName=%s\nExec="%s/wobbly-tap" %s\nTerminal=false\nIcon=applications-games\n' "$2" "$BIN" "$3" > "$d/wobbly-$1.desktop"
        chmod +x "$d/wobbly-$1.desktop"
    done
}
icon check "Wobbly: check version" check
icon backup "Wobbly: back up saves" backup
icon install "Wobbly: approve and install" install
icon undo "Wobbly: undo last install" undo
command -v kdialog >/dev/null || echo "Note: kdialog not found, so the icons will not work. Use wobbly-approve in Konsole instead."

systemctl --user daemon-reload
systemctl --user enable --now wobbly-update.timer
echo
echo "Done. Next, approve a version (you will see what it changes):   wobbly-approve"
echo "Make sure ~/.local/bin is in your PATH, or run:                  $BIN/wobbly-approve"
