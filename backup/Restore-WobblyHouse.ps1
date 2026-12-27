<#
.SYNOPSIS
  Puts a backed-up copy of Wobbly Life's save (Skylar's house) back, safely.

.DESCRIPTION
  Works with the snapshots that Backup-WobblyHouse.ps1 makes. By default it only LOOKS: it lists the
  snapshots, says which ones are intact, and says what it would do. Nothing changes until you add -Restore.

  What -Restore does, in order (it stops at the first problem and leaves the current save alone):
    1. Refuses if the game is running.
    2. Picks the snapshot: the one named with -Snapshot, or else the newest one that checks out.
       A snapshot is only used if every file matches its SHA256.txt and it holds no .log file.
       A damaged newest snapshot is skipped (and said out loud); the next intact one is used.
    3. Saves the CURRENT house first: copies the current Save folder to <Dest>\before-restore-<time>\
       and checks every file. If that copy does not check out, it stops.
    4. Copies the chosen snapshot next to the game's Save folder (Save.restoring) and checks every file.
    5. Swaps: current Save becomes Save.replaced-<time>, Save.restoring becomes Save. If the swap fails
       half way, it swaps back.
    6. Checks the new Save against the snapshot. Only then removes Save.replaced-<time>
       (the before-restore copy from step 3 stays).
  It never touches Player.log or any log. The before-restore folders are never pruned by the backup script.

  Try it on a copy first:  -SaveRoot and -Dest can point at scratch folders.
.PARAMETER SaveRoot  The game's LocalLow folder (not the Save folder inside it).
.PARAMETER Dest      Where the snapshots are (same as Backup-WobblyHouse.ps1).
.PARAMETER Snapshot  A snapshot name like 20261226-203247. Left out: the newest intact one.
.PARAMETER Restore   Really do it. Without this, only a preview.
.PARAMETER Yes       Skip the "type YES" question (for automatic tests).
.PARAMETER GameProcessName  Name of the game's program, to refuse while it runs.
.PARAMETER RenameTries  How many times each of the two folder renames is tried (a virus scanner or the search
                        indexer can hold a new folder for a moment: "Access to the path is denied"). Default 5.
.PARAMETER RetryWaitSeconds  Wait between those tries. Default 2.
.PARAMETER FailStagingRenameForTest  Test only: make the first N tries of the final rename throw, to rehearse the retry and the undo.
#>
[CmdletBinding()]
param(
    [string]$SaveRoot = (Join-Path $env:USERPROFILE "AppData\LocalLow\RubberBandGames\Wobbly Life"),
    [string]$Dest = "C:\dev\wobbly-save-backups\auto",
    [string]$Snapshot = "",
    [switch]$Restore,
    [switch]$Yes,
    [string]$GameProcessName = "Wobbly Life",
    [int]$RenameTries = 5,
    [int]$RetryWaitSeconds = 2,
    [int]$FailStagingRenameForTest = 0
)
$ErrorActionPreference = "Stop"
$namePattern = '^\d{8}-\d{6}$'
$source = Join-Path $SaveRoot "Save"
$logFile = Join-Path $Dest "restore.log"

function Write-Log([string]$msg) {
    $line = "{0:yyyy-MM-dd HH:mm:ss}  {1}" -f (Get-Date), $msg
    Write-Host $line
    if ($Restore -and (Test-Path -LiteralPath $Dest)) { Add-Content -LiteralPath $logFile -Value $line }
}
function Stop-Here([string]$msg) { Write-Log "STOPPED: $msg"; Write-Host "Nothing in the current save was changed." ; exit 1 }

