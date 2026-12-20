<#
.SYNOPSIS
  One-time setup of mod updates (and shared saves) on a PC that plays Wobbly Life.

.DESCRIPTION
  Run it from a checkout of a commit you have reviewed (it copies the updater from that checkout), in PowerShell:
      powershell -ExecutionPolicy Bypass -File .\tools\Install-WobblyUpdater.ps1
  If registering the task says "Access is denied", run the same line in a window opened as administrator.
  The task itself always runs as you, without admin rights.
  It:
    1. Checks git and the .NET SDK are installed, and finds the Wobbly Life folder.
    2. Clones the mods from GitHub to -RepoDir (default C:\dev\wobbly-mods), or fetches into the clone there.
       The updater never builds from that folder's files: it exports the approved commit into its own build folder.
    3. Copies the updater scripts (tools\updater\*.ps1 from the checkout this installer runs from) to
       %LOCALAPPDATA%\WobblyMods\updater\, OUTSIDE the clone, and logs their SHA-256. Nothing pulled from GitHub
       can change them; a new updater version arrives only when you run this installer again.
    4. Registers the scheduled task "Wobbly Mods Updater": that copy of Update-WobblyMods.ps1, at sign-in and every
       hour, hidden, as you with least privileges. It never changes anything while the game is running.
    5. Shared saves: a PC whose mod config already has a save folder keeps it (ROADWS3: G:\My Drive\WobblyLifeSaves)
       unless -SaveFolder is given. A PC without one gets %OneDrive%\WobblyLifeSaves if OneDrive is set up, and
       any existing saves are copied there (never overwriting).
    6. Runs Approve-WobblyUpdate.ps1 so you can approve a version, then installs it.
  Works in Windows PowerShell 5.1 and PowerShell 7 (keep this file plain ASCII). Safe to run again: give the same
  -RepoDir and -Branch as before, or the task is pointed at the defaults.

.PARAMETER RepoDir
  Where the updater's clone of the mods lives. The scheduled task remembers it.

.PARAMETER Branch
  The GitHub branch approved versions must be on (main). The scheduled task remembers it.

.PARAMETER GameDir
  The Wobbly Life folder. Found from Steam's library list when left out. The scheduled task remembers it.

.PARAMETER SaveFolder
  Cloud-synced folder for saves, e.g. "G:\My Drive\WobblyLifeSaves". Without it, a folder already set in the
  mod's config is kept; otherwise %OneDrive%\WobblyLifeSaves is used if OneDrive is set up.
#>
[CmdletBinding()]
param(
    [string]$RepoDir = "C:\dev\wobbly-mods",
    [string]$Branch = "main",
    [string]$RepoUrl = "https://github.com/TedKelly561/wobbly-mods.git",
    [string]$GameDir = "",
    [string]$SaveFolder = "<auto>"
)

$ErrorActionPreference = "Stop"
function Say([string]$Message) { Write-Host ("[Wobbly setup] " + $Message) }

$source = Join-Path $PSScriptRoot "updater"
if (-not (Test-Path (Join-Path $source "Update-WobblyMods.ps1"))) {
    throw "No tools\updater\Update-WobblyMods.ps1 next to this installer. Run it from a checkout of main."
}
. (Join-Path $source "WobblyUpdater.Common.ps1")

