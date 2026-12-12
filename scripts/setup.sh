#!/usr/bin/env bash
# Install dependencies: check the .NET SDK and restore NuGet packages.
# Env: NUGET_SOURCE_URL (company NuGet mirror, optional), LOCKED_MODE=1 (fail if lock files would change).
source "$(dirname "${BASH_SOURCE[0]}")/_common.sh"

info "dotnet SDK: $(dotnet --version)  (global.json requires 10.0.x)"
if [[ -n "${NUGET_SOURCE_URL:-}" ]]; then
  info "NuGet source: NUGET_SOURCE_URL (mirror)"
else
  info "NuGet source: default (nuget.org or user NuGet.Config)"
fi
dotnet_restore
info "setup OK"
