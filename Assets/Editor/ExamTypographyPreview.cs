using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace University.EditorTools
{
    // 字体实验独立于正式关卡：在预览场景里以原分辨率输出，关卡布局和字体不受影响。
    internal static class ExamTypographyPreview
    {
        const string FontPath = "Assets/Art/Fonts/SourceHanSansCN/SourceHanSansCN-Regular.otf";
        const string SdfPath = "Assets/Art/Fonts/SourceHanSansCN/SourceHanSansCN-Regular-SDF.asset";
        const string OutputFolder = "Library/Locus/tmp/typography";
        const int PreviewLayer = 31;

        static readonly string[] Headings =
        {
            "A  现有微软雅黑 · uGUI Text",
            "B  思源黑体 · uGUI Text",
            "C  同一思源黑体 · TMP SDF"
        };

        static readonly string[] Samples =
        {
            "如果 上坡通道被挡：向右画",
            "低于出口　向右上画　队首／队尾",
            "8 / 8 个空格已填入",
            "选中字块，再点击代码区的空格",
            "拖动下方字块填空 · 返回编辑",
            "已检查 71 个位置 ｜ 路线 22 格",
            "（13,9）　← ↑ → ↓　…　0 1 2 3"
        };

        static readonly int[] Sizes = { 26, 24, 30, 22, 16, 18, 13 };
        static readonly string[] RowLabels =
        {
            "代码 · 26（720p 下约 17px）",
            "字块 · 24（约 16px）",
            "结果 · 30（约 20px）",
            "操作提示 · 22（约 15px）",
            "次要说明 · 16（约 11px）",
            "指标建议 · 18（约 12px）",
            "小字下限测试 · 13（约 9px，不推荐）"
        };

        static readonly Color Ink = new Color32(30, 51, 82, 255);
        static readonly Color Muted = new Color32(91, 108, 136, 255);
        static readonly Color Board = new Color32(233, 237, 245, 255);
        static readonly Color Key = new Color32(92, 120, 172, 255);

        [MenuItem("Tools/考试关/导出字体对比样张", false, 40)]
        static async void ExportMenu()
        {
            try
            {
                await ExportAsync(1280, 720);
                await ExportAsync(1920, 1080);
                Debug.Log("[考试关] 字体样张已输出到 " + OutputFolder + "。请以 100% 比例比较。");
            }
            catch (Exception e) { Debug.LogException(e); }
        }

        internal static async System.Threading.Tasks.Task<string> ExportAsync(int width, int height)
        {
            if (width < 960 || height < 540) throw new ArgumentOutOfRangeException(nameof(width));
            var source = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            var sdf = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SdfPath);
            if (!source || !sdf) throw new InvalidOperationException("缺少思源黑体或 SDF 字体资源。");
            if (!Shader.Find("TextMeshPro/Mobile/Distance Field"))
                throw new InvalidOperationException("尚未导入 TMP Essential Resources。");

            var existing = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 32);
            var scene = EditorSceneManager.NewPreviewScene();
            GameObject root = null;
            RenderTexture rt = null;
            Texture2D pixels = null;
            var previousActive = RenderTexture.active;
            try
            {
                root = new GameObject("ExamTypographyPreview");
                SceneManager.MoveGameObjectToScene(root, scene);
                var cameraGo = new GameObject("Preview Camera", typeof(Camera));
                cameraGo.transform.SetParent(root.transform, false);
                var camera = cameraGo.GetComponent<Camera>();
                camera.scene = scene;
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Board;
                camera.cullingMask = 1 << PreviewLayer;
                camera.enabled = false;
                camera.nearClipPlane = .1f;
                camera.farClipPlane = 100f;
                var additional = cameraGo.AddComponent<UniversalAdditionalCameraData>();
                additional.renderPostProcessing = false;
                additional.antialiasing = AntialiasingMode.None;

                rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                rt.name = "Typography " + width + "x" + height;
                rt.antiAliasing = 1;
                rt.Create();
                camera.targetTexture = rt;

                var canvasGo = new GameObject("Typography Canvas", typeof(Canvas), typeof(CanvasScaler));
                canvasGo.transform.SetParent(root.transform, false);
                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 10f;
                canvas.pixelPerfect = true;
                var scaler = canvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = .5f;

                var panel = (RectTransform)canvasGo.transform;
                Fill(panel, "Board", 0, 0, 1920, 1080, Board);
                Tmp(panel, "Title", "字体对比样张 · 正式考试界面尚未替换", 32, 22, 1820, 54, 34, Ink, sdf);
                Tmp(panel, "Subtitle", width + " × " + height + " 原图 / 三列同字号、同颜色、同位置；无描边、阴影、自动缩字。请以 100% 比例查看。",
                    32, 82, 1840, 42, 23, Muted, sdf);

                for (int col = 0; col < 3; col++)
                {
                    float x = 32 + col * 628;
                    Fill(panel, "Card" + col, x, 140, 600, 900, Color.white);
                    Tmp(panel, "Heading" + col, Headings[col], x + 18, 154, 570, 48, 27, Ink, sdf);
                    for (int row = 0; row < Samples.Length; row++)
                    {
                        float y = 216 + row * 112;
                        Tmp(panel, "Caption" + col + "_" + row, RowLabels[row], x + 20, y, 560, 28, 20, Muted, sdf);
                        bool dark = row == 1 || row == 3;
                        if (dark) Fill(panel, "Dark" + col + "_" + row, x + 14, y + 35, 572, 56, Key);
                        Color textColor = dark ? Color.white : Ink;
                        float textX = x + 24;
                        if (col == 2)
                            Tmp(panel, "Sample" + col + "_" + row, Samples[row], textX, y + 36, 548, 52,
                                Sizes[row], textColor, sdf, row == 1 || row == 2);
                        else
                            Legacy(panel, "Sample" + col + "_" + row, Samples[row], textX, y + 36, 548, 52,
                                Sizes[row], textColor, col == 0 ? existing : source, row == 1 || row == 2);
                    }
                }
                SetLayer(root.transform);
                Canvas.ForceUpdateCanvases();
                foreach (var t in root.GetComponentsInChildren<TMP_Text>(true)) t.ForceMeshUpdate();
                // 让 CanvasScaler 与字体贴图先完成一次真实更新再截帧。
                await System.Threading.Tasks.Task.Delay(120);
                Canvas.ForceUpdateCanvases();
                foreach (var t in root.GetComponentsInChildren<TMP_Text>(true)) t.ForceMeshUpdate();
                camera.Render();
                RenderTexture.active = rt;
                pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                Directory.CreateDirectory(OutputFolder);
                string path = OutputFolder + "/font-comparison-" + width + "x" + height + ".png";
                File.WriteAllBytes(path, pixels.EncodeToPNG());
                Debug.Log("[考试关] 字体样张 " + path + " / Canvas scale=" + canvas.scaleFactor);
                return path;
            }
            finally
            {
                RenderTexture.active = previousActive;
                if (root) UnityEngine.Object.DestroyImmediate(root);
                if (rt) { rt.Release(); UnityEngine.Object.DestroyImmediate(rt); }
                if (pixels) UnityEngine.Object.DestroyImmediate(pixels);
                if (existing) UnityEngine.Object.DestroyImmediate(existing);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        static void SetLayer(Transform transform)
        {
            transform.gameObject.layer = PreviewLayer;
            foreach (Transform child in transform) SetLayer(child);
        }

        static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        static void Fill(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var rt = Rect(parent, name, x, y, w, h);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        static void Legacy(Transform parent, string name, string text, float x, float y, float w, float h,
            int size, Color color, Font font, bool bold = false)
        {
            var rt = Rect(parent, name, x, y, w, h);
            var label = rt.gameObject.AddComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.resizeTextForBestFit = false;
            label.supportRichText = false;
            label.color = color;
            label.alignment = TextAnchor.MiddleLeft;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
        }

        static void Tmp(Transform parent, string name, string text, float x, float y, float w, float h,
            int size, Color color, TMP_FontAsset font, bool bold = false)
        {
            var rt = Rect(parent, name, x, y, w, h);
            var label = rt.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSharedMaterial = font.material;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.enableAutoSizing = false;
            label.richText = false;
            label.color = color;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
        }
    }
}
