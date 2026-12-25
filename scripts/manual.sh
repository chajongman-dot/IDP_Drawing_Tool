#!/usr/bin/env bash
# Regenerate the screenshots of the in-app user manual (src/IdpDrawingTool.Desktop/Manual/img).
# The text lives in Manual/manual.html and is edited by hand; numbers in the pictures must match it.
# Drawings shown are synthetic (tests/IdpDrawingTool.Desktop.Tests/ManualCaptureTests.cs).
source "$(dirname "${BASH_SOURCE[0]}")/_common.sh"

IMG_DIR="$REPO_ROOT/src/IdpDrawingTool.Desktop/Manual/img"
# Capture into a temporary folder first so that a failed build keeps the current pictures.
IDP_CAPTURE_DIR="$(mktemp -d)"
export IDP_CAPTURE_DIR
trap 'rm -rf "$IDP_CAPTURE_DIR"' EXIT
"$REPO_ROOT/scripts/test.sh" --filter "FullyQualifiedName~ManualCaptureTests"
ls "$IDP_CAPTURE_DIR"/*.png > /dev/null
rm -rf "$IMG_DIR"
mkdir -p "$IMG_DIR"
cp "$IDP_CAPTURE_DIR"/*.png "$IMG_DIR/"
info "manual images OK: $IMG_DIR"
