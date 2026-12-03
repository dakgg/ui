using UnityEngine;
using UnityEngine.Serialization;

namespace Dakgg.UI
{
    public interface IViewCamera
    {
        void SetViewCameraDepth(int depth);

        void SetVisibleState(bool visible);
    }
    
    public class CameraPageView<T> : PageView, IViewAddedListener, IViewRemovedListener, IViewVisibleListener
        where T : MonoBehaviour, IViewCamera
    {
        [FormerlySerializedAs("m_CameraPrefab")]
        [field: SerializeField] 
        private T _cameraPrefab;

        public T CameraInstance { get; private set; }
        
        public virtual void OnViewAdded()
        {
            if (_cameraPrefab != null)
            {
                CameraInstance = Instantiate(_cameraPrefab);
                CameraInstance.SetViewCameraDepth(GetComponent<Canvas>().sortingOrder);
            }
        }

        public virtual void OnViewRemoved()
        {
            if (CameraInstance != null)
            {
                Destroy(CameraInstance.gameObject);
            }
        }

        public virtual void OnViewVisible(bool visibleState)
        {
            if (CameraInstance != null)
            {
                CameraInstance.SetVisibleState(visibleState);
            }
        }
    }
}