<#
.SYNOPSIS
  Put back an earlier installed version of the mods (one of the last 3 the updater kept).

.DESCRIPTION
  Run it yourself, with Wobbly Life closed, in a normal PowerShell window:
      powershell -ExecutionPolicy Bypass -File "$env:LOCALAPPDATA\WobblyMods\updater\Restore-WobblyMods.ps1"
  Without -Name it lists the kept versions and asks which one. It replaces the four mod DLLs and the models
  folder in BepInEx\plugins\WobblyMods\ with the kept copy, keeps the version it replaces (so this can be undone
  the same way), and sets approved-commit.txt to the restored commit, so the hourly updater leaves it alone
  until a newer version is approved.

.PARAMETER Name
  The kept version's folder name in BepInEx\WobblyMods-history\ (as listed). Without it, you are asked.
#>
[CmdletBinding()]
param(
    [string]$GameDir = "",
    [string]$Name = ""
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "WobblyUpdater.Common.ps1")

try {
    if (Test-GameRunning) { throw "Close Wobbly Life first." }
    if (-not $GameDir) { $GameDir = Find-GameDir }
    if (-not $GameDir) { throw "Wobbly Life folder not found. Pass -GameDir." }
    $game = Get-GamePaths $GameDir
    $script:StatusFile = $game.Status
    if (-not (Test-Path -LiteralPath $game.History)) { throw "No kept versions in $($game.History)." }
    $kept = @(Get-ChildItem -LiteralPath $game.History -Directory | Sort-Object Name -Descending)
    if ($kept.Count -eq 0) { throw "No kept versions in $($game.History)." }

    if (-not $Name) {
        Write-Host "Kept versions (newest first):"
        for ($i = 0; $i -lt $kept.Count; $i++) {
            $c = Read-OneLine (Join-Path $kept[$i].FullName "installed-commit.txt")
            Write-Host ("  {0}. {1}   commit {2}" -f ($i + 1), $kept[$i].Name, $(if ($c) { $c.Substring(0, [Math]::Min(7, $c.Length)) } else { "unknown" }))
        }
        $pick = "" + (Read-Host "Which one? Type its number")
        $n = 0
        if (-not [int]::TryParse($pick.Trim(), [ref]$n) -or $n -lt 1 -or $n -gt $kept.Count) { Write-Host "Nothing restored."; exit 1 }
        $from = $kept[$n - 1]
    } else {
        $from = $kept | Where-Object { $_.Name -eq $Name } | Select-Object -First 1
        if (-not $from) { throw "No kept version named '$Name' in $($game.History)." }
    }
    if (-not (Test-Inside $from.FullName $game.History)) { throw "Unexpected folder $($from.FullName)." }
    foreach ($dll in $script:ModDllNames) {
        if (-not (Test-Path -LiteralPath (Join-Path $from.FullName $dll))) { throw "$($from.Name) has no $dll, so it can't be restored as a whole set." }
    }
    $restoredCommit = Read-OneLine (Join-Path $from.FullName "installed-commit.txt")

    # Keep what is there now, the same way the updater does.
    $installed = Read-OneLine $game.Stamp
    $label = "none"
    if (Test-CommitId $installed) { $label = $installed.Substring(0, 7) }
    $snapshot = Join-Path $game.History ("{0:yyyyMMdd-HHmmss}-{1}-before-restore" -f (Get-Date), $label)
    if (Test-Path -LiteralPath $game.Target) { Copy-Item -LiteralPath $game.Target -Destination $snapshot -Recurse -Force }

    foreach ($dll in $script:ModDllNames) {
        Copy-Item -LiteralPath (Join-Path $from.FullName $dll) -Destination (Join-Path $game.Target $dll) -Force
    }
    $modelsTo = Join-Path $game.Target "models"
    $modelsFrom = Join-Path $from.FullName "models"
    if (Test-Path -LiteralPath $modelsFrom) {
        if (Test-Path -LiteralPath $modelsTo) { Remove-Item -LiteralPath $modelsTo -Recurse -Force }
        Copy-Item -LiteralPath $modelsFrom -Destination $modelsTo -Recurse -Force
    }

    if (Test-CommitId $restoredCommit) {
        Set-Content -LiteralPath $game.Stamp -Value $restoredCommit -Encoding ASCII
        Set-Content -LiteralPath $script:ApprovedFile -Value $restoredCommit -Encoding ASCII
    } else {
        # Unknown version: clear both, so the updater waits for a new approval instead of reinstalling.
        if (Test-Path -LiteralPath $game.Stamp) { Remove-Item -LiteralPath $game.Stamp -Force }
        if (Test-Path -LiteralPath $script:ApprovedFile) { Remove-Item -LiteralPath $script:ApprovedFile -Force }
    }
    $msg = "restored {0} from {1} (the version before is kept in {2})" -f $(if ($restoredCommit) { $restoredCommit.Substring(0, 7) } else { "an unknown version" }), $from.Name, (Split-Path $snapshot -Leaf)
    Write-Log ("Restore: " + $msg)
    try { Add-Content -LiteralPath $script:HistoryFile -Value ("=== {0:yyyy-MM-dd HH:mm:ss}  {1}" -f (Get-Date), $msg) } catch { }
    Write-Status $msg
    Write-Host "Done. The updater keeps this version until you approve a newer one."
    exit 0
}
catch {
    Write-Host ("Restore failed: " + $_.Exception.Message) -ForegroundColor Red
    exit 1
}
