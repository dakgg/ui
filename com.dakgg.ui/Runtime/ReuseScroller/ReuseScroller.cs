using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Serialization;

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
        static Vector3[] _corners = new Vector3[4];

        [FormerlySerializedAs("m_ScrollDirection")]
        [SerializeField] Direction _scrollDirection;
        [FormerlySerializedAs("m_StartPoint")]
        [SerializeField] StartPoint _startPoint;
        [FormerlySerializedAs("m_CellTemplate")]
        [SerializeField] TCell _cellTemplate;
        [FormerlySerializedAs("m_PositionDeltaIndex")]
        [SerializeField] int _positionDeltaIndex = 0;
        [FormerlySerializedAs("m_DefaultCellSize")]
        [SerializeField] Vector2 _defaultCellSize = new Vector2(200.0f, 200.0f);
        [FormerlySerializedAs("m_CellCountPerLine")]
        [SerializeField, Range(1, 12)] protected int _cellCountPerLine = 4;
        [FormerlySerializedAs("m_Spacing")]
        [SerializeField] Vector2 _spacing = new Vector2(20.0f, 20.0f);
        [FormerlySerializedAs("m_ContentPadding")]
        [SerializeField] protected RectOffset _contentPadding;
        [FormerlySerializedAs("m_SortTransform")]
        [SerializeField] bool _sortTransform;
        [FormerlySerializedAs("m_ResizeElement")]
        [SerializeField] bool _resizeElement;
        [FormerlySerializedAs("m_CenterAlign")]
        [SerializeField, Tooltip("Center each line on the cross axis (e.g. horizontally for a vertical scroller) when it is smaller than the viewport.")]
        bool _centerAlign;

        RectTransform _contentRectTransform;
        public RectTransform ContentRectTransform => _contentRectTransform;
        public override StartPoint StartPoint => _startPoint;
        public override Direction Direction => _scrollDirection;
        public override Vector2 DefaultCellSize => _defaultCellSize;
        public override Vector2 Spacing => _spacing;
        public override RectOffset ContentPadding => _contentPadding;

        public bool CenterAlign
        {
            get => _centerAlign;
            set
            {
                if (_centerAlign == value) return;
                _centerAlign = value;
                if (_hasInit) UpdateCells();
            }
        }

        protected RectTransform _rectTransform;
        ScrollRect _scrollRect;
        Vector2 _scrollPosition;
        Vector2 _viewportSize;
        protected LinkedList<TCell> _cells = new LinkedList<TCell>();
        bool _hasInit;
        bool _scrollReverse;
        Coroutine _smoothScrollCoroutine;

        List<TData> _cellData = new List<TData>();
        public List<TData> CellData
        {
            get => _cellData;
            set
            {
                _cellData = value;
                if (_hasInit)
                    ReloadData(false);
            }
        }

        public override ScrollRect ScrollRect => _scrollRect;

        public RectOffset ContnetPadding
        {
            get => _contentPadding;
            set => _contentPadding = value;
        }

        protected virtual bool IsSelected(TData cellData) => false;

        public int GetCellCountPerLine() => _cellCountPerLine;

        public void RefreshSortedList(List<TData> sortedList, bool isReset = false, bool keepPosition = false)
        {
            _cellData = sortedList;
            ReloadData(isReset, keepPosition);
        }

        public void UpdateSelection() => UpdateCellsContent(false, true);

        void CalculateReverse()
        {
            if (_scrollDirection == Direction.Horizontal)
                _scrollReverse = _startPoint != StartPoint.TopLeft && _startPoint != StartPoint.BottomLeft;
            else
                _scrollReverse = _startPoint != StartPoint.TopLeft && _startPoint != StartPoint.TopRight;
        }

        protected override void Awake()
        {
            base.Awake();

            if (_cellTemplate != null && _cellTemplate.gameObject.activeSelf && _cellTemplate.gameObject.scene.IsValid())
                _cellTemplate.gameObject.SetActive(false);

            _scrollRect = GetComponent<ScrollRect>();
            _rectTransform = GetComponent<RectTransform>();
            CalculateReverse();
            _contentRectTransform = _scrollRect.content;
            SetAncher(_startPoint, _contentRectTransform);

            _contentRectTransform.anchoredPosition = Vector2.zero;
            _contentRectTransform.sizeDelta = Vector2.zero;
            _scrollRect.normalizedPosition = _contentRectTransform.anchorMin;
            _scrollRect.onValueChanged.AddListener(OnScrolled);

            _hasInit = true;

            if (_cellData.Count > 0) ReloadData(true);
        }

        protected sealed override void RefreshLayoutInternal()
        {
            _contentRectTransform.anchoredPosition = Vector2.zero;
            _contentRectTransform.sizeDelta = Vector2.zero;
            _scrollRect.normalizedPosition = _contentRectTransform.anchorMin;
            if (_cellData.Count > 0) ReloadData(true);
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

            if (_cellTemplate != null && _resizeElement)
            {
                _resizeElement = false;
                var rect = _cellTemplate.GetComponent<RectTransform>();
                var viewPort = GetComponent<ScrollRect>().viewport;
                if (_scrollDirection == Direction.Horizontal)
                {
                    var contentSize = viewPort.rect.height - _contentPadding.vertical - (_cellCountPerLine - 1) * _spacing.y;
                    rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentSize / _cellCountPerLine);
                    rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, _defaultCellSize.x);
                }
                else
                {
                    var contentSize = viewPort.rect.width - _contentPadding.horizontal - (_cellCountPerLine - 1) * _spacing.x;
                    rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, contentSize / (float)_cellCountPerLine);
                    rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _defaultCellSize.y);
                }

                _defaultCellSize = new Vector2(rect.rect.width, rect.rect.height);

                SetAncher(_startPoint, rect);
                SetNodePosition(_cellTemplate.GetComponent<TCell>(), 0);
            }
        }
