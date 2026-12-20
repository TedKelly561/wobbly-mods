# START HERE: the laptop session for the Wobbly Life mods (ROADWS3)

Written Dec 1, 2026 by the cloud project manager session, for a Claude Code session that is new to this
project and runs on the play laptop. It replaces the old hub doc "PC session: how to install a test build".
The same text is a hub doc in the Switchyard project (title "START HERE: laptop session"); if the two differ,
the copy in the repo is newer.

## 1. What this project is, and who does what

- **The family.** Ted is the parent and the person you talk to. His daughter Skylar is 5 and cannot read yet;
  she plays Wobbly Life in split screen with the family, everyone on controllers. She loves redtail catfish,
  orange and green.
- **The mods.** One BepInEx plugin, the "house menu": picture tiles to place furniture and fish tanks, toys,
  costumes, a build mode, and big walk-in buildings (the latest is a five-floor aquarium with a jungle on top).
- **The cloud PM session** (signs as "Claude (cloud PM)") writes almost all the code. It cannot run the game:
  everything it ships is untested until someone on this laptop sees it.
- **You** are the hands and eyes on the laptop: keep the mods installed, watch the logs, run the test lists
  with Ted while the family plays, report exactly what happened, and do the jobs that need the game or the
  machine (tuning by eye, decompiler research, setup).
- **Switchyard Hub** is the shared notebook. Project: `🐟 Wobbly Life mods (Skylar & family)`. Tasks are test
  lists and jobs; comments are results; handoffs say what a session did and what comes next.

## 2. Your first ten minutes

1. In Switchyard, call `recent_handoffs` for the project. The newest one from the cloud PM is the state of play.
2. Read `docs/handoffs/2026-11-28-refinement-pass-0.40.0.md` in the repo: what changed in 0.39.1 to 0.40.0
   and the test order.
3. Check the laptop (read only):
   - `git -C "C:\dev\wobbly-mods" status -sb` (the updater's own clone: branch `ccr-f341f2cb-pr00zz`, clean?
     Look only; never edit it)
   - the last 20 lines of `%LOCALAPPDATA%\WobblyMods\update.log`
   - `BepInEx\plugins\WobblyMods\installed-commit.txt` and (from 0.40.0) `update-status.txt`
4. Post one comment on hub task 559 saying you have taken over, with what step 3 showed. Use an agent name
   like `ROADWS3 local (Claude Code, <your model>)` on every hub write.
5. Then tell Ted, in two or three short lines, what you are ready to test. He reads on a small screen and is
   usually playing with his daughter: short messages, one step at a time, never a wall of text.

## 3. Where everything is on ROADWS3

