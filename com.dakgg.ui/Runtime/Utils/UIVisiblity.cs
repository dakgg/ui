using System.Collections.Generic;
using UnityEngine;


namespace Dakgg.UI
{
    /// <summary>
    /// Update Only when visible on canvas
    /// </summary>
    public class UIVisiblity : MonoBehaviour
    {
        bool _isVisible = false;

        public static void RegisterUpdate(IViewUpdateListener updateReceiver, GameObject go)
        {
            if (updateReceiver == null) return;
            var updator = go.GetComponent<UIVisiblity>();
            if (updator == null)
            {
                updator = go.AddComponent<UIVisiblity>();
                updator.hideFlags = HideFlags.HideInInspector;
            }
            updator._updateListeners.Add(updateReceiver);
            updator.RefreshEnable();
        }

        public static void RegisterVisible(IViewVisibleListener visibleReceiver, GameObject go)
        {
            if (visibleReceiver == null) return;
            var updator = go.GetComponent<UIVisiblity>();
            if (updator == null)
            {
                updator = go.AddComponent<UIVisiblity>();
                updator.hideFlags = HideFlags.HideInInspector;
            }
            updator._vislbleListeners.Add(visibleReceiver);
            visibleReceiver.OnViewVisible(updator._isVisible);
        }

        List<IViewUpdateListener> _updateListeners = new List<IViewUpdateListener>();
        List<IViewVisibleListener> _vislbleListeners = new List<IViewVisibleListener>();

        private void Update()
        {
            for (int i = _updateListeners.Count - 1; i >= 0; i--)
            {
                if (_updateListeners[i] == null)
                {
                    _updateListeners.RemoveAt(i);
                    if (_updateListeners.Count == 0)
                    {
                        RefreshEnable();
                        break;
                    }
                    else
                    {
                        continue;
                    }
                }
                _updateListeners[i].OnViewUpdate();
            }
        }

        private void RefreshEnable()
        {
            enabled = _isVisible && _updateListeners.Count > 0;
        }

        private void OnCanvasHierarchyChanged()
        {
            var canvas = GetComponentInParent<Canvas>();
            var wasVisible = _isVisible;
            _isVisible = canvas != null && canvas.enabled;
            if(wasVisible != _isVisible)
            {
                for (int i = _vislbleListeners.Count - 1; i >= 0; i--)
                {
                    if (_vislbleListeners[i] == null)
                    {
                        _vislbleListeners.RemoveAt(i);
                        continue;
                    }
                    _vislbleListeners[i].OnViewVisible(_isVisible);
                }
            }
            RefreshEnable();
        }
    }

}