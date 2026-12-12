#!/usr/bin/env bash
# Lint: formatting/style check (dotnet format, no changes allowed) + vulnerable package check.
# Env: SKIP_VULN_CHECK=1 to skip the vulnerability check (e.g. mirror without audit data).
# To fix formatting locally: dotnet format IdpDrawingTool.sln
source "$(dirname "${BASH_SOURCE[0]}")/_common.sh"

dotnet_restore
info "format check (dotnet format --verify-no-changes)"
dotnet format "$SOLUTION" --verify-no-changes --no-restore --severity warn

if [[ "${SKIP_VULN_CHECK:-}" == "1" ]]; then
  info "vulnerable package check skipped (SKIP_VULN_CHECK=1)"
else
  info "vulnerable package check"
  report="$(dotnet list "$SOLUTION" package --vulnerable --include-transitive)"
  printf '%s\n' "$report"
  if grep -q 'has the following vulnerable packages' <<<"$report"; then
    fail "vulnerable packages found"
  fi
fi
info "lint OK"
