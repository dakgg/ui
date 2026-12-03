using System;
using System.Collections.Generic;

namespace Dakgg.UI
{
    public class ViewLayer
    {
        public enum Type { Default, Special }
        public readonly int MinSortOrder;
        public readonly int MaxSortOrder;

        readonly List<ViewRequestBase> _activeViews = new();
        readonly List<IViewLayerListener> _listeners = new();

        readonly int _viewGap = 10;
        public ViewLayer(IViewLayerListener listener, int minOrder, int maxOrder)
        {
            AddListener(listener);
            MinSortOrder = minOrder;
            MaxSortOrder = maxOrder;
        }

        public void AddListener(IViewLayerListener listener)
        {
            if (!_listeners.Contains(listener)) _listeners.Add(listener);
        }

        public bool TryGetTopView(out ViewBase view)
        {
            if (_activeViews.Count == 0)
            {
                view = default;
                return false;
            }
            else
            {
                view = _activeViews[^1].View;
                return true;
            }
        }

        internal void PushInternal(ViewRequestBase viewRequest)
        {
            if (viewRequest == null) throw new NullReferenceException();

            if (TryGetTopView(out var topView) && topView.CanvasOrderInternal >= MaxSortOrder) throw new Exception("Max sorting layer exceeded");

            if (_activeViews.Contains(viewRequest)) throw new Exception("views is already pushed");

            //set order
            viewRequest.View.CanvasOrderInternal = topView == null ? MinSortOrder : topView.CanvasOrderInternal + _viewGap;
            _activeViews.Add(viewRequest);
            viewRequest.View.SetAddOrRemoveInternal(true);
            viewRequest.View.SetViewActiveInternal(true);
            _listeners.ForEach(listener => listener.OnViewAdded(viewRequest.View));
        }

        internal void PopInternal(ViewRequestBase viewRequest)
        {
            if (viewRequest == null) throw new NullReferenceException();
            
            var removeIndex = _activeViews.IndexOf(viewRequest);
            if (removeIndex < 0) throw new Exception("view not found");

            //remove first
            _activeViews.RemoveAt(removeIndex);

            //re-align order
            for (var i = removeIndex; i < _activeViews.Count; i++)
            {
                _activeViews[i].View.CanvasOrderInternal -= _viewGap;
            }
            
            _listeners.ForEach(listener => listener.OnViewRemoved(viewRequest.View));
            viewRequest.View.SetAddOrRemoveInternal(false);
            viewRequest.View.SetViewActiveInternal(false);
        }

        public void Refresh(ref bool childVisible, ref ViewBase focusedView)
        {
            for (int i = _activeViews.Count - 1; i >= 0; i--)
            {
                var current = _activeViews[i].View;
                current.SetCanvasVisibleInternal(childVisible);
                if (childVisible) childVisible = !current.GetViewProperty().HideBehindViews;
                if (focusedView == null) focusedView = current;
                current.SetInputAllowedInternal(focusedView == current);
            }
        }


        public void CloseAll()
        {
            while (_activeViews.Count > 0)
            {
                if(_activeViews[^1].View is IViewRoot) return;
                _activeViews[^1].View.Complete();
            }
        }
    }

    public interface IViewLayerListener
    {
        void OnViewAdded(ViewBase view);
        void OnViewRemoved(ViewBase view);
    }
}
