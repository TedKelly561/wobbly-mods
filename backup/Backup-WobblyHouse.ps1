<#
.SYNOPSIS
  Keeps dated copies of Wobbly Life's own save (Skylar's house, her slots, settings).

.DESCRIPTION
  Copies ONLY the game's "Save" folder (LocalLow\RubberBandGames\Wobbly Life\Save). It never reads or copies
  Player.log or Player-prev.log, because those hold Steam sign-in tickets. A finished snapshot is checked
  and refused if it contains any .log file or anything outside the save.

  A snapshot is made only when something changed since the last one. It is copied to a temporary folder,
  checked file by file (SHA256) against the original, and only then renamed to its final name, so a
  half-copied snapshot never looks real. If the game is writing while we copy, it tries again.

  Keeps: the newest 24 snapshots, plus the newest one of each day for 30 days. Only folders named
  yyyyMMdd-HHmmss inside -Dest are ever removed. Nothing in the game's folder is ever changed.

  Try without changing anything:  .\Backup-WobblyHouse.ps1 -WhatIf
.PARAMETER SaveRoot  The game's LocalLow folder (not the Save folder inside it).
.PARAMETER Dest      Where snapshots go.
.PARAMETER MirrorTo  Optional second place (another drive or a synced folder). Gets the same finished snapshot.
#>
[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [string]$SaveRoot = (Join-Path $env:USERPROFILE "AppData\LocalLow\RubberBandGames\Wobbly Life"),
    [string]$Dest = "C:\dev\wobbly-save-backups\auto",
    [string]$MirrorTo = "",
    [int]$KeepNewest = 24,
    [int]$KeepDays = 30
)
$ErrorActionPreference = "Stop"
$namePattern = '^\d{8}-\d{6}$'
$source = Join-Path $SaveRoot "Save"
$logFile = Join-Path $Dest "backup.log"

function Write-Log([string]$msg) {
    $line = "{0:yyyy-MM-dd HH:mm:ss}  {1}" -f (Get-Date), $msg
    Write-Host $line
    if (-not $WhatIfPreference -and (Test-Path -LiteralPath $Dest)) { Add-Content -LiteralPath $logFile -Value $line }
}

