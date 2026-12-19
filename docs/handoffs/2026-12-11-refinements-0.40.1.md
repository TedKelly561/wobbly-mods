# 0.40.1: the ROADWS3 review's remaining fixes (Dec 11, ROADWS3 local session)

On Nov 28 Ted asked the ROADWS3 session to "make all refinements that you see need doing". It ran four read-only
reviews, while the cloud PM ran its own and shipped 0.39.1 to 0.40.0. Ted said "push it live" on Dec 11. This is
what the ROADWS3 review found that **0.40.0 doesn't already do**, rebuilt on 0.40.0 (a63fdbb).

Left as the PM wrote them (both reviews found these): safe saves and backups, the 180-degree furniture turn, the
Rewired and reflection caches, shared materials, the dry tunnel, trees inside the glass, Catfish car! in catfish
world, piece size clearing build history, DeployToGame off, and **the updater** (the ROADWS3 version of
Update-WobblyMods.ps1, which builds in its own worktree and refuses commits whose tests fail, stays on branch
`local/refine-1128` at tag `refine-1128-v2` in case it's wanted).

Builds clean; 353 Core + 185 BuildMode tests pass (2 new). **Nothing here has been seen in game.**

## Fixed
- **Loaded houses couldn't be undone, so Reset house couldn't clear them.** Each thing put back now has an undo entry.
- **Paint brush had no undo.** It's now undoable, per player.
- **Reset house stopped at the first undo that failed.** It now carries on and logs the failure
  (`UndoStack.RevertFailed`, tested).
- **One menu item that threw skipped every other player's update for that frame.** Errors are now caught per player
  ("Oops, that didn't work." plus a log line; `SessionManager.ActionFailed`, tested).
- **The press that closes the menu reached the game** (A on "Bubble gun", B on the first page, the LB+RB hold could
  also jump or grab). Her controls now stay paused until that button is let go (at most 3 s).
- **A pause that only half worked went unrecorded,** which left the camera frozen after the menu closed.
  `SetGameplayPaused` now counts any of its three calls working.
- **Costume colour was lost after a respawn** (Take off didn't restore it; a new costume saved the fur as the
  "original").
- **`%OneDrive%` not set on a PC** made saves go to a folder literally named `%OneDrive%` inside the game folder.
  It's now treated as "can't be used" and logged.
- `ModelSize` clamped to 0.5 to 6.

## Aquarium
- **Gathered fish swam out through the glass:** the gathering clamps the loop's middle, not the loop. Open-ocean fish
  went up to 6 m out near a tank end; river redtails passed through the river glass. Now each side is clamped by the
  loop's own size.
- **Ripple lights (range 15.2 m since 0.38.1) lit the storey below through its floor** (F4's ripples brightened the
  dark F3). The range is back to FH + 2, with the intensity raised so the floor is as bright as 0.38.1.
  `RippleStrength = 0` now makes no ripple lights.
- About 1 wall-tank fish in 7 looped through the end walls. Fixed, with the random draws kept in order so the rest of
  each tank is unchanged.
- **Fish were measured after a random turn,** so many came out up to 1.3 times too big. They're now measured unturned.
- **Bounce pad:** a second player stepping on cut short the first one's throw. Each player now gets their own.
- The 10 cm see-through slit over both tunnel doorways is closed.

## Game logs are kept
- BepInEx replaces `LogOutput.log` on every launch (that's how the first aquarium's missing-fish lines were lost).
  The house menu now also writes each session's log to `%LOCALAPPDATA%\WobblyMods\game-logs\` (newest 20). The
  "loaded." line says where.

## Please check (ROADWS3)
1. The log says "Wobbly House Menu 0.40.1 loaded. This session's log is also kept in ...", and a `session-*.log`
   appears there.
2. Load a house, then Reset house: is everything removed?
3. Paint something, then Undo: is the paint gone?
4. Close the menu with A on "Bubble gun": does she jump?
5. Big aquarium: when a tank is fed, does any fish leave the glass? Is F3 still dark? Are the F1, F2 and F4 ripples as
   strong as before? Two players on a bounce pad together: do both go up?
