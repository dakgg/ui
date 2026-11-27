# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Layout

This git repo holds a Unity UPM package plus a Unity project used to test it:

- `com.dakgg.ui/` — the package (`com.dakgg.ui`, "ViewSystem UI Framework"). All source, `package.json`, README and CHANGELOG live here. **Read `com.dakgg.ui/CLAUDE.md` for the architecture** (ViewManager, layer stack, Addressables loading, focus/input refresh).
- `test.client/` — Unity project (URP, Input System, Addressables) that consumes the package through `"com.dakgg.ui": "file:../../com.dakgg.ui"` in `Packages/manifest.json`. Test scenes/views are in `Assets/ViewTest`. Currently untracked in git; its `Library/`, `Temp/`, `Logs/`, generated `*.csproj`/`*.sln` must not be committed.

Because `package.json` is not at the repo root, git-URL installs must use `https://github.com/dakgg/ui.git?path=/com.dakgg.ui` (append `#<tag>` to pin a version).

## Build / test

No CLI build or tests. Open `test.client` in the Unity Editor (package targets Unity 2021.3+) to compile and try views. Unity-generated `.csproj` files are not hand-edited.

## Conventions

- Every asset/script needs its `.meta` file committed (`.gitignore` deliberately does not ignore them); Unity generates them, so new files under `com.dakgg.ui/` should be created or imported via the Editor, or have a `.meta` added.
- When bumping the version, update both `com.dakgg.ui/package.json` and `com.dakgg.ui/CHANGELOG.md`.
- Runtime assembly `Dakgg.UI` (namespace `ViewSystem`) depends on `Unity.Addressables`, `Unity.InputSystem`, `UnityEngine.UI`; keep `package.json` dependencies in sync with `Runtime/Dakgg.UI.asmdef` references.
