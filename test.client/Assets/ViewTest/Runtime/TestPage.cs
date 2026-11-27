using UnityEngine;
using UnityEngine.UI;
using ViewSystem;

namespace ViewTest
{
    /// <summary>Base for full-screen test pages: stretches itself, builds a menu, shows live state.</summary>
    public abstract class TestPage : PageView, ILifecycleLogger
    {
        public int UpdateCount { get; set; }

        protected abstract string Title { get; }
        protected virtual Color Background => new Color(0.12f, 0.14f, 0.2f, 1f);
        protected RectTransform Content { get; private set; }
        Text m_Info;

        protected virtual void Awake()
        {
            ViewTestUI.Fullscreen(transform, Background);
            Content = ViewTestUI.VerticalPanel(transform, Title, new Color(0, 0, 0, 0.35f), new Vector2(700, 100), new Vector2(0.5f, 0.5f));
            m_Info = ViewTestUI.Label(Content, "Info", "", 18, TextAnchor.MiddleLeft);
            m_Info.gameObject.AddComponent<LayoutElement>().preferredHeight = 70;
            ViewTestActions.BuildMenu(Content);
            BuildExtra(Content);
        }

        protected virtual void BuildExtra(Transform content)
        {
            ViewTestUI.Button(content, "Close this view (Complete)", () => this.Complete());
        }

        // IViewUpdateListener - only runs while this page's canvas is visible
        public virtual void OnViewUpdate()
        {
            UpdateCount++;
            if (m_Info == null) return;
            m_Info.text = $"sortingOrder={GetComponent<Canvas>().sortingOrder}  focused={IsViewFocused}  inputLocked={InputLocked}\n" +
                          $"updates while visible={UpdateCount}";
        }
    }
}
