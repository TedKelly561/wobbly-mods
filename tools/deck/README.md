# The mods on a Steam Deck

Hub task 578 (Dec 10, 2026). Ted confirmed plain Wobbly Life plays on the family's Deck. **Not yet seen
working with the mods on a Deck**: the scripts were tested on ROADWS3 against a fake game folder only.

The Deck runs the Windows game through Proton, so the same BepInEx 5 and the same mod DLLs are used. The
Windows updater task can't run there, so the mods go over as one zip.

## Steps

1. **On the play laptop (ROADWS3)**, game closed or open, it only reads:

       powershell -ExecutionPolicy Bypass -File tools\deck\Pack-WobblyDeck.ps1

   It writes `WobblyMods-deck-<commit>.zip` to `G:\My Drive\WobblyDeck` (or the Desktop when Google Drive is
   away). In the zip: the BepInEx 5 loader and `plugins\WobblyMods` exactly as installed on the laptop, plus
   `install-wobbly-deck.sh`. No game files, settings or saves. Never commit the zip.

2. **On the Deck**, Desktop Mode (hold the power button > Switch to Desktop):
   - download the zip from Google Drive in the browser (it lands in Downloads)
   - open Konsole and run:

         unzip -p ~/Downloads/WobblyMods-deck-*.zip install-wobbly-deck.sh | bash

3. **Once only, in Steam**: Wobbly Life > gear > Properties > General > Launch Options, paste:

       WINEDLLOVERRIDES="winhttp=n,b" %command%

   Without this line Proton uses its own `winhttp` and the mods don't load (the game still plays).

4. Start the game with **Play Crossplay**. In the world hold **LB+RB** for one second.

## Proof it worked

`<game>/BepInEx/LogOutput.log` exists after a game start and says `Wobbly House Menu <version> loaded.`
The game folder on a Deck: `~/.local/share/Steam/steamapps/common/Wobbly Life`, or on the SD card under
`/run/media/.../steamapps/common/Wobbly Life` (the installer prints it).

## To update

**Updates are approved on the Deck first** (since the Dec 24, 2026 security check). The Deck used to build and
install whatever was at the tip of the followed branch every hour; anything that could push to GitHub could run code
there. Now an hourly timer installs only a commit you approved, and only if it is on GitHub's `main`.

One-time setup, in Konsole, from a checkout of `main` that you have looked at:

    git clone -b main https://github.com/TedKelly561/wobbly-mods.git ~/wobbly-mods-review
    bash ~/wobbly-mods-review/tools/deck/updater/install-deck-updater.sh

That puts `wobbly-update`, `wobbly-approve` and `wobbly-restore` in `~/.local/bin` (outside the clone, so a pull can't
change them), saves the old `wobbly-update` in `~/.local/share/wobbly-mods/old-scripts`, and replaces the timer. Then:

    wobbly-approve          # shows the commits and files, flags build-time code, asks you to type yes
    systemctl --user start wobbly-update.service     # install now (game closed), or wait for the hourly timer

- `wobbly-update` skips while the game runs, builds the approved commit from a `git archive` export, copies only the
  four mod DLLs and the model files (`.obj`, `.mtl`, `.png`, `pack.txt`, no links) into `BepInEx/plugins/WobblyMods`,
  keeps the last 3 versions in `BepInEx/WobblyMods-history`, and logs time, old and new commit, changed files and DLL
  SHA-256 in `~/.local/share/wobbly-mods/update.log` and `history.txt`. Any failed check stops it and logs `FAILED`.
- `wobbly-restore` puts one of the kept versions back.
- Last result for the mod's menu: `BepInEx/plugins/WobblyMods/update-status.txt`.
- The zip route above still works for a first install without internet; the zip's mods are not tied to an approval.

## Tapping instead of typing (Desktop Mode)

After `install-deck-updater.sh` (run once from a reviewed checkout of `main`), four icons appear on the Desktop and in the applications menu:
**Wobbly: check version**, **Wobbly: back up saves**, **Wobbly: approve and install** and **Wobbly: undo last install**.
They need `kdialog` (part of Desktop Mode). Approve and install shows what changed and a two-choice list with **No** already selected, so a stray tap or Enter approves nothing; approving takes two taps (pick Yes, then OK). Cancel and closing the pop-up also approve nothing.
It then backs up the settings and the saves to `~/WobblyBackups/deck-<time>` and starts the install. Approval is still given on the Deck by a person; nothing here approves remotely.

## What is different on a Deck

- **Saves stay on the Deck** (`<game>/BepInEx/config/WobblyHouse` and `WobblyBuilds`): `[Saves] SaveFolder`
  is empty there, and there is no Google Drive. Houses from the laptop don't appear. The installer never
  touches `BepInEx/config`.
- **Updates are approved on the Deck** (see "To update").
- **Slower graphics.** If the Big aquarium is slow: `[Aquarium] JungleTrees` (60, down to 2) in
  `<game>/BepInEx/config/wobblymods.housemenu.cfg`, game closed.
- Keyboard backups (F1, F2, F3) need a keyboard.

## To switch the mods off

Clear the launch option. Nothing has to be deleted.
