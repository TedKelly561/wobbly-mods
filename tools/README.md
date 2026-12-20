# Mod updates (and shared saves)

For a PC that plays Wobbly Life with Skylar's mods. Today that is one machine: the laptop **ROADWS3**.
(The Legion, ROADWS2, is gone. REMOTEWS2 is being moved to a relative's house and is not the play machine.)

## How updates work now (since the Dec 20, 2026 security check)

Nothing from GitHub reaches the game until a person approves that exact version **on the PC**.

1. Changes arrive as pull requests and are merged into **`main`**.
2. On the PC, you run **`Approve-WobblyUpdate.ps1`**. It shows the commits and files that would change (files that
   run code during the build or on the PC are listed separately, under LOOK CLOSELY) and asks you to type `yes`.
   It writes that commit id to `%LOCALAPPDATA%\WobblyMods\approved-commit.txt`.
3. The scheduled task **Wobbly Mods Updater** (hourly and at sign-in, hidden, as you, without admin rights) installs
   only that commit, and only if it is on GitHub's `main`.

Why: the old updater built and installed whatever was at the tip of the followed branch every hour, and updated
itself from the same pull. Anyone or anything that could push to that branch (including AI sessions using the
GitHub token) could run code on the PC. GitHub can't tell Ted from a session acting as Ted, so the approval lives
on the PC.

```powershell
# approve the newest version on main (normal window, no admin)
powershell -ExecutionPolicy Bypass -File "$env:LOCALAPPDATA\WobblyMods\updater\Approve-WobblyUpdate.ps1"
# install it right away instead of waiting for the hourly run (game closed)
Start-ScheduledTask -TaskName "Wobbly Mods Updater"
# put back an earlier version (the last 3 are kept)
powershell -ExecutionPolicy Bypass -File "$env:LOCALAPPDATA\WobblyMods\updater\Restore-WobblyMods.ps1"
```

## Where things are

- **The updater scripts:** `%LOCALAPPDATA%\WobblyMods\updater\` (copied from `tools\updater\` by the installer).
  They are **outside** the clone, so a pull can't change them. A new updater version arrives only when you run
  the installer again from a checkout you reviewed.
- **The clone:** `C:\dev\wobbly-mods`. The updater only fetches into it and exports the approved commit from it
  (`git archive`) into `%LOCALAPPDATA%\WobblyMods\build\`. It never builds from the clone's own files, so local
  changes there can't get into the game. Still, nobody needs to work in it.
- **Installed mod:** `BepInEx\plugins\WobblyMods\` (the four DLLs, `models\`, `installed-commit.txt`,
  `update-status.txt`).
- **Earlier versions:** `BepInEx\WobblyMods-history\<time>-<commit>\`, a full copy of the mod folder from before
  each install or restore. The newest 3 are kept.
- **Log:** `%LOCALAPPDATA%\WobblyMods\update.log`. **Install history:** `%LOCALAPPDATA%\WobblyMods\history.txt` (time,
  old and new commit, changed files, SHA-256 of each installed DLL, where the previous version was kept).
- **Last result for the mod's menu:** `update-status.txt` (`up to date`, `installed <commit>`, `waiting: ...` or
  `FAILED: <why>`), read by `HouseMenu/src/UpdateStatus.cs`.

## What the updater does (`tools\updater\Update-WobblyMods.ps1`)

1. Refuses to run from inside the clone. Skips while Wobbly Life is running.
2. Reads `approved-commit.txt`. Nothing approved: "waiting". Already installed: "up to date".
3. Fetches `main` and checks the approved commit is on it.
4. Exports that commit into a fresh build folder and builds it (`-p:DeployToGame=false`). Checks the four DLLs.
5. Checks the model files: only `.obj`, `.mtl`, `.png` and `pack.txt`, no links, only paths inside
   `plugins\WobblyMods\models\`.
6. Checks again that the game isn't running.
7. Keeps a full copy of the current mod folder in `WobblyMods-history`, copies the four DLLs (all or none; put
   back if a copy fails), then new or changed model files.
8. Moves older hand-installed copies of our DLLs to `BepInEx\plugins-backup-auto\<time>\` (Scout stays).
9. Writes `installed-commit.txt` and the history record.

Any failed check stops the run before anything in the game folder changes (or puts the previous DLLs back), and
logs `FAILED` with the reason.

## One-time setup (per PC), and moving ROADWS3 to the new updater

Needs: Wobbly Life (Steam) with BepInEx 5 installed and run once, `git`, the .NET SDK
(`winget install Git.Git`, `winget install Microsoft.DotNet.SDK.8`).

1. Make sure GitHub's `main` has the version you want (merge the pull requests into `main`).
2. Get a checkout of `main` that you have looked at (not `C:\dev\wobbly-mods`), for example:
   ```powershell
   git clone -b main https://github.com/TedKelly561/wobbly-mods.git C:\dev\wobbly-mods-review
   ```
3. Run the installer from it:
   ```powershell
   powershell -ExecutionPolicy Bypass -File C:\dev\wobbly-mods-review\tools\Install-WobblyUpdater.ps1 -RepoDir C:\dev\wobbly-mods
   ```
   If it says "Access is denied" when registering the task, run the same line in a window opened as administrator.
   The task still runs as you, without admin rights ("Run with highest privileges" stays off).
4. It copies the updater out of the clone, points the task at that copy, asks you to approve a version, and
   installs it.

`-GameDir` is found from Steam's library list (ROADWS3: `D:\SteamLibrary\steamapps\common\Wobbly Life`); pass it if
the installer picks the wrong folder. `-RepoDir`, `-Branch` (default `main`) and `-GameDir` are remembered by the
task, so give the same ones each time you run the installer.

A PC whose task still runs the old `C:\dev\wobbly-mods\tools\Update-WobblyMods.ps1` gets a stub after its next pull:
it installs nothing and the mod's menu says updates are paused until the new updater is installed.

## Installing by hand, on purpose

A plain build does **not** copy anything into the game. To build and install deliberately, with the game closed:

```powershell
dotnet build HouseMenu/HouseMenu.csproj -c Release -p:DeployToGame=true -p:GameDir="D:\SteamLibrary\steamapps\common\Wobbly Life"
```

That doesn't touch `installed-commit.txt`. The updater replaces it the next time a different version is approved.

## Shared saves

The mod setting `[Saves] SaveFolder` (in `BepInEx\config\wobblymods.housemenu.cfg`) can point more than one PC at
the same cloud-synced folder, so saved houses (`WobblyHouse\`) and builds (`WobblyBuilds\`) follow Skylar. Save on
one PC, wait for the cloud to sync, then load on the other. Don't play on two PCs at the same moment with the
same slot. If the folder can't be reached when the game starts, the mod logs a warning and uses
`BepInEx\config` for that session.

## Limits worth knowing

- Approval protects against unreviewed pushes. It does not review the code for you: the mod DLLs run inside the
  game with your Windows rights, so look at what you approve, especially the LOOK CLOSELY list.
- `approved-commit.txt` and the updater folder can be changed by any program running as you. That is the same
  trust level the PC already gives everything you run; keeping admin rights out of it limits the damage.

## When changing these scripts

The updater no longer updates itself, so a broken change only reaches the PC when someone runs the installer.
Keep the scripts plain ASCII and Windows PowerShell 5.1-compatible (that is what the task runs), and try a change
against a throw-away clone and a fake game folder (`<folder>\BepInEx\core\BepInEx.dll` is enough) before merging.
PowerShell 7 on Linux works for that (`dotnet tool install --global PowerShell --version 7.4.6`).
