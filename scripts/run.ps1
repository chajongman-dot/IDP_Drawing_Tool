# Run the desktop app for development (Mac/Windows). Not a deployment.
# Env: CONFIGURATION (default Debug for run). Extra args are passed to the app.
$scriptArgs = @($args)   # capture before dot-sourcing (dot-sourcing replaces $args)
if (-not $env:CONFIGURATION) { $env:CONFIGURATION = 'Debug'; $resetConfiguration = $true } else { $resetConfiguration = $false }
. (Join-Path $PSScriptRoot '_common.ps1')
if ($resetConfiguration) { Remove-Item Env:CONFIGURATION }

Invoke-DotnetRestore
Write-Info "run ($Configuration)"
Invoke-Native 'dotnet' (@('run', '--project', $DesktopProject, '-c', $Configuration, '--no-restore', '--') + $scriptArgs)
exit 0
