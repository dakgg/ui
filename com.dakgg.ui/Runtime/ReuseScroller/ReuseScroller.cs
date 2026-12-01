using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dakgg.UI
{
    public enum StartPoint
    {
        TopLeft, TopRight, BottomLeft, BottomRight
    }

    public enum Direction
    {
        Horizontal, Vertical
    }

    public abstract class ReuseScrollerBase : UIBehaviour
    {
        [ContextMenu("Refresh Layout")]
        public void RefreshLayout() => RefreshLayoutInternal();

        public abstract StartPoint StartPoint { get; }
        public abstract Direction Direction { get; }
        public abstract ScrollRect ScrollRect { get; }
        public abstract Vector2 DefaultCellSize { get; }
        public abstract Vector2 Spacing { get; }
        public abstract RectOffset ContentPadding { get; }

        virtual protected void RefreshLayoutInternal() { }
    }

    [RequireComponent(typeof(RectTransform), typeof(ScrollRect))]
    [DisallowMultipleComponent]
    public abstract class ReuseScroller<TData, TCell> : ReuseScrollerBase where TCell : ReuseCell<TData>
    {
        static Vector3[] s_Corners = new Vector3[4];

        [SerializeField] Direction m_ScrollDirection;
        [SerializeField] StartPoint m_StartPoint;
        [SerializeField] TCell m_CellTemplate;
        [SerializeField] int m_PositionDeltaIndex = 0;
        [SerializeField] Vector2 m_DefaultCellSize = new Vector2(200.0f, 200.0f);
        [SerializeField, Range(1, 12)] protected int m_CellCountPerLine = 4;
        [SerializeField] Vector2 m_Spacing = new Vector2(20.0f, 20.0f);
        [SerializeField] protected RectOffset m_ContentPadding;
        [SerializeField] bool m_SortTransform;
        [SerializeField] bool m_ResizeElement;
        [SerializeField, Tooltip("Center each line on the cross axis (e.g. horizontally for a vertical scroller) when it is smaller than the viewport.")]
        bool m_CenterAlign;

        RectTransform m_ContentRectTransform;
        public RectTransform ContentRectTransform => m_ContentRectTransform;
        public override StartPoint StartPoint => m_StartPoint;
        public override Direction Direction => m_ScrollDirection;
        public override Vector2 DefaultCellSize => m_DefaultCellSize;
        public override Vector2 Spacing => m_Spacing;
        public override RectOffset ContentPadding => m_ContentPadding;

        public bool CenterAlign
        {
            get => m_CenterAlign;
            set
            {
                if (m_CenterAlign == value) return;
                m_CenterAlign = value;
                if (m_HasInit) UpdateCells();
            }
        }

        protected RectTransform m_RectTransform;
        ScrollRect m_ScrollRect;
        Vector2 m_ScrollPosition;
        Vector2 m_ViewportSize;
        protected LinkedList<TCell> m_Cells = new LinkedList<TCell>();
        bool m_HasInit;
        bool m_ScrollReverse;
        Coroutine m_SmoothScrollCoroutine;

        List<TData> m_CellData = new List<TData>();
        public List<TData> CellData
        {
            get => m_CellData;
            set
            {
                m_CellData = value;
                if (m_HasInit)
                    ReloadData(false);
            }
        }

        public override ScrollRect ScrollRect => m_ScrollRect;

        public RectOffset ContnetPadding
        {
            get => m_ContentPadding;
            set => m_ContentPadding = value;
        }

        protected virtual bool IsSelected(TData cellData) => false;

        public int GetCellCountPerLine() => m_CellCountPerLine;

        public void RefreshSortedList(List<TData> sortedList, bool isReset = false, bool keepPosition = false)
        {
            m_CellData = sortedList;
            ReloadData(isReset, keepPosition);
        }

        public void UpdateSelection() => UpdateCellsContent(false, true);

        void CalculateReverse()
        {
            if (m_ScrollDirection == Direction.Horizontal)
                m_ScrollReverse = m_StartPoint != StartPoint.TopLeft && m_StartPoint != StartPoint.BottomLeft;
            else
                m_ScrollReverse = m_StartPoint != StartPoint.TopLeft && m_StartPoint != StartPoint.TopRight;
        }

        protected override void Awake()
        {
            base.Awake();

            if (m_CellTemplate != null && m_CellTemplate.gameObject.activeSelf && m_CellTemplate.gameObject.scene.IsValid())
                m_CellTemplate.gameObject.SetActive(false);

            m_ScrollRect = GetComponent<ScrollRect>();
            m_RectTransform = GetComponent<RectTransform>();
            CalculateReverse();
            m_ContentRectTransform = m_ScrollRect.content;
            SetAncher(m_StartPoint, m_ContentRectTransform);

            m_ContentRectTransform.anchoredPosition = Vector2.zero;
            m_ContentRectTransform.sizeDelta = Vector2.zero;
            m_ScrollRect.normalizedPosition = m_ContentRectTransform.anchorMin;
            m_ScrollRect.onValueChanged.AddListener(OnScrolled);

            m_HasInit = true;

            if (m_CellData.Count > 0) ReloadData(true);
        }

        protected sealed override void RefreshLayoutInternal()
        {
            m_ContentRectTransform.anchoredPosition = Vector2.zero;
            m_ContentRectTransform.sizeDelta = Vector2.zero;
            m_ScrollRect.normalizedPosition = m_ContentRectTransform.anchorMin;
            if (m_CellData.Count > 0) ReloadData(true);
        }

        private static void SetAncher(StartPoint point, RectTransform rect)
        {
            //left bottom corner is min anchor and (0,0) side
            switch (point)
            {
                case StartPoint.TopLeft:
                    rect.anchorMin = Vector2.up;
                    rect.anchorMax = Vector2.up;
                    break;
                case StartPoint.TopRight:
                    rect.anchorMin = Vector2.one;
                    rect.anchorMax = Vector2.one;
                    break;
                case StartPoint.BottomLeft:
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.zero;
                    break;
                case StartPoint.BottomRight:
                    rect.anchorMin = Vector2.right;
                    rect.anchorMax = Vector2.right;
                    break;
            }
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();

            if (m_CellTemplate != null && m_ResizeElement)
            {
                m_ResizeElement = false;
                var rect = m_CellTemplate.GetComponent<RectTransform>();
                var viewPort = GetComponent<ScrollRect>().viewport;
                if (m_ScrollDirection == Direction.Horizontal)
                {
                    var contentSize = viewPort.rect.height - m_ContentPadding.vertical - (m_CellCountPerLine - 1) * m_Spacing.y;
                    rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentSize / m_CellCountPerLine);
                    rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, m_DefaultCellSize.x);
                }
                else
                {
                    var contentSize = viewPort.rect.width - m_ContentPadding.horizontal - (m_CellCountPerLine - 1) * m_Spacing.x;
                    rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, contentSize / (float)m_CellCountPerLine);
                    rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, m_DefaultCellSize.y);
                }

                m_DefaultCellSize = new Vector2(rect.rect.width, rect.rect.height);

                SetAncher(m_StartPoint, rect);
                SetNodePosition(m_CellTemplate.GetComponent<TCell>(), 0);
            }
        }
