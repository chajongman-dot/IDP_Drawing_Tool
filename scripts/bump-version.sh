#!/usr/bin/env bash
# Change the app version. VERSION is the single source; Directory.Build.props reads it at build time.
#   ./scripts/bump-version.sh patch|minor|major
#   ./scripts/bump-version.sh 1.2.3
# Does not commit or tag. Add a CHANGELOG.md entry; tags (vX.Y.Z) are created by a person after merge.
set -euo pipefail
REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
version_file="$REPO_ROOT/VERSION"

usage() { echo "usage: $0 patch|minor|major|X.Y.Z" >&2; exit 2; }
[[ $# -eq 1 ]] || usage

current="$(tr -d ' \r\n' < "$version_file")"
semver='^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$'
[[ "$current" =~ $semver ]] || { echo "ERROR: VERSION is not X.Y.Z: '$current'" >&2; exit 1; }
major="${BASH_REMATCH[1]}"; minor="${BASH_REMATCH[2]}"; patch="${BASH_REMATCH[3]}"

case "$1" in
  major) next="$((major + 1)).0.0" ;;
  minor) next="$major.$((minor + 1)).0" ;;
  patch) next="$major.$minor.$((patch + 1))" ;;
  *)
    [[ "$1" =~ $semver ]] || usage
    next="$1" ;;
esac

printf '%s\n' "$next" > "$version_file"
echo "==> version: $current -> $next"
echo "    next: add a CHANGELOG.md entry for $next (added/changed/fixed/removed, F-n)."
