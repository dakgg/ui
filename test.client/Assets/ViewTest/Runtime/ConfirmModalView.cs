using UnityEngine;
using UnityEngine.UI;
using ViewSystem;

namespace ViewTest
{
    /// <summary>Returns a bool through ViewRequest&lt;bool&gt;. Cancel / Escape = Complete() (no result).</summary>
    public class ConfirmModalView : TestModal, IViewResult<bool>
    {
        protected override string Title => "Confirm";
        Text m_Message;

        protected override void BuildExtra(Transform content)
        {
            m_Message = ViewTestUI.Label(content, "Message", "", 24);
            m_Message.gameObject.AddComponent<LayoutElement>().preferredHeight = 50;
            ViewTestUI.Button(content, "Yes  -> Success(true)", () => this.Success(true));
            ViewTestUI.Button(content, "No   -> Success(false)", () => this.Success(false));
            ViewTestUI.Button(content, "Cancel -> Complete()", () => this.Complete());
        }

        public void Setup(string message)
        {
            if (m_Message != null) m_Message.text = message;
        }
    }
}
