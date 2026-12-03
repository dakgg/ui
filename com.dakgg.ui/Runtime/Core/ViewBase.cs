using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;
using UnityEngine.Serialization;

namespace Dakgg.UI
{
    /// <summary>
    /// base class of all view
    /// </summary>
    public class ViewBase : MonoBehaviour
    {
        [System.Serializable]
        public struct ViewPropertyParams
        {
            /// <summary>
            /// functionality to hide behind vies
            /// </summary>
            public bool HideBehindViews;
            /// <summary>
            /// is this canvas global canvas? (Dont destory on scene load);
            /// </summary>
            public bool IsGlobal;
            /// <summary>
            /// this view's layertype
            /// </summary>
            public ViewLayer.Type LayerType;
        }

        public virtual ViewPropertyParams GetViewProperty() => default;
        
        private int _lockCount = 0;
        private bool _inputAllowedByManager = false;
        private bool _initialFocusCalled = false;
        
        public bool IsViewActive { get; private set; } = false;
        public bool IsViewFocused { get; private set; } = false;
        public bool InputLocked => _lockCount > 0 || !_inputAllowedByManager;
        private Canvas _canvas;
        private CanvasGroup _canvasGroup;
        internal int CanvasOrderInternal { get => _canvas.sortingOrder; set => _canvas.sortingOrder = value; }
        public ViewRequestBase CurrentRequestBase { get; internal set; }


        //to call add/remove callback
        internal void SetAddOrRemoveInternal(bool add)
        {
            IsViewActive = add;
            if (add)
            {
                if (this is IViewAddedListener listener) listener.OnViewAdded();
            }
            else
            {
                if (this is IViewRemovedListener listener) listener.OnViewRemoved();
            }
        }

        //back button control
        internal void SetBackButtonInternal()
        {
            if (_canvasGroup.blocksRaycasts)
            {
                if (this is IViewBackButtonListener listener)
                {
                    listener.OnViewBackButton();
                }
                else
                {
                    CurrentRequestBase.DoneInternal(false);
                }
            }
        }

        //focus control, when this view has become currentview or vise versa
        internal void SetFocusInternal(bool focus)
        {
            IsViewFocused = focus;
            if (focus)
            {
                if (!_initialFocusCalled && this is IViewInitialFocusListener initialListener)
                {
                    initialListener.OnViewInitialFocus();
                    _initialFocusCalled = true;
                }
                if (this is IViewFocusListener listener) listener.OnViewFocus(true);
            }
            else
            {
                if (this is IViewFocusListener listener) listener.OnViewFocus(false);
            }
        }

        internal void SetInputAllowedInternal(bool allow)
        {
            _inputAllowedByManager = allow;
            var allowed = _lockCount <= 0 && _inputAllowedByManager;
            _canvasGroup.blocksRaycasts = allowed;
        }

        //visiblity control, used when active but background
        internal void SetCanvasVisibleInternal(bool visible)
        {
            _canvas.enabled = visible;
        }

        //active control, used when added/removed
        internal void SetViewActiveInternal(bool active)
        {
            SetViewActive(active);
        }

        //called by self or view manager when it need to be active
        protected virtual void SetViewActive(bool active)
        {
            gameObject.SetActive(active);
        }

        private void ValidateComponents()
        {
            //init canvas
            _canvas = GetComponent<Canvas>();
            if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
            _canvas.overrideSorting = true;

            //init raycaster
            var raycaster = GetComponent<GraphicRaycaster>();
            if (raycaster == null) gameObject.AddComponent<GraphicRaycaster>();

            //init canvasgroup
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            _canvasGroup.ignoreParentGroups = true;
        }

        public void SetInputEnable(bool enable)
        {
            _lockCount += enable ? -1 : 1;
            _canvasGroup.blocksRaycasts = _lockCount <= 0 && _inputAllowedByManager;
        }

        public void EscapeUI(bool escape = true)
        {
            if (_canvasGroup) _canvasGroup.alpha = escape ? 0 : 1;
        }

        
        [DisallowMultipleComponent]
        [DefaultExecutionOrder(ExecutionOrder.Fastest)]
        public class ViewEventCaller : MonoBehaviour
        {   
            ViewBase _targetView;
            string _viewName;
            AsyncOperationHandle _handle;
            bool _isApplicationQuitting;
            
            public void Setup(string viewName, ViewBase viewBase, AsyncOperationHandle handle)
            {
                _viewName = viewName;
                _targetView = viewBase;
                _handle = handle;
                
                viewBase.ValidateComponents();

                //when loaded by scene. we don't rebuild entire ui. so disable canvas first
                //will be enabled later in Add
                ViewManager.TrackView(viewName, _targetView);

                //register updater listener if needed
                if (_targetView is IViewUpdateListener updatelistener) UIVisiblity.RegisterUpdate(updatelistener, gameObject);

                //register visible listener if needed
                if (_targetView is IViewVisibleListener visibleListener) UIVisiblity.RegisterVisible(visibleListener, gameObject);
                
                _targetView.SetViewActiveInternal(false);
            }

            private void OnApplicationQuit()
            {
                _isApplicationQuitting = true;
            }

            private void OnDestroy()
            {
                //skip when is quitting
                if (_isApplicationQuitting) return;
                ViewManager.UntrackView(_viewName);
                Addressables.Release(_handle);
            }
        }
    }

    public class ModalView : ViewBase
    {
        [FormerlySerializedAs("m_OpenAnimationSet")]
        [SerializeField] AnimationSet _openAnimationSet;

        public override ViewPropertyParams GetViewProperty()
        {
            return new ViewPropertyParams()
            {
                IsGlobal = false,
                HideBehindViews = false,
                LayerType = ViewLayer.Type.Default,
            };
        }

        public Coroutine CoPlayModalAnimationSet(bool isOpenAni = true)
        {
            if (_openAnimationSet == null) return null;
            if (isOpenAni) return StartCoroutine(_openAnimationSet.CoPlayAnimation(isOpenAni));
            return StartCoroutine(CoPlayCloseModalAni());
        }

        IEnumerator CoPlayCloseModalAni()
        {
            if (_openAnimationSet == null) yield break;
            var view = ViewManager.CurrentView;
            view.SetInputEnable(false);
            yield return _openAnimationSet.CoPlayAnimation(false);
            view.SetInputEnable(true);
        }
    }

    public class PageView : ViewBase
    {
        public override ViewPropertyParams GetViewProperty()
        {
            return new ViewPropertyParams()
            {
                IsGlobal = false,
                LayerType = ViewLayer.Type.Default,
                HideBehindViews = true,
            };
        }
    }

    [System.Serializable]
    public class AnimationSet
    {
        [SerializeField] public UIAnimation Animation;
        [SerializeField] public AnimationClip FoldAnimationClip;
        [SerializeField] public AnimationClip UnfoldAnimationClip;

        public IEnumerator CoPlayAnimation(bool isOpen)
        {
            if (Animation == null) throw new System.Exception("Animation is null");
            
            Animation.SampleProgress(0);
            if (isOpen)
            {
                if (UnfoldAnimationClip != null) Animation.AnimationToPlay = UnfoldAnimationClip;
                else throw new System.Exception("FoldAnimationClip is null");
            }
            else
            {
                if (FoldAnimationClip != null) Animation.AnimationToPlay = FoldAnimationClip;
                else throw new System.Exception("UnfoldAnimationClip is null");
            }

            yield return Animation.ShowAnimation();
        }
    }
}