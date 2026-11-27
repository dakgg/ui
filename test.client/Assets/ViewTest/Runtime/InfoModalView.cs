using UnityEngine;
using ViewSystem;

namespace ViewTest
{
    public class InfoModalView : TestModal
    {
        protected override string Title => "Info Modal";

        protected override void BuildExtra(Transform content)
        {
            ViewTestUI.Button(content, "Open Confirm (modal on modal)", () => ViewTestActions.AskConfirm("Stacked confirm?"));
            ViewTestUI.Button(content, "Open Special Layer Popup", () => ViewTestActions.OpenSpecialPopup());
            ViewTestUI.Button(content, "Close (Complete)", () => this.Complete());
        }
    }
}
