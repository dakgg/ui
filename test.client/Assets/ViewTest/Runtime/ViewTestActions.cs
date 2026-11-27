using System;
using System.Collections;
using UnityEngine;
using ViewSystem;

namespace ViewTest
{
    /// <summary>Everything the test buttons do. Each action exercises one ViewSystem feature.</summary>
    public static class ViewTestActions
    {
        public static ViewRequest OpenPageA() => ViewRequest.Open<PageAView>(_ => { });
        public static ViewRequest OpenPageC() => ViewRequest.Open<PageCView>(_ => { });
        public static ViewRequest OpenPageB() => ViewRequest.Open<PageBView>(_ => { });
        public static ViewRequest OpenCameraPage() => ViewRequest.Open<CameraTestPageView>(_ => { });
        public static ViewRequest OpenInfoModal() => ViewRequest.Open<InfoModalView>(_ => { });
        public static ViewRequest OpenSpecialPopup() => ViewRequest.Open<SpecialPopupView>(_ => { });
        public static ViewRequest OpenGlobalBanner() => ViewRequest.Open<GlobalBannerView>(_ => { });

        /// <summary>Opens a result-returning modal and awaits it (ViewRequest&lt;bool&gt; + Success/Complete).</summary>
        public static async void AskConfirm(string message, Action<bool> onAnswered = null)
        {
            var req = ViewRequest<bool>.Open<ConfirmModalView>(v => v.Setup(message));
            await req;
            if (req.TryGetResult(out var answer))
            {
                ViewTestLog.Add($"Confirm result = {answer}");
                onAnswered?.Invoke(answer);
            }
            else
            {
                ViewTestLog.Add("Confirm cancelled (Complete)");
            }
        }

        /// <summary>SetInputEnable is ref-counted; clicks on this view are ignored while locked.</summary>
        public static IEnumerator LockInput(ViewBase view, float seconds)
        {
            ViewTestLog.Add(view, "InputLock");
            view.SetInputEnable(false);
            yield return new WaitForSecondsRealtime(seconds);
            if (view != null) view.SetInputEnable(true);
            ViewTestLog.Add(view != null ? view.GetType().Name + ".InputUnlock" : "InputUnlock");
        }

        public static void CloseAll()
        {
            var manager = UnityEngine.Object.FindFirstObjectByType<ViewManager>();
            if (manager != null) manager.CloseAll();
        }

        public static void ToggleEscapeControl()
        {
            var manager = UnityEngine.Object.FindFirstObjectByType<ViewManager>();
            if (manager == null) return;
            manager.EscapeControl = !manager.EscapeControl;
            ViewTestLog.Add($"EscapeControl(disabled) = {manager.EscapeControl}");
        }

        public static void ToggleTooltip()
        {
            if (ViewManager.TryGetOverlay<TooltipOverlay>(out var tip)) tip.Toggle();
        }

        /// <summary>Fills a content panel with the full toolbox so every view can reach every feature.</summary>
        public static void BuildMenu(Transform parent)
        {
            var grid = ViewTestUI.ButtonGrid(parent);
            ViewTestUI.Button(grid, "Open PageA", () => OpenPageA());
            ViewTestUI.Button(grid, "Open PageB (custom back)", () => OpenPageB());
            ViewTestUI.Button(grid, "Open PageC (non-legacy anim)", () => OpenPageC());
            ViewTestUI.Button(grid, "Open Camera Page", () => OpenCameraPage());
            ViewTestUI.Button(grid, "Open Info Modal", () => OpenInfoModal());
            ViewTestUI.Button(grid, "Confirm Modal (result)", () => AskConfirm("Proceed?"));
            ViewTestUI.Button(grid, "Special Layer Popup", () => OpenSpecialPopup());
            ViewTestUI.Button(grid, "Global Banner", () => OpenGlobalBanner());
            ViewTestUI.Button(grid, "Toggle Tooltip Overlay", ToggleTooltip);
            ViewTestUI.Button(grid, "Toggle Escape Control", ToggleEscapeControl);
            ViewTestUI.Button(grid, "Close All (keeps IViewRoot)", CloseAll);
        }
    }
}
