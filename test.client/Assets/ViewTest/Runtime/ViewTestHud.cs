using System.Text;
using UnityEngine;
using UnityEngine.UI;
using ViewSystem;

namespace ViewTest
{
    /// <summary>Always-on-top debug HUD (an OverlayView, so it never blocks input).</summary>
    public class ViewTestHud : OverlayView
    {
        Text m_Text;
        readonly StringBuilder m_Sb = new();

        protected override void Awake()
        {
            base.Awake();
            var panel = ViewTestUI.Panel(transform, "HudPanel", new Color(0, 0, 0, 0.6f), new Vector2(640, 520), new Vector2(0f, 0f));
            panel.anchoredPosition = new Vector2(10, 10);
            m_Text = ViewTestUI.Label(panel, "Text", "", 15, TextAnchor.LowerLeft);
            ViewTestUI.Stretch(m_Text.rectTransform);
            m_Text.rectTransform.offsetMin = new Vector2(8, 8);
            m_Text.rectTransform.offsetMax = new Vector2(-8, -8);
            m_Text.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        void Update()
        {
            var current = ViewManager.CurrentView;
            var page = ViewManager.CurrentViewPage;
            m_Sb.Clear();
            m_Sb.AppendLine($"CurrentView : {(current != null ? current.GetType().Name : "-")}");
            m_Sb.AppendLine($"CurrentPage : {(page != null ? page.GetType().Name : "-")}   (Esc = back)");
            m_Sb.AppendLine("--- log ---");
            const int shown = 16;
            for (int i = Mathf.Max(0, ViewTestLog.Lines.Count - shown); i < ViewTestLog.Lines.Count; i++)
                m_Sb.AppendLine(ViewTestLog.Lines[i]);
            m_Text.text = m_Sb.ToString();
        }
    }
}