#endif

        private void OnScrolled(Vector2 pos)
        {
            ReuseCells(m_ScrollPosition - m_ScrollRect.content.anchoredPosition);
            FillCells();
            m_ScrollPosition = m_ScrollRect.content.anchoredPosition;
            OnScrollUpdate();
        }

        protected virtual void OnScrollUpdate() { }

        public void SetCellSize(Vector2 size) => m_DefaultCellSize = size;

        public void ReloadData(bool isReset = false, bool keepPosition = false)
        {
            if (!m_HasInit) return;

            CalculateReverse();

            CalculateScrollSize();

            if (!keepPosition) m_ScrollRect.normalizedPosition = m_ScrollRect.content.anchorMin;

            if (isReset)
            {
                foreach (var cell in m_Cells)
                {
                    Destroy(cell.gameObject);
                }
                m_Cells.Clear();
                m_ScrollRect.onValueChanged.Invoke(m_ScrollRect.normalizedPosition);
            }
            else
            {
                UpdateCells();
                ReuseCells(m_ScrollPosition);
                FillCells();
                m_ScrollPosition = m_ScrollRect.content.anchoredPosition;
            }
        }

        protected virtual void CalculateScrollSize()
        {
            Vector2 sizeDelta = m_ScrollRect.content.sizeDelta;

            var dataCount = CellData.Count + m_PositionDeltaIndex;
            var lineCount = Mathf.Ceil((float)dataCount / m_CellCountPerLine);

            if (m_ScrollDirection == Direction.Vertical)
            {
                var lineSize = m_CellCountPerLine * m_DefaultCellSize.x + (m_CellCountPerLine > 1 ? (m_CellCountPerLine - 1) * m_Spacing.x : 0) + m_ContentPadding.horizontal;
                var contentSize = lineCount * m_DefaultCellSize.y + (lineCount > 1 ? (lineCount - 1) * m_Spacing.y : 0) + m_ContentPadding.vertical;

                sizeDelta.x = m_CenterAlign ? Mathf.Max(lineSize, ViewportCrossLength) : lineSize;
                sizeDelta.y = contentSize;
            }
            else
            {
                var lineSize = m_CellCountPerLine * m_DefaultCellSize.y + (m_CellCountPerLine > 1 ? (m_CellCountPerLine - 1) * m_Spacing.y : 0) + m_ContentPadding.vertical;
                var contentSize = lineCount * m_DefaultCellSize.x + (lineCount > 1 ? (lineCount - 1) * m_Spacing.x : 0) + m_ContentPadding.horizontal;

                sizeDelta.x = contentSize;
                sizeDelta.y = m_CenterAlign ? Mathf.Max(lineSize, ViewportCrossLength) : lineSize;
            }

            m_ScrollRect.content.sizeDelta = sizeDelta;
        }

        protected virtual void CreateCell(int index)
        {
            var cell = Instantiate(m_CellTemplate).GetComponent<TCell>();
            cell.SetParentScroller(this);
            cell.SetAnchors(m_ScrollRect.content.anchorMin, m_ScrollRect.content.anchorMax);
            cell.transform.SetParent(m_ScrollRect.content.transform, false);

            OnCellCreated(cell);
            // ReSharper disable once SuspiciousTypeConversion.Global
            if (cell is ICellCreateHandler handler)
                handler.OnCreate();
            //update content of the cell
            UpdateCell(cell, index);
            SetNodePosition(cell, cell.PositionIndex);

            if (m_SortTransform) cell.transform.SetAsFirstSibling();
            m_Cells.AddLast(cell);
        }

        protected virtual void OnCellCreated(TCell cell)
        {
            //If need to Inject dependency to cell when create
        }

        void UpdateCell(TCell cell, int index)
        {
            cell.PositionIndex = index;
            cell.DataIndex = cell.PositionIndex - m_PositionDeltaIndex;
            if (cell.PositionIndex >= m_PositionDeltaIndex && cell.PositionIndex < m_CellData.Count + m_PositionDeltaIndex)
            {
                cell.Width = m_DefaultCellSize.x;
                cell.Height = m_DefaultCellSize.y;
                cell.gameObject.SetActive(true);
                cell.StopLongPress();
                cell.UpdateContent(m_CellData[cell.DataIndex]);
                cell.OnSelectionUpdate(IsSelected(m_CellData[cell.DataIndex]));
            }
            else
            {
                cell.gameObject.SetActive(false);
            }
        }

        void UpdateCellsContent(bool content, bool selection)
        {
            if (m_Cells.Count == 0) return;
            if (!content && !selection) return; //quick exit

            LinkedListNode<TCell> node = m_Cells.First;

            UpdateCellContent(node.Value, content, selection);
            node = node.Next;
            while (node != null)
            {
                UpdateCellContent(node.Value, content, selection);
                node = node.Next;
            }
        }

        void UpdateCellContent(TCell cell, bool content, bool selection)
        {
            if (!cell.gameObject.activeSelf) return;
            //we're currently tracking
            if (content) cell.GetComponent<TCell>().UpdateContent(m_CellData[cell.DataIndex]);
            if (selection) cell.OnSelectionUpdate(IsSelected(m_CellData[cell.DataIndex]));
        }

        public void UpdateCells()
        {
            if (m_Cells.Count == 0) return;

            CalculateScrollSize();

            LinkedListNode<TCell> node = m_Cells.First;
            UpdateCell(node.Value, node.Value.PositionIndex);
            SetNodePosition(node.Value, node.Value.PositionIndex);
            node = node.Next;
            while (node != null)
            {
                UpdateCell(node.Value, node.Previous.Value.PositionIndex + 1);
                SetNodePosition(node.Value, node.Value.PositionIndex);
                node = node.Next;
            }
        }

        void FillCells()
        {
            //optimization for reduce initial loading time(do not build cells at awake)
            if (m_CellData.Count == 0) return;

            if (m_Cells.Count == 0)
            {
                for (int i = 0; i < m_CellCountPerLine; i++)
                    CreateCell(i);
            }

            var space = m_ScrollDirection == Direction.Horizontal ? m_Spacing.x : m_Spacing.y;
            while (CellsTailEdge + space <= ActiveTailEdge)
            {
                for (int i = 0; i < m_CellCountPerLine; i++)
                    CreateCell(m_Cells.Last.Value.PositionIndex + 1);
            }
        }

        protected virtual void ReuseCells(Vector2 scrollDelta)
        {
            if (m_Cells.Count == 0) return;

            if (m_ScrollReverse) scrollDelta *= -1;

            //resue cells by comparing current edge to visible edge.
            //if current edge is small than visible edge, create or move cell to there.
            if (m_ScrollDirection == Direction.Vertical)
            {
                if (scrollDelta.y > 0)
                {
                    while (CellsTailEdge - m_DefaultCellSize.y >= ActiveTailEdge)
                    {
                        for (int i = 0; i < m_CellCountPerLine; i++)
                            MoveCellLastToFirst();
                    }
                }
                else if (scrollDelta.y < 0)
                {
                    while (CellsHeadEdge + m_DefaultCellSize.y <= ActiveHeadEdge)
                    {
                        for (int i = 0; i < m_CellCountPerLine; i++)
                            MoveCellFirstToLast();
                    }
                }
            }
            else if (m_ScrollDirection == Direction.Horizontal)
            {
                if (scrollDelta.x > 0)
                {
                    while (CellsHeadEdge + m_DefaultCellSize.x <= ActiveHeadEdge)
                    {
                        for (int i = 0; i < m_CellCountPerLine; i++)
                            MoveCellFirstToLast();
                    }
                }
                else if (scrollDelta.x < 0)
                {
                    while (CellsTailEdge - m_DefaultCellSize.x >= ActiveTailEdge)
                    {
                        for (int i = 0; i < m_CellCountPerLine; i++)
                            MoveCellLastToFirst();
                    }
                }
            }
        }

        protected virtual void MoveCellFirstToLast()
        {
            if (m_Cells.Count == 0) return;
            TCell firstCell = m_Cells.First.Value;
            TCell lastCell = m_Cells.Last.Value;
            UpdateCell(firstCell, lastCell.PositionIndex + 1);
            SetNodePosition(firstCell, firstCell.PositionIndex);

            m_Cells.RemoveFirst();
            if (m_SortTransform) firstCell.transform.SetAsFirstSibling();
            m_Cells.AddLast(firstCell);
        }

        protected virtual void MoveCellLastToFirst()
        {
            if (m_Cells.Count == 0) return;
            TCell lastCell = m_Cells.Last.Value;
            TCell firstCell = m_Cells.First.Value;
            UpdateCell(lastCell, firstCell.PositionIndex - 1);
            SetNodePosition(lastCell, lastCell.PositionIndex);

            m_Cells.RemoveLast();
            if (m_SortTransform) lastCell.transform.SetAsLastSibling();
            m_Cells.AddFirst(lastCell);
        }

        //visible head edge by viewport in contents rect local position
        float ActiveHeadEdge
        {
            get
            {
                float edge = 0;
                if (m_ScrollDirection == Direction.Vertical)
                {
                    if (m_ScrollReverse)
                    {
                        edge += m_ScrollRect.content.rect.height - (m_ScrollRect.content.anchoredPosition.y + m_ScrollRect.content.rect.height * (1 - m_ScrollRect.content.pivot.y));
                    }
                    else
                    {
                        edge += (m_ScrollRect.content.anchoredPosition.y + m_ScrollRect.content.rect.height * (1 - m_ScrollRect.content.pivot.y));
                    }
                }
                else if (m_ScrollDirection == Direction.Horizontal)
                {
                    if (m_ScrollReverse)
                    {
                        edge += m_ScrollRect.content.rect.width + (m_ScrollRect.content.anchoredPosition.x - m_ScrollRect.content.rect.width * m_ScrollRect.content.pivot.x);
                    }
                    else
                    {
                        edge += -(m_ScrollRect.content.anchoredPosition.x - m_ScrollRect.content.rect.width * m_ScrollRect.content.pivot.x);
                    }
                }
                return edge;
            }
        }

        //visible tail edge by viewport in contents rect local position
        float ActiveTailEdge
        {
            get
            {
                float edge = 0;
                if (m_ScrollDirection == Direction.Vertical)
                {
                    if (m_ScrollReverse)
                    {
                        edge += m_ScrollRect.content.rect.height - (m_ScrollRect.content.anchoredPosition.y + m_ScrollRect.content.rect.height * (1 - m_ScrollRect.content.pivot.y)) + m_RectTransform.rect.height;
                    }
                    else
                    {
                        edge += (m_ScrollRect.content.anchoredPosition.y + m_ScrollRect.content.rect.height * (1 - m_ScrollRect.content.pivot.y)) + m_RectTransform.rect.height;
                    }
                }
                else if (m_ScrollDirection == Direction.Horizontal)
                {
                    if (m_ScrollReverse)
                    {
                        edge += m_ScrollRect.content.rect.width + (m_ScrollRect.content.anchoredPosition.x - m_ScrollRect.content.rect.width * m_ScrollRect.content.pivot.x) + m_RectTransform.rect.width;
                    }
                    else
                    {
                        edge += -(m_ScrollRect.content.anchoredPosition.x - m_ScrollRect.content.rect.width * m_ScrollRect.content.pivot.x) + m_RectTransform.rect.width;
                    }
                }
                return edge;
            }
        }

        //current head edge
        float CellsHeadEdge
        {
            get
            {
                if (m_ScrollDirection == Direction.Vertical)
                {
                    if (m_ScrollReverse)
                    {
                        return m_Cells.Count > 0 ? m_Cells.First.Value.Bottom : m_ContentPadding.bottom;
                    }
                    else
                    {
                        return m_Cells.Count > 0 ? -m_Cells.First.Value.Top : m_ContentPadding.top;
                    }
                }
                else if (m_ScrollDirection == Direction.Horizontal)
                {
                    if (m_ScrollReverse)
                    {
                        return m_Cells.Count > 0 ? -m_Cells.First.Value.Right : m_ContentPadding.right;
                    }
                    else
                    {
                        return m_Cells.Count > 0 ? m_Cells.First.Value.Left : m_ContentPadding.left;
                    }
                }
                return 0;
            }
        }

        //current tail edge
        float CellsTailEdge
        {
            get
            {
                if (m_ScrollDirection == Direction.Vertical)
                {
                    if (m_ScrollReverse)
                    {
                        return m_Cells.Count > 0 ? m_Cells.Last.Value.Top : m_ContentPadding.top;
                    }
                    else
                    {
                        return m_Cells.Count > 0 ? -m_Cells.Last.Value.Bottom : m_ContentPadding.bottom;
                    }
                }
                else if (m_ScrollDirection == Direction.Horizontal)
                {
                    if (m_ScrollReverse)
                    {
                        return m_Cells.Count > 0 ? -m_Cells.Last.Value.Left : m_ContentPadding.left;
                    }
                    else
                    {
                        return m_Cells.Count > 0 ? m_Cells.Last.Value.Right : m_ContentPadding.right;
                    }
                }
                return 0;
            }
        }

        protected virtual void OnDrawGizmosSelected()
        {
            var rect = GetComponent<ScrollRect>().viewport;
            rect.GetLocalCorners(s_Corners);

            s_Corners[0] += transform.right * m_ContentPadding.left + transform.up * m_ContentPadding.bottom;
            s_Corners[1] += transform.right * m_ContentPadding.left + transform.up * -m_ContentPadding.top;
            s_Corners[2] += transform.right * -m_ContentPadding.right + transform.up * -m_ContentPadding.top;
            s_Corners[3] += transform.right * -m_ContentPadding.right + transform.up * m_ContentPadding.bottom;

            var one = rect.TransformPoint(s_Corners[0]);
            var two = rect.TransformPoint(s_Corners[1]);
            var three = rect.TransformPoint(s_Corners[2]);
            var four = rect.TransformPoint(s_Corners[3]);

            Gizmos.color = Color.red;
            Gizmos.DrawLine(one, two);
            Gizmos.DrawLine(three, two);
            Gizmos.DrawLine(three, four);
            Gizmos.DrawLine(one, four);
        }

        float ToScrollRectPosition(float position)
        {
            position = float.IsNaN(position) ? 0f : Mathf.Clamp01(position);
            var reverse = m_ScrollDirection == Direction.Horizontal
                ? m_StartPoint == StartPoint.TopRight || m_StartPoint == StartPoint.BottomRight
                : m_StartPoint == StartPoint.TopLeft || m_StartPoint == StartPoint.TopRight;
            return reverse ? 1f - position : position;
        }

        float CurrentScrollRectPosition => m_ScrollDirection == Direction.Horizontal
            ? m_ScrollRect.horizontalNormalizedPosition : m_ScrollRect.verticalNormalizedPosition;

        void SetScrollRectPosition(float position)
        {
            if (m_ScrollDirection == Direction.Horizontal)
                m_ScrollRect.horizontalNormalizedPosition = position;
            else
                m_ScrollRect.verticalNormalizedPosition = position;
        }

        void StopSmoothScroll()
        {
            if (m_SmoothScrollCoroutine == null) return;
            StopCoroutine(m_SmoothScrollCoroutine);
            m_SmoothScrollCoroutine = null;
        }

        public void SetNormalizedPosition(float normalizedPosition)
        {
            StopSmoothScroll();
            SetScrollRectPosition(ToScrollRectPosition(normalizedPosition));
        }

        public void SetFocus(int index) => SetNormalizedPosition(GetNormalizedPosition(index));

        public void SetFocusSmooth(int index)
        {
            StopSmoothScroll();
            var targetPos = ToScrollRectPosition(GetNormalizedPosition(index));
            var initialPos = CurrentScrollRectPosition;
            var duration = Mathf.Abs(targetPos - initialPos) * 0.1f;
            if (duration <= Mathf.Epsilon)
            {
                SetScrollRectPosition(targetPos);
                return;
            }

            m_SmoothScrollCoroutine = StartCoroutine(SmoothScroll());
            IEnumerator SmoothScroll()
            {
                var elapsed = 0f;
                while (elapsed < duration)
                {
                    yield return null;
                    elapsed += Time.deltaTime;
                    SetScrollRectPosition(Mathf.Lerp(initialPos, targetPos, Mathf.Clamp01(elapsed / duration)));
                }
                SetScrollRectPosition(targetPos);
                m_SmoothScrollCoroutine = null;
            }
        }

        float LeadingPadding => m_ScrollDirection == Direction.Horizontal
            ? (m_StartPoint == StartPoint.TopLeft || m_StartPoint == StartPoint.BottomLeft
                ? m_ContentPadding.left : m_ContentPadding.right)
            : (m_StartPoint == StartPoint.TopLeft || m_StartPoint == StartPoint.TopRight
                ? m_ContentPadding.top : m_ContentPadding.bottom);

        float ViewportLength => m_ScrollDirection == Direction.Horizontal
            ? m_ScrollRect.viewport.rect.width : m_ScrollRect.viewport.rect.height;

        float ContentLength => m_ScrollDirection == Direction.Horizontal
            ? m_ContentRectTransform.rect.width : m_ContentRectTransform.rect.height;

        float LinePosition(int dataIndex)
        {
            var lineIndex = Mathf.FloorToInt((float)(dataIndex + m_PositionDeltaIndex) / m_CellCountPerLine);
            var stride = m_ScrollDirection == Direction.Horizontal
                ? m_DefaultCellSize.x + m_Spacing.x : m_DefaultCellSize.y + m_Spacing.y;
            return LeadingPadding + lineIndex * stride;
        }

        public float GetNormalizedPosition(int dataIndex)
        {
            var scrollLength = ContentLength - ViewportLength;
            if (scrollLength <= Mathf.Epsilon || m_CellData.Count == 0 || dataIndex < 0) return 0f;
            if (dataIndex >= m_CellData.Count) return 1f;
            var cellLength = m_ScrollDirection == Direction.Horizontal ? m_DefaultCellSize.x : m_DefaultCellSize.y;
            return Mathf.Clamp01((LinePosition(dataIndex) + cellLength * 0.5f - ViewportLength * 0.5f) / scrollLength);
        }

        float ViewportCrossLength => m_ScrollRect.viewport != null
            ? (m_ScrollDirection == Direction.Horizontal ? m_ScrollRect.viewport.rect.height : m_ScrollRect.viewport.rect.width)
            : 0f;

        //extra offset on the cross axis (from the start edge) that centers a line within the viewport
        float CrossAxisOffset
        {
            get
            {
                if (!m_CenterAlign) return 0f;
                var horizontal = m_ScrollDirection == Direction.Horizontal;
                var cell = horizontal ? m_DefaultCellSize.y : m_DefaultCellSize.x;
                var space = horizontal ? m_Spacing.y : m_Spacing.x;
                var padding = horizontal ? m_ContentPadding.vertical : m_ContentPadding.horizontal;
                var inner = m_CellCountPerLine * cell + (m_CellCountPerLine - 1) * space;
                return Mathf.Max(0f, (ViewportCrossLength - padding - inner) * 0.5f);
            }
        }

        void SetNodePosition(TCell node, int positionIndex)
        {
            var crossOffset = CrossAxisOffset;
            var lineIndex = Mathf.FloorToInt(positionIndex / m_CellCountPerLine);
            var inLineIndex = positionIndex % m_CellCountPerLine;
            switch (m_StartPoint)
            {
                case StartPoint.TopLeft:
                    if (m_ScrollDirection == Direction.Horizontal)
                    {
                        var xPoint = m_ContentPadding.left + lineIndex * (m_DefaultCellSize.x + m_Spacing.x);
                        var yPoint = m_ContentPadding.top + inLineIndex * (m_DefaultCellSize.y + m_Spacing.y) + crossOffset;
                        node.SetPosition(m_StartPoint, new Vector2(xPoint, -yPoint));
                    }
                    else
                    {
                        var xPoint = m_ContentPadding.left + inLineIndex * (m_DefaultCellSize.x + m_Spacing.x) + crossOffset;
                        var yPoint = m_ContentPadding.top + lineIndex * (m_DefaultCellSize.y + m_Spacing.y);
                        node.SetPosition(m_StartPoint, new Vector2(xPoint, -yPoint));
                    }
                    break;
                case StartPoint.TopRight:
                    if (m_ScrollDirection == Direction.Horizontal)
                    {
                        var xPoint = m_ContentPadding.right + lineIndex * (m_DefaultCellSize.x + m_Spacing.x);
                        var yPoint = m_ContentPadding.top + inLineIndex * (m_DefaultCellSize.y + m_Spacing.y) + crossOffset;
                        node.SetPosition(m_StartPoint, new Vector2(-xPoint, -yPoint));
                    }
                    else
                    {
                        var xPoint = m_ContentPadding.right + inLineIndex * (m_DefaultCellSize.x + m_Spacing.x) + crossOffset;
                        var yPoint = m_ContentPadding.top + lineIndex * (m_DefaultCellSize.y + m_Spacing.y);
                        node.SetPosition(m_StartPoint, new Vector2(-xPoint, -yPoint));
                    }
                    break;
                case StartPoint.BottomLeft:
                    if (m_ScrollDirection == Direction.Horizontal)
                    {
                        var xPoint = m_ContentPadding.left + lineIndex * (m_DefaultCellSize.x + m_Spacing.x);
                        var yPoint = m_ContentPadding.bottom + inLineIndex * (m_DefaultCellSize.y + m_Spacing.y) + crossOffset;
                        node.SetPosition(m_StartPoint, new Vector2(xPoint, yPoint));
                    }
                    else
                    {
                        var xPoint = m_ContentPadding.left + inLineIndex * (m_DefaultCellSize.x + m_Spacing.x) + crossOffset;
                        var yPoint = m_ContentPadding.bottom + lineIndex * (m_DefaultCellSize.y + m_Spacing.y);
                        node.SetPosition(m_StartPoint, new Vector2(xPoint, yPoint));
                    }
                    break;
                case StartPoint.BottomRight:
                    if (m_ScrollDirection == Direction.Horizontal)
                    {
                        var xPoint = m_ContentPadding.right + lineIndex * (m_DefaultCellSize.x + m_Spacing.x);
                        var yPoint = m_ContentPadding.bottom + inLineIndex * (m_DefaultCellSize.y + m_Spacing.y) + crossOffset;
                        node.SetPosition(m_StartPoint, new Vector2(-xPoint, yPoint));
                    }
                    else
                    {
                        var xPoint = m_ContentPadding.right + inLineIndex * (m_DefaultCellSize.x + m_Spacing.x) + crossOffset;
                        var yPoint = m_ContentPadding.bottom + lineIndex * (m_DefaultCellSize.y + m_Spacing.y);
                        node.SetPosition(m_StartPoint, new Vector2(-xPoint, yPoint));
                    }
                    break;
            }
        }

        public void RefreshCell(int dataIndex)
        {
            if (!m_HasInit) return;
            CalculateScrollSize();
            var scrollLength = ContentLength - ViewportLength;
            var offset = m_CellData.Count == 0 ? 0f
                : LinePosition(Mathf.Clamp(dataIndex, 0, m_CellData.Count - 1)) - LeadingPadding;
            SetNormalizedPosition(scrollLength > Mathf.Epsilon ? offset / scrollLength : 0f);
            ReloadData(true, true);
        }

        protected float GetContentWidth() => (m_ScrollRect.content.transform as RectTransform).rect.width;

        protected float GetScrollRectWidth() => (transform as RectTransform).rect.width;

        protected float GetScrollRectHeight() => (transform as RectTransform).rect.height;
    }

    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public class ReuseCell<TData> : UIBehaviour,
        IPointerClickHandler,
        IPointerDownHandler,
        IPointerUpHandler,
        IBeginDragHandler,
        IDragHandler,
        IEndDragHandler
    {
        static Vector3[] s_CornerArray = new Vector3[4];
        static readonly RectOffset s_EmptyOffset = new RectOffset();

        [HideInInspector] public int PositionIndex = -1;
        [HideInInspector] public int DataIndex = -1;

        protected RectTransform m_RectTransform;

        Coroutine m_LongPressCoroutine;
        bool m_LongClickTriggered;
        [SerializeField] float m_LongPressTime = 1f;
        protected ReuseScrollerBase m_ParentScroller;

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            if (m_RectTransform == null)
                m_RectTransform = GetComponent<RectTransform>();
        }
