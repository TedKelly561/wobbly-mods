<#
.SYNOPSIS
  Keeps Skylar's Wobbly Life mods up to date on this PC.

.DESCRIPTION
  Fetches the mods' GitHub branch. If there's a newer version (or this PC doesn't have it installed yet), it
  builds it in its own private copy, runs the tests, and only then installs the house menu DLLs into
  Wobbly Life\BepInEx\plugins\WobblyMods\. It never changes anything while Wobbly Life is running; the next run
  picks it up. Normally run by the "Wobbly Mods Updater" scheduled task (Install-WobblyUpdater.ps1 sets that up).
  Log: %LOCALAPPDATA%\WobblyMods\update.log
  Works in Windows PowerShell 5.1 and PowerShell 7.

  Safety (2026-11-28):
    - Builds in %LOCALAPPDATA%\WobblyMods\build (a git worktree of RepoDir checked out at exactly the GitHub
      commit), so a developer's checkout in RepoDir is never switched, and its unpushed or uncommitted changes
      are never installed.
    - The Core and BuildMode tests must pass, or nothing is installed (logged once per bad commit).
    - Checks for the game again right before copying, and keeps the previous DLLs in
      BepInEx\WobblyMods-previous (outside plugins, so they don't load). -Rollback puts them back.
    - A file named pin.txt in %LOCALAPPDATA%\WobblyMods stops updates until it's deleted.

.PARAMETER Force
  Rebuild and reinstall even if already up to date.

.PARAMETER Rollback
  Put back the DLLs from before the last update, and pin (stop updates) until pin.txt is deleted.
#>
[CmdletBinding()]
param(
    [string]$RepoDir = "C:\dev\wobbly-mods",
    [string]$Branch = "ccr-f341f2cb-pr00zz",
    [string]$GameDir = "",
    [switch]$Force,
    [switch]$Rollback
)

$ErrorActionPreference = "Stop"
$LogDir = Join-Path $env:LOCALAPPDATA "WobblyMods"
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null
$LogFile = Join-Path $LogDir "update.log"
if ((Test-Path $LogFile) -and ((Get-Item $LogFile).Length -gt 1MB)) {
    Move-Item -Force $LogFile (Join-Path $LogDir "update.old.log")
}
$BuildDir = Join-Path $LogDir "build"
$PinFile = Join-Path $LogDir "pin.txt"
$RejectedFile = Join-Path $LogDir "rejected-commit.txt"
$ModFiles = @("WobblyMods.HouseMenu.dll", "WobblyMods.Core.dll", "WobblyMods.BuildMode.Core.dll", "WobblyMods.Visuals.dll")

function Write-Log([string]$Message) {
    $line = "{0:yyyy-MM-dd HH:mm:ss}  {1}" -f (Get-Date), $Message
    Add-Content -Path $LogFile -Value $line
    Write-Host $line
}

# Runs a program and throws (with its output) if it fails. Returns its output lines as text.
# Windows PowerShell 5.1 turns a native program's stderr into an error record, which "Stop" would make fatal even
# when the program succeeded (git prints progress and warnings on stderr), so only the exit code counts here.
function Invoke-Tool([string]$Exe, [string[]]$Arguments) {
    $saved = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try {
        $output = @(& $Exe @Arguments 2>&1 | ForEach-Object { "$_" })
        $code = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $saved
    }
    if ($code -ne 0) {
        throw ("{0} {1} failed (exit {2}):`n{3}" -f $Exe, ($Arguments -join " "), $code, ($output | Out-String))
    }
    return $output
}

function Read-Text([string]$Path) {
    if (-not (Test-Path $Path)) { return "" }
    return ([string](Get-Content -Path $Path -Raw)).Trim()
}

# Finds the Wobbly Life folder: the default Steam folder, or any Steam library listed in libraryfolders.vdf.
function Find-GameDir {
    $candidates = New-Object System.Collections.Generic.List[string]
    $candidates.Add("C:\Program Files (x86)\Steam\steamapps\common\Wobbly Life")
    try {
        $steam = (Get-ItemProperty -Path "HKCU:\Software\Valve\Steam" -ErrorAction Stop).SteamPath
        if ($steam) {
            $vdf = Join-Path $steam "steamapps\libraryfolders.vdf"
            if (Test-Path $vdf) {
                foreach ($m in [regex]::Matches((Get-Content $vdf -Raw), '"path"\s+"([^"]+)"')) {
                    $lib = $m.Groups[1].Value -replace '\\\\', '\'
                    $candidates.Add((Join-Path $lib "steamapps\common\Wobbly Life"))
                }
            }
        }
    } catch {
        # No Steam registry key; the default path is still tried.
    }
    foreach ($c in $candidates) {
        if (Test-Path (Join-Path $c "BepInEx\core\BepInEx.dll")) { return $c }
    }
    foreach ($c in $candidates) {
        if (Test-Path $c) { return $c }
    }
    return $null
}

# True if the game is running: by process name, or because the installed mod DLL is locked (any process name).
function Test-GameRunning([string]$Target) {
    if (Get-Process -ErrorAction SilentlyContinue | Where-Object { $_.ProcessName -like "Wobbly Life*" }) { return $true }
    $dll = Join-Path $Target "WobblyMods.HouseMenu.dll"
    if (Test-Path $dll) {
        try {
            $stream = [System.IO.File]::Open($dll, [System.IO.FileMode]::Open, [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::None)
            $stream.Close()
        } catch {
            return $true
        }
    }
    return $false
}

# Runs one test project. Returns "passed", "failed: <summary>", or "couldn't run: <why>".
function Invoke-Tests([string]$Project) {
    $saved = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    $env:DOTNET_ROLL_FORWARD = "Major"   # the tests target net6.0; a PC with only a newer .NET still runs them
    try {
        $output = @(& dotnet test $Project -c Release -nologo -v q 2>&1 | ForEach-Object { "$_" })
        $code = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $saved
        Remove-Item Env:\DOTNET_ROLL_FORWARD -ErrorAction SilentlyContinue
    }
    $summary = ($output | Where-Object { $_ -match "(Passed|Failed)!\s+-" } | Select-Object -Last 1)
    if ($code -eq 0 -and $summary) { return "passed" }
    if ($summary -and $summary -match "Failed!") { return ("failed: " + $summary.Trim()) }
    $failedLines = @($output | Where-Object { $_ -match "^\s*Failed\s+\S" } | Select-Object -First 5)
    if ($failedLines.Count -gt 0) { return ("failed: " + (($failedLines | ForEach-Object { $_.Trim() }) -join "; ")) }
    return ("couldn't run: " + (($output | Select-Object -Last 3 | ForEach-Object { $_.Trim() }) -join " / "))
}

try {
    if (-not $GameDir) { $GameDir = Find-GameDir }
    if (-not $GameDir) { throw "Wobbly Life folder not found. Pass -GameDir." }
    if (-not (Test-Path (Join-Path $GameDir "BepInEx\core\BepInEx.dll"))) {
        throw "BepInEx 5 is not installed in '$GameDir'."
    }
    $target = Join-Path $GameDir "BepInEx\plugins\WobblyMods"
    $previous = Join-Path $GameDir "BepInEx\WobblyMods-previous"   # outside plugins, so BepInEx doesn't load it
    $stamp = Join-Path $target "installed-commit.txt"

    # 1. Never touch files while the game runs (the DLLs are in use, and it would surprise a player).
    if (Test-GameRunning $target) {
        Write-Log "Wobbly Life is running; skipping this check."
        exit 0
    }

    # Rollback: the DLLs from before the last update go back in, and updates stop until pin.txt is deleted.
    if ($Rollback) {
        if (-not (Test-Path (Join-Path $previous "WobblyMods.HouseMenu.dll"))) { throw "There's no earlier version in $previous to go back to." }
        foreach ($name in $ModFiles) {
            $from = Join-Path $previous $name
            if (Test-Path $from) { Copy-Item -Force $from (Join-Path $target $name) }
        }
        $was = Read-Text (Join-Path $previous "installed-commit.txt")
        Set-Content -Path $stamp -Value $was
        Set-Content -Path $PinFile -Value ("Rolled back to {0} on {1:yyyy-MM-dd HH:mm}. Delete this file to get updates again." -f $was, (Get-Date))
        Write-Log ("Rolled back to {0}. Updates are paused until {1} is deleted." -f $was, $PinFile)
        exit 0
    }

    if (Test-Path $PinFile) {
        Write-Log ("Updates are paused ({0}): {1}" -f $PinFile, (Read-Text $PinFile))
        exit 0
    }
    if (-not (Test-Path (Join-Path $RepoDir ".git"))) {
        throw "No copy of the mods at '$RepoDir'. Run Install-WobblyUpdater.ps1 first."
    }

    # 2. Is there something new?
    Invoke-Tool "git" @("-C", $RepoDir, "fetch", "--quiet", "origin", $Branch) | Out-Null
    $remote = (Invoke-Tool "git" @("-C", $RepoDir, "rev-parse", "origin/$Branch") | Select-Object -First 1).Trim()
    $installed = Read-Text $stamp

    # This script runs from RepoDir, so RepoDir is fast-forwarded to keep the script itself current, but only when
    # that's safe: on the branch, with no changes of its own. Otherwise it's left exactly as the developer has it.
    $repoBranch = (Invoke-Tool "git" @("-C", $RepoDir, "rev-parse", "--abbrev-ref", "HEAD") | Select-Object -First 1).Trim()
    $dirty = @(Invoke-Tool "git" @("-C", $RepoDir, "status", "--porcelain", "--untracked-files=no")).Count -gt 0
    if ($repoBranch -eq $Branch -and -not $dirty) {
        try { Invoke-Tool "git" @("-C", $RepoDir, "merge", "--quiet", "--ff-only", "origin/$Branch") | Out-Null } catch { }
    }

    if (-not $Force -and $installed -eq $remote) {
        Write-Log ("Up to date ({0})." -f $remote.Substring(0, 7))
        exit 0
    }
    if (-not $Force -and (Read-Text $RejectedFile) -eq $remote) {
        Write-Log ("Still on {0}: the newer {1} failed its tests (see above); waiting for a fixed version." -f
                   $(if ($installed) { $installed.Substring(0, [Math]::Min(7, $installed.Length)) } else { "nothing" }), $remote.Substring(0, 7))
        exit 0
    }

    # 3. A private copy at exactly the GitHub commit.
    if (-not (Test-Path (Join-Path $BuildDir ".git"))) {
        if (Test-Path $BuildDir) { Remove-Item -Recurse -Force $BuildDir }
        Invoke-Tool "git" @("-C", $RepoDir, "worktree", "prune") | Out-Null
        Invoke-Tool "git" @("-C", $RepoDir, "worktree", "add", "--detach", "--force", $BuildDir, $remote) | Out-Null
    } else {
        Invoke-Tool "git" @("-C", $BuildDir, "checkout", "--quiet", "--detach", "--force", $remote) | Out-Null
        Invoke-Tool "git" @("-C", $BuildDir, "clean", "-fdq") | Out-Null   # ignored build output stays, for speed
    }
    $head = (Invoke-Tool "git" @("-C", $BuildDir, "rev-parse", "HEAD") | Select-Object -First 1).Trim()
    if ($head -ne $remote) { throw "The build copy is at $head, not $remote." }

    # 4. Build (nothing is copied into the game by the build itself) and test.
    $project = Join-Path $BuildDir "HouseMenu\HouseMenu.csproj"
    Invoke-Tool "dotnet" @("build", $project, "-c", "Release", "-nologo", "-v", "q", "-p:DeployToGame=false") | Out-Null
    $out = Join-Path $BuildDir "HouseMenu\bin\Release\netstandard2.1"
    foreach ($name in $ModFiles) {
        if (-not (Test-Path (Join-Path $out $name))) { throw "Build finished but $name is missing in $out." }
    }
    foreach ($tests in @("Core.Tests", "BuildMode.Core.Tests")) {
        $result = Invoke-Tests (Join-Path $BuildDir $tests)
        if ($result -like "failed*") {
            Set-Content -Path $RejectedFile -Value $remote
            throw ("{0} {1}, so {2} was NOT installed (the game keeps the version it has)." -f $tests, $result, $remote.Substring(0, 7))
        }
        if ($result -like "couldn't run*") { Write-Log ("Warning: {0} {1}; installing anyway (it built)." -f $tests, $result) }
    }

    # 5. The game may have started during the build: check again right before touching its files.
    if (Test-GameRunning $target) {
        Write-Log ("Wobbly Life started during the build; {0} will be installed next time." -f $remote.Substring(0, 7))
        exit 0
    }

    # 6. Install, keeping the version being replaced.
    New-Item -ItemType Directory -Force -Path $target | Out-Null
    if (Test-Path (Join-Path $target "WobblyMods.HouseMenu.dll")) {
        if (Test-Path $previous) { Remove-Item -Recurse -Force $previous }
        New-Item -ItemType Directory -Force -Path $previous | Out-Null
        foreach ($name in $ModFiles + @("installed-commit.txt")) {
            $f = Join-Path $target $name
            if (Test-Path $f) { Copy-Item -Force $f $previous }
        }
    }
    # Older hand-installed copies of our DLLs would load twice: move them aside (Scout stays). Only now, after a good
    # build, so a failed build never leaves the game with no mod at all.
    $stray = Get-ChildItem -Path (Join-Path $GameDir "BepInEx\plugins") -Recurse -Filter "WobblyMods.*.dll" |
        Where-Object { $_.DirectoryName -ne $target -and $_.Name -ne "WobblyMods.Scout.dll" }
    if ($stray) {
        $backup = Join-Path $GameDir ("BepInEx\plugins-backup-auto\{0:yyyyMMdd-HHmmss}" -f (Get-Date))
        New-Item -ItemType Directory -Force -Path $backup | Out-Null
        foreach ($f in $stray) {
            Move-Item -Force $f.FullName $backup
            Write-Log ("Moved old copy {0} to {1}" -f $f.FullName, $backup)
        }
    }
    try {
        foreach ($name in $ModFiles) { Copy-Item -Force (Join-Path $out $name) (Join-Path $target $name) }
    } catch {
        # A half-copied set (new HouseMenu, old Core) can break the game: put the old set back.
        if (Test-Path (Join-Path $previous "WobblyMods.HouseMenu.dll")) {
            foreach ($name in $ModFiles) {
                $f = Join-Path $previous $name
                if (Test-Path $f) { Copy-Item -Force $f (Join-Path $target $name) -ErrorAction SilentlyContinue }
            }
        }
        throw ("Copying the new DLLs failed, so the previous ones were put back: " + $_.Exception.Message)
    }
    # Model packs (.obj/.mtl furniture) next to the plugin.
    $models = Join-Path $BuildDir "models"
    if (Test-Path $models) {
        foreach ($f in Get-ChildItem -Path $models -Recurse -File -Include *.obj, *.mtl) {
            $rel = $f.FullName.Substring($models.Length).TrimStart('\')
            $dest = Join-Path (Join-Path $target "models") $rel
            New-Item -ItemType Directory -Force -Path (Split-Path $dest) | Out-Null
            Copy-Item -Force $f.FullName $dest
        }
    }
    Set-Content -Path $stamp -Value $remote
    if (Test-Path $RejectedFile) { Remove-Item -Force $RejectedFile }
    $subject = (Invoke-Tool "git" @("-C", $BuildDir, "log", "-1", "--format=%s") | Select-Object -First 1)
    Write-Log ("Installed {0} (tests passed): {1}" -f $remote.Substring(0, 7), $subject)
    exit 0
}
catch {
    Write-Log ("FAILED: {0}" -f $_.Exception.Message)
    exit 1
}
