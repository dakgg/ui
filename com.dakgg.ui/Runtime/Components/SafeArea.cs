#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.EventSystems;

namespace Dakgg.UI
{
    [DefaultExecutionOrder(ExecutionOrder.Fastest)]
    [RequireComponent(typeof(RectTransform))]
    [ExecuteAlways]
    public class SafeArea : UIBehaviour
    {
        private DrivenRectTransformTracker _tracker;
        private Rect _pixelRect;
        private Rect _safeArea;

        protected override void OnEnable()
        {
            Canvas.willRenderCanvases -= OnWillRenderCanvas;
            Canvas.willRenderCanvases += OnWillRenderCanvas;
        }

        protected override void OnDisable()
        {
            _tracker.Clear();
            Canvas.willRenderCanvases -= OnWillRenderCanvas;
        }

        public void Apply(bool force)
        {
            ApplyInternal(force);
        }

        private void OnWillRenderCanvas()
        {
            ApplyInternal(false);
        }

        private void ApplyInternal(bool force)
        {
            var rect = GetComponent<RectTransform>();
            var canvas = GetComponentInParent<Canvas>();

            // no components
            if (canvas == null || rect == null) return;

#if UNITY_EDITOR
            // in prefab mode, SafeArea does not need to be applied.
            var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            if (prefabStage != null && prefabStage.IsPartOfPrefabContents(gameObject))
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                return;
            }
#endif

            var safeArea = Screen.safeArea;

            // scene view is not visible and safe area remains old value
            if (Application.isEditor && new Vector2(Screen.width, Screen.height) != canvas.pixelRect.size)
            {
                safeArea = canvas.pixelRect;
            }

            // when not forced, skip same value
            if (!force && _safeArea == safeArea && _pixelRect == canvas.pixelRect) return;

            _safeArea = safeArea;
            _pixelRect = canvas.pixelRect;

            _tracker.Clear();
            _tracker.Add(this, rect,
                DrivenTransformProperties.AnchorMin |
                DrivenTransformProperties.AnchorMax |
                DrivenTransformProperties.AnchoredPosition |
                DrivenTransformProperties.SizeDelta |
                DrivenTransformProperties.Pivot);

            var anchorMin = new Vector2(safeArea.position.x, 0); // don't apply bottom safe area
            var anchorMax = safeArea.position + safeArea.size;
            anchorMin.x /= canvas.pixelRect.width;
            anchorMin.y /= canvas.pixelRect.height;
            anchorMax.x /= canvas.pixelRect.width;
            anchorMax.y /= canvas.pixelRect.height;

            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
