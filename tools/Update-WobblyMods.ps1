<#
.SYNOPSIS
  Retired. The updater now lives outside the repo, in %LOCALAPPDATA%\WobblyMods\updater\.

.DESCRIPTION
  This file used to be the updater, run by the scheduled task straight from the clone it pulled into. That meant
  anything pushed to GitHub was built and installed on the PC, and could even replace the updater, without
  anyone approving it (security check, Dec 20, 2026).

  The new updater (tools\updater\) installs only a commit a person approved on the PC with
  Approve-WobblyUpdate.ps1, and it runs from a copy outside the clone. Install-WobblyUpdater.ps1 sets it up
  and points the scheduled task at it.

  A PC whose task still runs this file gets here after its next pull. This stub installs nothing: it logs and
  shows in the mod's menu that automatic updates are paused until the new updater is installed. Keep it plain
  ASCII (Windows PowerShell 5.1 runs it).
#>
[CmdletBinding()]
param(
    [string]$RepoDir = "C:\dev\wobbly-mods",
    [string]$Branch = "",
    [string]$GameDir = "",
    [switch]$Force
)

$why = "automatic updates are paused until the new updater is installed: run tools\Install-WobblyUpdater.ps1 from a checkout of main (see tools\README.md)"
try {
    $logDir = Join-Path $env:LOCALAPPDATA "WobblyMods"
    New-Item -ItemType Directory -Force -Path $logDir | Out-Null
    Add-Content -Path (Join-Path $logDir "update.log") -Value ("{0:yyyy-MM-dd HH:mm:ss}  Old updater (in {1}): {2}. Nothing was changed." -f (Get-Date), $RepoDir, $why)
} catch { }
try {
    if ($GameDir -and (Test-Path (Join-Path $GameDir "BepInEx\plugins\WobblyMods"))) {
        $status = Join-Path $GameDir "BepInEx\plugins\WobblyMods\update-status.txt"
        Set-Content -Path $status -Encoding ASCII -Value @(("time=" + (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")), ("result=waiting: " + $why))
    }
} catch { }
Write-Host $why
exit 0
