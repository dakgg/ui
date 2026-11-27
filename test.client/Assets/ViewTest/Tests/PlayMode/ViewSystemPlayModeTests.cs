using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using ViewSystem;

namespace ViewTest.Tests
{
    /// <summary>
    /// PlayMode tests for com.dakgg.ui. Views load through Addressables (run "Tools/ViewTest/Setup All" first;
    /// the default "Use Asset Database" play mode script means no content build is needed).
    /// </summary>
    public class ViewSystemPlayModeTests : InputTestFixture
    {
        ViewManager m_Manager;

        [UnitySetUp]
        public IEnumerator SetUpViews()
        {
            ViewTestLog.Clear();
            m_Manager = Object.FindFirstObjectByType<ViewManager>();
            if (m_Manager == null) m_Manager = new GameObject("ViewManager").AddComponent<ViewManager>();
            m_Manager.EscapeControl = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDownViews()
        {
            m_Manager.EscapeControl = false;
            ViewManager.ActiveComplete<ConfirmModalView>();
            ViewManager.ActiveComplete<InfoModalView>();
            ViewManager.ActiveComplete<SpecialPopupView>();
            ViewManager.ActiveComplete<GlobalBannerView>();
            ViewManager.ActiveComplete<CameraTestPageView>();
            ViewManager.ActiveComplete<PageBView>();
            ViewManager.ActiveComplete<PageAView>();
            ViewManager.ActiveComplete<PageCView>();
            ViewManager.ActiveComplete<HomeView>();
            yield return null;
        }

        // ---- helpers -------------------------------------------------------------------------------------------

        static IEnumerator WaitOpen(ViewRequestBase req, float timeout = 10f)
        {
            var end = Time.realtimeSinceStartup + timeout;
            while (!(req.IsOpened && req.View.IsViewActive))
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail($"Timed out opening {req.ViewName}");
                yield return null;
            }
        }

        static Canvas CanvasOf(ViewBase v) => v.GetComponent<Canvas>();

        // ---- open / focus / lifecycle -------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Open_Page_BecomesActiveFocusedAndCurrentPage()
        {
            var req = ViewTestActions.OpenPageA();
            yield return WaitOpen(req);

            Assert.IsInstanceOf<PageAView>(ViewManager.CurrentView);
            Assert.IsTrue(ViewManager.CurrentView.IsViewActive);
            Assert.IsTrue(ViewManager.CurrentView.IsViewFocused);
            Assert.AreSame(ViewManager.CurrentView, ViewManager.CurrentViewPage);
        }

        [UnityTest]
        public IEnumerator Lifecycle_Added_BeforeInitialFocus_BeforeFocus_ThenRemoved()
        {
            // views are cached after first load; drop cached instances so InitialFocus fires for a fresh one
            yield return m_Manager.Clear();
            ViewTestLog.Clear();

            var req = ViewTestActions.OpenPageA();
            yield return WaitOpen(req);

            var added = ViewTestLog.IndexOf("PageAView.Added");
            var initial = ViewTestLog.IndexOf("PageAView.InitialFocus");
            var focus = ViewTestLog.IndexOf("PageAView.Focus(True)");
            Assert.GreaterOrEqual(added, 0, "Added not logged");
            Assert.Greater(initial, added, "InitialFocus should come after Added");
            Assert.Greater(focus, initial, "Focus(true) should come after InitialFocus");

            ((PageAView)req.View).Complete();
            Assert.IsTrue(req.IsCompleted);
            Assert.IsFalse(req.Succeeded);
            Assert.GreaterOrEqual(ViewTestLog.IndexOf("PageAView.Focus(False)"), 0);
            Assert.GreaterOrEqual(ViewTestLog.IndexOf("PageAView.Removed"), 0);
        }

        [UnityTest]
        public IEnumerator Lifecycle_InitialFocus_FiresOnlyOncePerInstance()
        {
            yield return m_Manager.Clear();
            var first = ViewTestActions.OpenPageA();
            yield return WaitOpen(first);
            ((PageAView)first.View).Complete();
            ViewTestLog.Clear();

            var second = ViewTestActions.OpenPageA(); // cached instance is reused
            yield return WaitOpen(second);

            Assert.AreSame(first.View, second.View, "closed views are cached, not re-instantiated");
            Assert.AreEqual(-1, ViewTestLog.IndexOf("PageAView.InitialFocus"), "InitialFocus is a Start() replacement");
            Assert.GreaterOrEqual(ViewTestLog.IndexOf("PageAView.Focus(True)"), 0);
        }

        [UnityTest]
        public IEnumerator OpeningSameViewTwice_LogsError_AndKeepsFirst()
        {
            var first = ViewTestActions.OpenPageA();
            yield return WaitOpen(first);

            LogAssert.Expect(LogType.Error, new Regex("View Operation Has Failed"));
            ViewTestActions.OpenPageA();
            yield return null;

            Assert.IsFalse(first.IsCompleted);
            Assert.IsTrue(first.View.IsViewActive);
        }

