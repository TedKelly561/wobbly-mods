<#
.SYNOPSIS
  Approve a version of the mods for this PC. The hourly updater installs only what was approved here.

.DESCRIPTION
  Run it yourself, in a normal PowerShell window (no admin needed), after you have reviewed and merged the pull
  request on GitHub:
      powershell -ExecutionPolicy Bypass -File "$env:LOCALAPPDATA\WobblyMods\updater\Approve-WobblyUpdate.ps1"
  It fetches main, shows what would change compared with what is installed (commits and files), points out
  changes to files that run code during the build or on this PC, and asks you to type yes. Then it writes the
  full commit id to %LOCALAPPDATA%\WobblyMods\approved-commit.txt. The next updater run (hourly, or run it by
  hand) installs it.

.PARAMETER Commit
  Approve this commit instead of the newest one on main. It must be on main.
#>
[CmdletBinding()]
param(
    [string]$RepoDir = "C:\dev\wobbly-mods",
    [string]$Branch = "main",
    [string]$GameDir = "",
    [string]$Commit = ""
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "WobblyUpdater.Common.ps1")

if (-not (Test-Path (Join-Path $RepoDir ".git"))) { throw "No clone of the mods at '$RepoDir'. Run Install-WobblyUpdater.ps1 first." }
$env:GIT_TERMINAL_PROMPT = "0"
Invoke-Tool "git" @("-C", $RepoDir, "fetch", "--quiet", "--no-tags", "origin", $Branch) "Could not get the latest version from GitHub" | Out-Null
$tip = Get-Commit $RepoDir ("origin/" + $Branch)
if ($Commit) { $target = Get-Commit $RepoDir $Commit } else { $target = $tip }
if (-not (Test-OnBranch $RepoDir $target $tip)) { throw ("{0} is not on GitHub's {1}. Only commits on {1} can be approved." -f $target.Substring(0, 7), $Branch) }

if (-not $GameDir) { $GameDir = Find-GameDir }
$installed = ""
if ($GameDir) { $installed = Read-OneLine (Get-GamePaths $GameDir).Stamp }
$previouslyApproved = Read-OneLine $script:ApprovedFile

Write-Host ""
Write-Host ("Version to approve: {0}" -f $target)
Write-Host ("  " + ((Invoke-Tool "git" @("-C", $RepoDir, "log", "-1", "--format=%ad  %an  %s", "--date=format:%Y-%m-%d %H:%M", $target)) -join ""))
if ($target -eq $tip) { Write-Host ("  (the newest commit on {0})" -f $Branch) } else { Write-Host ("  ({0} is newer: {1})" -f $Branch, $tip.Substring(0, 7)) }
Write-Host ("Installed now:      {0}" -f $(if ($installed) { $installed } else { "nothing (or unknown)" }))
Write-Host ("Approved before:    {0}" -f $(if ($previouslyApproved) { $previouslyApproved } else { "nothing" }))

$haveBase = $false
if (Test-CommitId $installed) {
    $ErrorActionPreference = "Continue"
    & git -C $RepoDir cat-file -e ($installed + "^{commit}") 2>&1 | Out-Null
    $haveBase = ($LASTEXITCODE -eq 0)
    $ErrorActionPreference = "Stop"
}
if ($haveBase -and $installed -ne $target) {
    Write-Host ""
    Write-Host "Commits since the installed version:"
    Invoke-Tool "git" @("-C", $RepoDir, "log", "--format=  %h %ad %s", "--date=short", ($installed + ".." + $target)) | ForEach-Object { Write-Host $_ }
    $files = @(Invoke-Tool "git" @("-C", $RepoDir, "diff", "--name-only", $installed, $target))
    Write-Host ""
    Write-Host ("Files changed: {0}" -f $files.Count)
    # Files that run code during the build or on this PC deserve the closest look.
    $risky = @($files | Where-Object { $_ -match '\.(csproj|props|targets|sln|ps1|psm1|bat|cmd|sh|exe|dll)$' -or $_ -match '(^|/)(Directory\.Build|nuget\.config|global\.json)' -or $_ -match '^tools/' })
    if ($risky.Count -gt 0) {
        Write-Host ""
        Write-Host "LOOK CLOSELY: these run code during the build or on this PC:" -ForegroundColor Yellow
        foreach ($r in $risky) { Write-Host ("  " + $r) -ForegroundColor Yellow }
    }
    $other = @($files | Where-Object { $risky -notcontains $_ })
    $show = @($other | Select-Object -First 40)
    if ($show.Count -gt 0) { Write-Host ""; Write-Host "Other files:" }
    foreach ($f in $show) { Write-Host ("  " + $f) }
    if ($other.Count -gt $show.Count) { Write-Host ("  ... and {0} more" -f ($other.Count - $show.Count)) }
} elseif ($installed -eq $target) {
    Write-Host ""
    Write-Host "That version is already installed."
} else {
    Write-Host ""
    Write-Host "(The installed version is unknown here, so there is no list of changes.)"
}

Write-Host ""
$answer = "" + (Read-Host ("Approve {0} for this PC? Type yes to approve" -f $target.Substring(0, 7)))
if ($answer.Trim().ToLowerInvariant() -ne "yes") { Write-Host "Not approved. Nothing changed."; exit 1 }
Set-Content -LiteralPath $script:ApprovedFile -Value $target -Encoding ASCII
Write-Log ("Approved {0} for install (was {1})." -f $target, $(if ($previouslyApproved) { $previouslyApproved } else { "nothing" }))
Write-Host "Approved. The updater installs it on its next run (within the hour, when the game is closed)."
Write-Host "To install now (game closed):  Start-ScheduledTask -TaskName 'Wobbly Mods Updater'"
exit 0
