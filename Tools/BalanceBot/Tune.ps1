<#
.SYNOPSIS
  Runs the balance bot with changed game constants, to compare tunings side by side.

.DESCRIPTION
  Each set names constants from Source/HandsOnFishing/FishingMinigame.cs and new values for them.
  The script builds a changed copy of the game rules for each set and runs the bot on it.
  The real source file is never modified.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -Command "./Tools/BalanceBot/Tune.ps1 -Sets 'StrengthCommon=0.3;StrengthPerRarity=0.12', 'ZoneHeightMaster=0.28' -Difficulty 0.5,1"
#>
param(
    [Parameter(Mandatory)] [string[]] $Sets,
    [float[]] $Difficulty = @(1),
    [int[]] $Skills = @(0, 2, 5, 10, 20),
    [int] $Games = 1000
)

$ErrorActionPreference = 'Stop'
$rules = Join-Path $PSScriptRoot '..\..\Source\HandsOnFishing\FishingMinigame.cs'
$original = [IO.File]::ReadAllText($rules)
$copy = Join-Path ([IO.Path]::GetTempPath()) 'HandsOnFishing-Tune-FishingMinigame.cs'
$project = Join-Path $PSScriptRoot 'BalanceBot.csproj'
$inv = [Globalization.CultureInfo]::InvariantCulture

try {
    foreach ($set in $Sets) {
        $text = $original
        foreach ($pair in $set.Split(';', [StringSplitOptions]::RemoveEmptyEntries)) {
            $name, $value = $pair.Split('=').Trim()
            $pattern = "(const float $name = )-?[0-9.]+f"
            if ($text -notmatch $pattern) { throw "No float constant named '$name' in FishingMinigame.cs." }
            $text = [regex]::Replace($text, $pattern, "`${1}${value}f")
        }
        [IO.File]::WriteAllText($copy, $text)
        "=== $set"
        dotnet run --project $project -c Release "-p:GameRules=$copy" -- `
            --difficulty (($Difficulty | ForEach-Object { $_.ToString($inv) }) -join ',') `
            --skills ($Skills -join ',') --games $Games
        if ($LASTEXITCODE -ne 0) { throw "The balance bot failed for set '$set'." }
    }
}
finally {
    Remove-Item $copy -ErrorAction SilentlyContinue
}