# Read a file even while the game has it open.
function Get-ShareHash([string]$path) {
    $fs = [System.IO.File]::Open($path, 'Open', 'Read', 'ReadWrite,Delete')
    try { $sha = [System.Security.Cryptography.SHA256]::Create(); ([BitConverter]::ToString($sha.ComputeHash($fs))).Replace("-", "") }
    finally { $fs.Dispose() }
}
function Copy-ShareFile([string]$from, [string]$to) {
    $in = [System.IO.File]::Open($from, 'Open', 'Read', 'ReadWrite,Delete')
    try {
        $out = [System.IO.File]::Create($to)
        try { $in.CopyTo($out) } finally { $out.Dispose() }
    } finally { $in.Dispose() }
}
# One line per file: "<hash>  <relative path>", sorted, so two manifests can be compared as text.
function Get-Manifest([string]$root) {
    $rootFull = (Get-Item -LiteralPath $root).FullName.TrimEnd('\')
    Get-ChildItem -LiteralPath $root -Recurse -File -Force | Sort-Object FullName | ForEach-Object {
        "{0}  {1}" -f (Get-ShareHash $_.FullName), $_.FullName.Substring($rootFull.Length + 1)
    }
}

if (-not (Test-Path -LiteralPath $source)) { throw "No game save found at $source. Nothing was changed." }
$srcFiles = @(Get-ChildItem -LiteralPath $source -Recurse -File -Force)
if ($srcFiles.Count -eq 0) { throw "The save folder is empty ($source). Not backing up an empty save." }

if (-not $WhatIfPreference) { New-Item -ItemType Directory -Path $Dest -Force | Out-Null }

# Newest finished snapshot, to see whether anything changed.
$snaps = @()
if (Test-Path -LiteralPath $Dest) { $snaps = @(Get-ChildItem -LiteralPath $Dest -Directory | Where-Object { $_.Name -match $namePattern } | Sort-Object Name) }
$last = $snaps | Select-Object -Last 1

$made = $null
for ($try = 1; $try -le 3 -and -not $made; $try++) {
    $tmp = $null
    try {
        $before = @(Get-Manifest $source)
        if ($last) {
            $lastManifest = Join-Path $last.FullName "SHA256.txt"
            if ((Test-Path -LiteralPath $lastManifest) -and ((@(Get-Content -LiteralPath $lastManifest) -join "`n") -eq ($before -join "`n"))) {
                # Same as the last snapshot's list. Also make sure that snapshot is still intact on disk.
                $lastSave = Join-Path $last.FullName "Save"
                $intact = $false
                try { $intact = (Test-Path -LiteralPath $lastSave) -and ((@(Get-Manifest $lastSave) -join "`n") -eq ($before -join "`n")) } catch { $intact = $false }
                if ($intact) {
                    Write-Log "No change since $($last.Name). No new snapshot."
                    $made = $last.FullName
                    break
                }
                Write-Log "The newest snapshot $($last.Name) is damaged or incomplete. Making a fresh one."
            }
        }
        $stamp = Get-Date -Format "yyyyMMdd-HHmmss"
        $tmp = Join-Path $Dest ".tmp-$stamp"
        $final = Join-Path $Dest $stamp
        if (-not $PSCmdlet.ShouldProcess($final, "Copy $($srcFiles.Count) save files")) { $made = "whatif"; break }
        if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Recurse -Force }
        New-Item -ItemType Directory -Path (Join-Path $tmp "Save") -Force | Out-Null
        $rootFull = (Get-Item -LiteralPath $source).FullName.TrimEnd('\')
        foreach ($f in (Get-ChildItem -LiteralPath $source -Recurse -File -Force)) {
            $rel = $f.FullName.Substring($rootFull.Length + 1)
            $to = Join-Path (Join-Path $tmp "Save") $rel
            New-Item -ItemType Directory -Path (Split-Path $to) -Force | Out-Null
            Copy-ShareFile $f.FullName $to
        }
        $copied = @(Get-Manifest (Join-Path $tmp "Save"))
        $after = @(Get-Manifest $source)
        if (($copied -join "`n") -ne ($before -join "`n") -or ($after -join "`n") -ne ($before -join "`n")) {
            Write-Log "The save changed while copying (try $try of 3). Trying again in 10 seconds."
            Remove-Item -LiteralPath $tmp -Recurse -Force
            Start-Sleep -Seconds 10
            continue
        }
        # Privacy guard: nothing but the save may be in a snapshot.
        $bad = @(Get-ChildItem -LiteralPath $tmp -Recurse -File -Force | Where-Object { $_.Extension -eq ".log" })
        if ($bad.Count) { Remove-Item -LiteralPath $tmp -Recurse -Force; throw "Refused: a log file was in the snapshot ($($bad[0].Name)). Nothing was kept." }
        Set-Content -LiteralPath (Join-Path $tmp "SHA256.txt") -Value $before
        Rename-Item -LiteralPath $tmp -NewName $stamp
        Write-Log "Snapshot $stamp saved: $($srcFiles.Count) files, checked against the original."
        $made = $final
    }
    catch {
        if ($_.Exception.Message -like 'Refused:*') { throw }
        Write-Log "Copy problem (try $try of 3): $($_.Exception.Message)"
        if ($tmp -and (Test-Path -LiteralPath $tmp)) { Remove-Item -LiteralPath $tmp -Recurse -Force }
        Start-Sleep -Seconds 10
    }
}
if (-not $made) { Write-Log "FAILED: could not get a clean copy after 3 tries (see lines above). No snapshot made."; exit 2 }
if ($made -eq "whatif") { return }

# Second copy (optional).
if ($MirrorTo -and (Test-Path -LiteralPath $made) -and $PSCmdlet.ShouldProcess($MirrorTo, "Copy snapshot to the second place")) {
    try {
        $name = Split-Path $made -Leaf
        $mDest = Join-Path $MirrorTo $name
        if (-not (Test-Path -LiteralPath $mDest)) {
            New-Item -ItemType Directory -Path $MirrorTo -Force | Out-Null
            if (Test-Path -LiteralPath "$mDest.partial") { Remove-Item -LiteralPath "$mDest.partial" -Recurse -Force }
            Copy-Item -LiteralPath $made -Destination "$mDest.partial" -Recurse
            Rename-Item -LiteralPath "$mDest.partial" -NewName $name
            Write-Log "Mirror copy made at $mDest"
        }
    } catch { Write-Log "Mirror copy FAILED (the main copy is fine): $($_.Exception.Message)" }
}

# Keep the newest N, plus the newest of each day for KeepDays. Only yyyyMMdd-HHmmss folders directly inside $Dest.
function Invoke-Prune([string]$root, $Cmdlet) {
    $all = @(Get-ChildItem -LiteralPath $root -Directory | Where-Object { $_.Name -match $namePattern } | Sort-Object Name -Descending)
    $keep = @{}
    $all | Select-Object -First $KeepNewest | ForEach-Object { $keep[$_.Name] = 1 }
    $cut = (Get-Date).AddDays(-$KeepDays).ToString("yyyyMMdd")
    $seenDay = @{}
    foreach ($s in $all) {
        $day = $s.Name.Substring(0, 8)
        if (-not $seenDay[$day]) { $seenDay[$day] = 1; if ($day -ge $cut) { $keep[$s.Name] = 1 } }
    }
    foreach ($s in $all) {
        if (-not $keep[$s.Name]) {
            if ($Cmdlet.ShouldProcess($s.FullName, "Remove old snapshot")) { Remove-Item -LiteralPath $s.FullName -Recurse -Force; Write-Log "Removed old snapshot $($s.Name)" }
        }
    }
}
Invoke-Prune $Dest $PSCmdlet
if ($MirrorTo -and (Test-Path -LiteralPath $MirrorTo)) { try { Invoke-Prune $MirrorTo $PSCmdlet } catch { Write-Log "Mirror prune skipped: $($_.Exception.Message)" } }
