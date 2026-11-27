using UnityEngine;
using UnityEngine.UI;
using ViewSystem;

namespace ViewTest
{
    /// <summary>IsGlobal view: parented under the DontDestroyOnLoad root canvas.</summary>
    public class GlobalBannerView : TestModal
    {
        protected override string Title => "Global Banner (DontDestroyOnLoad root)";
        protected override Vector2 PanelSize => new Vector2(560, 100);

        public override ViewPropertyParams GetViewProperty() => new ViewPropertyParams
        {
            IsGlobal = true,
            HideBehindViews = false,
            LayerType = ViewLayer.Type.Default,
        };

        protected override void BuildExtra(Transform content)
        {
            ViewTestUI.Button(content, "Close (Complete)", () => this.Complete());
        }

        public override void OnViewUpdate()
        {
            UpdateCount++;
            if (Info != null) Info.text = $"scene={gameObject.scene.name}  sortingOrder={GetComponent<Canvas>().sortingOrder}";
        }
    }
}
