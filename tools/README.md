# Automatic mod updates (and shared saves)

For any PC that plays Wobbly Life with Skylar's mods (REMOTEWS2 in the living room, the office laptop).

## One-time setup (per PC)

Needs: Wobbly Life (Steam) with BepInEx 5 installed and run once, `git`, and the .NET SDK
(`winget install Git.Git`, `winget install Microsoft.DotNet.SDK.8`), and GitHub access to `TedKelly561/wobbly-mods`.

In PowerShell:

```powershell
# get the setup script (or clone the repo yourself first)
git clone -b ccr-f341f2cb-pr00zz https://github.com/TedKelly561/wobbly-mods.git C:\dev\wobbly-mods
powershell -ExecutionPolicy Bypass -File C:\dev\wobbly-mods\tools\Install-WobblyUpdater.ps1
```

It registers the scheduled task **Wobbly Mods Updater** (at sign-in and every hour, with no window at all on Windows 10
21H2 and newer: `conhost --headless`, so it can't pull a full-screen game out of focus), points the mod's saves at
`%OneDrive%\WobblyLifeSaves` (copying existing saves there, never overwriting), and installs the latest version now.
Use `-SaveFolder "D:\Somewhere\Synced"` for a different synced folder, or `-SaveFolder ""` to keep saves local.

## What the updater does (`Update-WobblyMods.ps1`)

- Skips while Wobbly Life is running (by process name, or because the mod DLL is locked), and checks again right
  before copying, since a build takes a minute.
- Fetches the branch. If there's a new commit (or this PC isn't on it yet), it builds that exact commit in its own copy,
  `%LOCALAPPDATA%\WobblyMods\build` (a git worktree of the repo), so a developer's checkout in `-RepoDir` is never
  switched, and its unpushed or uncommitted changes are never installed. The repo itself is only fast-forwarded (to
  keep this script current) when it's on the branch with no changes of its own.
- Runs the Core and BuildMode tests. **If any fail, nothing is installed** (logged once; it waits for a fixed commit).
  If the tests can't run at all (no suitable .NET), it says so and installs the build anyway.
- Installs `WobblyMods.HouseMenu/Core/BuildMode.Core/Visuals.dll` and the model packs into `BepInEx\plugins\WobblyMods\`,
  writing `installed-commit.txt` there. The version it replaces is kept in `BepInEx\WobblyMods-previous\` (outside
  `plugins`, so it doesn't load); if copying fails half-way, the previous set is put back.
- Moves older hand-installed copies of those DLLs to `BepInEx\plugins-backup-auto\<time>\` (Scout is left alone), only
  after a good build.
- Log: `%LOCALAPPDATA%\WobblyMods\update.log` (the task's "last result" in Task Scheduler is always 0 with the
  headless launcher; the log is the record). Run it by hand any time; `-Force` reinstalls.

## Stopping updates, and going back

- `Update-WobblyMods.ps1 -RepoDir <repo> -Rollback` puts back the version from before the last update and pauses
  updates. Delete `%LOCALAPPDATA%\WobblyMods\pin.txt` to get updates again.
- Any `pin.txt` in that folder (write anything in it) pauses updates, e.g. before a test you don't want to change.

## Game logs are kept

BepInEx replaces `LogOutput.log` every time the game starts. The house menu (0.39.1 and later) also writes each
session's log to `%LOCALAPPDATA%\WobblyMods\game-logs\session-<date>-<time>.log`, keeping the newest 20, so a test's
lines are still there after the game has been started again.

## Shared saves

The mod setting `[Saves] SaveFolder` (in `BepInEx\config\wobblymods.housemenu.cfg`) points both PCs at the same
cloud-synced folder, so saved houses (`WobblyHouse\`) and builds (`WobblyBuilds\`) follow Skylar. Save on one PC, wait
for the cloud to sync, then load on the other. Don't play on both PCs at the same moment with the same slot.

## If the branch changes

The updater follows `ccr-f341f2cb-pr00zz`. If the work moves to `main`, re-run the installer with `-Branch main`.
