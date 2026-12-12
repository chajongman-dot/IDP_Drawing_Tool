#!/usr/bin/env bash
# Common helpers for scripts/*.sh. Sourced, not executed.
# Mirror of scripts/_common.ps1 - keep both in sync.
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
SOLUTION="$REPO_ROOT/IdpDrawingTool.sln"
DESKTOP_PROJECT="$REPO_ROOT/src/IdpDrawingTool.Desktop/IdpDrawingTool.Desktop.csproj"
ARTIFACTS_DIR="$REPO_ROOT/artifacts"
CONFIGURATION="${CONFIGURATION:-Release}"

# No telemetry from the .NET CLI or the Avalonia build tasks (offline company network, no data leaving the PC).
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1
export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
export AVALONIA_TELEMETRY_OPTOUT=1
# English tool output so logs look the same on every machine.
export DOTNET_CLI_UI_LANGUAGE="${DOTNET_CLI_UI_LANGUAGE:-en}"

info() { printf '==> %s\n' "$*"; }
fail() { printf 'ERROR: %s\n' "$*" >&2; exit 1; }

# Find dotnet: PATH first, then common install locations (Homebrew dotnet@10 is keg-only).
find_dotnet() {
  if command -v dotnet >/dev/null 2>&1; then return 0; fi
  local candidate
  for candidate in \
    "${DOTNET_ROOT:-}/dotnet" \
    "$HOME/.dotnet/dotnet" \
    "/opt/homebrew/opt/dotnet@10/bin/dotnet" \
    "/usr/local/opt/dotnet@10/bin/dotnet" \
    "/usr/local/share/dotnet/dotnet" \
    "/usr/share/dotnet/dotnet"; do
    if [[ -x "$candidate" ]]; then
      export PATH="$(dirname "$candidate"):$PATH"
      return 0
    fi
  done
  fail "dotnet SDK not found. Install .NET 10 SDK (see README / PROJECT.md section 5)."
}

# Restore NuGet packages.
#  - NUGET_SOURCE_URL set   -> restore only from that source (company mirror). Not stored in the repo.
#  - CI=true or LOCKED_MODE=1 -> --locked-mode: fail if packages.lock.json would change.
dotnet_restore() {
  local args=("$SOLUTION")
  if [[ -n "${NUGET_SOURCE_URL:-}" ]]; then
    args+=(--source "$NUGET_SOURCE_URL")
  fi
  if [[ "${CI:-}" == "true" || "${LOCKED_MODE:-}" == "1" ]]; then
    args+=(--locked-mode)
  fi
  dotnet restore "${args[@]}"
}

read_version() {
  tr -d ' \r\n' < "$REPO_ROOT/VERSION"
}

find_dotnet
cd "$REPO_ROOT"
