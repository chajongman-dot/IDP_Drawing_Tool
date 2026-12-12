#!/usr/bin/env bash
# Unit + integration + headless UI tests (all xUnit test projects in the solution).
# PerfTests is a console app and is not run here.
# Env: CONFIGURATION (default Release). Extra args go to `dotnet test`, e.g. --filter "FullyQualifiedName~AC-31".
# Results (TRX): artifacts/test-results/
source "$(dirname "${BASH_SOURCE[0]}")/_common.sh"

results="$ARTIFACTS_DIR/test-results"
rm -rf "$results"
dotnet_restore
info "test ($CONFIGURATION)"
dotnet test "$SOLUTION" -c "$CONFIGURATION" --no-restore \
  --logger "trx" --results-directory "$results" "$@"
info "test OK (results: artifacts/test-results)"