        // ---- layers, ordering, visibility, input -----------------------------------------------------------------

        [UnityTest]
        public IEnumerator Page_HidesViewsBehindIt()
        {
            var a = ViewTestActions.OpenPageA();
            yield return WaitOpen(a);
            var b = ViewTestActions.OpenPageB();
            yield return WaitOpen(b);

            Assert.IsFalse(CanvasOf(a.View).enabled, "page behind a page must be hidden");
            Assert.IsTrue(CanvasOf(b.View).enabled);
        }

        [UnityTest]
        public IEnumerator Modal_KeepsPageVisible_ButBlocksItsInput()
        {
            var page = ViewTestActions.OpenPageA();
            yield return WaitOpen(page);
            var modal = ViewTestActions.OpenInfoModal();
            yield return WaitOpen(modal);

            Assert.IsTrue(CanvasOf(page.View).enabled, "page behind a modal stays visible");
            Assert.IsFalse(page.View.GetComponent<CanvasGroup>().blocksRaycasts, "page input must be blocked");
            Assert.IsTrue(modal.View.GetComponent<CanvasGroup>().blocksRaycasts);
            Assert.AreSame(modal.View, ViewManager.CurrentView);
            Assert.AreSame(page.View, ViewManager.CurrentViewPage, "CurrentViewPage ignores modals");
        }

        [UnityTest]
        public IEnumerator ClosingTopView_RestoresFocusAndInputBelow()
        {
            var page = ViewTestActions.OpenPageA();
            yield return WaitOpen(page);
            var modal = ViewTestActions.OpenInfoModal();
            yield return WaitOpen(modal);

            ((InfoModalView)modal.View).Complete();

            Assert.AreSame(page.View, ViewManager.CurrentView);
            Assert.IsTrue(page.View.IsViewFocused);
            Assert.IsTrue(page.View.GetComponent<CanvasGroup>().blocksRaycasts);
        }

        [UnityTest]
        public IEnumerator SortingOrder_StepsByGapWithinLayer()
        {
            var page = ViewTestActions.OpenPageA();
            yield return WaitOpen(page);
            var modal = ViewTestActions.OpenInfoModal();
            yield return WaitOpen(modal);

            Assert.AreEqual(0, CanvasOf(page.View).sortingOrder);
            Assert.AreEqual(10, CanvasOf(modal.View).sortingOrder);
        }

        [UnityTest]
        public IEnumerator SpecialLayer_RendersAboveDefaultLayer()
        {
            var modal = ViewTestActions.OpenInfoModal();
            yield return WaitOpen(modal);
            var special = ViewTestActions.OpenSpecialPopup();
            yield return WaitOpen(special);

            Assert.GreaterOrEqual(CanvasOf(special.View).sortingOrder, 100);
            Assert.Greater(CanvasOf(special.View).sortingOrder, CanvasOf(modal.View).sortingOrder);
            Assert.AreSame(special.View, ViewManager.CurrentView, "Special layer top view takes focus");
        }

        [UnityTest]
        public IEnumerator GlobalView_LivesInDontDestroyOnLoadScene()
        {
            var req = ViewTestActions.OpenGlobalBanner();
            yield return WaitOpen(req);

            Assert.AreEqual("DontDestroyOnLoad", req.View.gameObject.scene.name);
        }

        [UnityTest]
        public IEnumerator SetInputEnable_IsRefCounted()
        {
            var req = ViewTestActions.OpenPageA();
            yield return WaitOpen(req);
            var view = req.View;

            Assert.IsFalse(view.InputLocked);
            view.SetInputEnable(false);
            view.SetInputEnable(false);
            view.SetInputEnable(true);
            Assert.IsTrue(view.InputLocked, "one lock still outstanding");
            Assert.IsFalse(view.GetComponent<CanvasGroup>().blocksRaycasts);
            view.SetInputEnable(true);
            Assert.IsFalse(view.InputLocked);
            Assert.IsTrue(view.GetComponent<CanvasGroup>().blocksRaycasts);
        }

        [UnityTest]
        public IEnumerator UpdateListener_RunsOnlyWhileVisible()
        {
            var a = ViewTestActions.OpenPageA();
            yield return WaitOpen(a);
            var pageA = (PageAView)a.View;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.Greater(pageA.UpdateCount, 0, "visible page should receive OnViewUpdate");

            var b = ViewTestActions.OpenPageB(); // hides A
            yield return WaitOpen(b);
            yield return null;
            var frozen = pageA.UpdateCount;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreEqual(frozen, pageA.UpdateCount, "hidden page must not receive OnViewUpdate");
        }

