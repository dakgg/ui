#!/usr/bin/env bash
# Releases com.dakgg.ui as a UPM version: tag "<version>" + GitHub release.
#
# - package.json version has no tag yet  -> tag it as is (manual bump).
# - version already tagged but the package changed since that tag
#                                        -> bump patch, move CHANGELOG [Unreleased]
#                                           into the new version, commit, tag.
# - nothing changed since the tag        -> do nothing.
#
# DRY_RUN=1 edits files but skips commit, tag, push and release.
set -euo pipefail

PKG_DIR=com.dakgg.ui
PKG_JSON=$PKG_DIR/package.json
CHANGELOG=$PKG_DIR/CHANGELOG.md
DRY_RUN=${DRY_RUN:-0}

cd "$(git rev-parse --show-toplevel)"

version=$(jq -r .version "$PKG_JSON")

if git rev-parse -q --verify "refs/tags/$version" >/dev/null; then
  if git diff --quiet "$version" HEAD -- "$PKG_DIR"; then
    echo "No changes in $PKG_DIR since $version; nothing to release."
    exit 0
  fi

  IFS=. read -r major minor patch <<<"$version"
  new="$major.$minor.$((patch + 1))"
  today=$(date -u +%Y-%m-%d)
  echo "Auto-bumping $version -> $new"

  tmp=$(mktemp)
  jq --arg v "$new" '.version = $v' "$PKG_JSON" >"$tmp" && mv "$tmp" "$PKG_JSON"

  # Body of [Unreleased]; when empty, list the package commits since the last tag.
  unreleased=$(awk '/^## \[Unreleased\]/{f=1;next} /^## \[/{f=0} f' "$CHANGELOG" | sed '/^[[:space:]]*$/d')
  if [ -z "$unreleased" ]; then
    notes=$(git log --no-merges --format='- %s' "$version"..HEAD -- "$PKG_DIR")
    body=$'### Changed\n'"$notes"
  else
    body=""
  fi

  BODY="$body" awk -v ver="$new" -v date="$today" '
    /^## \[Unreleased\]/ {
      print; print ""; print "## [" ver "] - " date
      if (ENVIRON["BODY"] != "") { print ""; print ENVIRON["BODY"]; print "" }
      skip_blank = 1; next
    }
    skip_blank && /^[[:space:]]*$/ { next }
    { skip_blank = 0 }
    { print }
  ' "$CHANGELOG" >"$tmp"
  # keep one blank line before the first entry under the new heading
  awk 'prev ~ /^## \[/ && $0 !~ /^[[:space:]]*$/ {print ""} {print; prev=$0}' "$tmp" >"$CHANGELOG"
  rm -f "$tmp"

  version=$new
  if [ "$DRY_RUN" != 1 ]; then
    git add "$PKG_JSON" "$CHANGELOG"
    git commit -m "$version: release com.dakgg.ui [skip ci]"
  fi
fi

notes=$(awk -v ver="$version" '
  index($0, "## [" ver "]") == 1 {f=1; next}
  /^## \[/ {f=0}
  f' "$CHANGELOG" | sed '/./,$!d')
if [ -z "$notes" ]; then
  prev=$(git describe --tags --abbrev=0 HEAD^ 2>/dev/null || true)
  notes=$(git log --no-merges --format='- %s' ${prev:+"$prev"..HEAD} -- "$PKG_DIR")
fi

if [ "$DRY_RUN" = 1 ]; then
  echo "DRY_RUN: would tag $version with notes:"
  echo "$notes"
  exit 0
fi

git tag "$version"
git push origin HEAD "refs/tags/$version"
gh release create "$version" --title "$version" --notes "$notes"
