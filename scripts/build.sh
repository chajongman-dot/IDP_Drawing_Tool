#!/usr/bin/env bash
# Build the whole solution. Warnings are errors (Directory.Build.props).
# Env: CONFIGURATION (default Release). Extra args are passed to `dotnet build`.
source "$(dirname "${BASH_SOURCE[0]}")/_common.sh"

dotnet_restore
info "build ($CONFIGURATION)"
dotnet build "$SOLUTION" -c "$CONFIGURATION" --no-restore "$@"
info "build OK"
