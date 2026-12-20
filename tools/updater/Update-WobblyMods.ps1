<#
.SYNOPSIS
  Installs the version of Skylar's Wobbly Life mods that a person approved, and nothing else.

.DESCRIPTION
  Run by the "Wobbly Mods Updater" scheduled task (at sign-in and hourly, hidden, without admin rights).
  It lives in %LOCALAPPDATA%\WobblyMods\updater\, outside the clone of the mods, so nothing pushed to GitHub can
  change it. Install-WobblyUpdater.ps1 puts it there.

  What it installs is decided on this PC, not on GitHub: the commit in %LOCALAPPDATA%\WobblyMods\approved-commit.txt,
  which Approve-WobblyUpdate.ps1 writes after a person has looked at it. With no approved commit, it does nothing.

  Each run:
    1. Skips while Wobbly Life is running.
    2. Reads the approved commit. Nothing approved, or already installed: done.
    3. Fetches the followed branch (main) and checks the approved commit is on it.
    4. Exports exactly that commit into a fresh build folder (git archive: no other files, no local changes) and
       builds it with dotnet. Checks the four DLLs exist and aren't empty.
    5. Checks the model files: only .obj, .mtl, .png and pack.txt, and only paths inside the mod's models folder.
    6. Checks again that the game isn't running.
    7. Keeps the whole current BepInEx\plugins\WobblyMods folder in BepInEx\WobblyMods-history\ (last 3 kept),
       then copies the four DLLs (all or none) and the changed model files into BepInEx\plugins\WobblyMods\.
    8. Moves older hand-installed copies of our DLLs out of plugins (Scout stays).
    9. Writes installed-commit.txt, and logs time, old and new commit, changed files and DLL hashes in update.log
       and history.txt.
  Any failed check stops the run, installs nothing, and logs FAILED with the reason (the mod's menu shows it).

  Log: %LOCALAPPDATA%\WobblyMods\update.log. History: %LOCALAPPDATA%\WobblyMods\history.txt.
  Works in Windows PowerShell 5.1 and PowerShell 7. Keep this file plain ASCII.

.PARAMETER Force
  Rebuild and reinstall the approved commit even if it is already installed.
#>
[CmdletBinding()]
param(
    [string]$RepoDir = "C:\dev\wobbly-mods",
    [string]$Branch = "main",
    [string]$GameDir = "",
    [switch]$Force
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "WobblyUpdater.Common.ps1")

try {
    if ((Test-Path $script:LogFile) -and ((Get-Item $script:LogFile).Length -gt 1MB)) {
        Move-Item -Force $script:LogFile (Join-Path $script:WobblyHome "update.old.log")
    }
} catch { }

try {
    Write-Log ("Started (branch {0}, mods at {1}, updater at {2})." -f $Branch, $RepoDir, $PSScriptRoot)

    # Refuse to run from inside the clone: then a pull could change this script.
    if (Test-Inside $PSScriptRoot $RepoDir) {
        throw "This updater is running from inside the mods' clone ($PSScriptRoot). Run Install-WobblyUpdater.ps1 so the task uses the copy in $script:WobblyHome\updater."
    }

    $env:GIT_TERMINAL_PROMPT = "0"
    $env:GCM_INTERACTIVE = "never"

    # 1. Never touch files while the game runs.
    if (Test-GameRunning) {
        Write-Log "Wobbly Life is running; skipping this check."
        exit 0
    }

    if (-not $GameDir) { $GameDir = Find-GameDir }
    if (-not $GameDir) { throw "Wobbly Life folder not found. Pass -GameDir." }
    if (-not (Test-Path (Join-Path $GameDir "BepInEx/core/BepInEx.dll"))) {
        throw "BepInEx 5 is not installed in '$GameDir'."
    }
    $game = Get-GamePaths $GameDir
    $script:StatusFile = $game.Status

    # 2. What did a person approve?
    $approved = Read-OneLine $script:ApprovedFile
    if (-not $approved) {
        Write-Log "No update approved yet ($script:ApprovedFile is missing). Run Approve-WobblyUpdate.ps1 to approve one."
        Write-Status "waiting: no mod update approved yet"
        exit 0
    }
    if (-not (Test-CommitId $approved)) {
        throw "approved-commit.txt doesn't hold a full commit id (40 hex characters). Run Approve-WobblyUpdate.ps1 again."
    }
    $installed = Read-OneLine $game.Stamp
    if (-not $Force -and $installed -eq $approved) {
        Write-Log ("Up to date ({0})." -f $approved.Substring(0, 7))
        Write-Status ("up to date ({0})" -f $approved.Substring(0, 7))
        exit 0
    }

    # 3. Is the approved commit on GitHub's main?
    if (-not (Test-Path (Join-Path $RepoDir ".git"))) {
        throw "No clone of the mods at '$RepoDir'. Run Install-WobblyUpdater.ps1 first."
    }
    Invoke-Tool "git" @("-C", $RepoDir, "fetch", "--quiet", "--no-tags", "origin", $Branch) "Could not get the latest version from GitHub" | Out-Null
    $tip = Get-Commit $RepoDir ("origin/" + $Branch)
    $null = Get-Commit $RepoDir $approved
    if (-not (Test-OnBranch $RepoDir $approved $tip)) {
        throw ("The approved commit {0} is not on GitHub's {1}. Nothing was built. Approve a commit from {1} with Approve-WobblyUpdate.ps1." -f $approved.Substring(0, 7), $Branch)
    }

    # 4. Export exactly that commit and build it. The clone's working folder is never used for the build.
    $buildRoot = Join-Path $script:WobblyHome "build"
    if (Test-Path -LiteralPath $buildRoot) { Remove-Item -LiteralPath $buildRoot -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $buildRoot | Out-Null
    $zip = Join-Path $script:WobblyHome "build.zip"
    if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
    Invoke-Tool "git" @("-C", $RepoDir, "archive", "--format=zip", "-o", $zip, $approved) "Could not export the approved commit" | Out-Null
    Expand-Archive -LiteralPath $zip -DestinationPath $buildRoot -Force
    Remove-Item -LiteralPath $zip -Force

    $project = Join-Path $buildRoot "HouseMenu/HouseMenu.csproj"
    if (-not (Test-Path -LiteralPath $project)) { throw "The approved commit has no HouseMenu\HouseMenu.csproj." }
    Invoke-Tool "dotnet" @("build", $project, "-c", "Release", "-nologo", "-v", "q", "-p:DeployToGame=false") "The approved version did not build" | Out-Null

    $built = Join-Path $buildRoot "HouseMenu/bin/Release/netstandard2.1"
    foreach ($name in $script:ModDllNames) {
        $file = Join-Path $built $name
        if (-not (Test-Path -LiteralPath $file)) { throw "Build finished but $name is missing in $built." }
        if ((Get-Item -LiteralPath $file).Length -eq 0) { throw "Build finished but $name in $built is empty." }
    }

    # 5. The model files: only the expected kinds, only inside the mod's models folder, no links.
    $modelsTo = Join-Path $game.Target "models"
    $modelCopies = New-Object System.Collections.Generic.List[object]
    $modelsFrom = Join-Path $buildRoot "models"
    if (Test-Path -LiteralPath $modelsFrom) {
        $modelsRoot = (Get-Item -LiteralPath $modelsFrom).FullName
        foreach ($f in (Get-ChildItem -LiteralPath $modelsRoot -Recurse -File -Force)) {
            $isModel = ($script:ModelExtensions -contains $f.Extension.ToLowerInvariant()) -or ($script:ModelNames -contains $f.Name.ToLowerInvariant())
            if (-not $isModel) { continue }
            if ($f.Attributes -band [System.IO.FileAttributes]::ReparsePoint) { throw "Model file $($f.FullName) is a link. Nothing was installed." }
            $relative = $f.FullName.Substring($modelsRoot.Length).TrimStart('\', '/')
            $dest = Join-Path $modelsTo $relative
            if (-not (Test-Inside $dest $modelsTo)) { throw "Model file '$relative' would land outside the mod's models folder. Nothing was installed." }
            $modelCopies.Add(@{ From = $f.FullName; To = $dest; Relative = $relative })
        }
    }

    # 6. Building takes a while: if someone started the game meanwhile, change nothing (next run installs it).
    if (Test-GameRunning) {
        Write-Log "Wobbly Life was started while the update was building; nothing was copied. The next run installs it."
        Write-Status "waiting: Wobbly Life was started while the update was building; the next run installs it"
        exit 0
    }

    # 7. Keep the current version, then install. Every write below is checked to be inside the game's mod folders.
    foreach ($p in @($game.Target, $game.History)) {
        if (-not (Test-Inside $p (Join-Path $GameDir "BepInEx"))) { throw "Unexpected folder $p. Nothing was installed." }
    }
    New-Item -ItemType Directory -Force -Path $game.Target | Out-Null
    New-Item -ItemType Directory -Force -Path $game.History | Out-Null
    $oldLabel = "none"
    if (Test-CommitId $installed) { $oldLabel = $installed.Substring(0, 7) }
    $snapshot = Join-Path $game.History ("{0:yyyyMMdd-HHmmss}-{1}" -f (Get-Date), $oldLabel)
    Copy-Item -LiteralPath $game.Target -Destination $snapshot -Recurse -Force
    Write-Log ("Kept the version that was installed ({0}) in {1}" -f $oldLabel, $snapshot)

    try {
        foreach ($name in $script:ModDllNames) {
            Copy-Item -LiteralPath (Join-Path $built $name) -Destination (Join-Path $game.Target $name) -Force
        }
    } catch {
        $why = $_.Exception.Message
        foreach ($name in $script:ModDllNames) {
            $current = Join-Path $game.Target $name
            $kept = Join-Path $snapshot $name
            try {
                if (Test-Path -LiteralPath $kept) { Copy-Item -LiteralPath $kept -Destination $current -Force }
                elseif (Test-Path -LiteralPath $current) { Remove-Item -LiteralPath $current -Force }
            } catch { Write-Log ("Could not put back {0}: {1}" -f $name, $_.Exception.Message) }
        }
        throw ("Copying the new mod files into the game failed, so the ones from before were put back. " + $why)
    }

    $modelsCopied = 0
    foreach ($m in $modelCopies) {
        $same = $false
        if (Test-Path -LiteralPath $m.To) {
            $same = ((Get-Item -LiteralPath $m.To).Length -eq (Get-Item -LiteralPath $m.From).Length) -and ((Get-Sha256 $m.To) -eq (Get-Sha256 $m.From))
        }
        if (-not $same) {
            $destDir = Split-Path $m.To
            if (-not (Test-Path -LiteralPath $destDir)) { New-Item -ItemType Directory -Force -Path $destDir | Out-Null }
            Copy-Item -LiteralPath $m.From -Destination $m.To -Force
            $modelsCopied++
        }
    }

    # Keep only the newest few earlier versions (and only folders inside WobblyMods-history).
    $old = @(Get-ChildItem -LiteralPath $game.History -Directory | Sort-Object Name -Descending | Select-Object -Skip $script:KeepVersions)
    foreach ($d in $old) {
        if (Test-Inside $d.FullName $game.History) { Remove-Item -LiteralPath $d.FullName -Recurse -Force }
    }

    # 8. Older hand-installed copies of our DLLs would load twice: move them out of plugins. Scout stays.
    $stray = Get-ChildItem -Path $game.Plugins -Recurse -Filter "WobblyMods.*.dll" |
        Where-Object { (Get-FullPath $_.DirectoryName) -ne (Get-FullPath $game.Target) -and $_.Name -ne "WobblyMods.Scout.dll" }
    if ($stray) {
        $backup = Join-Path $GameDir ("BepInEx/plugins-backup-auto/{0:yyyyMMdd-HHmmss}" -f (Get-Date))
        New-Item -ItemType Directory -Force -Path $backup | Out-Null
        foreach ($f in $stray) {
            Move-Item -Force -LiteralPath $f.FullName -Destination $backup
            Write-Log ("Moved old copy {0} to {1}" -f $f.FullName, $backup)
        }
    }

    # 9. Done: remember the version, and log what changed.
    Set-Content -LiteralPath $game.Stamp -Value $approved -Encoding ASCII
    $subject = "" + (Invoke-Tool "git" @("-C", $RepoDir, "log", "-1", "--format=%s", $approved) | Select-Object -First 1)
    $changedFiles = @()
    if ((Test-CommitId $installed) -and ($installed -ne $approved)) {
        try { $changedFiles = @(Invoke-Tool "git" @("-C", $RepoDir, "diff", "--name-only", $installed, $approved)) } catch { $changedFiles = @("(could not list: " + $_.Exception.Message + ")") }
    }
    $record = New-Object System.Collections.Generic.List[string]
    $record.Add(("=== {0:yyyy-MM-dd HH:mm:ss}  installed {1} (was {2}): {3}" -f (Get-Date), $approved, $(if ($installed) { $installed } else { "none" }), $subject))
    $record.Add(("    previous version kept in {0}" -f $snapshot))
    foreach ($name in $script:ModDllNames) { $record.Add(("    sha256 {0}  {1}" -f (Get-Sha256 (Join-Path $game.Target $name)), $name)) }
    $record.Add(("    model files copied: {0}" -f $modelsCopied))
    $record.Add(("    changed files in the repo: {0}" -f $changedFiles.Count))
    foreach ($c in $changedFiles) { $record.Add("      " + $c) }
    try { Add-Content -LiteralPath $script:HistoryFile -Value $record } catch { }
    foreach ($l in $record) { Write-Log $l }

    Write-Log ("Installed {0}: {1}" -f $approved.Substring(0, 7), $subject)
    Write-Status ("installed {0}: {1}" -f $approved.Substring(0, 7), $subject)
    exit 0
}
catch {
    $why = "" + $_.Exception.Message
    Write-Log ("FAILED: {0}" -f $why)
    Write-Status ("FAILED: " + $why)
    exit 1
}
