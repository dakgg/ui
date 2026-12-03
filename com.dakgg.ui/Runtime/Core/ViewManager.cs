using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using UnityEngine.AddressableAssets;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.Serialization;

namespace Dakgg.UI
{
    public class ViewManager : MonoBehaviour, IViewLayerListener
    {
        public static int UnityThreadId { get; private set; }
        const int MaxCountPerLayer = 100;

        internal static ViewManager Instance { get; private set; }
        private readonly List<ViewLayer> _layers = new();
        private readonly Dictionary<ViewLayer.Type, ViewLayer> _layerDict = new();

        public static UnityEvent OnOrientationChange = new UnityEvent();
        public static ViewBase CurrentView { get => Instance == null ? null : Instance._focused; }
        public static ViewBase CurrentViewPage { get => Instance == null ? null : Instance._currentViewPage; }

        [FormerlySerializedAs("m_Focused")]
        [SerializeField] ViewBase _focused;
        [FormerlySerializedAs("m_CurrentViewPage")]
        [SerializeField] ViewBase _currentViewPage;

        //currently Instantiated and not destroyed view
        Dictionary<string, ViewBase> _availableViews = new();
        Dictionary<string, (ViewRequestBase request, ViewLayer layer)> _activeViewToLayer = new();
        Dictionary<string, OverlayView> _availableOverlayViews = new();
        Dictionary<string, AsyncOperationHandle<ViewBase>> _loadingViews = new();

        List<IViewOperationListener> _viewOperationListeners = new List<IViewOperationListener>();

        ScreenOrientation _currentOrientation;
        bool _orientationChagnedLastFrame = false;
        int _currentStaticViewSortLayer = 0;

        public bool EscapeControl = false;

        private void Awake()
        {
            Instance = this;
            _currentOrientation = Screen.orientation;
            AddLayer(ViewLayer.Type.Default);
            AddLayer(ViewLayer.Type.Special);
            UnityThreadId = System.Threading.Thread.CurrentThread.ManagedThreadId;
            DontDestroyOnLoad(gameObject);
            _currentStaticViewSortLayer = _layers.Count * MaxCountPerLayer;
        }

        public void AddOperationListener(IViewOperationListener listener)
        {
            _viewOperationListeners.Add(listener);
        }

        public void RemoveOperationListener(IViewOperationListener listener)
        {
            _viewOperationListeners.Remove(listener);
        }


        private ViewLayer AddLayer(ViewLayer.Type type)
        {
            var minOrder = _layers.Count * MaxCountPerLayer;
            var maxOrder = minOrder + MaxCountPerLayer;
            var layer = new ViewLayer(this, minOrder, maxOrder);
            _layers.Add(layer);
            _layerDict.Add(type, layer);
            return layer;
        }

        private bool TryGetTopView(out ViewBase foundView)
        {
            for (int i = _layers.Count - 1; i >= 0; i--)
            {
                if (!_layers[i].TryGetTopView(out foundView)) continue;
                return true;
            }
            foundView = default;
            return false;
        }

        public void CloseAll()
        {
            for (int i = _layers.Count - 1; i >= 0; i--)
            {
                _layers[i].CloseAll();
            }
        }

        public static T Get<T>() where T : ViewBase
        {
            if (!Instance._availableViews.TryGetValue(ViewNames.GetName(typeof(T)), out var view))
            {
                throw new Exception("View not loaded, try Ensure(Aysnc) First");
            }
            return view as T;
        }

        public static bool TryGet<T>(out T view) where T : ViewBase
        {
            var result = Instance._availableViews.TryGetValue(ViewNames.GetName(typeof(T)), out var found);
            view = found as T;
            return result;
        }

        public static bool TryGetActive<T>(out T view) where T : ViewBase
        {
            var result = Instance._availableViews.TryGetValue(ViewNames.GetName(typeof(T)), out var found) && found.IsViewActive;
            view = found as T;
            return result;
        }

        public static void ActiveComplete<T>() where T : ViewBase
        {
            if (Instance._availableViews.TryGetValue(ViewNames.GetName(typeof(T)), out var found) && found.IsViewActive)
            {
                found.Complete();
            }
        }

