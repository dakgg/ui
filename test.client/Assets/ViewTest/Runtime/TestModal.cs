using UnityEngine;
using UnityEngine.UI;
using ViewSystem;

namespace ViewTest
{
    /// <summary>Base for modal test views: dim full-screen backdrop (blocks clicks) + centered panel.</summary>
    public abstract class TestModal : ModalView, ILifecycleLogger
    {
        public int UpdateCount { get; set; }

        protected abstract string Title { get; }
        protected virtual Vector2 PanelSize => new Vector2(520, 100);
        protected RectTransform Content { get; private set; }
        protected Text Info { get; private set; }

        protected virtual void Awake()
        {
            ViewTestUI.Fullscreen(transform, new Color(0, 0, 0, 0.55f));
            Content = ViewTestUI.VerticalPanel(transform, Title, new Color(0.18f, 0.2f, 0.28f, 1f), PanelSize, new Vector2(0.5f, 0.5f));
            Info = ViewTestUI.Label(Content, "Info", "", 18, TextAnchor.MiddleCenter);
            Info.gameObject.AddComponent<LayoutElement>().preferredHeight = 60;
            BuildExtra(Content);
        }

        protected virtual void BuildExtra(Transform content) { }

        public virtual void OnViewUpdate()
        {
            UpdateCount++;
            if (Info != null) Info.text = $"sortingOrder={GetComponent<Canvas>().sortingOrder}  focused={IsViewFocused}  inputLocked={InputLocked}";
        }
    }
}
