<#
.SYNOPSIS
  Runs every check: formatting, analyzers (warnings fail), the mod build, and the tests.

.DESCRIPTION
  Run this before committing. It needs RimWorld installed, because it builds the mod itself.
  GitHub CI runs the same checks except the mod build, its style analyzers, and the integration
  tests, since RimWorld isn't available there.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File ./Tools/Check.ps1
  powershell -ExecutionPolicy Bypass -File ./Tools/Check.ps1 -Fix    # apply formatting fixes instead of only reporting them
#>
param([switch] $Fix)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$projects = @(
    'Source/HandsOnFishing/HandsOnFishing.csproj',
    'Tests/HandsOnFishing.Tests/HandsOnFishing.Tests.csproj',
    'Tools/BalanceBot/BalanceBot.csproj'
)

function Invoke-Step([string] $name, [scriptblock] $action) {
    Write-Host "== $name" -ForegroundColor Cyan
    & $action
    if ($LASTEXITCODE -ne 0) { throw "$name failed." }
}

Push-Location $root
$previousCi = $env:CI
try {
    # Treat every warning as an error, the same as on CI.
    $env:CI = 'true'
    foreach ($project in $projects) {
        if ($Fix) {
            Invoke-Step "Format $project" { dotnet format $project }
        }
        else {
            Invoke-Step "Check formatting of $project" { dotnet format $project --verify-no-changes }
        }
    }
    Invoke-Step 'Build the mod' { dotnet build $projects[0] -c Release -nologo }
    Invoke-Step 'Build the balance bot' { dotnet build $projects[2] -c Release -nologo }
    Invoke-Step 'Run the unit tests' { dotnet test $projects[1] -c Release -nologo --filter 'Category!=Integration' }
    # These read the installed game, and report themselves skipped if it isn't found.
    Invoke-Step 'Run the integration tests' { dotnet test $projects[1] -c Release -nologo --filter 'Category=Integration' }
    Write-Host 'All checks passed.' -ForegroundColor Green
}
finally {
    $env:CI = $previousCi
    Pop-Location
}
