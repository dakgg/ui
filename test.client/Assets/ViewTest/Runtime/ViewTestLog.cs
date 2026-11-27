using System.Collections.Generic;
using ViewSystem;

namespace ViewTest
{
    /// <summary>Static ring buffer of lifecycle/test events; also readable from PlayMode tests.</summary>
    public static class ViewTestLog
    {
        public const int Capacity = 200;
        public static readonly List<string> Lines = new();

        public static void Clear() => Lines.Clear();

        public static void Add(string line)
        {
            Lines.Add(line);
            if (Lines.Count > Capacity) Lines.RemoveAt(0);
            UnityEngine.Debug.Log($"[ViewTest] {line}");
        }

        public static void Add(ViewBase view, string evt) => Add($"{view.GetType().Name}.{evt}");

        public static int IndexOf(string line) => Lines.IndexOf(line);
    }

    /// <summary>
    /// Opt-in lifecycle logging for test views. Uses default interface methods so a view only
    /// needs to list this interface to get Added/InitialFocus/Focus/Removed/Visible/Update logging.
    /// </summary>
    public interface ILifecycleLogger : IViewAddedListener, IViewRemovedListener, IViewInitialFocusListener,
        IViewFocusListener, IViewVisibleListener, IViewUpdateListener
    {
        int UpdateCount { get; set; }

        void IViewAddedListener.OnViewAdded() => ViewTestLog.Add((ViewBase)this, "Added");
        void IViewRemovedListener.OnViewRemoved() => ViewTestLog.Add((ViewBase)this, "Removed");
        void IViewInitialFocusListener.OnViewInitialFocus() => ViewTestLog.Add((ViewBase)this, "InitialFocus");
        void IViewFocusListener.OnViewFocus(bool focus) => ViewTestLog.Add((ViewBase)this, $"Focus({focus})");
        void IViewVisibleListener.OnViewVisible(bool visible) => ViewTestLog.Add((ViewBase)this, $"Visible({visible})");
        void IViewUpdateListener.OnViewUpdate() => UpdateCount++;
    }
}
