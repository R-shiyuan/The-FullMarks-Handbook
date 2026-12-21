using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace University.EditorTools
{
    // 只覆盖这一次 Play 的启动场景，退出后回到原先打开的编辑场景。
    [InitializeOnLoad]
    internal static class HandbookPreview
    {
        const string Menu = "Tools/满分宝典/校园翻页预览";
        const string Previous = "University.Handbook.PreviousStartScene";

        static HandbookPreview()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredEditMode) return;
                string path = SessionState.GetString(Previous, "-");
                if (path == "-") return;
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(path)
                    ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
                SessionState.EraseString(Previous);
            };
        }

        [MenuItem(Menu,true)]
        static bool Available() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

        [MenuItem(Menu)]
        internal static void Play()
        {
            if (!Available()) return;
            var campus = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Campus.unity");
            if (!campus) { Debug.LogError("未找到校园场景。"); return; }
            SessionState.SetString(Previous, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = campus;
            EditorApplication.EnterPlaymode();
        }
    }
}
