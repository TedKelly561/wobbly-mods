# Putting Skylar's house back from a backup

The backup task (Backup-WobblyHouse.ps1) keeps snapshots in `C:\dev\wobbly-save-backups\auto`.
`Restore-WobblyHouse.ps1` puts one back. It never deletes anything it hasn't first copied aside and checked.

## Steps (PowerShell, game CLOSED)
1. `cd` to the folder that holds the script (the reviewed `main` checkout, `backup\`).
2. Look first, changes nothing:
   `.\Restore-WobblyHouse.ps1`
   It lists snapshots (OK or SKIP + reason) and says which one it would use.
3. Do it:
   `.\Restore-WobblyHouse.ps1 -Restore`
   Type `YES` when asked. To pick a specific snapshot add `-Snapshot 20261226-203247`.
4. Start the game and look at the house.

## What it protects against
- Game running: refuses.
- Newest snapshot damaged or half-copied: skipped, next intact one used (says so).
- Current house is copied to `...\auto\before-restore-<time>\` and checked BEFORE anything is overwritten. If that copy fails, it stops.
- New Save is staged, checked, then swapped in. If Windows says "access denied" on a rename (a scanner or indexer holding the new folder), each rename is tried up to 5 times, 2 seconds apart; if every try fails the swap is undone and the current house stays as it was.
- Logs (Steam tickets) are never restored; a snapshot containing one is refused.

## Undo
The house as it was before is in `before-restore-<time>`. To go back, copy its `Save` folder over the game's `Save` folder (game closed), or point `-SaveRoot` at a scratch copy first.

## Rehearse on a copy (recommended before the first real use)
Copy a real backup folder and a copy of the game's `Save` into scratch folders, then:
`.\Restore-WobblyHouse.ps1 -SaveRoot C:\scratch\LocalLow -Dest C:\scratch\auto -Restore`

## Cloud test
`pwsh -File backup/tests/Test-RestoreWobblyHouse.ps1` (made-up saves; 26 checks, includes the denied-rename retry and undo).
Run on Windows too (RoadWS, PowerShell 7), against scratch copies only, never the real game folder: this test passed all its checks, and 20 restores in a row matched all 57 files by SHA-256 (one first rename was denied once and the retry cleared it; nothing was left over).
