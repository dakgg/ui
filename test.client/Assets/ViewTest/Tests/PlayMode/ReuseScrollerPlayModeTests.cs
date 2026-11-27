using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Dakgg.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ViewTest.Tests
{
    public class ScrollerTestCell : ReuseCell<int>, ICellClickHandler, ICellLongPressHandler
    {
        public int Value;
        public int Clicks;
        public int LongPresses;
        public override void UpdateContent(int data) => Value = data;
        public void OnClick(int index) => Clicks++;
        public void OnLongPress(int index) => LongPresses++;
    }

    public class ScrollerTestView : ReuseScroller<int, ScrollerTestCell>
    {
        public ScrollerTestCell[] Cells => m_Cells.ToArray();
    }

    public class ReuseScrollerPlayModeTests
    {
        readonly List<GameObject> m_Roots = new List<GameObject>();
        float m_PreviousTimeScale;

        [SetUp]
        public void RememberTimeScale() => m_PreviousTimeScale = Time.timeScale;

        static void Field(object target, string name, object value)
        {
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field == null) continue;
                field.SetValue(target, value);
                return;
            }
            throw new MissingFieldException(name);
        }

        static RectTransform Rect(string name, Transform parent, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            return rect;
        }

        ScrollerTestView Create(StartPoint point = StartPoint.TopLeft, Direction direction = Direction.Vertical,
            int count = 100, int perLine = 1, RectOffset padding = null, float spacing = 20)
        {
            var root = new GameObject("Scroller test canvas", typeof(RectTransform), typeof(Canvas));
            m_Roots.Add(root);
            root.SetActive(false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var host = Rect("Scroller", root.transform, new Vector2(500, 500));
            var viewport = Rect("Viewport", host, new Vector2(500, 500));
            var content = Rect("Content", viewport, Vector2.zero);
            content.pivot = new Vector2(point == StartPoint.TopRight || point == StartPoint.BottomRight ? 1 : 0,
                point == StartPoint.TopLeft || point == StartPoint.TopRight ? 1 : 0);
            var scroll = host.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = direction == Direction.Horizontal;
            scroll.vertical = direction == Direction.Vertical;
            scroll.inertia = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var template = Rect("Cell template", viewport, new Vector2(100, 100));
            template.gameObject.SetActive(false);
            var cell = template.gameObject.AddComponent<ScrollerTestCell>();
            var scroller = host.gameObject.AddComponent<ScrollerTestView>();
            Field(scroller, "m_StartPoint", point);
            Field(scroller, "m_ScrollDirection", direction);
            Field(scroller, "m_CellTemplate", cell);
            Field(scroller, "m_DefaultCellSize", new Vector2(100, 100));
            Field(scroller, "m_CellCountPerLine", perLine);
            Field(scroller, "m_ContentPadding", padding ?? new RectOffset());
            Field(scroller, "m_Spacing", new Vector2(spacing, spacing));
            scroller.CellData = Enumerable.Range(0, count).ToList();
            root.SetActive(true);
            Canvas.ForceUpdateCanvases();
            scroller.ReloadData(true);
            return scroller;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = m_PreviousTimeScale;
            foreach (var root in m_Roots) if (root != null) Object.Destroy(root);
            m_Roots.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator InitialLayout_UsesStartCornerAndPadding(
            [Values] StartPoint point, [Values] Direction direction)
        {
            var s = Create(point, direction, padding: new RectOffset(10, 30, 20, 40));
            yield return null;
            var cell = s.Cells.First(c => c.DataIndex == 0);
            var right = point == StartPoint.TopRight || point == StartPoint.BottomRight;
            var top = point == StartPoint.TopLeft || point == StartPoint.TopRight;
            Assert.That(right ? -cell.Right : cell.Left, Is.EqualTo(right ? 30 : 10).Within(.01f), "horizontal padding");
            Assert.That(top ? -cell.Top : cell.Bottom, Is.EqualTo(top ? 20 : 40).Within(.01f), "vertical padding");
        }

        [UnityTest]
        public IEnumerator Scroll_ReusesCellsAndBindsCorrectData(
            [Values] StartPoint point, [Values] Direction direction, [Values(1, 4)] int perLine)
        {
            var s = Create(point, direction, perLine: perLine);
            yield return null;
            var original = s.Cells.Select(c => c.GetInstanceID()).ToArray();
            s.SetNormalizedPosition(.5f);
            s.ScrollRect.onValueChanged.Invoke(s.ScrollRect.normalizedPosition);
            yield return null;
            Assert.That(s.Cells.Any(c => c.DataIndex > 40 && c.gameObject.activeSelf), "must reach middle data");
            CollectionAssert.AreEquivalent(original, s.Cells.Select(c => c.GetInstanceID()).ToArray(), "reuse the same cell instances");
            foreach (var cell in s.Cells.Where(c => c.gameObject.activeSelf)) Assert.That(cell.Value, Is.EqualTo(cell.DataIndex));
            s.SetNormalizedPosition(0);
            s.ScrollRect.onValueChanged.Invoke(s.ScrollRect.normalizedPosition);
            yield return null;
            Assert.That(s.Cells.Any(c => c.DataIndex == 0 && c.gameObject.activeSelf), "return to first item");
        }

        [UnityTest]
        public IEnumerator SmoothFocus_MatchesImmediateFocus(
            [Values] StartPoint point, [Values] Direction direction)
        {
            var s = Create(point, direction);
            yield return null;
            s.SetFocus(20);
            var expected = s.ScrollRect.normalizedPosition;
            s.SetNormalizedPosition(0);
            s.SetFocusSmooth(20);
            yield return new WaitForSecondsRealtime(.25f);
            var actual = s.ScrollRect.normalizedPosition;
            Assert.That(direction == Direction.Horizontal ? actual.x : actual.y,
                Is.EqualTo(direction == Direction.Horizontal ? expected.x : expected.y).Within(.002f));
        }

        [UnityTest]
        public IEnumerator HorizontalSmoothFocus_DoesNotJumpAtFirstFrame()
        {
            var s = Create(direction: Direction.Horizontal);
            Time.timeScale = 0;
            yield return null;
            // Give both axes scrollable space and different positions so reading the wrong axis is observable.
            var size = s.ContentRectTransform.sizeDelta;
            size.y = 1000;
            s.ContentRectTransform.sizeDelta = size;
            s.ScrollRect.verticalNormalizedPosition = .9f;
            s.SetNormalizedPosition(.2f);
            var before = s.ScrollRect.horizontalNormalizedPosition;
            s.SetFocusSmooth(20);
            Assert.That(s.ScrollRect.horizontalNormalizedPosition, Is.EqualTo(before).Within(.01f),
                "At zero elapsed scaled time interpolation must start at the current horizontal position");
        }

        [UnityTest]
        public IEnumerator Focus_WhenContentMatchesViewport_ReturnsFinitePosition()
        {
            var s = Create(count: 5, spacing: 0);
            yield return null;
            var position = s.GetNormalizedPosition(0);
            Assert.That(!float.IsNaN(position) && !float.IsInfinity(position), $"position={position}");
        }

        [UnityTest]
        public IEnumerator Focus_FirstAndLastItem_StayWithinScrollBounds()
        {
            var s = Create(count: 10, spacing: 0);
            yield return null;
            s.SetFocus(0);
            Assert.That(s.ScrollRect.verticalNormalizedPosition, Is.InRange(0f, 1f), "first item");
            s.SetFocus(9);
            Assert.That(s.ScrollRect.verticalNormalizedPosition, Is.InRange(0f, 1f), "last item");
        }

        [UnityTest]
        public IEnumerator VisiblePosition_RightStartFirstCell_IsZero()
        {
            var s = Create(StartPoint.TopRight, Direction.Horizontal);
            yield return null;
            var cell = s.Cells.First(c => c.DataIndex == 0);
            Assert.That(cell.GetNormalizedVisiblePosition(true, true), Is.EqualTo(0).Within(.01f));
        }

        [UnityTest]
        public IEnumerator RefreshCell_UsesGridRowAndSpacing()
        {
            var s = Create(count: 100, perLine: 4);
            yield return null;
            s.RefreshCell(5);
            Assert.That(s.ContentRectTransform.anchoredPosition.y, Is.EqualTo(120).Within(.01f));
        }

        [UnityTest]
        public IEnumerator Reload_EmptyThenRepopulate_RebindsVisibleCells()
        {
            var s = Create();
            yield return null;
            s.CellData = new List<int>();
            Assert.That(s.Cells.All(c => !c.gameObject.activeSelf));
            s.CellData = Enumerable.Range(1000, 10).ToList();
            yield return null;
            Assert.That(s.Cells.Any(c => c.gameObject.activeSelf));
            foreach (var c in s.Cells.Where(c => c.gameObject.activeSelf)) Assert.That(c.Value, Is.EqualTo(1000 + c.DataIndex));
        }

        [UnityTest]
        public IEnumerator Reload_AfterScrollingToEnd_ShrinkReturnsToFirstItem()
        {
            var s = Create();
            yield return null;
            s.SetNormalizedPosition(1);
            s.ScrollRect.onValueChanged.Invoke(s.ScrollRect.normalizedPosition);
            yield return null;
            s.CellData = Enumerable.Range(1000, 3).ToList();
            yield return null;
            var active = s.Cells.Where(c => c.gameObject.activeSelf).ToArray();
            Assert.That(active.Length, Is.EqualTo(3));
            CollectionAssert.AreEquivalent(new[] { 1000, 1001, 1002 }, active.Select(c => c.Value));
        }

        [UnityTest]
        public IEnumerator NormalClick_FiresOnce()
        {
            var s = Create();
            yield return null;
            var cell = s.Cells.First(c => c.DataIndex == 0);
            var pointer = Pointer();
            ExecuteEvents.Execute(cell.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(cell.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(cell.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            Assert.That(cell.Clicks, Is.EqualTo(1));
            Assert.That(cell.LongPresses, Is.Zero);
        }

        PointerEventData Pointer()
        {
            var root = new GameObject("Test events", typeof(EventSystem));
            m_Roots.Add(root);
            return new PointerEventData(root.GetComponent<EventSystem>())
            { button = PointerEventData.InputButton.Left, position = new Vector2(250, 250) };
        }

        [UnityTest]
        public IEnumerator LongPress_Release_DoesNotAlsoClick()
        {
            var s = Create();
            yield return null;
            var cell = s.Cells.First(c => c.DataIndex == 0);
            Field(cell, "m_LongPressTime", .03f);
            var pointer = Pointer();
            ExecuteEvents.Execute(cell.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(.08f);
            Assert.That(cell.LongPresses, Is.EqualTo(1));
            ExecuteEvents.Execute(cell.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(cell.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            Assert.That(cell.Clicks, Is.Zero, "pointerUp precedes pointerClick in Unity input modules");
        }

        [UnityTest]
        public IEnumerator CellDrag_AfterLongPress_ForwardsToScrollRect()
        {
            var s = Create();
            yield return null;
            var cell = s.Cells.First(c => c.DataIndex == 0);
            Field(cell, "m_LongPressTime", .03f);
            var pointer = Pointer();
            ExecuteEvents.Execute(cell.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(.08f);
            Assert.That(cell.LongPresses, Is.EqualTo(1));
            var before = s.ContentRectTransform.anchoredPosition.y;
            ExecuteEvents.Execute(cell.gameObject, pointer, ExecuteEvents.beginDragHandler);
            pointer.position += Vector2.up * 100;
            ExecuteEvents.Execute(cell.gameObject, pointer, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(cell.gameObject, pointer, ExecuteEvents.endDragHandler);
            Assert.That(s.ContentRectTransform.anchoredPosition.y, Is.GreaterThan(before + 50));
        }

        [Test]
        public void CustomCellDragInterfaces_AreRemoved()
        {
            var names = typeof(ReuseScrollerBase).Assembly.GetTypes().Select(t => t.Name);
            Assert.That(names.Any(n => n.StartsWith("ICellDrag", StringComparison.Ordinal)), Is.False);
        }
    }
}
