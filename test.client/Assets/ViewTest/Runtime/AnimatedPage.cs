using UnityEngine;
using Dakgg.UI;

namespace ViewTest
{
    /// <summary>
    /// Page that exercises UIAnimation: the prefab root carries a UIAnimation (AutoPlayOnlyVisible) plus an
    /// AnimationSet wired into PageView, with unfold/fold clips that fade + scale the page.
    /// Subclasses differ only in which clip type (legacy / non-legacy) the prefab is wired with.
    /// </summary>
    public abstract class AnimatedPage : TestPage
    {
        [SerializeField] AnimationClip m_FoldClip;

        protected override void BuildExtra(Transform content)
        {
            ViewTestUI.Button(content, "Play Unfold (PlayOpenAnimationSet)", () => PlayOpenAnimationSet(true));
            ViewTestUI.Button(content, "Play Fold (ShowAnimation clip)", () => GetComponent<UIAnimation>().ShowAnimation(m_FoldClip));
            ViewTestUI.Button(content, "Lock input 2s (SetInputEnable)", () => StartCoroutine(ViewTestActions.LockInput(this, 2f)));
            base.BuildExtra(content);
        }

        /// <summary>Animation event target, invoked by UIAnimation via reflection (string parameter).</summary>
        public void OnAnimEvent(string tag) => ViewTestLog.Add($"{GetType().Name}.AnimEvent({tag})");
    }
}
