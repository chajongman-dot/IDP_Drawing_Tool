# Regenerate the screenshots of the in-app user manual (src/IdpDrawingTool.Desktop/Manual/img).
# The text lives in Manual/manual.html and is edited by hand; numbers in the pictures must match it.
# Drawings shown are synthetic (tests/IdpDrawingTool.Desktop.Tests/ManualCaptureTests.cs).
. (Join-Path $PSScriptRoot '_common.ps1')

$imgDir = Join-Path $RepoRoot 'src/IdpDrawingTool.Desktop/Manual/img'
# Capture into a temporary folder first so that a failed build keeps the current pictures.
$env:IDP_CAPTURE_DIR = Join-Path ([IO.Path]::GetTempPath()) ('idp-manual-' + [Guid]::NewGuid().ToString('N'))
& (Join-Path $PSScriptRoot 'test.ps1') '--filter' 'FullyQualifiedName~ManualCaptureTests'
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
if (-not (Test-Path (Join-Path $env:IDP_CAPTURE_DIR '*.png'))) { Write-Error 'no manual images were produced'; exit 1 }
if (Test-Path $imgDir) { Remove-Item -Recurse -Force $imgDir }
New-Item -ItemType Directory -Force $imgDir | Out-Null
Copy-Item (Join-Path $env:IDP_CAPTURE_DIR '*.png') $imgDir
Remove-Item -Recurse -Force $env:IDP_CAPTURE_DIR
Write-Info "manual images OK: $imgDir"
exit 0
