using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ViewTest
{
    /// <summary>Tiny code-only uGUI factory so test prefabs/overlays need no art assets.</summary>
    public static class ViewTestUI
    {
        static Font s_Font;
        public static Font Font => s_Font != null ? s_Font : (s_Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static RectTransform Panel(Transform parent, string name, Color color, Vector2 size, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            return rt;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        public static Text Label(Transform parent, string name, string text, int size = 22,
            TextAnchor align = TextAnchor.MiddleCenter, Color? color = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = Font;
            t.fontSize = size;
            t.alignment = align;
            t.color = color ?? Color.white;
            t.text = text;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(Transform parent, string label, UnityAction onClick)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.25f, 0.45f, 0.8f);
            go.GetComponent<LayoutElement>().preferredHeight = 52;
            var l = Label(go.transform, "Text", label, 22);
            Stretch((RectTransform)l.transform);
            var b = go.GetComponent<Button>();
            if (onClick != null) b.onClick.AddListener(onClick);
            return b;
        }

        /// <summary>A vertical list panel: title + content container with a VerticalLayoutGroup.</summary>
        public static RectTransform VerticalPanel(Transform parent, string title, Color color, Vector2 size, Vector2 anchor)
        {
            var panel = Panel(parent, title + "Panel", color, size, anchor);
            var vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 16, 16);
            vlg.spacing = 8;
            vlg.childControlWidth = vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            var fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var t = Label(panel, "Title", title, 28, TextAnchor.MiddleCenter, Color.yellow);
            t.gameObject.AddComponent<LayoutElement>().preferredHeight = 44;
            return panel;
        }

        /// <summary>Two-column grid container for buttons, inside a layout-driven panel.</summary>
        public static RectTransform ButtonGrid(Transform parent, int columns = 2)
        {
            var go = new GameObject("Grid", typeof(RectTransform), typeof(GridLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var grid = go.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(330, 52);
            grid.spacing = new Vector2(8, 8);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            return (RectTransform)go.transform;
        }

        public static void Fullscreen(Transform t, Color color)
        {
            var rt = (RectTransform)t;
            Stretch(rt);
            var img = rt.GetComponent<Image>();
            if (img == null) img = rt.gameObject.AddComponent<Image>();
            img.color = color;
        }
    }
}