        // ---- UIAnimation ----------------------------------------------------------------------------------------

        static IEnumerator WaitUntilOrFail(System.Func<bool> condition, string what, float timeout = 3f)
        {
            var end = Time.realtimeSinceStartup + timeout;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail($"Timed out waiting for: {what}");
                yield return null;
            }
        }

        // Same scenarios run for legacy clips (PageA) and non-legacy clips (PageC).
        static ViewRequest OpenAnimated(System.Type t) => t == typeof(PageAView) ? ViewTestActions.OpenPageA() : ViewTestActions.OpenPageC();

        [UnityTest]
        public IEnumerator UIAnimation_AutoPlaysUnfoldWhenVisible_AndDispatchesEvent([Values(typeof(PageAView), typeof(PageCView))] System.Type viewType)
        {
            yield return m_Manager.Clear();
            ViewTestLog.Clear();
            var req = OpenAnimated(viewType);
            yield return WaitOpen(req);
            var group = req.View.GetComponent<CanvasGroup>();

            // UIAnimation (AutoPlayOnlyVisible) plays the unfold clip: event fires mid-clip, ends at alpha 1 / scale 1
            yield return WaitUntilOrFail(() => ViewTestLog.IndexOf($"{viewType.Name}.AnimEvent(mid)") >= 0, "animation event via reflection");
            yield return WaitUntilOrFail(() => Mathf.Approximately(group.alpha, 1f), "unfold finishing at alpha 1");
            Assert.AreEqual(1f, req.View.transform.localScale.x, 0.001f);
            Assert.AreEqual(viewType == typeof(PageAView), req.View.GetComponent<UIAnimation>().AnimationToPlay.legacy);
        }

        [UnityTest]
        public IEnumerator UIAnimation_Samples_IntermediateValues_WhileRunning([Values(typeof(PageAView), typeof(PageCView))] System.Type viewType)
        {
            yield return m_Manager.Clear(); // fresh instance so the unfold plays from the start
            var req = OpenAnimated(viewType);
            yield return WaitOpen(req);
            var group = req.View.GetComponent<CanvasGroup>();

            var sawIntermediate = false;
            var end = Time.realtimeSinceStartup + 3f;
            while (!Mathf.Approximately(group.alpha, 1f) && Time.realtimeSinceStartup < end)
            {
                if (group.alpha > 0.01f && group.alpha < 0.99f) sawIntermediate = true;
                yield return null;
            }
            Assert.IsTrue(sawIntermediate, "alpha should animate through intermediate values, not jump");
            Assert.AreEqual(1f, group.alpha, 0.001f);
        }

        [UnityTest]
        public IEnumerator UIAnimation_AnimationSet_FoldThenUnfold([Values(typeof(PageAView), typeof(PageCView))] System.Type viewType)
        {
            yield return m_Manager.Clear();
            var req = OpenAnimated(viewType);
            yield return WaitOpen(req);
            var page = (PageView)req.View;
            var group = page.GetComponent<CanvasGroup>();
            yield return WaitUntilOrFail(() => Mathf.Approximately(group.alpha, 1f), "initial unfold");

            page.PlayOpenAnimationSet(false); // fold clip
            yield return WaitUntilOrFail(() => Mathf.Approximately(group.alpha, 0f), "fold finishing at alpha 0");
            Assert.AreEqual(0.9f, page.transform.localScale.x, 0.001f);

            page.PlayOpenAnimationSet(true); // unfold clip
            yield return WaitUntilOrFail(() => Mathf.Approximately(group.alpha, 1f), "unfold finishing at alpha 1");
            Assert.AreEqual(1f, page.transform.localScale.x, 0.001f);
        }

        [UnityTest]
        public IEnumerator UIAnimation_ReopeningCachedView_ReplaysUnfold([Values(typeof(PageAView), typeof(PageCView))] System.Type viewType)
        {
            var first = OpenAnimated(viewType);
            yield return WaitOpen(first);
            var group = first.View.GetComponent<CanvasGroup>();
            yield return WaitUntilOrFail(() => Mathf.Approximately(group.alpha, 1f), "first unfold");
            first.View.Complete();

            var second = OpenAnimated(viewType); // cached instance is re-activated
            yield return WaitOpen(second);

            Assert.AreSame(first.View, second.View);
            yield return WaitUntilOrFail(() => Mathf.Approximately(group.alpha, 1f), "page must animate back in (not stay at alpha 0) after re-open");
        }

        // ---- results ------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Confirm_Success_ReturnsResult()
        {
            var req = ViewRequest<bool>.Open<ConfirmModalView>(v => v.Setup("test"));
            yield return WaitOpen(req);

            var view = (ConfirmModalView)req.View;
            view.Success(true);

            Assert.IsTrue(req.IsCompleted);
            Assert.IsTrue(req.TryGetResult(out var result));
            Assert.IsTrue(result);
        }