        public static T GetOverlay<T>() where T : OverlayView
        {
            if (!Instance._availableOverlayViews.TryGetValue(ViewNames.GetName(typeof(T)), out var view))
            {
                throw new Exception("view not loaded, try Ensure(Aysnc) First");
            }
            return view as T;
        }

        public static bool TryGetOverlay<T>(out T view) where T : OverlayView
        {
            var result = Instance._availableOverlayViews.TryGetValue(ViewNames.GetName(typeof(T)), out var found);
            view = found as T;
            return result;
        }

        public static void AddOrReplaceOverlay<T>(T view) where T : OverlayView
        {
            var canvas = view.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            var viewName = ViewNames.GetName(typeof(T));

            if (!Instance._availableOverlayViews.TryGetValue(viewName, out var prev))
            {
                canvas.sortingOrder = Instance._currentStaticViewSortLayer;
                Instance._currentStaticViewSortLayer++;
                Instance._availableOverlayViews.Add(viewName, view);
            }
            else
            {
                canvas.sortingOrder = prev.GetComponent<Canvas>().sortingOrder;
                Instance._availableOverlayViews[viewName] = view;
                Destroy(prev);
            }
        }

        public Coroutine Clear()
        {
            //clear loading views
            _loadingViews.Values.ToList().ForEach(handle => handle.ReleaseIfValid());
            _loadingViews.Clear();

            var notActiveViews = _availableViews.Values.Where(view => !view.IsViewActive).ToArray();
            foreach (var view in notActiveViews) Destroy(view.gameObject);
            return StartCoroutine(WaitForViewDestroyed());

            IEnumerator WaitForViewDestroyed() { yield return null; }
        }

        internal static void TrackView(string viewName, ViewBase view)
        {
            if (view == null) throw new NullReferenceException();

            if (!Instance._availableViews.TryAdd(viewName, view))
            {
                throw new Exception("Same type of view already registered");
            }
        }

        internal static void UntrackView(string viewName)
        {
            DoneImmediately(viewName);
            if (!Instance._availableViews.Remove(viewName, out _))
            {
                throw new Exception("view is not tacked or tracked vie is not the same one");
            }
        }

        internal static void DoneImmediately(string viewName)
        {
            if (Instance._activeViewToLayer.Remove(viewName, out var tuple))
            {
                if (!tuple.request.IsCompleted)
                {
                    tuple.request.DoneInternal(false);
                }
                tuple.layer.PopInternal(tuple.request);
            }
        }

        public static void Preload(string viewName)
        {
            Instance.PreloadInternal(viewName);
        }

        private void PreloadInternal(string viewName)
        {
            //already loaded
            if (_availableViews.ContainsKey(viewName)) return;

            //in any case, this is leading one
            if (!_loadingViews.Remove(viewName, out var handle))
            {
                handle = LoadViewAddressableInternal(viewName);
            }

            handle.WaitForCompletion();

            //this is leading one so instantiate
            InstantiateViewInternal(viewName, handle);
        }

        internal void OpenInternal(ViewRequestBase req, Action<ViewBase> openAction, bool instant)
        {
            OpenInternalAsync().Forget();
            async Awaitable OpenInternalAsync()
            {
                if (!_availableViews.TryGetValue(req.ViewName, out var view))
                {
                    if (!_loadingViews.TryGetValue(req.ViewName, out var handle))
                    {
                        handle = LoadViewAddressableInternal(req.ViewName);
                        _loadingViews.Add(req.ViewName, handle);
                    }

                    if (instant)
                    {
                        handle.WaitForCompletion();
                    }
                    else
                    {
                        var currentView = CurrentView;
                        currentView?.SetInputEnable(false);
                        await handle.Task;
                        currentView?.SetInputEnable(true);
                    }

                    //if remove success, it's leading one
                    if (_loadingViews.Remove(req.ViewName))
                    {
                        if (handle.Status != AsyncOperationStatus.Succeeded)
                        {
                            req.DoneInternal(false);
                            Debug.LogError($"View Operation Has Failed ! Name : {req.ViewName}");
                            return;
                        }

                        view = InstantiateViewInternal(req.ViewName, handle);
                    }
                }

                var layer = _layerDict[view.GetViewProperty().LayerType];
                if (_activeViewToLayer.TryGetValue(req.ViewName, out _))
                {
                    Debug.LogError($"View Operation Has Failed ! Name : {req.ViewName}");
                    return;
                }

                _activeViewToLayer.Add(req.ViewName, (req, layer));
                req.SetViewInternal(view);

                req.View.CurrentRequestBase = req;
                layer.PushInternal(req);

                if (openAction == null)
                {
                    if (view is IViewOpenWithoutActionListener viewOpenListener)
                    {
                        viewOpenListener.OnViewOpenWithoutAction();
                    }
                }
                else
                {
                    openAction?.Invoke(req.View);
                }
            }
        }

