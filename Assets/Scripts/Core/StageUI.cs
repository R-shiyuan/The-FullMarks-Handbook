using UnityEngine;
using UnityEngine.UI;

namespace University
{
    // 礼堂、投影、录像和章节转场共用同一套字体和坐标约定。所有屏幕坐标按 1600 × 900 设计。
    internal static class StageUI
    {
        public static readonly Color Gold = new Color32(251, 210, 136, 255);
        public static readonly Color Ink = new Color32(10, 16, 27, 228);
        static Font _font;

        public static RectTransform Rect(Transform parent, string name, float w = 0, float h = 0,
            float x = 0, float y = 0, float anchorX = .5f, float anchorY = .5f)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(w == 0 ? 0 : anchorX, h == 0 ? 0 : anchorY);
            rt.anchorMax = new Vector2(w == 0 ? 1 : anchorX, h == 0 ? 1 : anchorY);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, y);
            return rt;
        }

        public static Image Paint(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Text Label(RectTransform rect, string value, int size, Color color, bool bold = false)
        {
            if (!_font)
                _font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei",
                    "PingFang SC", "Noto Sans CJK SC", "Arial" }, 32);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = _font ? _font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.supportRichText = false;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(12, size * 2 / 3);
            text.resizeTextMaxSize = size;
            return text;
        }
    }
}
