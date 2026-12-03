using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;

namespace Dakgg.UI
{
    /// <summary>
    /// base class of static view
    /// </summary>
    public class OverlayView : MonoBehaviour
    {
        Canvas _viewCanvas;
        GraphicRaycaster _racaster;

        [FormerlySerializedAs("m_NeedRaycaster")]
        [SerializeField]
        bool _needRaycaster;

        protected virtual void Awake() => ValidateComponents();

        void ValidateComponents()
        {
            _viewCanvas = GetComponent<Canvas>();
            if (_viewCanvas == null) _viewCanvas = gameObject.AddComponent<Canvas>();
            _viewCanvas.overrideSorting = true;
            _racaster = GetComponent<GraphicRaycaster>();
            if (!_needRaycaster) return;
            if (_racaster == null) _racaster = gameObject.AddComponent<GraphicRaycaster>();
            _racaster.enabled = _needRaycaster;
        }
    }

    public class OverlayTooltip : IOverlayTooltip
    {
        
    }
    public interface IOverlayTooltip{}
}