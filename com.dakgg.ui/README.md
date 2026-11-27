# dakgg-ui-kit

A view/UI management framework for Unity (uGUI). It provides a stack-based view
manager with focus and input control, layered canvases, back-button handling,
and Addressables-based loading.

> Version: `0.4.0` · Package name: `com.dakgg.ui` · Namespace: `Dakgg.UI` · Assembly: `Dakgg.UI`

## Features

- **Stack-based views** — `ViewManager` keeps views in ordered layers
  (`Default`, `Special`), each with its own canvas sort-order band.
- **View types** — `ViewBase` and its subclasses `ModalView`, `PageView`, and
  `CameraPageView<T>` (a page that spawns a companion camera). `OverlayView` is a
  separate, non-stacked static view type (e.g. tooltips).
- **Awaitable open/close** — `ViewRequest.Open<T>()` returns a request that you
  can `await` or `yield return`. Close or return a result with the `Complete()`,
  `Success()`, and `Success(result)` extension methods; typed results via
  `ViewRequest<T>`.
- **Lifecycle via interfaces** — opt into events by implementing marker
  interfaces (`IViewAddedListener`, `IViewInitialFocusListener`,
  `IViewFocusListener`, `IViewBackButtonListener`, `IViewUpdateListener`,
  `IViewVisibleListener`, …) — no base-method overrides needed.
- **Focus, visibility & input control** — a single refresh pass recomputes the
  focused view, hides views behind a `HideBehindViews` page, and toggles raycast
  blocking per view. Per-view input can be locked with `SetInputEnable`.
- **Back button & orientation** — the focused view receives the Escape/back
  button (auto-closes if unhandled); `ViewManager.OnOrientationChange` fires on
  screen rotation.
- **Addressables** — views load from Addressables using the key
  `{TypeName}@View` (override the path with `[ViewLoad("…")]`). `BundleUtility`
  wraps load/instantiate/release with automatic handle cleanup.
- **UI animation** — `UIAnimation` samples legacy `AnimationClip`s manually
  (timescale-independent) and dispatches animation events by reflection;
  `AnimationSet` pairs fold/unfold clips for open/close.
- **Reusable scrolling** — `ReuseScroller<TData, TCell>` reuses cells for horizontal
  and vertical lists/grids, with four start corners, selection, focus, and long-press events.

## Installation (UPM)

Add the package to your project's `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.dakgg.ui": "https://github.com/dakgg/ui.git?path=/com.dakgg.ui"
  }
}
```

Or in the Unity Editor: **Window → Package Manager → + → Add package from git URL…**
and enter `https://github.com/dakgg/ui.git?path=/com.dakgg.ui`.

To pin a published version, append its tag (for example, `...ui.git?path=/com.dakgg.ui#0.4.0` once that tag is published).

### Requirements

- Unity **2021.3** or newer
- `com.unity.addressables` (1.19.19)

## Usage

A `ViewManager` and a `ViewRootCanvas` must exist in the scene (the root canvas
prefab is loaded from `Resources/ViewRootCanvas`). Then:

```csharp
using Dakgg.UI;

// Define a view. The Addressables key defaults to "SettingsView@View".
public class SettingsView : PageView, IViewInitialFocusListener
{
    public void OnViewInitialFocus() { /* Start() replacement */ }
}

// Open it (awaitable or yieldable).
await ViewRequest.Open<SettingsView>(view => { /* configure before show */ });

// A view that returns a result.
public class ConfirmView : ModalView, IViewResult<bool>
{
    public void OnYes() => this.Success(true);
    public void OnNo()  => this.Complete();   // cancelled
}

var req = ViewRequest<bool>.Open<ConfirmView>();
await req;
if (req.TryGetResult(out var ok) && ok) { /* confirmed */ }
```

### UIAnimation clips

**Set `AnimationClip.legacy = true` for every clip assigned to `UIAnimation`,
including `AnimationToPlay`, `EditingClips`, and clips used by a view's `AnimationSet`.**
For clips created in code:

```csharp
var clip = new AnimationClip { legacy = true };
```

This is required for the editor editing and preview workflow: `UIAnimation`
creates a temporary legacy `Animation` component and registers the clips with
`AnimationUtility.SetAnimationClips`. That component accepts only Legacy clips,
and `UIAnimation.CollectClips()` explicitly excludes clips with `legacy = false`.
Without this setting, the clip is omitted from the Animation window's clip list
for that component, so it cannot be selected there for editing and preview.

Runtime playback uses `AnimationClip.SampleAnimation` directly and can sample
non-Legacy clips, but use `legacy = true` so editor authoring and runtime playback
share the same clips. An Animator Controller is not required by `UIAnimation`.

## Layout

```
Runtime/Core/    Dakgg.UI         — ViewManager, ViewBase, ModalView, PageView,
                                    ViewLayer, ViewRequest, OverlayView, …
Runtime/Utils/                    — BundleUtility, UIAnimation, UIVisiblity, …
Runtime/ReuseScroller/            — ReuseScroller, ReuseCell, cell event interfaces
Editor/          Dakgg.UI.Editor  — editor-only assembly
Editor/AddressablePacker/         — Addressables editor tooling (see below)
```

## Addressable Packer (Editor)

Editor-only Addressables tooling (merged from `com.dakgg.addressable-packer`; Addressables 1.19.19).

### Directory-based groups

1. Create an Addressable group (Window → Asset Management → Addressables → Groups).
2. Add the **Auto Asset Directory** schema to the group.
3. Set **Directory Path**, **Recursive** (default on) and an optional comma-separated **Extensions** filter (e.g. `png, prefab`).
4. Run **`Addressable Packer → Rebuild Addressables Directory Groups`** (or *CONTEXT → AddressableAssetSettings → Rebuild Directory Groups*).

Each entry's address is its path relative to the owning directory (no extension) suffixed with `@{GroupName}`, plus a `${GroupName}` label. Nested directory-groups win over ancestors. Manually-managed groups are untouched.

### Resolve duplicate dependencies

- **`Addressable Packer → Resolve Addressables Duplicate Assets`** runs *Check Duplicate Bundle Dependencies V2* and auto-fixes: duplicates are grouped by their set of bundle parents and packed into a `Duplicate Assets Sorted By Label` group.
- Both custom rules (*V2* and *Multi-Isolated Groups*) also appear in the Addressables **Analyze** window.

The Analyze rules subclass Unity's internal analyze infrastructure; re-validate if you bump `com.unity.addressables`.

## License

[MIT](LICENSE.md)
