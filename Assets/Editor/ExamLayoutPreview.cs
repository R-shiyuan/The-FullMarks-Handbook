using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using University.Exam;

namespace University.EditorTools
{
    // 用正式 ExamUI 导出多分辨率布局，不修改已打开的场景或 Game 视图分辨率。
    internal static class ExamLayoutPreview
    {
        const string FontPath = "Assets/Art/Fonts/SourceHanSansCN/SourceHanSansCN-Regular-SDF.asset";
        const string OutputFolder = "Library/Locus/tmp/exam-layout";
        const int Layer = 31;

        [MenuItem("Tools/考试关/导出本版布局预览", false, 45)]
        static async void ExportMenu()
        {
            try
            {
                foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(1024, 768) })
                {
                    await ExportAsync(size.x, size.y, false);
                    await ExportAsync(size.x, size.y, true);
                }
                Debug.Log("[考试关] 布局预览已输出到 " + OutputFolder);
            }
            catch (Exception e) { Debug.LogException(e); }
        }

        internal static async Task<string> ExportAsync(int width, int height, bool search)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (!font) throw new InvalidOperationException("中文字体尚未生成。");
            var scene = EditorSceneManager.NewPreviewScene();
            GameObject root = null;
            ExamUI ui = null;
            RenderTexture target = null;
            Texture2D pixels = null;
            var previousTarget = RenderTexture.active;
            try
            {
                root = new GameObject("ExamLayoutPreview");
                SceneManager.MoveGameObjectToScene(root, scene);
                var cameraGo = new GameObject("Preview Camera", typeof(Camera));
                cameraGo.transform.SetParent(root.transform, false);
                var camera = cameraGo.GetComponent<Camera>();
                camera.scene = scene;
                camera.orthographic = true;
                camera.enabled = false;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color32(15, 20, 30, 255);
                camera.cullingMask = 1 << Layer;
                camera.nearClipPlane = .1f;
                camera.farClipPlane = 100;
                var data = cameraGo.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = false;
                data.antialiasing = AntialiasingMode.None;
                target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                target.antiAliasing = 1;
                target.Create();
                camera.targetTexture = target;

                ui = new ExamUI(root.transform, font);
                var canvas = root.GetComponentInChildren<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 10;
                ui.RoadRoot.gameObject.SetActive(!search);
                ui.RoadKeysRoot.gameObject.SetActive(!search);
                ui.SearchRoot.gameObject.SetActive(search);
                ui.SearchKeysRoot.gameObject.SetActive(search);
                ui.SetTab(0, !search, false);
                ui.SetTab(1, search, false);
                if (!search)
                {
                    string[] values = { "10", "上坡通道被挡", "向右画", "低于出口", null, "与出口同高", null, null };
                    for (int i = 0; i < ExamData.RoadSlotKeys.Length; i++)
                    {
                        var slot = ui.RoadSlots[ExamData.RoadSlotKeys[i]];
                        bool selected = i == 4;
                        ui.SetSlot(slot, selected ? SlotState.Selected : SlotState.Normal,
                            values[i] ?? (selected ? "放入动作" : ExamUI.EmptyMark), selected);
                    }
                    ui.UpdateRoadActor(88, ExamData.StartY, false);
                    ui.SetOutput(0, "5 / 8 个空格已填入", "", "还差 3 个动作");
                    foreach (var token in ui.RoadTokens) ui.SetToken(token, false, token.Value == "up", false);
                }
                else
                {
                    string[] values = { "队首", "队尾", "右→下→左→上" };
                    for (int i = 0; i < ExamData.SearchSlotKeys.Length; i++)
                        ui.SetSlot(ui.SearchSlots[ExamData.SearchSlotKeys[i]], SlotState.Normal, values[i], false);
                    var solved = SearchPuzzle.Solve("front", "back", "rdlu");
                    for (int y = 0; y < ExamUI.MazeH; y++)
                        for (int x = 0; x < ExamUI.MazeW; x++)
                            ui.MazeCells[y * ExamUI.MazeW + x].color = SearchPuzzle.IsOpen(x, y) ? ExamData.MazeOpen : ExamData.MazeWall;
                    for (int i = 0; i + 1 < solved.Path.Count; i++)
                    {
                        var a = ui.MazeCenter(solved.Path[i]);
                        var b = ui.MazeCenter(solved.Path[i + 1]);
                        ui.MazePathLines[i].gameObject.SetActive(true);
                        ExamUI.SetLine(ui.MazePathLines[i], a.x, a.y, b.x, b.y, 4);
                    }
                    ui.SearchMetrics.text = "预测检查 71 处  ｜  列表最多 8  ｜  路线 22 格";
                    ui.SetOutput(1, "3 / 3 个空格已填入", "", "可以运行搜索");
                }
                foreach (var button in search ? ui.SearchButtons : ui.RoadButtons)
                    ui.SetButton(button, false, false, button.Id.Contains("undo"));
                SetLayer(root.transform);
                Canvas.ForceUpdateCanvases();
                await Task.Delay(120);
                Canvas.ForceUpdateCanvases();
                foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (!text.gameObject.activeInHierarchy) continue;
                    text.ForceMeshUpdate();
                    if (text.textInfo.characterInfo.Take(text.textInfo.characterCount).Any(c => c.isVisible &&
                        (c.bottomLeft.x < text.rectTransform.rect.xMin - 1 || c.topRight.x > text.rectTransform.rect.xMax + 1 ||
                         c.bottomLeft.y < text.rectTransform.rect.yMin - 1 || c.topRight.y > text.rectTransform.rect.yMax + 1)))
                        Debug.LogWarning("[考试关] 文字越界：" + text.name + " / " + text.text);
                }
                camera.Render();
                RenderTexture.active = target;
                pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                Directory.CreateDirectory(OutputFolder);
                string path = OutputFolder + "/exam-" + (search ? "search-" : "road-") + width + "x" + height + ".png";
                File.WriteAllBytes(path, pixels.EncodeToPNG());
                return path;
            }
            finally
            {
                RenderTexture.active = previousTarget;
                if (ui != null) ui.Dispose();
                if (root) UnityEngine.Object.DestroyImmediate(root);
                if (target) { target.Release(); UnityEngine.Object.DestroyImmediate(target); }
                if (pixels) UnityEngine.Object.DestroyImmediate(pixels);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        static void SetLayer(Transform t)
        {
            t.gameObject.layer = Layer;
            foreach (Transform child in t) SetLayer(child);
        }
    }
}
