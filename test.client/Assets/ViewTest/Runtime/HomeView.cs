using UnityEngine;
using ViewSystem;

namespace ViewTest
{
    /// <summary>Root page, auto-opened by ViewRootCanvas.m_RootViewName. IViewRoot -> CloseAll never pops it.</summary>
    public class HomeView : TestPage, IViewRoot
    {
        protected override string Title => "Home (IViewRoot)";
        protected override Color Background => new Color(0.1f, 0.2f, 0.15f, 1f);
        protected override void BuildExtra(Transform content) { } // root: no close button
    }
}
