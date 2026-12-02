using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Mario.EditorTools
{
    /// <summary>
    /// 실행 파일(Windows) 빌드. 메뉴 Mario/Build/Windows Player 또는
    /// 배치 모드 -executeMethod Mario.EditorTools.BuildTools.BuildWindows.
    /// 결과: Builds/Windows/Mario.exe
    /// </summary>
    public static class BuildTools
    {
        const string StageScene = "Assets/_Project/Scenes/Stage_1-1.unity";
        const string OutputPath = "Builds/Windows/Mario.exe";

        [MenuItem("Mario/Build/Windows Player")]
        public static void BuildWindows()
        {
            PlayerSettings.productName = "Mario";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { StageScene },
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log($"[Build] result={summary.result} size={summary.totalSize / (1024 * 1024)} MB time={summary.totalTime.TotalSeconds:0}s errors={summary.totalErrors} warnings={summary.totalWarnings} output={summary.outputPath}");
            if (summary.result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
