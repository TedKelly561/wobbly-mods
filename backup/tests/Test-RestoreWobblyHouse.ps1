<#
  Rehearsal of Restore-WobblyHouse.ps1 on made-up saves in a scratch folder. Touches nothing real.
  Run:  pwsh -File backup/tests/Test-RestoreWobblyHouse.ps1     (exit code 0 = all passed)
#>
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$backup = Join-Path (Split-Path $here -Parent) "Backup-WobblyHouse.ps1"
$restore = Join-Path (Split-Path $here -Parent) "Restore-WobblyHouse.ps1"
$work = Join-Path ([IO.Path]::GetTempPath()) ("wobbly-restore-test-" + [guid]::NewGuid().ToString("N").Substring(0, 8))
$script:fails = 0
function Check([bool]$ok, [string]$what) { if ($ok) { Write-Host "  PASS  $what" } else { Write-Host "  FAIL  $what"; $script:fails++ } }
function Run-Restore { param([string[]]$More = @()) $o = & pwsh -NoProfile -File $restore -SaveRoot $root -Dest $dest @More 2>&1 | Out-String; $script:code = $LASTEXITCODE; $o }
function Snap { Start-Sleep -Seconds 1; & pwsh -NoProfile -File $backup -SaveRoot $root -Dest $dest *>&1 | Out-Null }
function Set-House([string]$tag) {
    $s = Join-Path $root "Save"; New-Item -ItemType Directory -Path (Join-Path $s "slots") -Force | Out-Null
    Set-Content (Join-Path $s "house1.json") "house $tag"; Set-Content (Join-Path $s "slots/copy2.json") "slot $tag"
}
function Current { (Get-Content (Join-Path $root "Save/house1.json")) }
function Snaps { @(Get-ChildItem $dest -Directory | Where-Object { $_.Name -match '^\d{8}-\d{6}$' } | Sort-Object Name) }

try {
    $root = Join-Path $work "LocalLow"; $dest = Join-Path $work "backups"
    New-Item -ItemType Directory -Path $root | Out-Null
    Set-House "A"; Snap; Set-House "B"; Snap; Set-House "C"; Snap
    $s = Snaps; Check ($s.Count -eq 3) "three snapshots made (A, B, C)"
    Set-House "UNSAVED-NEW-STUFF"   # the house as it is right now, never backed up

    Write-Host "1. Preview changes nothing"
    $out = Run-Restore; Check ($out -match "PREVIEW ONLY") "says preview"; Check ((Current) -eq "house UNSAVED-NEW-STUFF") "save untouched"
    Check (-not (Test-Path (Join-Path $dest "restore.log"))) "no log written in preview"

    Write-Host "2. Newest snapshot damaged -> uses the next intact one, saves current house first"
    Set-Content (Join-Path $s[2].FullName "Save/house1.json") "garbage"
    $out = Run-Restore @("-Restore", "-Yes"); 
    Check ($script:code -eq 0) "exit 0"; Check ($out -match "SKIP - files do not match") "newest flagged damaged"
    Check ((Current) -eq "house B") "save is now snapshot B"
    $safe = @(Get-ChildItem $dest -Directory -Filter "before-restore-*")
    Check ($safe.Count -eq 1) "one before-restore folder"
    Check ((Get-Content (Join-Path $safe[0].FullName "Save/house1.json")) -eq "house UNSAVED-NEW-STUFF") "before-restore holds the house as it was"
    Check (-not (Test-Path (Join-Path $root "Save.restoring")) -and @(Get-ChildItem $root -Directory -Filter "Save.replaced*").Count -eq 0) "no leftovers in the game folder"
    Check (Test-Path (Join-Path $dest "restore.log")) "restore.log written"

    Write-Host "3. Asking for the damaged snapshot by name is refused"
    Set-House "NOW"
    $out = Run-Restore @("-Restore", "-Yes", "-Snapshot", $s[2].Name); 
    Check ($script:code -eq 1 -and $out -match "cannot be used") "refused"; Check ((Current) -eq "house NOW") "save untouched"

    Write-Host "4. Game running -> refused"
    $p = Start-Process sleep -ArgumentList 30 -PassThru
    try {
        $out = Run-Restore @("-Restore", "-Yes", "-GameProcessName", "sleep"); 
        Check ($script:code -eq 1 -and $out -match "is running") "refused while running"; Check ((Current) -eq "house NOW") "save untouched"
    } finally { Stop-Process -Id $p.Id -Force }

    Write-Host "5. Snapshot with a log file in it is skipped"
    Set-Content (Join-Path $s[1].FullName "Player.log") "ticket"
    Set-Content (Join-Path $s[0].FullName "Save/house1.json") "tampered"
    $out = Run-Restore @("-Restore", "-Yes"); 
    Check ($script:code -eq 1 -and $out -match "holds a .log file" -and $out -match "No intact snapshot") "all bad -> refuses, says why"
    Check ((Current) -eq "house NOW") "save untouched"
    Remove-Item (Join-Path $s[1].FullName "Player.log")
    Set-Content (Join-Path $s[0].FullName "Save/house1.json") "house A"

    Write-Host "6. Named snapshot A, with no current save at all"
    Remove-Item (Join-Path $root "Save") -Recurse -Force
    $out = Run-Restore @("-Restore", "-Yes", "-Snapshot", $s[0].Name); 
    Check ($script:code -eq 0 -and (Current) -eq "house A") "restored A into an empty spot"
    Check ((Test-Path (Join-Path $root "Save/slots/copy2.json"))) "sub-folders restored"

    Write-Host "7. Typing no -> nothing happens"
    Set-House "KEEP"
    $out = "no" | & pwsh -NoProfile -File $restore -SaveRoot $root -Dest $dest -Restore 2>&1 | Out-String
    Check ($LASTEXITCODE -eq 1 -and (Current) -eq "house KEEP") "answer other than YES stops it"

    Write-Host "8. Final rename briefly denied (scanner holds the new folder) -> retried, then works"
    Set-House "BEFORE8"
    $out = Run-Restore @("-Restore", "-Yes", "-Snapshot", $s[0].Name, "-FailStagingRenameForTest", "2", "-RetryWaitSeconds", "0")
    Check ($script:code -eq 0 -and (Current) -eq "house A") "restored after 2 denied tries"
    Check ($out -match "try 1 of 5" -and $out -match "try 2 of 5") "said it was trying again"

    Write-Host "9. Final rename denied every time -> swap undone, current house untouched, no leftovers"
    Set-House "BEFORE9"
    $out = Run-Restore @("-Restore", "-Yes", "-Snapshot", $s[0].Name, "-FailStagingRenameForTest", "99", "-RetryWaitSeconds", "0")
    Check ($script:code -eq 1 -and $out -match "swap failed and was undone") "stopped with a clear message"
    Check ((Current) -eq "house BEFORE9" -and (Test-Path (Join-Path $root "Save/slots/copy2.json"))) "current house back in place"
    Check (-not (Test-Path (Join-Path $root "Save.restoring")) -and @(Get-ChildItem $root -Directory -Filter "Save.replaced*").Count -eq 0) "no leftovers in the game folder"
    $out = Run-Restore @("-Restore", "-Yes", "-Snapshot", $s[0].Name, "-RetryWaitSeconds", "0")
    Check ($script:code -eq 0 -and (Current) -eq "house A") "running again works"
} finally {
    if (Test-Path $work) { Remove-Item $work -Recurse -Force }
}
if ($script:fails) { Write-Host "$script:fails check(s) FAILED"; exit 1 } else { Write-Host "All checks passed."; exit 0 }
