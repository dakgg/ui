using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

namespace Dakgg.UI
{
    [DefaultExecutionOrder(-1000)]
    public class ViewRootCanvas : MonoBehaviour
    {
        public static Transform TempParentTransform => _globalInstance.transform;

        static Canvas _sceneInstance;
        static Canvas _globalInstance;

        [FormerlySerializedAs("m_RootViewName")]
        [SerializeField]
        string _rootViewName;

        void Start()
        {
            //return if no root page
            if (string.IsNullOrWhiteSpace(_rootViewName)) return;
            ViewRequest.Open($"{_rootViewName}@View", null, true);
        }

        public static Transform GetSceneRoot()
        {
            if (_sceneInstance == null)
            {
                var sRoot = Instantiate(Resources.Load<GameObject>("ViewRootCanvas"));
                var baseScene = SceneManager.GetSceneAt(0);
                if (sRoot.scene != baseScene) SceneManager.MoveGameObjectToScene(sRoot, baseScene);
                _sceneInstance = sRoot.GetComponent<Canvas>();
            }
            return _sceneInstance.transform;
        }

        public static Transform GetGlobalRoot()
        {
            if (_globalInstance == null)
            {
                var gRoot = Instantiate(Resources.Load<GameObject>("ViewRootCanvas"));
                DontDestroyOnLoad(gRoot);
                _globalInstance = gRoot.GetComponent<Canvas>();
            }
            return _globalInstance.transform;
        }
    }
}