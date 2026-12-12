#!/usr/bin/env bash
# Publish the self-contained app folder and zip it (architecture section 12).
#   ./scripts/publish.sh [rid]     rid default: win-x64
# Output: artifacts/publish/IdpDrawingTool-<version>-<rid>/ and artifacts/IdpDrawingTool-<version>-<rid>.zip
# Code signing is NOT done here (undecided, see docs/handoff.md).
source "$(dirname "${BASH_SOURCE[0]}")/_common.sh"

rid="${1:-win-x64}"
version="$(read_version)"
name="IdpDrawingTool-$version-$rid"
publish_root="$ARTIFACTS_DIR/publish"
out_dir="$publish_root/$name"
zip_path="$ARTIFACTS_DIR/$name.zip"

command -v zip >/dev/null 2>&1 || fail "zip command not found"
rm -rf "$out_dir" "$zip_path"
dotnet_restore
info "publish $name (Release, self-contained, folder)"
dotnet publish "$DESKTOP_PROJECT" -c Release -r "$rid" --self-contained true \
  -p:PublishSingleFile=false -p:PublishTrimmed=false -o "$out_dir"

cp "$REPO_ROOT/THIRD-PARTY-NOTICES.md" "$out_dir/THIRD-PARTY-NOTICES.md"

info "zip -> artifacts/$name.zip"
(cd "$publish_root" && zip -qr "$zip_path" "$name")
info "publish OK: $zip_path"
