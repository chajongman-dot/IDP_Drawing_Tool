# Install dependencies: check the .NET SDK and restore NuGet packages.
# Env: NUGET_SOURCE_URL (company NuGet mirror, optional), LOCKED_MODE=1 (fail if lock files would change).
. (Join-Path $PSScriptRoot '_common.ps1')

Write-Info "dotnet SDK: $(dotnet --version)  (global.json requires 10.0.x)"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
if ($env:NUGET_SOURCE_URL) {
    Write-Info 'NuGet source: NUGET_SOURCE_URL (mirror)'
} else {
    Write-Info 'NuGet source: default (nuget.org or user NuGet.Config)'
}
Invoke-DotnetRestore
Write-Info 'setup OK'
exit 0
