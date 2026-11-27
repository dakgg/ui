using System;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using ViewSystem;

namespace ViewTest.Editor
{
    /// <summary>
    /// One-click setup for testing com.dakgg.ui:
    /// Resources/ViewRootCanvas prefab, view prefabs, Addressables entries ("{Type}@View"), and the test scene.
    /// Idempotent - safe to run repeatedly.  Menu: Tools/ViewTest/Setup All
    /// </summary>
    public static class ViewTestSetup
    {
        const string Root = "Assets/ViewTest";
        const string PrefabDir = Root + "/Prefabs";
        const string ResourcesDir = Root + "/Resources";
        const string AnimDir = Root + "/Animations";
        const string ScenePath = Root + "/ViewTestScene.unity";
        const string GroupName = "ViewTest";

        static readonly Type[] ViewTypes =
        {
            typeof(HomeView), typeof(PageAView), typeof(PageCView), typeof(PageBView), typeof(CameraTestPageView),
            typeof(InfoModalView), typeof(ConfirmModalView), typeof(SpecialPopupView), typeof(GlobalBannerView),
        };

        [MenuItem("Tools/ViewTest/Setup All")]
        public static void SetupAll()
        {
            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(ResourcesDir);
            Directory.CreateDirectory(AnimDir);
            CreateRootCanvasPrefab();
            var cameraPrefab = CreateCameraPrefab();
            foreach (var t in ViewTypes) CreateViewPrefab(t, cameraPrefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            RegisterAddressables();
            CreateScene();
            Debug.Log("[ViewTest] Setup complete. Open Assets/ViewTest/ViewTestScene.unity and press Play.");
        }

        [MenuItem("Tools/ViewTest/Open Test Scene")]
        public static void OpenScene() => EditorSceneManager.OpenScene(ScenePath);

        static void CreateRootCanvasPrefab()
        {
            var go = new GameObject("ViewRootCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            PrefabUtility.SaveAsPrefabAsset(go, $"{ResourcesDir}/ViewRootCanvas.prefab");
            UnityEngine.Object.DestroyImmediate(go);
        }

        static TestViewCamera CreateCameraPrefab()
        {
            var go = new GameObject("TestViewCamera", typeof(Camera), typeof(TestViewCamera));
            var cam = go.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.5f, 0.5f);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/TestViewCamera.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<TestViewCamera>();
        }

        static void CreateViewPrefab(Type viewType, TestViewCamera cameraPrefab)
        {
            var go = new GameObject(viewType.Name, typeof(RectTransform));
            var comp = go.AddComponent(viewType);
            if (comp is CameraTestPageView)
            {
                var so = new SerializedObject(comp);
                var prop = so.FindProperty("m_CameraPrefab");
                if (prop != null) { prop.objectReferenceValue = cameraPrefab; so.ApplyModifiedPropertiesWithoutUndo(); }
                else Debug.LogWarning("[ViewTest] m_CameraPrefab not serialized; assign the camera prefab manually.");
            }
            if (comp is AnimatedPage) SetupUIAnimation(go, comp, legacy: comp is PageAView);
            PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/{viewType.Name}.prefab");
            UnityEngine.Object.DestroyImmediate(go);
        }

        /// <summary>Adds UIAnimation to the page root and wires clips + PageView's AnimationSet list.</summary>
        static void SetupUIAnimation(GameObject go, Component page, bool legacy)
        {
            var unfold = CreateClip(page.GetType().Name + "_Unfold", true, legacy);
            var fold = CreateClip(page.GetType().Name + "_Fold", false, legacy);

            go.AddComponent<CanvasGroup>(); // the clips animate m_Alpha; ViewBase reuses an existing CanvasGroup
            var anim = go.AddComponent<UIAnimation>();
            anim.AnimationToPlay = unfold;
            anim.AutoPlay = true;
            anim.AutoPlayOnlyVisible = true;

            var so = new SerializedObject(page);
            so.FindProperty("m_FoldClip").objectReferenceValue = fold;
            var sets = so.FindProperty("m_OpenAnimationSets");
            sets.arraySize = 1;
            var set = sets.GetArrayElementAtIndex(0);
            set.FindPropertyRelative("Animation").objectReferenceValue = anim;
            set.FindPropertyRelative("FoldAnimationClip").objectReferenceValue = fold;
            set.FindPropertyRelative("UnfoldAnimationClip").objectReferenceValue = unfold;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static AnimationClip CreateClip(string name, bool unfold, bool legacy)
        {
            const float length = 0.4f;
            var clip = new AnimationClip { name = name, legacy = legacy, wrapMode = WrapMode.Once };
            float a0 = unfold ? 0f : 1f, a1 = 1f - a0;
            float s0 = unfold ? 0.9f : 1f, s1 = unfold ? 1f : 0.9f;
            Set(clip, typeof(CanvasGroup), "m_Alpha", AnimationCurve.EaseInOut(0, a0, length, a1));
            Set(clip, typeof(RectTransform), "m_LocalScale.x", AnimationCurve.EaseInOut(0, s0, length, s1));
            Set(clip, typeof(RectTransform), "m_LocalScale.y", AnimationCurve.EaseInOut(0, s0, length, s1));
            if (unfold)
            {
                AnimationUtility.SetAnimationEvents(clip, new[]
                {
                    new AnimationEvent { time = 0.2f, functionName = "OnAnimEvent", stringParameter = "mid" }
                });
            }
            var path = $"{AnimDir}/{name}.anim";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(clip, path);
            return AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        }

        // SetEditorCurve works for both legacy and non-legacy clips (AnimationClip.SetCurve is legacy-oriented)
        static void Set(AnimationClip clip, Type type, string property, AnimationCurve curve) =>
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", type, property), curve);

        static void RegisterAddressables()
        {
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            var group = settings.FindGroup(GroupName) ?? settings.CreateGroup(
                GroupName, false, false, true, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            foreach (var t in ViewTypes)
            {
                var guid = AssetDatabase.AssetPathToGUID($"{PrefabDir}/{t.Name}.prefab");
                var entry = settings.CreateOrMoveEntry(guid, group, false, false);
                entry.address = ViewNames.GetName(t); // "{TypeName}@View"
            }
            settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true);
            AssetDatabase.SaveAssets();
        }

        static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cam.tag = "MainCamera";
            cam.GetComponent<Camera>().backgroundColor = Color.black;
            cam.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;

            new GameObject("ViewManager", typeof(ViewManager));

            var rootCanvas = new GameObject("ViewRootCanvasOpener", typeof(ViewRootCanvas));
            var so = new SerializedObject(rootCanvas.GetComponent<ViewRootCanvas>());
            so.FindProperty("m_RootViewName").stringValue = nameof(HomeView);
            so.ApplyModifiedPropertiesWithoutUndo();

            new GameObject("ViewTestBootstrap", typeof(ViewTestBootstrap));

            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = EditorBuildSettings.scenes;
            foreach (var s in scenes) if (s.path == ScenePath) return;
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes)
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
