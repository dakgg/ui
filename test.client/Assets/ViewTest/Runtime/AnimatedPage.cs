using UnityEngine;
using Dakgg.UI;
using UnityEngine.Serialization;

namespace ViewTest
{
    /// <summary>
    /// Page that exercises UIAnimation: the prefab root carries a UIAnimation (AutoPlayOnlyVisible) plus an
    /// AnimationSet wired into PageView, with unfold/fold clips that fade + scale the page.
    /// Subclasses differ only in which clip type (legacy / non-legacy) the prefab is wired with.
    /// </summary>
    public abstract class AnimatedPage : TestPage
    {
        [FormerlySerializedAs("m_FoldClip")]
        [SerializeField] AnimationClip _foldClip;

        protected override void BuildExtra(Transform content)
        {
            ViewTestUI.Button(content, "Play Fold (ShowAnimation clip)", () => GetComponent<UIAnimation>().ShowAnimation(_foldClip));
            ViewTestUI.Button(content, "Lock input 2s (SetInputEnable)", () => StartCoroutine(ViewTestActions.LockInput(this, 2f)));
            base.BuildExtra(content);
        }

        /// <summary>Animation event target, invoked by UIAnimation via reflection (string parameter).</summary>
        public void OnAnimEvent(string tag) => ViewTestLog.Add($"{GetType().Name}.AnimEvent({tag})");
    }
}
