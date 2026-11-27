using UnityEngine;

namespace ViewTest
{
    /// <summary>UIAnimation with NON-legacy (Generic/Mecanim-type) clips.</summary>
    public class PageCView : AnimatedPage
    {
        protected override string Title => "Page C (UIAnimation, non-legacy clips)";
        protected override Color Background => new Color(0.18f, 0.12f, 0.24f, 1f);
    }
}
