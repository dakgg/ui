# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Layout

This git repo holds a Unity UPM package plus a Unity project used to test it:

- `com.dakgg.ui/` — the package (`com.dakgg.ui`, "dakgg-ui-kit"). All source, `package.json`, README and CHANGELOG live here. **Read `com.dakgg.ui/CLAUDE.md` for the architecture** (ViewManager, layer stack, Addressables loading, focus/input refresh).
- `test.client/` — Unity 6000.6.12f1 project (URP, Input System, Addressables) that consumes the package through `"com.dakgg.ui": "file:../../com.dakgg.ui"` in `Packages/manifest.json`. Test scenes/views are in `Assets/ViewTest`. Its `Library/`, `Temp/`, `Logs/`, generated `*.csproj`/`*.sln` must not be committed.

Because `package.json` is not at the repo root, git-URL installs must use `https://github.com/dakgg/ui.git?path=/com.dakgg.ui` (append `#<tag>` to pin a version).

## Build / test

No CLI build or tests. Open `test.client` in the Unity Editor (package targets Unity 2021.3+) to compile and try views. Unity-generated `.csproj` files are not hand-edited.

## Conventions

- Every asset/script needs its `.meta` file committed (`.gitignore` deliberately does not ignore them); Unity generates them, so new files under `com.dakgg.ui/` should be created or imported via the Editor, or have a `.meta` added.
- When bumping the version, update both `com.dakgg.ui/package.json` and `com.dakgg.ui/CHANGELOG.md`.
- UPM releases are automated by `.github/workflows/upm-release.yml` (script: `.github/scripts/upm-release.sh`) on every push to `master` that touches `com.dakgg.ui/**`. If `package.json`'s version has no tag yet it is tagged as is; otherwise the bot bumps the patch version, moves `CHANGELOG.md` `[Unreleased]` into the new version (or lists the commit subjects if it is empty), commits, tags `<version>` and creates a GitHub release. So: write package changes under `[Unreleased]`, bump `package.json` by hand only for minor/major versions, and `git pull` after pushing to pick up the bot's commit.
- Runtime assembly `Dakgg.UI` (namespace `ViewSystem`) depends on `Unity.Addressables`, `Unity.InputSystem`, `UnityEngine.UI`; keep `package.json` dependencies in sync with `Runtime/Dakgg.UI.asmdef` references.