function Get-ShareHash([string]$path) {
    $fs = [System.IO.File]::Open($path, 'Open', 'Read', 'ReadWrite,Delete')
    try { $sha = [System.Security.Cryptography.SHA256]::Create(); ([BitConverter]::ToString($sha.ComputeHash($fs))).Replace("-", "") }
    finally { $fs.Dispose() }
}
function Copy-ShareFile([string]$from, [string]$to) {
    $in = [System.IO.File]::Open($from, 'Open', 'Read', 'ReadWrite,Delete')
    try { $out = [System.IO.File]::Create($to); try { $in.CopyTo($out) } finally { $out.Dispose() } } finally { $in.Dispose() }
}
# "<hash>  <relative path>" lines, slashes unified so a Windows manifest compares equal anywhere, sorted.
function Get-Manifest([string]$root) {
    $rootFull = (Get-Item -LiteralPath $root).FullName.TrimEnd('\', '/')
    $lines = Get-ChildItem -LiteralPath $root -Recurse -File -Force | ForEach-Object {
        "{0}  {1}" -f (Get-ShareHash $_.FullName), $_.FullName.Substring($rootFull.Length + 1).Replace('\', '/')
    }
    $arr = @($lines); [Array]::Sort($arr, [StringComparer]::Ordinal); $arr
}
function Read-Manifest([string]$file) {
    $arr = @(Get-Content -LiteralPath $file | Where-Object { $_.Trim() } | ForEach-Object { $_.Replace('\', '/') })
    [Array]::Sort($arr, [StringComparer]::Ordinal); $arr
}
function Copy-Tree([string]$from, [string]$to) {
    $rootFull = (Get-Item -LiteralPath $from).FullName.TrimEnd('\', '/')
    New-Item -ItemType Directory -Path $to -Force | Out-Null
    foreach ($f in (Get-ChildItem -LiteralPath $from -Recurse -File -Force)) {
        $target = Join-Path $to $f.FullName.Substring($rootFull.Length + 1)
        New-Item -ItemType Directory -Path (Split-Path $target) -Force | Out-Null
        Copy-ShareFile $f.FullName $target
    }
}
# Rename a folder, trying again a few times: a scanner or indexer can hold a fresh folder for a second or two.
$script:simulatedFailures = $FailStagingRenameForTest
function Rename-WithRetry([string]$path, [string]$newName) {
    for ($try = 1; ; $try++) {
        try {
            if ($script:simulatedFailures -gt 0 -and (Split-Path $path -Leaf) -eq "Save.restoring") {
                $script:simulatedFailures--
                throw [System.UnauthorizedAccessException]::new("Access to the path '$path' is denied. (simulated)")
            }
            Rename-Item -LiteralPath $path -NewName $newName
            return
        } catch {
            if ($try -ge $RenameTries) { throw }
            Write-Log "Rename of $(Split-Path $path -Leaf) did not work (try $try of $RenameTries): $($_.Exception.Message) Trying again in $RetryWaitSeconds seconds."
            Start-Sleep -Seconds $RetryWaitSeconds
        }
    }
}
# Returns "" if the snapshot is fine, else the reason it is not.
function Test-Snapshot([System.IO.DirectoryInfo]$snap) {
    $save = Join-Path $snap.FullName "Save"; $man = Join-Path $snap.FullName "SHA256.txt"
    if (-not (Test-Path -LiteralPath $man)) { return "no SHA256.txt (never finished?)" }
    if (-not (Test-Path -LiteralPath $save)) { return "no Save folder" }
    try {
        if (@(Get-ChildItem -LiteralPath $snap.FullName -Recurse -File -Force | Where-Object { $_.Extension -eq ".log" }).Count) { return "holds a .log file" }
        $want = Read-Manifest $man
        if ($want.Count -eq 0) { return "empty list of files" }
        $have = Get-Manifest $save
        if (($want -join "`n") -ne ($have -join "`n")) { return "files do not match SHA256.txt (damaged or incomplete)" }
    } catch { return "could not be read: $($_.Exception.Message)" }
    return ""
}

# ---- look around ----
if (-not (Test-Path -LiteralPath $Dest)) { Stop-Here "No backup folder at $Dest." }
$destFull = (Get-Item -LiteralPath $Dest).FullName.TrimEnd('\', '/')
if ($Dest -and (Test-Path -LiteralPath $SaveRoot) -and $destFull.StartsWith((Get-Item -LiteralPath $SaveRoot).FullName.TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar)) {
    Stop-Here "The backup folder must not be inside the game's folder."
}
$snaps = @(Get-ChildItem -LiteralPath $Dest -Directory | Where-Object { $_.Name -match $namePattern } | Sort-Object Name -Descending)
if ($snaps.Count -eq 0) { Stop-Here "No snapshots found in $Dest." }

Write-Host "Snapshots in $Dest (newest first):"
$status = @{}
foreach ($s in $snaps) {
    $why = Test-Snapshot $s
    $status[$s.Name] = $why
    Write-Host ("  {0}   {1}" -f $s.Name, $(if ($why) { "SKIP - $why" } else { "OK" }))
}

if ($Snapshot) {
    if ($Snapshot -notmatch $namePattern) { Stop-Here "-Snapshot must look like 20261226-203247." }
    if (-not $status.ContainsKey($Snapshot)) { Stop-Here "Snapshot $Snapshot does not exist." }
    if ($status[$Snapshot]) { Stop-Here "Snapshot $Snapshot cannot be used: $($status[$Snapshot])." }
    $chosen = $Snapshot
} else {
    $chosen = ($snaps | Where-Object { -not $status[$_.Name] } | Select-Object -First 1).Name
    if (-not $chosen) { Stop-Here "No intact snapshot to restore from." }
    $skipped = @($snaps | Where-Object { $_.Name -gt $chosen })
    if ($skipped.Count) { Write-Host "Skipping $($skipped.Count) newer damaged snapshot(s): $(($skipped | ForEach-Object Name) -join ', ')" }
}
$chosenSave = Join-Path (Join-Path $Dest $chosen) "Save"
$fileCount = @(Get-ChildItem -LiteralPath $chosenSave -Recurse -File -Force).Count
Write-Host ""
Write-Host "Would restore snapshot $chosen ($fileCount files) into: $source"

if (-not $Restore) {
    Write-Host "PREVIEW ONLY. Nothing was changed. To do it for real: close the game, then run again with -Restore"
    return
}

# ---- do it ----
if (Get-Process -Name $GameProcessName -ErrorAction SilentlyContinue) { Stop-Here "$GameProcessName is running. Close the game first." }
if (-not $Yes) {
    $answer = Read-Host "This replaces the current save with snapshot $chosen. The current save is copied aside first. Type YES to go on"
    if ($answer -cne "YES") { Stop-Here "You did not type YES." }
}
$stamp = Get-Date -Format "yyyyMMdd-HHmmss"
$safety = Join-Path $Dest "before-restore-$stamp"
$staging = Join-Path $SaveRoot "Save.restoring"
$replaced = Join-Path $SaveRoot "Save.replaced-$stamp"
Write-Log "Restore of $chosen started."

# 3. Save the current house first.
if ((Test-Path -LiteralPath $source) -and @(Get-ChildItem -LiteralPath $source -Recurse -File -Force).Count) {
    try {
        Copy-Tree $source (Join-Path $safety "Save")
        $mine = @(Get-Manifest $source); $copy = @(Get-Manifest (Join-Path $safety "Save"))
        if (($mine -join "`n") -ne ($copy -join "`n")) { throw "the copy of the current save does not match (the game may still be writing)" }
        Set-Content -LiteralPath (Join-Path $safety "SHA256.txt") -Value $mine
        Write-Log "Current save copied to $safety and checked."
    } catch {
        if (Test-Path -LiteralPath $safety) { Remove-Item -LiteralPath $safety -Recurse -Force }
        Stop-Here "could not safely copy the current save aside: $($_.Exception.Message)"
    }
} else {
    Write-Log "There is no current save (or it is empty), so there is nothing to copy aside."
}

# 4. Stage the snapshot beside the save and check it.
try {
    if (Test-Path -LiteralPath $staging) { Remove-Item -LiteralPath $staging -Recurse -Force }
    Copy-Tree $chosenSave $staging
    $want = Read-Manifest (Join-Path (Join-Path $Dest $chosen) "SHA256.txt")
    if ((@(Get-Manifest $staging) -join "`n") -ne ($want -join "`n")) { throw "the staged copy does not match the snapshot" }
} catch {
    if (Test-Path -LiteralPath $staging) { Remove-Item -LiteralPath $staging -Recurse -Force }
    Stop-Here "could not stage the snapshot: $($_.Exception.Message)"
}

# 5. Swap, and swap back if it goes wrong.
$hadSave = Test-Path -LiteralPath $source
try {
    if ($hadSave) { Rename-WithRetry $source (Split-Path $replaced -Leaf) }
    Rename-WithRetry $staging "Save"
} catch {
    if ($hadSave -and (Test-Path -LiteralPath $replaced) -and -not (Test-Path -LiteralPath $source)) { Rename-WithRetry $replaced "Save" }
    if (Test-Path -LiteralPath $staging) { Remove-Item -LiteralPath $staging -Recurse -Force }
    Stop-Here "the swap failed and was undone: $($_.Exception.Message)"
}

# 6. Check the result.
$final = @(Get-Manifest $source)
if (($final -join "`n") -ne ($want -join "`n")) {
    Write-Log "PROBLEM: the new Save does not match the snapshot. Putting the old one back."
    Remove-Item -LiteralPath $source -Recurse -Force
    if ($hadSave) { Rename-WithRetry $replaced "Save" }
    exit 2
}
if ($hadSave) { Remove-Item -LiteralPath $replaced -Recurse -Force }
Write-Log "Restored snapshot $chosen ($fileCount files, checked). The house you had before is kept in $safety"
Write-Host "Done. Start the game and look at the house."