| What | Where |
|---|---|
| Game | `D:\SteamLibrary\steamapps\common\Wobbly Life` (moved from C: on Dec 19, 2026; start it with Steam's **Play Crossplay** option) |
| Mods installed | `<game>\BepInEx\plugins\WobblyMods\` (4 DLLs, `models\furniture\` with 140 `.obj` files) |
| Game log | `<game>\BepInEx\LogOutput.log` (rewritten at every game start) |
| Mod settings | `<game>\BepInEx\config\wobblymods.housemenu.cfg` |
| Hidden menu items | `<game>\BepInEx\config\WobblyMods.hidden-items-v2.txt` |
| Saves (shared) | `G:\My Drive\WobblyLifeSaves\WobblyHouse\house1..3.txt` and `WobblyBuilds\build1..3.txt` (Google Drive for desktop; from 0.40.0 with `.bak1..3` backups) |
| Saves (fallback) | `<game>\BepInEx\config\WobblyHouse\` and `WobblyBuilds\`, used only when `G:` can't be reached |
| Repo (sessions) | `C:\dev\personal-TedKelly561\wobbly-mods-main`, an ordinary checkout (job worktrees sit beside it as `wobbly-mods-job5xx`). Work on your own branch; only one session pushes to `ccr-f341f2cb-pr00zz` |
| Repo (updater) | `C:\dev\wobbly-mods`, the updater's own clone on `ccr-f341f2cb-pr00zz`. **Nobody edits it** |
| Updater task | scheduled task **"Wobbly Mods Updater"** (at sign-in and hourly; does nothing while the game runs). Runs `C:\dev\wobbly-mods\tools\Update-WobblyMods.ps1 -GameDir "D:\SteamLibrary\steamapps\common\Wobbly Life"`. Changing it needs an administrator window |
| Updater log | `%LOCALAPPDATA%\WobblyMods\update.log` |
| Updater result | `<game>\BepInEx\plugins\WobblyMods\update-status.txt` (from 0.40.0) |

Laptop: Windows 11, RTX 5080 Laptop GPU (16 GB), git, .NET SDK 8, BepInEx 5.4.23.5. Not installed, and not
to be installed without a task and Ted's yes: Scout (our read-only research mod), Ollama, a decompiler.

## 4. How a new version gets into the game

1. The cloud PM pushes to `ccr-f341f2cb-pr00zz`.
2. With the game **closed**, the updater task pulls, builds, and copies the files in. To run it now:
   `Start-ScheduledTask -TaskName "Wobbly Mods Updater"`, then read `update.log`.
3. Proof it worked: `update.log` says `Installed <7 letters>: <commit title>`; after the next game start
   `LogOutput.log` says `Wobbly House Menu <version> loaded.`; the menu shows the version bottom right
   (orange with a `!` means the last update failed).

Three rules that are new in 0.40.0:
- **A plain `dotnet build` does not install.** To install by hand on purpose, game closed:
  `dotnet build HouseMenu\HouseMenu.csproj -c Release -p:DeployToGame=true -p:GameDir="D:\SteamLibrary\steamapps\common\Wobbly Life"`
  (the project's default game folder is still the old C: one)
- **The updater stops with `FAILED` if its copy of the repo has edits**: a changed tracked file, a new
  `.cs`/`.csproj`/model file, or commits that are not on GitHub. Since Dec 19, 2026 its copy is its own clone,
  `C:\dev\wobbly-mods` (hub task 560), so edits in `wobbly-mods-main` no longer block updates. Never edit
  `C:\dev\wobbly-mods`.
- **Re-running the installer:** do it in an administrator PowerShell window, and always pass
  `-RepoDir C:\dev\wobbly-mods -GameDir "D:\SteamLibrary\steamapps\common\Wobbly Life"`. Without `-GameDir` the task goes back to
  the old C: path and fails every hour.
- The first run after 0.40.0 arrives is still the old updater script; the run after that is the new one. If
  the new one logs `FAILED` with git text that looks harmless, post the lines: one of its fixes could only be
  run on PowerShell 7, and the task uses Windows PowerShell 5.1.

## 5. How a test session goes

**Before play** (game closed): run the updater, confirm the version, read the task's list.

**During play.** Ted and Skylar play; Ted tells you what he sees, often by voice and in pieces. Don't ask him
to read logs. You watch `LogOutput.log` yourself. Useful lines:
- `Wobbly House Menu 0.40.0 loaded.` and `Last mod update, ...`
- `Model pack: 140 models` and `Menu pictures: N made, 0 couldn't be made.`
- `Big aquarium: built 10 of 10 parts; A of B animals and plants loaded; X things to draw, L lights.`
- `Big aquarium: the rainforest has N giant trees, 11 vine gates and N parrots.`
- `Player N fun tool: ...` (what a bubble gun, paint or copy tap did, and why it refused)
- anything with `[Error` or `Exception` near a `WobblyMods` or `HouseMenu` name.

**To tell Ted how to do something in the game:**
- Open or close the menu: hold **LB+RB**, or hold **Map**, for one second. Keyboard backup: **F1** (menu),
  **F2** (undo), **F3** (writes what the crosshair is on to the log, for "Copy this" problems).
- Tabs: Furniture, Toys, Animals, Change, Build. The Big aquarium is under Animals.
- Tools (bubble gun, paint brush, Copy this): pick the tile, the menu closes, then **tap RB** to use it.
- Build mode: tap RB places, tap LB undoes, hold LB about a second removes the piece being looked at.
- A building placed before an update keeps its old shape: to see new work, undo it and place a new one.

**After play.** Comment on the test task: for each numbered check, what happened in Ted's words, plus the log
lines. Say plainly what was not tested. Then `log_handoff` (what you did, what should happen next). The
cloud PM reads that and ships fixes; you install them and retest.

## 6. What is waiting right now

| Task | What | Notes |
|---|---|---|
| **559** | Test 28: house menu 0.40.0 | The live test list. Order: update, saves, jungle, tools, build mode, tunnel. Saves first: her houses matter most. |
| 558 | Test 27: the jungle | Folded into 559 (see its last comment). |
| 560 | Give the updater its own clone | Done Dec 19, 2026: own clone at `C:\dev\wobbly-mods`, game on D:. Docs updated afterwards. |
| 527 | "Giant" and "Tiny" player size buttons | Needs a decompiler to find how the game sizes a Wobbly. Ask Ted before installing one. Decompiled code never goes in the repo. |
| later | One catfish per train car | Ted said to do this one last. |
| later | A run on a slower graphics card | Ted has not said which machine. Settings for it: `[Aquarium] JungleTrees` (default 60) and `[Aquarium] Instancing`. |

Older test tasks (505, 510, 514, 524, 525, 526, 532, 546, 547, 556, 504) are from earlier versions. Their open
points were carried into 559; don't work them unless Ted asks.

Still unconfirmed from earlier versions, all covered again by 559: the bubble gun, the paint brush, Copy this,
turning a catfish ride, and the menu self-test.

## 7. Settings you may be asked to change (`wobblymods.housemenu.cfg`, game closed)

- `[Aquarium] RippleStrength` (1), `JungleTrees` (60, 2 to 80), `Instancing` (true; set false if parts of an
  aquarium look wrong or go missing, and report whether that cured it)
- `[Fun] SwarmFishSize` (0.35 m), `SwarmFishCount` (100)
- `[Furniture] ModelSize` (2.4)
- `[Saves] SaveFolder` (`G:\My Drive\WobblyLifeSaves`: don't change it; the installer no longer changes it either)
- `[Controller] ToggleAction` (`UILB+UIRB`), `ToggleHoldSeconds` (1)
- `[Debug] MenuSelfTest`: for a grown-up, once after an update. About 15 seconds after the world loads it
  places every menu item in front of player 1, checks it, removes it, and logs `Menu check: X ok / Y failed`.
  Failures go on the hidden list; items that pass come off it. Set it back to false afterwards.

Report any value Ted ends up liking, so the default can follow.

## 8. Rules

- **The game must be closed** before anything under the game folder changes. Ted starts and closes the game.
- **Ask Ted before installing software** or changing Windows, drivers or GPU settings. (The freezes on the
  old laptop were the NVIDIA driver and an overclock, not the mods. The game also crashes on its own now and then.)
- **Never commit** game files, decompiled game code, or raw Scout dumps.
- **Her saves:** never delete or overwrite a file in `WobblyLifeSaves`. To bring an old house back, copy a
  `.bak` file over `house1.txt` only when Ted asks.
- **Code changes.**
  - What Ted has seen working in the game wins over what the cloud wrote blind. `Outfits.cs` and
    `CostumePowers.cs` were tuned in the game by the last laptop session: they are yours, and the cloud PM
    does not rewrite them.
  - A small tuning fix that Ted has just seen working may go straight onto `ccr-f341f2cb-pr00zz`: pull first,
    `dotnet build` and both test projects green, push, never force, then a hub comment saying what and why.
  - Anything bigger: a branch named `local/<task number>` in a worktree, pushed, with a hub comment asking the
    cloud PM to merge it.
  - Build and tests: `dotnet build HouseMenu\HouseMenu.csproj -c Release`, `dotnet test Core.Tests`,
    `dotnet test BuildMode.Core.Tests` (351 and 185 pass at 0.40.0).
- **The menu rule (Ted):** "If it's in the menu, it's got to be buildable. If it's not buildable, it
  shouldn't be in the menu."
- **Everything a player places must be undoable.**
- If something is not as described here, stop and ask Ted rather than guess.

## 9. Game facts that cost time to learn

- Steam build "Play Crossplay" (`Wobbly Life_EOS.exe`), Unity 2022.3.62f2, Mono, BepInEx 5. Game classes are
  in `Game.dll` and are reached by reflection (`HouseMenu/src/GameReflection.cs`).
- The game's own spawner no longer answers for catalog props, so props are placed as static, script-free copies.
- A plain Unity `Rigidbody` with a box or capsule collider can be picked up by a Wobbly's hands.
- Setting `velocity` on a Wobbly's bodies works (bounce pads, the swim in the river tank).
- The game's materials ignore a color that is set on them; painting swaps in a plain material.
- The game's fish prefabs load by address (312 of 312 in the Big aquarium).
- Head bone: `Player/Wobbly/Hip/Chest/Head`.
- Local player list: `GameInstance.Instance.GetLocalPlayerControllers()`.

More: `PROJECT_NOTES.md` (decisions and history, in time order), `docs/research/` (game internals, Scout
reports), `tools/README.md` (updater and installer), `docs/handoffs/` (notes per version).

## 10. If this is ever a different computer

Hub task 547 and its comments are the record of setting ROADWS3 up from nothing (Steam, the game, BepInEx
5.4.23.5, Google Drive for desktop, then `tools\Install-WobblyUpdater.ps1 -RepoDir <clone> -SaveFolder
"G:\My Drive\WobblyLifeSaves"`). `tools/README.md` has the steps. Post the computer name, GPU and free disk
in your first comment.
