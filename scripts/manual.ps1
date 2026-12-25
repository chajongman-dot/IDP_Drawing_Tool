# Regenerate the screenshots of the in-app user manual (src/IdpDrawingTool.Desktop/Manual/img).
# The text lives in Manual/manual.html and is edited by hand; numbers in the pictures must match it.
# Drawings shown are synthetic (tests/IdpDrawingTool.Desktop.Tests/ManualCaptureTests.cs).
. (Join-Path $PSScriptRoot '_common.ps1')

$env:IDP_CAPTURE_DIR = Join-Path $RepoRoot 'src/IdpDrawingTool.Desktop/Manual/img'
if (Test-Path $env:IDP_CAPTURE_DIR) { Remove-Item -Recurse -Force $env:IDP_CAPTURE_DIR }
& (Join-Path $PSScriptRoot 'test.ps1') '--filter' 'FullyQualifiedName~ManualCaptureTests'
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Info "manual images OK: $env:IDP_CAPTURE_DIR"
exit 0
