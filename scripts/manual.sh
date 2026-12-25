#!/usr/bin/env bash
# Regenerate the screenshots of the in-app user manual (src/IdpDrawingTool.Desktop/Manual/img).
# The text lives in Manual/manual.html and is edited by hand; numbers in the pictures must match it.
# Drawings shown are synthetic (tests/IdpDrawingTool.Desktop.Tests/ManualCaptureTests.cs).
source "$(dirname "${BASH_SOURCE[0]}")/_common.sh"

export IDP_CAPTURE_DIR="$REPO_ROOT/src/IdpDrawingTool.Desktop/Manual/img"
rm -rf "$IDP_CAPTURE_DIR"
"$REPO_ROOT/scripts/test.sh" --filter "FullyQualifiedName~ManualCaptureTests"
info "manual images OK: $IDP_CAPTURE_DIR"
