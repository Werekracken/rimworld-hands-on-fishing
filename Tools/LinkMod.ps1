<#
.SYNOPSIS
  Makes the mod appear in RimWorld's Mods folder, showing only the files that get published.

.DESCRIPTION
  Builds Publish/HandsOnFishing in the repo: a folder of links to the mod's own files (About,
  1.7, Defs, Languages, Patches, and LICENSE). Then points RimWorld's Mods/HandsOnFishing at it.

  Because they're links, builds and edits show up in the game straight away. And because the
  folder holds nothing else, RimWorld's Workshop uploader (which uploads everything in the mod's
  folder) can't pick up .git, Source/obj (which has local file paths), Tests, or Tools.

  Safe to run again at any time, for example after adding a new top-level mod folder.
  Needs no administrator rights.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File ./Tools/LinkMod.ps1
  powershell -ExecutionPolicy Bypass -File ./Tools/LinkMod.ps1 -RimWorldDir "D:\Games\RimWorld"
#>
param(
    [string] $RimWorldDir = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
# What gets published. Keep in step with the README's "Publishing" section.
$folders = @('About', '1.7', 'Defs', 'Languages', 'Patches')
$files = @('LICENSE')

$publish = Join-Path $root 'Publish\HandsOnFishing'
$modLink = Join-Path $RimWorldDir 'Mods\HandsOnFishing'

if (-not (Test-Path (Join-Path $RimWorldDir 'Mods'))) {
    throw "No Mods folder in $RimWorldDir. Pass -RimWorldDir if RimWorld is installed elsewhere."
}

# Rebuild the publish folder from scratch. It only ever holds links, so removing them is safe.
if (Test-Path $publish) {
    Get-ChildItem $publish -Force | ForEach-Object {
        if ($_.LinkType) { $_.Delete() } else { Remove-Item $_.FullName -Force }
    }
}
else {
    New-Item -ItemType Directory -Path $publish | Out-Null
}
foreach ($folder in $folders) {
    New-Item -ItemType Junction -Path (Join-Path $publish $folder) -Target (Join-Path $root $folder) | Out-Null
}
foreach ($file in $files) {
    New-Item -ItemType HardLink -Path (Join-Path $publish $file) -Target (Join-Path $root $file) | Out-Null
}

# Point the Mods folder entry at it. Only ever replace a link, never a real folder.
$existing = Get-Item $modLink -Force -ErrorAction SilentlyContinue
if ($existing) {
    if (-not $existing.LinkType) {
        throw "$modLink is a real folder, not a link. Move it out of the way first."
    }
    $existing.Delete()
}
New-Item -ItemType Junction -Path $modLink -Target $publish | Out-Null

Write-Host "RimWorld's Mods\HandsOnFishing now shows only: $(($folders + $files) -join ', ')" -ForegroundColor Green
