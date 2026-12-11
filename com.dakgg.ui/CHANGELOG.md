# Changelog

All notable changes to this package are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.6.2] - 2026-12-11

### Fixed
- `CheckBundleDupeDependenciesMultiIsolatedGroups` compile error on Unity 6000.6 (`GUID` moved out of `UnityEditor`). Asset GUIDs are now keyed as `string`, so `GetImplicitAssetsToGroup` returns `Dictionary<string, List<AddressableAssetGroup>>`.

### Removed
- Unused `UIAnimation._isRealtime` field (CS0414 warning).

## [0.6.1] - 2026-12-04

### Fixed
- Compile error in `ViewManager` (`_OnComplete` method group missed by the 0.6.0 rename).

## [0.6.0] - 2026-12-04

### Added
- `UIButton` (color-transition button with long press and click sound hook `UIButton.PlaySound`) and `SafeArea` in `Runtime/Components/`.
- `Unity.TextMeshPro` reference in `Dakgg.UI.asmdef` (used by the `UIButton` editor menu).

### Changed
- Code now follows standard C# conventions: private/protected fields use `_camelCase` (was `m_`/`s_` prefixes), local functions and constants use PascalCase (`ExecutionOrder.Fastest`, was `FASTEST`; `MaxCountPerLayer`). Serialized fields keep their data through `[FormerlySerializedAs("m_...")]`.
- **Breaking:** `ExecutionOrder` constants were renamed to PascalCase (`SYSTEM_LAST` -> `SystemLast`, `SLOWEST` -> `Slowest`, ..., `SYSTEM_INIT` -> `SystemInit`).

## [0.5.0] - 2026-12-02

### Added
- `ReuseScroller` `CenterAlign` option (`m_CenterAlign`) that centers each line on the cross axis of the viewport, e.g. a single-column vertical list.
- Play Mode tests in `test.client` for center alignment (not yet run).

### Removed
- `PageView.m_OpenAnimationSets` and `PageView.PlayOpenAnimationSet()`; `ModalView` and the `AnimationSet` type are unchanged.

## [0.4.0] - 2026-11-27

### Added
- `ReuseScroller<TData, TCell>`, `ReuseCell<TData>`, and cell creation, click, long-press, and selection hooks in the `Dakgg.UI` namespace.
- 43 Play Mode tests in `test.client` covering scroller layouts, cell reuse, list updates, focus, clicks, and scroll forwarding; all pass.
- UIAnimation usage instructions requiring `AnimationClip.legacy = true` for editor editing and preview, with an explanation of the temporary legacy `Animation` component.

### Changed
- Renamed the package display name and documentation title to `dakgg-ui-kit`.

### Fixed
- Scroller bottom-corner padding, normalized visible coordinates, and grid-aware `RefreshCell` positioning.
- Smooth focus direction and interpolation origin, focus bounds, and division by zero when content matches the viewport.
- Long-press release triggering an additional ordinary click.

### Removed
- Custom `ICellDrag*` handlers and drop-destination interfaces; cell drag events forward to the underlying `ScrollRect`.

## [0.3.0] - 2026-11-27

### Changed
- **Breaking:** namespaces unified under `Dakgg.UI` (was `ViewSystem`; `UIAnimation`, `BundleUtility`, `ExecutionOrder`, `TaskExtension` moved from the global namespace into `Dakgg.UI`). Consumers must replace `using ViewSystem;` with `using Dakgg.UI;`.

### Added
- Merged the former `com.dakgg.addressable-packer` package into this package's `Editor/AddressablePacker/` folder (assembly `Dakgg.UI.Editor`): `DirectoryBaseGroupSchema` ("Auto Asset Directory"), `Addressable Packer/...` menu items, and the `CheckBundleDupeDependenciesV2` / `CheckBundleDupeDependenciesMultiIsolatedGroups` Analyze rules.

## [0.2.0] - 2026-11-27

### Added
- `CameraPageView`, `OverlayView`, `ViewLayer`, `ViewRootCanvas`, and view operation/callback types.
- Utilities: `BundleUtility`, `TaskExtension`, `UIAnimation`, `UIVisibility`.

### Changed
- Input handling switched to the Input System package (`com.unity.inputsystem` 1.14.2 dependency).
- Updated README and CLAUDE.md.

### Removed
- `SubView`, `ServiceLocator`, `ServiceLocatorScene`, `Accessor`, and the custom attributes.

## [0.1.0] - 2026-06-19

### Added
- Initial package layout (`Runtime`/`Editor` assemblies, UPM manifest).
- `UIBase` base class with view lifecycle, focus, input-lock, and canvas visibility control.
- `ModalView` and `PageView` view types with Addressables-driven animation sets.
