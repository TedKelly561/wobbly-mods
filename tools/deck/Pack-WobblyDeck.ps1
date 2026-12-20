<#
.SYNOPSIS
    Makes one zip that puts the Wobbly mods on a Steam Deck. Run it on the Windows play computer.

.DESCRIPTION
    Takes what is installed in this computer's game folder right now:
      - the BepInEx 5 loader (winhttp.dll, doorstop_config.ini, .doorstop_version, BepInEx\core)
      - our mods (BepInEx\plugins\WobblyMods: the DLLs and the furniture models)
    and writes WobblyMods-deck-<commit>.zip, with install-wobbly-deck.sh inside it.

    It takes no game files, no settings and no saves, and it changes nothing in the game folder.
    The zip is for the family's own Deck: never commit it.

    On the Deck (Desktop Mode, Konsole), after downloading the zip to Downloads:
        unzip -p ~/Downloads/WobblyMods-deck-*.zip install-wobbly-deck.sh | bash

    Works on Windows PowerShell 5.1 and PowerShell 7.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools\deck\Pack-WobblyDeck.ps1
.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools\deck\Pack-WobblyDeck.ps1 -GameDir "E:\Games\Wobbly Life"
#>
[CmdletBinding()]
param(
    # The game folder. Default: the first of these that exists (the game moved to D: on ROADWS3 on Dec 19).
    [string]$GameDir = "",
    # Where the zip goes. Default: "G:\My Drive\WobblyDeck" when Google Drive is there, else the Desktop.
    [string]$OutDir = ""
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

if (-not $GameDir) {
    foreach ($try in @("D:\SteamLibrary\steamapps\common\Wobbly Life",
                       "C:\Program Files (x86)\Steam\steamapps\common\Wobbly Life")) {
        if (Test-Path -LiteralPath (Join-Path $try "BepInEx")) { $GameDir = $try; break }
    }
    if (-not $GameDir) { throw "Wobbly Life with BepInEx not found on D:\SteamLibrary or C:. Pass -GameDir." }
}

$plugin = Join-Path $GameDir "BepInEx\plugins\WobblyMods"
$core = Join-Path $GameDir "BepInEx\core"
$installer = Join-Path $PSScriptRoot "install-wobbly-deck.sh"

foreach ($need in @((Join-Path $GameDir "winhttp.dll"), (Join-Path $GameDir "doorstop_config.ini"),
                    (Join-Path $core "BepInEx.dll"), (Join-Path $plugin "WobblyMods.HouseMenu.dll"), $installer)) {
    if (-not (Test-Path -LiteralPath $need)) { throw "Missing: $need" }
}

$commit = "unknown"
$stamp = Join-Path $plugin "installed-commit.txt"
if (Test-Path -LiteralPath $stamp) {
    $text = (Get-Content -LiteralPath $stamp -Raw).Trim()
    if ($text.Length -ge 7) { $commit = $text.Substring(0, 7) }
}
$bepinex = [System.Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $core "BepInEx.dll")).FileVersion

if (-not $OutDir) {
    if (Test-Path -LiteralPath "G:\My Drive") { $OutDir = "G:\My Drive\WobblyDeck" }
    else { $OutDir = [Environment]::GetFolderPath("Desktop") }
}
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$zipPath = Join-Path $OutDir ("WobblyMods-deck-{0}.zip" -f $commit)
$tmpPath = $zipPath + ".tmp"
if (Test-Path -LiteralPath $tmpPath) { Remove-Item -LiteralPath $tmpPath -Force }

# Entry names are written with forward slashes by hand: Windows PowerShell 5.1's own zip commands write
# backslashes, which Linux unpacks as odd file names instead of folders.
$count = 0
$zip = [System.IO.Compression.ZipFile]::Open($tmpPath, [System.IO.Compression.ZipArchiveMode]::Create)
try {
    function Add-Bytes([string]$entryName, [byte[]]$bytes) {
        $entry = $zip.CreateEntry($entryName, [System.IO.Compression.CompressionLevel]::Optimal)
        $stream = $entry.Open()
        try { $stream.Write($bytes, 0, $bytes.Length) } finally { $stream.Dispose() }
        $script:count++
    }
    function Add-File([string]$path, [string]$entryName) {
        Add-Bytes $entryName ([System.IO.File]::ReadAllBytes($path))
    }
    function Add-Tree([string]$dir, [string]$entryRoot, [string[]]$skipNames) {
        $base = (Resolve-Path -LiteralPath $dir).Path.TrimEnd('\')
        Get-ChildItem -LiteralPath $base -Recurse -File -Force | ForEach-Object {
            if ($skipNames -contains $_.Name) { return }
            $rel = $_.FullName.Substring($base.Length + 1).Replace('\', '/')
            Add-File $_.FullName ($entryRoot + "/" + $rel)
        }
    }

    # The installer goes in with Unix line endings whatever git did to this copy.
    $sh = [System.IO.File]::ReadAllText($installer).Replace("`r`n", "`n")
    Add-Bytes "install-wobbly-deck.sh" ([System.Text.UTF8Encoding]::new($false).GetBytes($sh))

    $about = "Wobbly mods pack for a Steam Deck`ncommit=$commit`nbepinex=$bepinex`nmade=$(Get-Date -Format 'yyyy-MM-dd HH:mm')`nfrom=$env:COMPUTERNAME`n"
    Add-Bytes "wobbly-deck-pack.txt" ([System.Text.UTF8Encoding]::new($false).GetBytes($about))

    Add-File (Join-Path $GameDir "winhttp.dll") "game/winhttp.dll"
    Add-File (Join-Path $GameDir "doorstop_config.ini") "game/doorstop_config.ini"
    $doorstopVersion = Join-Path $GameDir ".doorstop_version"
    if (Test-Path -LiteralPath $doorstopVersion) { Add-File $doorstopVersion "game/.doorstop_version" }
    Add-Tree $core "game/BepInEx/core" @()
    # update-status.txt is this computer's updater result; the Deck installer writes its own.
    Add-Tree $plugin "game/BepInEx/plugins/WobblyMods" @("update-status.txt")
}
finally {
    $zip.Dispose()
}

if (Test-Path -LiteralPath $zipPath) { Remove-Item -LiteralPath $zipPath -Force }
Move-Item -LiteralPath $tmpPath -Destination $zipPath

$sizeMb = [Math]::Round((Get-Item -LiteralPath $zipPath).Length / 1MB, 1)
Write-Host ("Made {0} ({1} files, {2} MB): mods {3}, BepInEx {4}." -f $zipPath, $count, $sizeMb, $commit, $bepinex)
Write-Host "On the Deck (Desktop Mode): download it to Downloads, open Konsole, and run:"
Write-Host "    unzip -p ~/Downloads/WobblyMods-deck-*.zip install-wobbly-deck.sh | bash"
