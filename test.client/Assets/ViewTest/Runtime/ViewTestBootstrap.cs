using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using ViewSystem;

namespace ViewTest
{
    /// <summary>Scene entry point: wires EventSystem, overlays and an operation listener.</summary>
    public class ViewTestBootstrap : MonoBehaviour, IViewOperationListener
    {
        void Start()
        {
            ViewTestLog.Clear();
            EnsureEventSystem();

            var manager = FindFirstObjectByType<ViewManager>();
            manager.AddOperationListener(this);

            ViewManager.AddOrReplaceOverlay(new GameObject("TooltipOverlay").AddComponent<TooltipOverlay>());
            ViewManager.AddOrReplaceOverlay(new GameObject("ViewTestHud").AddComponent<ViewTestHud>());
            ViewTestLog.Add("Bootstrap ready");
        }

        public static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        public void OnViewAdded<T>(T view) where T : ViewBase => ViewTestLog.Add($"[Manager] added {view.GetType().Name}");
        public void OnViewRemoved<T>(T view) where T : ViewBase => ViewTestLog.Add($"[Manager] removed {view.GetType().Name}");
    }
}
