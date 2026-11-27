using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace ViewTest.Editor
{
    [InitializeOnLoad]
    public static class ScrollerTestRunner
    {
        const string ActiveKey = "ViewTest.ScrollerTests.Active";
        static readonly string Trigger = Path.GetFullPath("Temp/run-scroller-tests");
        static readonly string Result = Path.GetFullPath("Logs/ReuseScrollerTests.xml");
        static TestRunnerApi s_Api;

        static ScrollerTestRunner()
        {
            s_Api = ScriptableObject.CreateInstance<TestRunnerApi>();
            s_Api.RegisterCallbacks(new Callbacks());
            EditorApplication.delayCall += CheckTrigger;
        }

        static void CheckTrigger()
        {
            if (!File.Exists(Trigger) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Trigger);
            Run();
        }

        [MenuItem("Tools/ViewTest/Run ReuseScroller Tests")]
        public static void Run()
        {
            if (File.Exists(Trigger)) File.Delete(Trigger);
            Directory.CreateDirectory(Path.GetDirectoryName(Result));
            SessionState.SetBool(ActiveKey, true);
            s_Api.Execute(new ExecutionSettings(new Filter
            {
                testMode = TestMode.PlayMode,
                groupNames = new[] { "^ViewTest.Tests.ReuseScrollerPlayModeTests" }
            }));
        }

        class Callbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
            public void RunFinished(ITestResultAdaptor result)
            {
                if (!SessionState.GetBool(ActiveKey, false)) return;
                TestRunnerApi.SaveResultToFile(result, Result);
                SessionState.SetBool(ActiveKey, false);
                Debug.Log($"ReuseScroller tests finished: {Result}");
            }
        }
    }
}