# 1. Tools and the game.
foreach ($tool in @("git", "dotnet")) {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) {
        $how = @{ git = "winget install Git.Git"; dotnet = "winget install Microsoft.DotNet.SDK.8" }[$tool]
        throw "$tool is not installed. Install it with:  $how   then open a new PowerShell window and run this again."
    }
}
if (-not $GameDir) { $GameDir = Find-GameDir }
if (-not $GameDir) { throw "Wobbly Life folder not found. Pass -GameDir `"<the Wobbly Life folder>`"." }
if (-not (Test-Path (Join-Path $GameDir "BepInEx/core/BepInEx.dll"))) {
    throw "BepInEx 5 isn't installed in '$GameDir'. Install BepInEx_win_x64_5.4.23.5 there first (see PROJECT_NOTES.md), run the game once, then run this again."
}
Say "Wobbly Life folder: $GameDir"

# 2. The mods' source.
if (Test-Path (Join-Path $RepoDir ".git")) {
    Say "Mods already cloned at $RepoDir; fetching $Branch."
    git -C $RepoDir fetch --quiet --no-tags origin $Branch
    if ($LASTEXITCODE -ne 0) { throw "git fetch failed. Check GitHub access on this PC." }
} else {
    Say "Cloning the mods to $RepoDir ..."
    New-Item -ItemType Directory -Force -Path (Split-Path $RepoDir) | Out-Null
    git clone --quiet -b $Branch $RepoUrl $RepoDir
    if ($LASTEXITCODE -ne 0) { throw "git clone failed. Check GitHub access on this PC." }
}

# 3. The updater, outside the clone.
$updaterDir = Join-Path $script:WobblyHome "updater"
if (Test-Inside $updaterDir $RepoDir) { throw "The updater folder $updaterDir is inside the clone $RepoDir. Pick another -RepoDir." }
if ((Get-FullPath $source) -ne (Get-FullPath $updaterDir)) {
    New-Item -ItemType Directory -Force -Path $updaterDir | Out-Null
    foreach ($f in (Get-ChildItem -LiteralPath $source -Filter "*.ps1" -File)) {
        Copy-Item -LiteralPath $f.FullName -Destination (Join-Path $updaterDir $f.Name) -Force
    }
}
$sourceCommit = ""
try { $sourceCommit = ("" + (git -C $PSScriptRoot rev-parse HEAD 2>$null)).Trim() } catch { }
Write-Log ("Installer put the updater in {0} (from {1}, commit {2})." -f $updaterDir, $source, $(if ($sourceCommit) { $sourceCommit } else { "unknown" }))
foreach ($f in (Get-ChildItem -LiteralPath $updaterDir -Filter "*.ps1" -File)) {
    Write-Log ("  sha256 {0}  {1}" -f (Get-Sha256 $f.FullName), $f.Name)
}
Say "Updater scripts copied to $updaterDir"

# 4. The scheduled task: as this user, least privileges, hidden.
$updater = Join-Path $updaterDir "Update-WobblyMods.ps1"
$arguments = ('-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "{0}" -RepoDir "{1}" -Branch "{2}" -GameDir "{3}"' -f
              $updater, $RepoDir, $Branch, $GameDir)
$action = New-ScheduledTaskAction -Execute "powershell.exe" -Argument $arguments
$me = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name
$principal = New-ScheduledTaskPrincipal -UserId $me -LogonType Interactive -RunLevel Limited
$atLogon = New-ScheduledTaskTrigger -AtLogOn -User $me
$hourly = New-ScheduledTaskTrigger -Once -At (Get-Date).AddMinutes(5) -RepetitionInterval (New-TimeSpan -Hours 1)
$settings = New-ScheduledTaskSettingsSet -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries `
                                         -ExecutionTimeLimit (New-TimeSpan -Minutes 20)
Register-ScheduledTask -TaskName "Wobbly Mods Updater" -Action $action -Principal $principal -Trigger @($atLogon, $hourly) -Settings $settings `
    -Description "Installs the approved version of Skylar's Wobbly Life mods (skips while the game runs). Approve with %LOCALAPPDATA%\WobblyMods\updater\Approve-WobblyUpdate.ps1. Log: %LOCALAPPDATA%\WobblyMods\update.log" `
    -Force | Out-Null
Say "Scheduled task 'Wobbly Mods Updater' registered (at sign-in and every hour, as $me, without admin rights)."

# 5. Shared saves.
$cfg = Join-Path $GameDir "BepInEx\config\wobblymods.housemenu.cfg"

# A PC that was set up before keeps its save folder unless -SaveFolder is given. (Running this again used to
# switch it to OneDrive, and the saves in the old folder then looked as if they were gone.)
$existingSaveFolder = ""
if (Test-Path $cfg) {
    foreach ($l in (Get-Content $cfg)) {
        if ($l -match '^\s*SaveFolder\s*=\s*(.*)$') { $existingSaveFolder = $Matches[1].Trim() }
    }
}
$keepSaveFolder = (-not $PSBoundParameters.ContainsKey("SaveFolder")) -and ($existingSaveFolder -ne "")

if ((-not $keepSaveFolder) -and ($SaveFolder -eq "<auto>")) {
    if ($env:OneDrive) { $SaveFolder = Join-Path $env:OneDrive "WobblyLifeSaves" } else { $SaveFolder = "" }
}
if ($keepSaveFolder) {
    Say "Saves stay in $existingSaveFolder (already set in $cfg). To move them, run this again with -SaveFolder <folder>."
} elseif ($SaveFolder) {
    New-Item -ItemType Directory -Force -Path $SaveFolder | Out-Null
    foreach ($kind in @("WobblyHouse", "WobblyBuilds")) {
        $old = Join-Path $GameDir ("BepInEx\config\" + $kind)
        $new = Join-Path $SaveFolder $kind
        New-Item -ItemType Directory -Force -Path $new | Out-Null
        if (Test-Path $old) {
            foreach ($f in Get-ChildItem -Path $old -File) {
                $dest = Join-Path $new $f.Name
                if (Test-Path $dest) {
                    Say ("Kept the cloud copy of {0}\{1} (a local copy also exists in {2})." -f $kind, $f.Name, $old)
                } else {
                    Copy-Item $f.FullName $dest
                    Say ("Copied save {0}\{1} to the cloud folder." -f $kind, $f.Name)
                }
            }
        }
    }

    # Set [Saves] SaveFolder in the mod's config (the mod adds any other missing settings itself).
    $line = "SaveFolder = " + $SaveFolder
    if (Test-Path $cfg) {
        $lines = New-Object System.Collections.Generic.List[string]
        $lines.AddRange([string[]](Get-Content $cfg))
        $at = -1
        for ($i = 0; $i -lt $lines.Count; $i++) { if ($lines[$i] -match '^\s*SaveFolder\s*=') { $at = $i } }
        if ($at -ge 0) {
            $lines[$at] = $line
        } else {
            $section = -1
            for ($i = 0; $i -lt $lines.Count; $i++) { if ($lines[$i].Trim() -eq "[Saves]") { $section = $i } }
            if ($section -ge 0) { $lines.Insert($section + 1, $line) } else { $lines.Add(""); $lines.Add("[Saves]"); $lines.Add($line) }
        }
        Set-Content -Path $cfg -Value $lines
    } else {
        New-Item -ItemType Directory -Force -Path (Split-Path $cfg) | Out-Null
        Set-Content -Path $cfg -Value @("[Saves]", $line)
    }
    Say "Saves will be kept in $SaveFolder (set in $cfg)."
} else {
    Say "No cloud folder found (OneDrive not set up); saves stay on this PC. Run again with -SaveFolder <folder> to share them."
}

# 6. Approve a version, then install it.
Say "Now approve the version to install (you'll see what it changes) ..."
& (Join-Path $updaterDir "Approve-WobblyUpdate.ps1") -RepoDir $RepoDir -Branch $Branch -GameDir $GameDir
if ($LASTEXITCODE -ne 0) {
    Say "Nothing approved yet. Approve later with:  powershell -ExecutionPolicy Bypass -File `"$updaterDir\Approve-WobblyUpdate.ps1`""
    exit 0
}
Say "Installing it now (building takes a minute the first time) ..."
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File $updater -RepoDir $RepoDir -Branch $Branch -GameDir $GameDir -Force
if ($LASTEXITCODE -ne 0) {
    throw "The install failed. See $env:LOCALAPPDATA\WobblyMods\update.log"
}
Say "All set. To update later: merge on GitHub, then run Approve-WobblyUpdate.ps1. The log is at $env:LOCALAPPDATA\WobblyMods\update.log"
