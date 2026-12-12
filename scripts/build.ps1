# Build the whole solution. Warnings are errors (Directory.Build.props).
# Env: CONFIGURATION (default Release). Extra args are passed to `dotnet build`.
$scriptArgs = @($args)   # capture before dot-sourcing (dot-sourcing replaces $args)
. (Join-Path $PSScriptRoot '_common.ps1')

Invoke-DotnetRestore
Write-Info "build ($Configuration)"
Invoke-Native 'dotnet' (@('build', $Solution, '-c', $Configuration, '--no-restore') + $scriptArgs)
Write-Info 'build OK'
exit 0
