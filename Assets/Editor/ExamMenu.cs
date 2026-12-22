using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using University.Exam;

namespace University.EditorTools
{
    // 考试关的入口与逻辑自检。不改场景内容，不写存档。
    internal static class ExamMenu
    {
        const string ScenePath = "Assets/Scenes/FreshmanExam.unity";
        const string Menu = "Tools/考试关/";

        [MenuItem(Menu + "打开考试关场景", true)]
        static bool CanOpen() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

        [MenuItem(Menu + "打开考试关场景", false, 0)]
        static void Open()
        {
            if (!CanOpen()) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        // 与网页原型对齐的读数：最短路 22 格、首取尾加检查 71 处、尾取尾加绕出 60 格。
        [MenuItem(Menu + "自检两题逻辑", false, 20)]
        static void Verify()
        {
            int shortest = SearchPuzzle.Shortest;
            var bfs = SearchPuzzle.Solve("front", "back", "rdlu");
            var dfs = SearchPuzzle.Solve("back", "back", "rdlu");
            var values = new[] { "10", "upBlocked", "flat", "below", "up", "above", "down", "flat" };
            var outcome = RoadPuzzle.Simulate(values, out float endX, out float endY);

            bool ok = shortest == 22 && bfs.Path.Count - 1 == 22 && bfs.Visited.Count == 71 && bfs.Peak == 8 &&
                      dfs.Path.Count - 1 == 60 && outcome == RoadPuzzle.Outcome.Success;
            string report = $"最短路 {shortest} 格；首取尾加 {bfs.Path.Count - 1} 格 / 检查 {bfs.Visited.Count} 处 / 列表最多 {bfs.Peak}；" +
                            $"尾取尾加 {dfs.Path.Count - 1} 格；画路 {outcome}（终点 {endX},{endY}）";
            if (ok) Debug.Log("[考试关] 自检通过：" + report);
            else Debug.LogError("[考试关] 自检不通过：" + report);
        }
    }
}
