# Publish the self-contained app folder and zip it (architecture section 12).
#   .\scripts\publish.ps1 [rid]     rid default: win-x64
# Output: artifacts/publish/IdpDrawingTool-<version>-<rid>/ and artifacts/IdpDrawingTool-<version>-<rid>.zip
# Code signing is NOT done here (undecided, see docs/handoff.md).
$scriptArgs = @($args)   # capture before dot-sourcing (dot-sourcing replaces $args)
. (Join-Path $PSScriptRoot '_common.ps1')

$rid = if ($scriptArgs.Count -ge 1) { [string]$scriptArgs[0] } else { 'win-x64' }
$version = Get-AppVersion
$name = "IdpDrawingTool-$version-$rid"
$publishRoot = Join-Path $ArtifactsDir 'publish'
$outDir = Join-Path $publishRoot $name
$zipPath = Join-Path $ArtifactsDir "$name.zip"

if (Test-Path $outDir) { Remove-Item -Recurse -Force $outDir }
if (Test-Path $zipPath) { Remove-Item -Force $zipPath }
Invoke-DotnetRestore
Write-Info "publish $name (Release, self-contained, folder)"
Invoke-Native 'dotnet' @('publish', $DesktopProject, '-c', 'Release', '-r', $rid, '--self-contained', 'true',
    '-p:PublishSingleFile=false', '-p:PublishTrimmed=false', '-o', $outDir)

Copy-Item -Path (Join-Path $RepoRoot 'THIRD-PARTY-NOTICES.md') -Destination (Join-Path $outDir 'THIRD-PARTY-NOTICES.md')

Write-Info "zip -> artifacts/$name.zip"
Compress-Archive -Path $outDir -DestinationPath $zipPath
Write-Info "publish OK: $zipPath"
exit 0
