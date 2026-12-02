using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Mario.EditorTools
{
    /// <summary>
    /// 프로젝트를 열면 빈 Untitled 씬 대신 Stage_1-1을 연다.
    /// 빈 씬에서 Play를 누르면 아무 일도 일어나지 않는 문제를 막는다.
    /// 에디터가 컴파일·임포트를 끝낼 때까지 기다렸다가 한 번만 연다.
    /// </summary>
    [InitializeOnLoad]
    public static class OpenSandboxOnStart
    {
        const string StartScenePath = "Assets/_Project/Scenes/Stage_1-1.unity";
        const string SandboxScenePath = "Assets/_Project/Scenes/Sandbox_001.unity";

        static OpenSandboxOnStart()
        {
            EditorApplication.update += OpenWhenReady;
        }

        [MenuItem("Mario/Open Stage 1-1")]
        public static void OpenStage()
        {
            Open(StartScenePath);
        }

        [MenuItem("Mario/Open Sandbox_001")]
        public static void OpenSandbox()
        {
            Open(SandboxScenePath);
        }

        static void Open(string path)
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
            }

            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }

        static void OpenWhenReady()
        {
            if (Application.isBatchMode)
            {
                EditorApplication.update -= OpenWhenReady;
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            EditorApplication.update -= OpenWhenReady;

            var active = EditorSceneManager.GetActiveScene();
            if (active.path == StartScenePath || active.path == SandboxScenePath)
            {
                return;
            }

            // 사용자가 저장하지 않은 작업 중인 씬을 덮어쓰지 않는다. 빈 씬이거나 저장된 씬일 때만 연다.
            if (active.isDirty && !string.IsNullOrEmpty(active.path))
            {
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(StartScenePath) != null)
            {
                EditorSceneManager.OpenScene(StartScenePath, OpenSceneMode.Single);
            }
        }
    }
}