#endif

        private void OnScrolled(Vector2 pos)
        {
            ReuseCells(_scrollPosition - _scrollRect.content.anchoredPosition);
            FillCells();
            _scrollPosition = _scrollRect.content.anchoredPosition;
            OnScrollUpdate();
        }

        protected virtual void OnScrollUpdate() { }

        public void SetCellSize(Vector2 size) => _defaultCellSize = size;

        public void ReloadData(bool isReset = false, bool keepPosition = false)
        {
            if (!_hasInit) return;

            CalculateReverse();

            CalculateScrollSize();

            if (!keepPosition) _scrollRect.normalizedPosition = _scrollRect.content.anchorMin;

            if (isReset)
            {
                foreach (var cell in _cells)
                {
                    Destroy(cell.gameObject);
                }
                _cells.Clear();
                _scrollRect.onValueChanged.Invoke(_scrollRect.normalizedPosition);
            }
            else
            {
                UpdateCells();
                ReuseCells(_scrollPosition);
                FillCells();
                _scrollPosition = _scrollRect.content.anchoredPosition;
            }
        }

        protected virtual void CalculateScrollSize()
        {
            Vector2 sizeDelta = _scrollRect.content.sizeDelta;

            var dataCount = CellData.Count + _positionDeltaIndex;
            var lineCount = Mathf.Ceil((float)dataCount / _cellCountPerLine);

            if (_scrollDirection == Direction.Vertical)
            {
                var lineSize = _cellCountPerLine * _defaultCellSize.x + (_cellCountPerLine > 1 ? (_cellCountPerLine - 1) * _spacing.x : 0) + _contentPadding.horizontal;
                var contentSize = lineCount * _defaultCellSize.y + (lineCount > 1 ? (lineCount - 1) * _spacing.y : 0) + _contentPadding.vertical;

                sizeDelta.x = _centerAlign ? Mathf.Max(lineSize, ViewportCrossLength) : lineSize;
                sizeDelta.y = contentSize;
            }
            else
            {
                var lineSize = _cellCountPerLine * _defaultCellSize.y + (_cellCountPerLine > 1 ? (_cellCountPerLine - 1) * _spacing.y : 0) + _contentPadding.vertical;
                var contentSize = lineCount * _defaultCellSize.x + (lineCount > 1 ? (lineCount - 1) * _spacing.x : 0) + _contentPadding.horizontal;

                sizeDelta.x = contentSize;
                sizeDelta.y = _centerAlign ? Mathf.Max(lineSize, ViewportCrossLength) : lineSize;
            }

            _scrollRect.content.sizeDelta = sizeDelta;
        }

        protected virtual void CreateCell(int index)
        {
            var cell = Instantiate(_cellTemplate).GetComponent<TCell>();
            cell.SetParentScroller(this);
            cell.SetAnchors(_scrollRect.content.anchorMin, _scrollRect.content.anchorMax);
            cell.transform.SetParent(_scrollRect.content.transform, false);

            OnCellCreated(cell);
            // ReSharper disable once SuspiciousTypeConversion.Global
            if (cell is ICellCreateHandler handler)
                handler.OnCreate();
            //update content of the cell
            UpdateCell(cell, index);
            SetNodePosition(cell, cell.PositionIndex);

            if (_sortTransform) cell.transform.SetAsFirstSibling();
            _cells.AddLast(cell);
        }

        protected virtual void OnCellCreated(TCell cell)
        {
            //If need to Inject dependency to cell when create
        }

        void UpdateCell(TCell cell, int index)
        {
            cell.PositionIndex = index;
            cell.DataIndex = cell.PositionIndex - _positionDeltaIndex;
            if (cell.PositionIndex >= _positionDeltaIndex && cell.PositionIndex < _cellData.Count + _positionDeltaIndex)
            {
                cell.Width = _defaultCellSize.x;
                cell.Height = _defaultCellSize.y;
                cell.gameObject.SetActive(true);
                cell.StopLongPress();
                cell.UpdateContent(_cellData[cell.DataIndex]);
                cell.OnSelectionUpdate(IsSelected(_cellData[cell.DataIndex]));
            }
            else
            {
                cell.gameObject.SetActive(false);
            }
        }

        void UpdateCellsContent(bool content, bool selection)
        {
            if (_cells.Count == 0) return;
            if (!content && !selection) return; //quick exit

            LinkedListNode<TCell> node = _cells.First;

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
            if (content) cell.GetComponent<TCell>().UpdateContent(_cellData[cell.DataIndex]);
            if (selection) cell.OnSelectionUpdate(IsSelected(_cellData[cell.DataIndex]));
        }

        public void UpdateCells()
        {
            if (_cells.Count == 0) return;

            CalculateScrollSize();

            LinkedListNode<TCell> node = _cells.First;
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
            if (_cellData.Count == 0) return;

            if (_cells.Count == 0)
            {
                for (int i = 0; i < _cellCountPerLine; i++)
                    CreateCell(i);
            }

            var space = _scrollDirection == Direction.Horizontal ? _spacing.x : _spacing.y;
            while (CellsTailEdge + space <= ActiveTailEdge)
            {
                for (int i = 0; i < _cellCountPerLine; i++)
                    CreateCell(_cells.Last.Value.PositionIndex + 1);
            }
        }

        protected virtual void ReuseCells(Vector2 scrollDelta)
        {
            if (_cells.Count == 0) return;

            if (_scrollReverse) scrollDelta *= -1;

            //resue cells by comparing current edge to visible edge.
            //if current edge is small than visible edge, create or move cell to there.
            if (_scrollDirection == Direction.Vertical)
            {
                if (scrollDelta.y > 0)
                {
                    while (CellsTailEdge - _defaultCellSize.y >= ActiveTailEdge)
                    {
                        for (int i = 0; i < _cellCountPerLine; i++)
                            MoveCellLastToFirst();
                    }
                }
                else if (scrollDelta.y < 0)
                {
                    while (CellsHeadEdge + _defaultCellSize.y <= ActiveHeadEdge)
                    {
                        for (int i = 0; i < _cellCountPerLine; i++)
                            MoveCellFirstToLast();
                    }
                }
            }
            else if (_scrollDirection == Direction.Horizontal)
            {
                if (scrollDelta.x > 0)
                {
                    while (CellsHeadEdge + _defaultCellSize.x <= ActiveHeadEdge)
                    {
                        for (int i = 0; i < _cellCountPerLine; i++)
                            MoveCellFirstToLast();
                    }
                }
                else if (scrollDelta.x < 0)
                {
                    while (CellsTailEdge - _defaultCellSize.x >= ActiveTailEdge)
                    {
                        for (int i = 0; i < _cellCountPerLine; i++)
                            MoveCellLastToFirst();
                    }
                }
            }
        }

        protected virtual void MoveCellFirstToLast()
        {
            if (_cells.Count == 0) return;
            TCell firstCell = _cells.First.Value;
            TCell lastCell = _cells.Last.Value;
            UpdateCell(firstCell, lastCell.PositionIndex + 1);
            SetNodePosition(firstCell, firstCell.PositionIndex);

            _cells.RemoveFirst();
            if (_sortTransform) firstCell.transform.SetAsFirstSibling();
            _cells.AddLast(firstCell);
        }

        protected virtual void MoveCellLastToFirst()
        {
            if (_cells.Count == 0) return;
            TCell lastCell = _cells.Last.Value;
            TCell firstCell = _cells.First.Value;
            UpdateCell(lastCell, firstCell.PositionIndex - 1);
            SetNodePosition(lastCell, lastCell.PositionIndex);

            _cells.RemoveLast();
            if (_sortTransform) lastCell.transform.SetAsLastSibling();
            _cells.AddFirst(lastCell);
        }

        //visible head edge by viewport in contents rect local position
        float ActiveHeadEdge
        {
            get
            {
                float edge = 0;
                if (_scrollDirection == Direction.Vertical)
                {
                    if (_scrollReverse)
                    {
                        edge += _scrollRect.content.rect.height - (_scrollRect.content.anchoredPosition.y + _scrollRect.content.rect.height * (1 - _scrollRect.content.pivot.y));
                    }
                    else
                    {
                        edge += (_scrollRect.content.anchoredPosition.y + _scrollRect.content.rect.height * (1 - _scrollRect.content.pivot.y));
                    }
                }
                else if (_scrollDirection == Direction.Horizontal)
                {
                    if (_scrollReverse)
                    {
                        edge += _scrollRect.content.rect.width + (_scrollRect.content.anchoredPosition.x - _scrollRect.content.rect.width * _scrollRect.content.pivot.x);
                    }
                    else
                    {
                        edge += -(_scrollRect.content.anchoredPosition.x - _scrollRect.content.rect.width * _scrollRect.content.pivot.x);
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
                if (_scrollDirection == Direction.Vertical)
                {
                    if (_scrollReverse)
                    {
                        edge += _scrollRect.content.rect.height - (_scrollRect.content.anchoredPosition.y + _scrollRect.content.rect.height * (1 - _scrollRect.content.pivot.y)) + _rectTransform.rect.height;
                    }
                    else
                    {
                        edge += (_scrollRect.content.anchoredPosition.y + _scrollRect.content.rect.height * (1 - _scrollRect.content.pivot.y)) + _rectTransform.rect.height;
                    }
                }
                else if (_scrollDirection == Direction.Horizontal)
                {
                    if (_scrollReverse)
                    {
                        edge += _scrollRect.content.rect.width + (_scrollRect.content.anchoredPosition.x - _scrollRect.content.rect.width * _scrollRect.content.pivot.x) + _rectTransform.rect.width;
                    }
                    else
                    {
                        edge += -(_scrollRect.content.anchoredPosition.x - _scrollRect.content.rect.width * _scrollRect.content.pivot.x) + _rectTransform.rect.width;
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
                if (_scrollDirection == Direction.Vertical)
                {
                    if (_scrollReverse)
                    {
                        return _cells.Count > 0 ? _cells.First.Value.Bottom : _contentPadding.bottom;
                    }
                    else
                    {
                        return _cells.Count > 0 ? -_cells.First.Value.Top : _contentPadding.top;
                    }
                }
                else if (_scrollDirection == Direction.Horizontal)
                {
                    if (_scrollReverse)
                    {
                        return _cells.Count > 0 ? -_cells.First.Value.Right : _contentPadding.right;
                    }
                    else
                    {
                        return _cells.Count > 0 ? _cells.First.Value.Left : _contentPadding.left;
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
                if (_scrollDirection == Direction.Vertical)
                {
                    if (_scrollReverse)
                    {
                        return _cells.Count > 0 ? _cells.Last.Value.Top : _contentPadding.top;
                    }
                    else
                    {
                        return _cells.Count > 0 ? -_cells.Last.Value.Bottom : _contentPadding.bottom;
                    }
                }
                else if (_scrollDirection == Direction.Horizontal)
                {
                    if (_scrollReverse)
                    {
                        return _cells.Count > 0 ? -_cells.Last.Value.Left : _contentPadding.left;
                    }
                    else
                    {
                        return _cells.Count > 0 ? _cells.Last.Value.Right : _contentPadding.right;
                    }
                }
                return 0;
            }
        }

        protected virtual void OnDrawGizmosSelected()
        {
            var rect = GetComponent<ScrollRect>().viewport;
            rect.GetLocalCorners(_corners);

            _corners[0] += transform.right * _contentPadding.left + transform.up * _contentPadding.bottom;
            _corners[1] += transform.right * _contentPadding.left + transform.up * -_contentPadding.top;
            _corners[2] += transform.right * -_contentPadding.right + transform.up * -_contentPadding.top;
            _corners[3] += transform.right * -_contentPadding.right + transform.up * _contentPadding.bottom;

            var one = rect.TransformPoint(_corners[0]);
            var two = rect.TransformPoint(_corners[1]);
            var three = rect.TransformPoint(_corners[2]);
            var four = rect.TransformPoint(_corners[3]);

            Gizmos.color = Color.red;
            Gizmos.DrawLine(one, two);
            Gizmos.DrawLine(three, two);
            Gizmos.DrawLine(three, four);
            Gizmos.DrawLine(one, four);
        }

        float ToScrollRectPosition(float position)
        {
            position = float.IsNaN(position) ? 0f : Mathf.Clamp01(position);
            var reverse = _scrollDirection == Direction.Horizontal
                ? _startPoint == StartPoint.TopRight || _startPoint == StartPoint.BottomRight
                : _startPoint == StartPoint.TopLeft || _startPoint == StartPoint.TopRight;
            return reverse ? 1f - position : position;
        }

        float CurrentScrollRectPosition => _scrollDirection == Direction.Horizontal
            ? _scrollRect.horizontalNormalizedPosition : _scrollRect.verticalNormalizedPosition;

        void SetScrollRectPosition(float position)
        {
            if (_scrollDirection == Direction.Horizontal)
                _scrollRect.horizontalNormalizedPosition = position;
            else
                _scrollRect.verticalNormalizedPosition = position;
        }

        void StopSmoothScroll()
        {
            if (_smoothScrollCoroutine == null) return;
            StopCoroutine(_smoothScrollCoroutine);
            _smoothScrollCoroutine = null;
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

            _smoothScrollCoroutine = StartCoroutine(SmoothScroll());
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
                _smoothScrollCoroutine = null;
            }
        }

        float LeadingPadding => _scrollDirection == Direction.Horizontal
            ? (_startPoint == StartPoint.TopLeft || _startPoint == StartPoint.BottomLeft
                ? _contentPadding.left : _contentPadding.right)
            : (_startPoint == StartPoint.TopLeft || _startPoint == StartPoint.TopRight
                ? _contentPadding.top : _contentPadding.bottom);

        float ViewportLength => _scrollDirection == Direction.Horizontal
            ? _scrollRect.viewport.rect.width : _scrollRect.viewport.rect.height;

        float ContentLength => _scrollDirection == Direction.Horizontal
            ? _contentRectTransform.rect.width : _contentRectTransform.rect.height;

        float LinePosition(int dataIndex)
        {
            var lineIndex = Mathf.FloorToInt((float)(dataIndex + _positionDeltaIndex) / _cellCountPerLine);
            var stride = _scrollDirection == Direction.Horizontal
                ? _defaultCellSize.x + _spacing.x : _defaultCellSize.y + _spacing.y;
            return LeadingPadding + lineIndex * stride;
        }

        public float GetNormalizedPosition(int dataIndex)
        {
            var scrollLength = ContentLength - ViewportLength;
            if (scrollLength <= Mathf.Epsilon || _cellData.Count == 0 || dataIndex < 0) return 0f;
            if (dataIndex >= _cellData.Count) return 1f;
            var cellLength = _scrollDirection == Direction.Horizontal ? _defaultCellSize.x : _defaultCellSize.y;
            return Mathf.Clamp01((LinePosition(dataIndex) + cellLength * 0.5f - ViewportLength * 0.5f) / scrollLength);
        }

        float ViewportCrossLength => _scrollRect.viewport != null
            ? (_scrollDirection == Direction.Horizontal ? _scrollRect.viewport.rect.height : _scrollRect.viewport.rect.width)
            : 0f;

        //extra offset on the cross axis (from the start edge) that centers a line within the viewport
        float CrossAxisOffset
        {
            get
            {
                if (!_centerAlign) return 0f;
                var horizontal = _scrollDirection == Direction.Horizontal;
                var cell = horizontal ? _defaultCellSize.y : _defaultCellSize.x;
                var space = horizontal ? _spacing.y : _spacing.x;
                var padding = horizontal ? _contentPadding.vertical : _contentPadding.horizontal;
                var inner = _cellCountPerLine * cell + (_cellCountPerLine - 1) * space;
                return Mathf.Max(0f, (ViewportCrossLength - padding - inner) * 0.5f);
            }
        }

        void SetNodePosition(TCell node, int positionIndex)
        {
            var crossOffset = CrossAxisOffset;
            var lineIndex = Mathf.FloorToInt(positionIndex / _cellCountPerLine);
            var inLineIndex = positionIndex % _cellCountPerLine;
            switch (_startPoint)
            {
                case StartPoint.TopLeft:
                    if (_scrollDirection == Direction.Horizontal)
                    {
                        var xPoint = _contentPadding.left + lineIndex * (_defaultCellSize.x + _spacing.x);
                        var yPoint = _contentPadding.top + inLineIndex * (_defaultCellSize.y + _spacing.y) + crossOffset;
                        node.SetPosition(_startPoint, new Vector2(xPoint, -yPoint));
                    }
                    else
                    {
                        var xPoint = _contentPadding.left + inLineIndex * (_defaultCellSize.x + _spacing.x) + crossOffset;
                        var yPoint = _contentPadding.top + lineIndex * (_defaultCellSize.y + _spacing.y);
                        node.SetPosition(_startPoint, new Vector2(xPoint, -yPoint));
                    }
                    break;
                case StartPoint.TopRight:
                    if (_scrollDirection == Direction.Horizontal)
                    {
                        var xPoint = _contentPadding.right + lineIndex * (_defaultCellSize.x + _spacing.x);
                        var yPoint = _contentPadding.top + inLineIndex * (_defaultCellSize.y + _spacing.y) + crossOffset;
                        node.SetPosition(_startPoint, new Vector2(-xPoint, -yPoint));
                    }
                    else
                    {
                        var xPoint = _contentPadding.right + inLineIndex * (_defaultCellSize.x + _spacing.x) + crossOffset;
                        var yPoint = _contentPadding.top + lineIndex * (_defaultCellSize.y + _spacing.y);
                        node.SetPosition(_startPoint, new Vector2(-xPoint, -yPoint));
                    }
                    break;
                case StartPoint.BottomLeft:
                    if (_scrollDirection == Direction.Horizontal)
                    {
                        var xPoint = _contentPadding.left + lineIndex * (_defaultCellSize.x + _spacing.x);
                        var yPoint = _contentPadding.bottom + inLineIndex * (_defaultCellSize.y + _spacing.y) + crossOffset;
                        node.SetPosition(_startPoint, new Vector2(xPoint, yPoint));
                    }
                    else
                    {
                        var xPoint = _contentPadding.left + inLineIndex * (_defaultCellSize.x + _spacing.x) + crossOffset;
                        var yPoint = _contentPadding.bottom + lineIndex * (_defaultCellSize.y + _spacing.y);
                        node.SetPosition(_startPoint, new Vector2(xPoint, yPoint));
                    }
                    break;
                case StartPoint.BottomRight:
                    if (_scrollDirection == Direction.Horizontal)
                    {
                        var xPoint = _contentPadding.right + lineIndex * (_defaultCellSize.x + _spacing.x);
                        var yPoint = _contentPadding.bottom + inLineIndex * (_defaultCellSize.y + _spacing.y) + crossOffset;
                        node.SetPosition(_startPoint, new Vector2(-xPoint, yPoint));
                    }
                    else
                    {
                        var xPoint = _contentPadding.right + inLineIndex * (_defaultCellSize.x + _spacing.x) + crossOffset;
                        var yPoint = _contentPadding.bottom + lineIndex * (_defaultCellSize.y + _spacing.y);
                        node.SetPosition(_startPoint, new Vector2(-xPoint, yPoint));
                    }
                    break;
            }
        }

        public void RefreshCell(int dataIndex)
        {
            if (!_hasInit) return;
            CalculateScrollSize();
            var scrollLength = ContentLength - ViewportLength;
            var offset = _cellData.Count == 0 ? 0f
                : LinePosition(Mathf.Clamp(dataIndex, 0, _cellData.Count - 1)) - LeadingPadding;
            SetNormalizedPosition(scrollLength > Mathf.Epsilon ? offset / scrollLength : 0f);
            ReloadData(true, true);
        }

        protected float GetContentWidth() => (_scrollRect.content.transform as RectTransform).rect.width;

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
        static Vector3[] _cornerArray = new Vector3[4];
        static readonly RectOffset _emptyOffset = new RectOffset();

        [HideInInspector] public int PositionIndex = -1;
        [HideInInspector] public int DataIndex = -1;

        protected RectTransform _rectTransform;

        Coroutine _longPressCoroutine;
        bool _longClickTriggered;
        [FormerlySerializedAs("m_LongPressTime")]
        [FormerlySerializedAs("m_ParentScroller")]
        [SerializeField] float _longPressTime = 1f;
        protected ReuseScrollerBase _parentScroller;

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            if (_rectTransform == null)
                _rectTransform = GetComponent<RectTransform>();
        }
#endif

        protected override void Awake()
        {
            base.Awake();
            GetRectTransform();
        }

        public void SetParentScroller(ReuseScrollerBase scroller) => _parentScroller = scroller;

        public virtual void UpdateContent(TData data) { }

        void GetRectTransform()
        {
            if (_rectTransform == null)
                _rectTransform = GetComponent<RectTransform>();
        }

        public void SetAnchors(Vector2 min, Vector2 max)
        {
            GetRectTransform();
            _rectTransform.anchorMin = min;
            _rectTransform.anchorMax = max;
        }

        public float GetNormalizedVisiblePosition(bool includeSize, bool includePadding)
        {
            GetRectTransform();
            var viewport = _parentScroller.ScrollRect.viewport;
            var startPoint = _parentScroller.StartPoint;
            var horizontal = _parentScroller.Direction == Direction.Horizontal;
            // Use the geometric center, independent of the cell's pivot.
            var center = viewport.InverseTransformPoint(_rectTransform.TransformPoint(_rectTransform.rect.center));
            var rect = viewport.rect;
            var padding = includePadding ? _parentScroller.ContentPadding : _emptyOffset;
            var cellSize = includeSize ? _parentScroller.DefaultCellSize : Vector2.zero;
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
            _rectTransform.offsetMin = new Vector2(_rectTransform.offsetMin.x, bottom);
            _rectTransform.offsetMax = new Vector2(_rectTransform.offsetMax.x, -top);
        }

        public void SetOffsetHorizontal(float left, float right)
        {
            _rectTransform.offsetMin = new Vector2(left, _rectTransform.offsetMin.y);
            _rectTransform.offsetMax = new Vector2(-right, _rectTransform.offsetMax.y);
        }

        public virtual void OnSelectionUpdate(bool selected) { }

        public float Width
        {
            get => _rectTransform.sizeDelta.x;
            set
            {
                Vector2 sizeDelta = _rectTransform.sizeDelta;
                sizeDelta.x = value;
                _rectTransform.sizeDelta = sizeDelta;
            }
        }

        public float Height
        {
            get => _rectTransform.sizeDelta.y;
            set
            {
                Vector2 sizeDelta = _rectTransform.sizeDelta;
                sizeDelta.y = value;
                _rectTransform.sizeDelta = sizeDelta;
            }
        }

        public float Left
        {
            get => _rectTransform.anchoredPosition.x + GetCornerAtIndex(0).x;
            set
            {
                _rectTransform.anchoredPosition = new Vector2(value - GetCornerAtIndex(0).x, 0);
            }
        }

        public float Top
        {
            get => _rectTransform.anchoredPosition.y + GetCornerAtIndex(1).y;
            set
            {
                _rectTransform.anchoredPosition = new Vector2(0, value - GetCornerAtIndex(1).y);
            }
        }

        public float Right
        {
            get => _rectTransform.anchoredPosition.x + GetCornerAtIndex(2).x;
            set
            {
                _rectTransform.anchoredPosition = new Vector2(value - GetCornerAtIndex(2).x, 0);
            }
        }

        public float Bottom
        {
            get => _rectTransform.anchoredPosition.y + GetCornerAtIndex(3).y;
            set
            {
                _rectTransform.anchoredPosition = new Vector2(0, value - GetCornerAtIndex(3).y);
            }
        }

        Vector3 GetCornerAtIndex(int index)
        {
            _rectTransform.GetLocalCorners(_cornerArray);
            return _cornerArray[index];
        }

        public void SetPosition(StartPoint origin, Vector2 position)
        {
            if (origin == StartPoint.BottomLeft || origin == StartPoint.BottomRight)
            {
                if (origin == StartPoint.BottomLeft)
                    _rectTransform.anchoredPosition = new Vector2(position.x - GetCornerAtIndex(0).x, position.y - GetCornerAtIndex(3).y);
                else
                    _rectTransform.anchoredPosition = new Vector2(position.x - GetCornerAtIndex(2).x, position.y - GetCornerAtIndex(3).y);
            }
            else
            {
                if (origin == StartPoint.TopLeft)
                    _rectTransform.anchoredPosition = new Vector2(position.x - GetCornerAtIndex(0).x, position.y - GetCornerAtIndex(1).y);
                else
                    _rectTransform.anchoredPosition = new Vector2(position.x - GetCornerAtIndex(2).x, position.y - GetCornerAtIndex(1).y);
            }
        }

        public virtual void OnPointerClick(PointerEventData eventData)
        {
            if (_longClickTriggered) return;
            if (this is ICellClickHandler handler) handler.OnClick(DataIndex);
            if (_parentScroller is ICellClickHandler parentHandler) parentHandler.OnClick(DataIndex);
            if (this is ICellAdditionalEvent addedEvent) addedEvent.AdditionalEvent?.Invoke();
        }

        public virtual void OnPointerDown(PointerEventData eventData)
        {
            StopLongPress();
            _longPressCoroutine = StartCoroutine(CheckLongPress());

            IEnumerator CheckLongPress()
            {
                var time = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - time < _longPressTime) yield return null;
                _longClickTriggered = true;

                if (this is ICellLongPressHandler handler) handler.OnLongPress(DataIndex);
                if (_parentScroller is ICellLongPressHandler parentHandler) parentHandler.OnLongPress(DataIndex);
            }
        }

        public void StopLongPress()
        {
            EndLongPress();
            _longClickTriggered = false;
        }

        void EndLongPress()
        {
            if (_longPressCoroutine != null)
            {
                StopCoroutine(_longPressCoroutine);
                _longPressCoroutine = null;
            }

            if (this is ICellLongPressEndHandler handler) handler.OnLongPressEnd();
            if (_parentScroller is ICellLongPressEndHandler parentHandler) parentHandler.OnLongPressEnd();
        }

        public virtual void OnPointerUp(PointerEventData eventData) => EndLongPress();

        public virtual void OnBeginDrag(PointerEventData eventData)
        {
            StopLongPress();
            if (_parentScroller != null) _parentScroller.ScrollRect.OnBeginDrag(eventData);
        }

        public virtual void OnDrag(PointerEventData eventData)
        {
            if (_parentScroller != null) _parentScroller.ScrollRect.OnDrag(eventData);
        }

        public virtual void OnEndDrag(PointerEventData eventData)
        {
            if (_parentScroller != null) _parentScroller.ScrollRect.OnEndDrag(eventData);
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