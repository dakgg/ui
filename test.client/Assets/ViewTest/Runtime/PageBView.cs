using UnityEngine;
using ViewSystem;

namespace ViewTest
{
    /// <summary>Handles back itself (IViewBackButtonListener) instead of auto-closing.</summary>
    public class PageBView : TestPage, IViewBackButtonListener
    {
        protected override string Title => "Page B (custom back handler)";
        protected override Color Background => new Color(0.2f, 0.14f, 0.14f, 1f);

        public void OnViewBackButton()
        {
            ViewTestLog.Add(this, "BackButton");
            ViewTestActions.AskConfirm("Leave Page B?", yes => { if (yes && this != null && IsViewActive) this.Complete(); });
        }
    }
}
