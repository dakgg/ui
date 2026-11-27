using UnityEngine;
using ViewSystem;

namespace ViewTest
{
    [RequireComponent(typeof(Camera))]
    public class TestViewCamera : MonoBehaviour, IViewCamera
    {
        public Camera Cam => GetComponent<Camera>();
        public void SetViewCameraDepth(int depth) { Cam.depth = depth; ViewTestLog.Add($"TestViewCamera.Depth({depth})"); }
        public void SetVisibleState(bool visible) { Cam.enabled = visible; ViewTestLog.Add($"TestViewCamera.Visible({visible})"); }
    }
}
