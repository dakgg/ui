using UnityEngine;
using UnityEngine.UI;
using ViewSystem;

namespace ViewTest
{
    /// <summary>CameraPageView spawns/destroys a companion camera with the page.</summary>
    public class CameraTestPageView : CameraPageView<TestViewCamera>, ILifecycleLogger
    {
        public int UpdateCount { get; set; }
        Text m_Info;

        void Awake()
        {
            ViewTestUI.Fullscreen(transform, new Color(0, 0, 0, 0.25f)); // see-through so the camera colour shows
            var content = ViewTestUI.VerticalPanel(transform, "Camera Page", new Color(0, 0, 0, 0.5f), new Vector2(700, 100), new Vector2(0.5f, 0.5f));
            m_Info = ViewTestUI.Label(content, "Info", "", 18, TextAnchor.MiddleLeft);
            m_Info.gameObject.AddComponent<LayoutElement>().preferredHeight = 50;
            ViewTestUI.Button(content, "Open Info Modal", () => ViewTestActions.OpenInfoModal());
            ViewTestUI.Button(content, "Open PageA (hides this -> camera hidden)", () => ViewTestActions.OpenPageA());
            ViewTestUI.Button(content, "Close this view (Complete)", () => this.Complete());
        }

        public override void OnViewAdded() { base.OnViewAdded(); ViewTestLog.Add(this, "Added"); }
        public override void OnViewRemoved() { ViewTestLog.Add(this, "Removed"); base.OnViewRemoved(); }
        public override void OnViewVisible(bool visible) { base.OnViewVisible(visible); ViewTestLog.Add(this, $"Visible({visible})"); }

        public void OnViewUpdate()
        {
            UpdateCount++;
            if (m_Info != null)
                m_Info.text = $"camera instance={(CameraInstance != null ? "alive" : "none")}  depth={(CameraInstance != null ? CameraInstance.Cam.depth : -1)}  enabled={(CameraInstance != null && CameraInstance.Cam.enabled)}";
        }

        void IViewInitialFocusListener.OnViewInitialFocus() => ViewTestLog.Add(this, "InitialFocus");
        void IViewFocusListener.OnViewFocus(bool focus) => ViewTestLog.Add(this, $"Focus({focus})");
    }
}