#endif

        protected override void Awake()
        {
            base.Awake();
            GetRectTransform();
        }

        public void SetParentScroller(ReuseScrollerBase scroller) => m_ParentScroller = scroller;

        public virtual void UpdateContent(TData data) { }

        void GetRectTransform()
        {
            if (m_RectTransform == null)
                m_RectTransform = GetComponent<RectTransform>();
        }

        public void SetAnchors(Vector2 min, Vector2 max)
        {
            GetRectTransform();
            m_RectTransform.anchorMin = min;
            m_RectTransform.anchorMax = max;
        }

        public float GetNormalizedVisiblePosition(bool includeSize, bool includePadding)
        {
            GetRectTransform();
            var viewport = m_ParentScroller.ScrollRect.viewport;
            var startPoint = m_ParentScroller.StartPoint;
            var horizontal = m_ParentScroller.Direction == Direction.Horizontal;
            // Use the geometric center, independent of the cell's pivot.
            var center = viewport.InverseTransformPoint(m_RectTransform.TransformPoint(m_RectTransform.rect.center));
            var rect = viewport.rect;
            var padding = includePadding ? m_ParentScroller.ContentPadding : s_EmptyOffset;
            var cellSize = includeSize ? m_ParentScroller.DefaultCellSize : Vector2.zero;
            float position;
            float available;
            if (horizontal)
            {
                var fromLeft = startPoint == StartPoint.TopLeft || startPoint == StartPoint.BottomLeft;
                position = (fromLeft ? center.x - rect.xMin : rect.xMax - center.x)
                    - (fromLeft ? padding.left : padding.right) - cellSize.x * 0.5f;
                available = rect.width - padding.horizontal - cellSize.x;
            }
            else
            {
                var fromTop = startPoint == StartPoint.TopLeft || startPoint == StartPoint.TopRight;
                position = (fromTop ? rect.yMax - center.y : center.y - rect.yMin)
                    - (fromTop ? padding.top : padding.bottom) - cellSize.y * 0.5f;
                available = rect.height - padding.vertical - cellSize.y;
            }
            return available > Mathf.Epsilon ? position / available : 0f;
        }

        public void SetOffsetVertical(float top, float bottom)
        {
            m_RectTransform.offsetMin = new Vector2(m_RectTransform.offsetMin.x, bottom);
            m_RectTransform.offsetMax = new Vector2(m_RectTransform.offsetMax.x, -top);
        }

        public void SetOffsetHorizontal(float left, float right)
        {
            m_RectTransform.offsetMin = new Vector2(left, m_RectTransform.offsetMin.y);
            m_RectTransform.offsetMax = new Vector2(-right, m_RectTransform.offsetMax.y);
        }

        public virtual void OnSelectionUpdate(bool selected) { }

        public float Width
        {
            get => m_RectTransform.sizeDelta.x;
            set
            {
                Vector2 sizeDelta = m_RectTransform.sizeDelta;
                sizeDelta.x = value;
                m_RectTransform.sizeDelta = sizeDelta;
            }
        }

        public float Height
        {
            get => m_RectTransform.sizeDelta.y;
            set
            {
                Vector2 sizeDelta = m_RectTransform.sizeDelta;
                sizeDelta.y = value;
                m_RectTransform.sizeDelta = sizeDelta;
            }
        }

        public float Left
        {
            get => m_RectTransform.anchoredPosition.x + GetCornerAtIndex(0).x;
            set
            {
                m_RectTransform.anchoredPosition = new Vector2(value - GetCornerAtIndex(0).x, 0);
            }
        }

        public float Top
        {
            get => m_RectTransform.anchoredPosition.y + GetCornerAtIndex(1).y;
            set
            {
                m_RectTransform.anchoredPosition = new Vector2(0, value - GetCornerAtIndex(1).y);
            }
        }

        public float Right
        {
            get => m_RectTransform.anchoredPosition.x + GetCornerAtIndex(2).x;
            set
            {
                m_RectTransform.anchoredPosition = new Vector2(value - GetCornerAtIndex(2).x, 0);
            }
        }

        public float Bottom
        {
            get => m_RectTransform.anchoredPosition.y + GetCornerAtIndex(3).y;
            set
            {
                m_RectTransform.anchoredPosition = new Vector2(0, value - GetCornerAtIndex(3).y);
            }
        }

        Vector3 GetCornerAtIndex(int index)
        {
            m_RectTransform.GetLocalCorners(s_CornerArray);
            return s_CornerArray[index];
        }

        public void SetPosition(StartPoint origin, Vector2 position)
        {
            if (origin == StartPoint.BottomLeft || origin == StartPoint.BottomRight)
            {
                if (origin == StartPoint.BottomLeft)
                    m_RectTransform.anchoredPosition = new Vector2(position.x - GetCornerAtIndex(0).x, position.y - GetCornerAtIndex(3).y);
                else
                    m_RectTransform.anchoredPosition = new Vector2(position.x - GetCornerAtIndex(2).x, position.y - GetCornerAtIndex(3).y);
            }
            else
            {
                if (origin == StartPoint.TopLeft)
                    m_RectTransform.anchoredPosition = new Vector2(position.x - GetCornerAtIndex(0).x, position.y - GetCornerAtIndex(1).y);
                else
                    m_RectTransform.anchoredPosition = new Vector2(position.x - GetCornerAtIndex(2).x, position.y - GetCornerAtIndex(1).y);
            }
        }

        public virtual void OnPointerClick(PointerEventData eventData)
        {
            if (m_LongClickTriggered) return;
            if (this is ICellClickHandler handler) handler.OnClick(DataIndex);
            if (m_ParentScroller is ICellClickHandler parentHandler) parentHandler.OnClick(DataIndex);
            if (this is ICellAdditionalEvent addedEvent) addedEvent.AdditionalEvent?.Invoke();
        }

        public virtual void OnPointerDown(PointerEventData eventData)
        {
            StopLongPress();
            m_LongPressCoroutine = StartCoroutine(_CheckLongPress());

            IEnumerator _CheckLongPress()
            {
                var time = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - time < m_LongPressTime) yield return null;
                m_LongClickTriggered = true;

                if (this is ICellLongPressHandler handler) handler.OnLongPress(DataIndex);
                if (m_ParentScroller is ICellLongPressHandler parentHandler) parentHandler.OnLongPress(DataIndex);
            }
        }

        public void StopLongPress()
        {
            EndLongPress();
            m_LongClickTriggered = false;
        }

        void EndLongPress()
        {
            if (m_LongPressCoroutine != null)
            {
                StopCoroutine(m_LongPressCoroutine);
                m_LongPressCoroutine = null;
            }

            if (this is ICellLongPressEndHandler handler) handler.OnLongPressEnd();
            if (m_ParentScroller is ICellLongPressEndHandler parentHandler) parentHandler.OnLongPressEnd();
        }

        public virtual void OnPointerUp(PointerEventData eventData) => EndLongPress();

        public virtual void OnBeginDrag(PointerEventData eventData)
        {
            StopLongPress();
            if (m_ParentScroller != null) m_ParentScroller.ScrollRect.OnBeginDrag(eventData);
        }

        public virtual void OnDrag(PointerEventData eventData)
        {
            if (m_ParentScroller != null) m_ParentScroller.ScrollRect.OnDrag(eventData);
        }

        public virtual void OnEndDrag(PointerEventData eventData)
        {
            if (m_ParentScroller != null) m_ParentScroller.ScrollRect.OnEndDrag(eventData);
        }
    }

    public interface ICellClickHandler
    {
        void OnClick(int dataIndex);
    }

    public interface ICellCreateHandler
    {
        void OnCreate();
    }

    public interface ICellLongPressHandler
    {
        void OnLongPress(int dataIndex);
    }

    public interface ICellLongPressEndHandler
    {
        void OnLongPressEnd();
    }

    public interface ICellAdditionalEvent
    {
        public delegate void OnAdditionalDelegate();
        public OnAdditionalDelegate AdditionalEvent { get; }
        public void SetAdditionalEvent(OnAdditionalDelegate dele);
    }

}