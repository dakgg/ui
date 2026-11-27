using UnityEngine;
using UnityEngine.UI;
using ViewSystem;

namespace ViewTest
{
    /// <summary>Non-stacked OverlayView registered with ViewManager.AddOrReplaceOverlay.</summary>
    public class TooltipOverlay : OverlayView
    {
        GameObject m_Panel;

        protected override void Awake()
        {
            base.Awake();
            var panel = ViewTestUI.Panel(transform, "TooltipPanel", new Color(0.9f, 0.7f, 0.1f, 0.95f), new Vector2(520, 60), new Vector2(0.5f, 1f));
            panel.anchoredPosition = new Vector2(0, -20);
            var label = ViewTestUI.Label(panel, "Text", "Overlay tooltip (above all layers, never blocks input)", 20, TextAnchor.MiddleCenter, Color.black);
            ViewTestUI.Stretch(label.rectTransform);
            m_Panel = panel.gameObject;
            m_Panel.SetActive(false);
        }

        public bool IsShown => m_Panel != null && m_Panel.activeSelf;
        public void Toggle() { if (m_Panel != null) m_Panel.SetActive(!m_Panel.activeSelf); }
    }
}
