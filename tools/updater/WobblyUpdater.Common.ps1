<#
  Shared helpers for the Wobbly Mods updater scripts. Dot-sourced by Update-WobblyMods.ps1,
  Approve-WobblyUpdate.ps1 and Restore-WobblyMods.ps1, which all live in the same folder.

  These scripts run from %LOCALAPPDATA%\WobblyMods\updater\, OUTSIDE the clone they update, so a push to GitHub
  can never replace them. Install-WobblyUpdater.ps1 copies them there; only a person running it changes them.

  Works in Windows PowerShell 5.1 and PowerShell 7. Keep this file plain ASCII.
#>

$script:WobblyHome = Join-Path $env:LOCALAPPDATA "WobblyMods"
$script:ApprovedFile = Join-Path $script:WobblyHome "approved-commit.txt"
$script:HistoryFile = Join-Path $script:WobblyHome "history.txt"
$script:LogFile = Join-Path $script:WobblyHome "update.log"
$script:StatusFile = $null

# The only files that are ever installed. Anything else in the build or the repo is ignored.
$script:ModDllNames = @("WobblyMods.HouseMenu.dll", "WobblyMods.Core.dll", "WobblyMods.BuildMode.Core.dll", "WobblyMods.Visuals.dll")
$script:ModelExtensions = @(".obj", ".mtl", ".png")
$script:ModelNames = @("pack.txt")
# How many earlier installs are kept for Restore-WobblyMods.ps1.
$script:KeepVersions = 3

New-Item -ItemType Directory -Force -Path $script:WobblyHome | Out-Null

function Write-Log([string]$Message) {
    $line = "{0:yyyy-MM-dd HH:mm:ss}  {1}" -f (Get-Date), $Message
    try { Add-Content -Path $script:LogFile -Value $line } catch { }
    Write-Host $line
}

# update-status.txt next to installed-commit.txt, read by HouseMenu\src\UpdateStatus.cs. Two lines. Never throws.
function Write-Status([string]$Result) {
    if (-not $script:StatusFile) { return }
    try {
        $dir = Split-Path $script:StatusFile
        if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
        $oneLine = ($Result -replace "\s+", " ").Trim()
        if ($oneLine.Length -gt 300) { $oneLine = $oneLine.Substring(0, 300) }
        $lines = @(("time=" + (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")), ("result=" + $oneLine))
        Set-Content -LiteralPath $script:StatusFile -Value $lines -Encoding ASCII
    } catch { }
}

# Runs a program; throws with its output if it fails. Returns its normal output lines.
function Invoke-Tool([string]$Exe, [string[]]$Arguments, [string]$What = "") {
    # Windows PowerShell 5.1 turns anything on a program's error stream into a stopping error while
    # ErrorActionPreference is "Stop", even on success (git writes notes there). Only the exit code counts.
    $ErrorActionPreference = "Continue"
    $output = & $Exe @Arguments 2>&1
    $code = $LASTEXITCODE
    $ErrorActionPreference = "Stop"
    if ($code -ne 0) {
        $text = ($output | ForEach-Object { "$_" }) -join "`n"
        if ($What) { $What = $What + ". " }
        throw ("{0}{1} {2} failed (exit {3}):`n{4}" -f $What, $Exe, ($Arguments -join " "), $code, $text)
    }
    return @($output | Where-Object { $_ -isnot [System.Management.Automation.ErrorRecord] } | ForEach-Object { "$_" })
}

function Test-CommitId([string]$Id) {
    return ($Id -match '^[0-9a-f]{40}$')
}

# Full commit id of a name ("origin/main", a full id) in a clone. Throws if it isn't a commit there.
function Get-Commit([string]$Repo, [string]$Name) {
    $id = Invoke-Tool "git" @("-C", $Repo, "rev-parse", "--verify", "--quiet", ($Name + "^{commit}")) "'$Name' is not a commit in '$Repo'" |
        Where-Object { $_ -match '^[0-9a-f]{40}$' } | Select-Object -First 1
    if (-not $id) { throw "Couldn't read which commit '$Name' is in '$Repo'." }
    return [string]$id
}

# True when $Commit is $Tip or one of its ancestors (that is: it is on that branch).
function Test-OnBranch([string]$Repo, [string]$Commit, [string]$Tip) {
    $ErrorActionPreference = "Continue"
    & git -C $Repo merge-base --is-ancestor $Commit $Tip 2>&1 | Out-Null
    $code = $LASTEXITCODE
    $ErrorActionPreference = "Stop"
    return ($code -eq 0)
}

function Read-OneLine([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { return "" }
    return ("" + (Get-Content -LiteralPath $Path -Raw)).Trim()
}

function Test-GameRunning {
    $running = Get-Process -ErrorAction SilentlyContinue | Where-Object { $_.ProcessName -like "Wobbly Life*" }
    if ($running) { return $true }
    return $false
}

# The Wobbly Life folder: any Steam library in libraryfolders.vdf, then the default Steam folder.
function Find-GameDir {
    $candidates = New-Object System.Collections.Generic.List[string]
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
    } catch { }
    $candidates.Add("D:\SteamLibrary\steamapps\common\Wobbly Life")
    $candidates.Add("C:\Program Files (x86)\Steam\steamapps\common\Wobbly Life")
    foreach ($c in $candidates) {
        if (Test-Path (Join-Path $c "BepInEx/core/BepInEx.dll")) { return $c }
    }
    return $null
}

# Full path, with "..", "." and mixed slashes resolved, without touching the disk.
function Get-FullPath([string]$Path) {
    return [System.IO.Path]::GetFullPath($Path)
}

# True when $Path is inside $Folder (or is $Folder). Both are resolved first, so "..\.." can't escape.
function Test-Inside([string]$Path, [string]$Folder) {
    $p = (Get-FullPath $Path).TrimEnd('\', '/')
    $f = (Get-FullPath $Folder).TrimEnd('\', '/')
    if ($p.Equals($f, [System.StringComparison]::OrdinalIgnoreCase)) { return $true }
    return $p.StartsWith($f + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)
}

function Get-Sha256([string]$Path) {
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

# The game folders this updater may write to. Everything it copies or removes must be inside one of these.
function Get-GamePaths([string]$GameDir) {
    $bepinex = Join-Path $GameDir "BepInEx"
    return @{
        Target  = Join-Path $bepinex "plugins/WobblyMods"
        Plugins = Join-Path $bepinex "plugins"
        History = Join-Path $bepinex "WobblyMods-history"
        Stamp   = Join-Path $bepinex "plugins/WobblyMods/installed-commit.txt"
        Status  = Join-Path $bepinex "plugins/WobblyMods/update-status.txt"
    }
}
