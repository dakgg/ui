using UnityEngine;
using ViewSystem;

namespace ViewTest
{
    /// <summary>Lives on the Special layer, so it always renders above every Default-layer view.</summary>
    public class SpecialPopupView : TestModal
    {
        protected override string Title => "Special Layer Popup";
        protected override Vector2 PanelSize => new Vector2(420, 100);

        public override ViewPropertyParams GetViewProperty() => new ViewPropertyParams
        {
            IsGlobal = false,
            HideBehindViews = false,
            LayerType = ViewLayer.Type.Special,
        };

        protected override void BuildExtra(Transform content)
        {
            ViewTestUI.Button(content, "Close (Complete)", () => this.Complete());
        }
    }
}
