# Common helpers for scripts/*.ps1. Dot-sourced, not executed.
# Mirror of scripts/_common.sh - keep both in sync. Works on Windows PowerShell 5.1 and PowerShell 7.
# Keep this file ASCII only: Windows PowerShell 5.1 reads BOM-less files as ANSI.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$Solution = Join-Path $RepoRoot 'IdpDrawingTool.sln'
$DesktopProject = Join-Path $RepoRoot 'src/IdpDrawingTool.Desktop/IdpDrawingTool.Desktop.csproj'
$ArtifactsDir = Join-Path $RepoRoot 'artifacts'
$Configuration = if ($env:CONFIGURATION) { $env:CONFIGURATION } else { 'Release' }

# No telemetry from the .NET CLI or the Avalonia build tasks (offline company network, no data leaving the PC).
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$env:AVALONIA_TELEMETRY_OPTOUT = '1'
# English tool output so logs look the same on every machine.
if (-not $env:DOTNET_CLI_UI_LANGUAGE) { $env:DOTNET_CLI_UI_LANGUAGE = 'en' }

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$OutputEncoding = [System.Text.Encoding]::UTF8

function Write-Info([string]$Message) { Write-Host "==> $Message" }

function Exit-WithError([string]$Message, [int]$Code = 1) {
    [Console]::Error.WriteLine("ERROR: $Message")
    exit $Code
}

# Run a native command and stop with its exit code on failure (same as `set -e` in bash).
# Arguments are passed as ONE array so PowerShell does not parse tokens like "-p:Name=Value" itself.
#   Invoke-Native 'dotnet' @('build', $Solution, '-c', 'Release')
function Invoke-Native([string]$FilePath, [string[]]$Arguments = @()) {
    & $FilePath @Arguments
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

function Find-Dotnet {
    if (Get-Command dotnet -ErrorAction SilentlyContinue) { return }
    $candidates = @()
    if ($env:DOTNET_ROOT) { $candidates += (Join-Path $env:DOTNET_ROOT 'dotnet.exe'); $candidates += (Join-Path $env:DOTNET_ROOT 'dotnet') }
    if ($env:ProgramFiles) { $candidates += (Join-Path $env:ProgramFiles 'dotnet/dotnet.exe') }
    if ($env:USERPROFILE) { $candidates += (Join-Path $env:USERPROFILE '.dotnet/dotnet.exe') }
    if ($env:HOME) { $candidates += (Join-Path $env:HOME '.dotnet/dotnet'); $candidates += '/opt/homebrew/opt/dotnet@10/bin/dotnet'; $candidates += '/usr/local/share/dotnet/dotnet' }
    foreach ($c in $candidates) {
        if (Test-Path $c) {
            $env:PATH = (Split-Path $c -Parent) + [IO.Path]::PathSeparator + $env:PATH
            return
        }
    }
    Exit-WithError 'dotnet SDK not found. Install .NET 10 SDK (see README / PROJECT.md section 5).'
}

# Restore NuGet packages.
#  - NUGET_SOURCE_URL set     -> restore only from that source (company mirror). Not stored in the repo.
#  - CI=true or LOCKED_MODE=1 -> --locked-mode: fail if packages.lock.json would change.
function Invoke-DotnetRestore {
    $restoreArgs = @('restore', $Solution)
    if ($env:NUGET_SOURCE_URL) { $restoreArgs += @('--source', $env:NUGET_SOURCE_URL) }
    if ($env:CI -eq 'true' -or $env:LOCKED_MODE -eq '1') { $restoreArgs += '--locked-mode' }
    Invoke-Native 'dotnet' $restoreArgs
}

function Get-AppVersion {
    return (Get-Content -Raw -Path (Join-Path $RepoRoot 'VERSION')).Trim()
}

Find-Dotnet
Set-Location $RepoRoot
