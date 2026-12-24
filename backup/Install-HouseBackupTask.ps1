<#
Sets up the automatic house backup: a scheduled task that runs Backup-WobblyHouse.ps1 every 30 minutes (missed runs start when the PC is back on).
It runs as you, hidden, and only reads the game's Save folder. Remove it any time:  .\Install-HouseBackupTask.ps1 -Remove
Try without changing anything:  .\Install-HouseBackupTask.ps1 -WhatIf
#>
[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [string]$Dest = "C:\dev\wobbly-save-backups\auto",
    [string]$MirrorTo = "",
    [string]$ScriptDir = "C:\dev\wobbly-save-backups\auto-tool",
    [switch]$Remove
)
$ErrorActionPreference = "Stop"
$taskName = "Wobbly House Backup"
if ($Remove) {
    if ($PSCmdlet.ShouldProcess($taskName, "Remove scheduled task")) { Unregister-ScheduledTask -TaskName $taskName -Confirm:$false; "Removed. Existing snapshots were not touched." }
    return
}
# The task runs a COPY of the script, so a later change in the repo (or the hourly updater) can't change what it runs.
if ($PSCmdlet.ShouldProcess($ScriptDir, "Copy Backup-WobblyHouse.ps1 there")) {
    New-Item -ItemType Directory -Path $ScriptDir -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot "Backup-WobblyHouse.ps1") -Destination $ScriptDir -Force
}
$taskArgs = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$(Join-Path $ScriptDir 'Backup-WobblyHouse.ps1')`" -Dest `"$Dest`""
if ($MirrorTo) { $taskArgs += " -MirrorTo `"$MirrorTo`"" }
$action = New-ScheduledTaskAction -Execute "powershell.exe" -Argument $taskArgs
$t2 = New-ScheduledTaskTrigger -Once -At (Get-Date).Date -RepetitionInterval (New-TimeSpan -Minutes 30)
$settings = New-ScheduledTaskSettingsSet -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Minutes 10)
if ($PSCmdlet.ShouldProcess($taskName, "Register scheduled task (every 30 min, no admin needed)")) {
    Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $t2 -Settings $settings -Description "Backs up Wobbly Life's Save folder (never the logs)." -Force | Out-Null
    "Installed. Runs every 30 minutes (missed runs start when the PC is back on)."
}