        [UnityTest]
        public IEnumerator Confirm_Complete_HasNoResult()
        {
            var req = ViewRequest<bool>.Open<ConfirmModalView>(v => v.Setup("test"));
            yield return WaitOpen(req);

            ((ConfirmModalView)req.View).Complete();

            Assert.IsTrue(req.IsCompleted);
            Assert.IsFalse(req.TryGetResult(out _));
        }

        [UnityTest]
        public IEnumerator Confirm_CanBeAwaitedByYield()
        {
            var req = ViewRequest<bool>.Open<ConfirmModalView>(v => v.Setup("test"));
            yield return WaitOpen(req);
            ((ConfirmModalView)req.View).Success(false);

            yield return req; // CustomYieldInstruction: returns immediately once done
            Assert.IsTrue(req.TryGetResult(out var result));
            Assert.IsFalse(result);
        }

        // ---- CloseAll / IViewRoot -------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator CloseAll_KeepsIViewRootView()
        {
            var home = ViewRequest.Open<HomeView>(_ => { });
            yield return WaitOpen(home);
            var page = ViewTestActions.OpenPageA();
            yield return WaitOpen(page);
            var modal = ViewTestActions.OpenInfoModal();
            yield return WaitOpen(modal);

            m_Manager.CloseAll();

            Assert.IsTrue(page.IsCompleted);
            Assert.IsTrue(modal.IsCompleted);
            Assert.IsFalse(home.IsCompleted);
            Assert.IsTrue(home.View.IsViewActive);
            Assert.AreSame(home.View, ViewManager.CurrentView);
        }

        // ---- back button / Escape -------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Escape_ClosesFocusedView_WhenNoBackListener()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var req = ViewTestActions.OpenPageA();
            yield return WaitOpen(req);

            Press(keyboard.escapeKey);
            yield return null;
            yield return null;

            Assert.IsTrue(req.IsCompleted, "Escape should auto-close a view without IViewBackButtonListener");
        }

        [UnityTest]
        public IEnumerator Escape_CallsBackListener_InsteadOfClosing()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var req = ViewTestActions.OpenPageB(); // implements IViewBackButtonListener
            yield return WaitOpen(req);

            Press(keyboard.escapeKey);
            yield return null;
            yield return null;

            Assert.GreaterOrEqual(ViewTestLog.IndexOf("PageBView.BackButton"), 0);
            Assert.IsFalse(req.IsCompleted, "custom back handler must prevent auto-close");
            Assert.IsTrue(ViewManager.TryGetActive<ConfirmModalView>(out _), "PageB asks for confirmation");
        }

        [UnityTest]
        public IEnumerator EscapeControl_DisablesBackButton()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var req = ViewTestActions.OpenPageA();
            yield return WaitOpen(req);
            m_Manager.EscapeControl = true;

            Press(keyboard.escapeKey);
            yield return null;
            yield return null;

            Assert.IsFalse(req.IsCompleted);
        }

        // ---- overlay / camera ---------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Overlay_SitsAboveEveryLayer_AndReplaceKeepsSortingOrder()
        {
            var first = new GameObject("Tooltip1").AddComponent<TooltipOverlay>();
            ViewManager.AddOrReplaceOverlay(first);
            yield return null;

            var order = first.GetComponent<Canvas>().sortingOrder;
            Assert.GreaterOrEqual(order, 200, "overlays start above the two layer bands");
            Assert.IsTrue(ViewManager.TryGetOverlay<TooltipOverlay>(out var found));
            Assert.AreSame(first, found);

            var second = new GameObject("Tooltip2").AddComponent<TooltipOverlay>();
            ViewManager.AddOrReplaceOverlay(second);
            Assert.AreEqual(order, second.GetComponent<Canvas>().sortingOrder);
            Assert.AreSame(second, ViewManager.GetOverlay<TooltipOverlay>());
        }

        [UnityTest]
        public IEnumerator CameraPage_SpawnsCamera_HidesWhenCovered_AndDestroysOnClose()
        {
            var req = ViewTestActions.OpenCameraPage();
            yield return WaitOpen(req);
            var page = (CameraTestPageView)req.View;

            Assert.IsNotNull(page.CameraInstance, "camera should spawn with the page");
            Assert.IsTrue(page.CameraInstance.Cam.enabled);
            var cam = page.CameraInstance;

            var cover = ViewTestActions.OpenPageA(); // PageView hides everything behind it
            yield return WaitOpen(cover);
            yield return null;
            Assert.IsFalse(cam.Cam.enabled, "camera follows page visibility");

            ((PageAView)cover.View).Complete();
            page.Complete();
            yield return null;
            Assert.IsTrue(cam == null, "camera should be destroyed with the page");
        }
    }
}
