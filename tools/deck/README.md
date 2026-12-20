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

Make a new zip on the laptop after the updater has installed a new version there, download it on the Deck,
run the same line. The installer takes the newest zip in Downloads, swaps the whole `WobblyMods` folder and
keeps the old one as `BepInEx/WobblyMods-previous`.

## What is different on a Deck

- **Saves stay on the Deck** (`<game>/BepInEx/config/WobblyHouse` and `WobblyBuilds`): `[Saves] SaveFolder`
  is empty there, and there is no Google Drive. Houses from the laptop don't appear. The installer never
  touches `BepInEx/config`.
- **No automatic updates.**
- **Slower graphics.** If the Big aquarium is slow: `[Aquarium] JungleTrees` (60, down to 2) in
  `<game>/BepInEx/config/wobblymods.housemenu.cfg`, game closed.
- Keyboard backups (F1, F2, F3) need a keyboard.

## To switch the mods off

Clear the launch option. Nothing has to be deleted.
