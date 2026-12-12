# Unit + integration + headless UI tests (all xUnit test projects in the solution).
# PerfTests is a console app and is not run here.
# Env: CONFIGURATION (default Release). Extra args go to `dotnet test`, e.g. --filter "FullyQualifiedName~AC-31".
# Results (TRX): artifacts/test-results/
$scriptArgs = @($args)   # capture before dot-sourcing (dot-sourcing replaces $args)
. (Join-Path $PSScriptRoot '_common.ps1')

$results = Join-Path $ArtifactsDir 'test-results'
if (Test-Path $results) { Remove-Item -Recurse -Force $results }
Invoke-DotnetRestore
Write-Info "test ($Configuration)"
Invoke-Native 'dotnet' (@('test', $Solution, '-c', $Configuration, '--no-restore', '--logger', 'trx', '--results-directory', $results) + $scriptArgs)
Write-Info 'test OK (results: artifacts/test-results)'
exit 0