        private AsyncOperationHandle<ViewBase> LoadViewAddressableInternal(string viewName)
        {
            var req = BundleUtility.LoadAsync<GameObject>(viewName);
            return Addressables.ResourceManager.CreateChainOperation(req, _OnComplete);
            static AsyncOperationHandle<ViewBase> OnComplete(AsyncOperationHandle<GameObject> handle)
            {
                if (handle.Status != AsyncOperationStatus.Succeeded)
                {
                    return Addressables.ResourceManager.CreateCompletedOperation<ViewBase>(null, "Loading view failed");
                }

                var viewBase = handle.Result.GetComponent<ViewBase>();
                if (viewBase == null)
                {
                    handle.ReleaseIfValid();
                    return Addressables.ResourceManager.CreateCompletedOperation<ViewBase>(null, "Loading view failed");
                }

                return Addressables.ResourceManager.CreateCompletedOperation(viewBase, string.Empty);
            }
        }

        private ViewBase InstantiateViewInternal(string viewName, AsyncOperationHandle<ViewBase> handle)
        {
            var viewBase = handle.Result;
            var parent = viewBase.GetViewProperty().IsGlobal
                ? ViewRootCanvas.GetGlobalRoot()
                : ViewRootCanvas.GetSceneRoot();

            var inst = Instantiate(viewBase, parent, false);
            inst.gameObject.AddComponent<ViewBase.ViewEventCaller>().Setup(viewName, inst, handle);
            return inst;
        }

        private void Update()
        {
            if (!EscapeControl && _focused != null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                _focused.SetBackButtonInternal();

            //orientation callback does not immedietly applied to safearea
            //we need to wait a frame
            if (_currentOrientation != Screen.orientation)
            {
                _currentOrientation = Screen.orientation;
                _orientationChagnedLastFrame = true;
            }
            else if (_orientationChagnedLastFrame)
            {
                OnOrientationChange.Invoke();
                _orientationChagnedLastFrame = false;
            }
        }

        internal static void OnContinuation(IAwaiterBase awaitor, System.Action continuation)
        {
            if (System.Threading.Thread.CurrentThread.ManagedThreadId != UnityThreadId)
            {
                throw new System.Exception("Should be awaited in UnityMainThread");
            }

            if (awaitor.IsCompleted) continuation.Invoke();
            else awaitor.OnDone += (_, _) => continuation.Invoke();
        }

        public static void Refresh()
        {
            Instance.RefreshInternal();
        }

        private ViewBase RefreshInternal()
        {
            var behindVisible = true;
            var newFocused = default(ViewBase);
            for (int i = _layers.Count - 1; i >= 0; i--)
            {
                _layers[i].Refresh(ref behindVisible, ref newFocused);
            }
            return newFocused;
        }

        public void OnViewAdded(ViewBase view)
        {
            var newFocused = RefreshInternal();
            if (newFocused != _focused)
            {
                if (_focused != null) _focused.SetFocusInternal(false);
                _focused = newFocused;
                if (_focused is PageView page) _currentViewPage = page;
                _focused.SetFocusInternal(true);
            }
            _viewOperationListeners.ForEach(listener => listener.OnViewAdded(view));
        }

        public void OnViewRemoved(ViewBase view)
        {
            var newFocused = RefreshInternal();
            if (newFocused != _focused)
            {
                if (_focused != null) _focused.SetFocusInternal(false);
                _focused = newFocused;
                if (_focused is PageView page) _currentViewPage = page;
                if (_focused != null) _focused.SetFocusInternal(true);
            }

            _viewOperationListeners.ForEach(listener => listener.OnViewRemoved(view));
        }
    }

    public interface IViewOperationListener
    {
        void OnViewAdded<T>(T viewBase) where T : ViewBase;
        void OnViewRemoved<T>(T viewBase) where T : ViewBase;
    }
}