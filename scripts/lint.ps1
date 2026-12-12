# Lint: formatting/style check (dotnet format, no changes allowed) + vulnerable package check.
# Env: SKIP_VULN_CHECK=1 to skip the vulnerability check (e.g. mirror without audit data).
# To fix formatting locally: dotnet format IdpDrawingTool.sln
. (Join-Path $PSScriptRoot '_common.ps1')

Invoke-DotnetRestore
Write-Info 'format check (dotnet format --verify-no-changes)'
Invoke-Native 'dotnet' @('format', $Solution, '--verify-no-changes', '--no-restore', '--severity', 'warn')

if ($env:SKIP_VULN_CHECK -eq '1') {
    Write-Info 'vulnerable package check skipped (SKIP_VULN_CHECK=1)'
} else {
    Write-Info 'vulnerable package check'
    $report = & dotnet list $Solution package --vulnerable --include-transitive
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    $report | ForEach-Object { Write-Host $_ }
    if ($report | Select-String -SimpleMatch 'has the following vulnerable packages') {
        Exit-WithError 'vulnerable packages found'
    }
}
Write-Info 'lint OK'
exit 0
