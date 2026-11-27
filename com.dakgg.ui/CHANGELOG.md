# Changelog

All notable changes to this package are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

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
