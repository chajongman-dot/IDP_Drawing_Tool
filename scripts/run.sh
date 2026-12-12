#!/usr/bin/env bash
# Run the desktop app for development (Mac/Windows). Not a deployment.
# Env: CONFIGURATION (default Debug for run). Extra args are passed to the app.
CONFIGURATION="${CONFIGURATION:-Debug}"
source "$(dirname "${BASH_SOURCE[0]}")/_common.sh"

dotnet_restore
info "run ($CONFIGURATION)"
dotnet run --project "$DESKTOP_PROJECT" -c "$CONFIGURATION" --no-restore -- "$@"
