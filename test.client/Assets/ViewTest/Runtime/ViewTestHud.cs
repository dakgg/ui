using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Dakgg.UI;

namespace ViewTest
{
    /// <summary>Always-on-top debug HUD (an OverlayView, so it never blocks input).</summary>
    public class ViewTestHud : OverlayView
    {
        Text _text;
        readonly StringBuilder _sb = new();

        protected override void Awake()
        {
            base.Awake();
            var panel = ViewTestUI.Panel(transform, "HudPanel", new Color(0, 0, 0, 0.6f), new Vector2(640, 520), new Vector2(0f, 0f));
            panel.anchoredPosition = new Vector2(10, 10);
            _text = ViewTestUI.Label(panel, "Text", "", 15, TextAnchor.LowerLeft);
            ViewTestUI.Stretch(_text.rectTransform);
            _text.rectTransform.offsetMin = new Vector2(8, 8);
            _text.rectTransform.offsetMax = new Vector2(-8, -8);
            _text.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        void Update()
        {
            var current = ViewManager.CurrentView;
            var page = ViewManager.CurrentViewPage;
            _sb.Clear();
            _sb.AppendLine($"CurrentView : {(current != null ? current.GetType().Name : "-")}");
            _sb.AppendLine($"CurrentPage : {(page != null ? page.GetType().Name : "-")}   (Esc = back)");
            _sb.AppendLine("--- log ---");
            const int shown = 16;
            for (int i = Mathf.Max(0, ViewTestLog.Lines.Count - shown); i < ViewTestLog.Lines.Count; i++)
                _sb.AppendLine(ViewTestLog.Lines[i]);
            _text.text = _sb.ToString();
        }
    }
}
