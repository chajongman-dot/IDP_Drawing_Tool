# Change the app version. VERSION is the single source; Directory.Build.props reads it at build time.
#   .\scripts\bump-version.ps1 patch|minor|major
#   .\scripts\bump-version.ps1 1.2.3
# Does not commit or tag. Add a CHANGELOG.md entry; tags (vX.Y.Z) are created by a person after merge.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$versionFile = Join-Path (Join-Path $PSScriptRoot '..') 'VERSION'

if ($args.Count -ne 1) { [Console]::Error.WriteLine('usage: bump-version.ps1 patch|minor|major|X.Y.Z'); exit 2 }
$semver = '^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$'

$current = (Get-Content -Raw -Path $versionFile).Trim()
$m = [regex]::Match($current, $semver)
if (-not $m.Success) { [Console]::Error.WriteLine("ERROR: VERSION is not X.Y.Z: '$current'"); exit 1 }
$major = [int]$m.Groups[1].Value; $minor = [int]$m.Groups[2].Value; $patch = [int]$m.Groups[3].Value

$arg = [string]$args[0]
switch ($arg) {
    'major' { $next = "$($major + 1).0.0" }
    'minor' { $next = "$major.$($minor + 1).0" }
    'patch' { $next = "$major.$minor.$($patch + 1)" }
    default {
        if (-not [regex]::IsMatch($arg, $semver)) { [Console]::Error.WriteLine('usage: bump-version.ps1 patch|minor|major|X.Y.Z'); exit 2 }
        $next = $arg
    }
}

# UTF-8 without BOM, LF - same bytes as bump-version.sh writes.
[IO.File]::WriteAllText((Resolve-Path $versionFile).Path, "$next`n", (New-Object System.Text.UTF8Encoding($false)))
Write-Host "==> version: $current -> $next"
Write-Host "    next: add a CHANGELOG.md entry for $next (added/changed/fixed/removed, F-n)."
exit 0
