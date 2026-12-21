using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace University.Campus
{
    // 覆盖层只在本场景存在。所有点击由 CampusExplorer 统一处理。
    internal sealed class CampusHUD
    {
        static readonly Color Ink = new Color32(34, 39, 43, 235);
        static readonly Color Paper = new Color32(249, 248, 241, 255);
        static readonly Color Accent = new Color32(255, 214, 132, 255);

        readonly Camera _view;
        readonly RectTransform _root, _guide, _panel;
        readonly Text _title, _description;
        readonly Dictionary<CampusPoint, Marker> _markers = new();

        sealed class Marker
        {
            public RectTransform Root, Tag;
            public Image Core;
            public Text Caption;
            public string Prompt;
        }

        public CampusHUD(Camera view, CampusPoint[] points)
        {
            _view = view;
            _root = StageUI.Rect(null, "Campus UI");
            var canvas = _root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scale = _root.gameObject.AddComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1600, 900);
            scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            foreach (var point in points)
            {
                if (!point) continue;
                var root = StageUI.Rect(_root, point.Title, 58, 58);
                var diamond = StageUI.Rect(root, "Marker", 25, 25);
                StageUI.Paint(diamond, Ink);
                diamond.localRotation = Quaternion.Euler(0, 0, 45);
                var core = StageUI.Paint(StageUI.Rect(diamond, "Center", 13, 13), Paper);
                var tag = StageUI.Rect(root, "Label", 196, 44, 0, 49);
                StageUI.Paint(tag, Ink);
                var caption = StageUI.Label(StageUI.Rect(tag, "Location", 178, 38), point.Title, 22, Paper);
                _markers.Add(point, new Marker { Root = root, Core = core, Tag = tag, Caption = caption, Prompt = "E   " + point.Title });
            }

            _guide = StageUI.Rect(_root, "Controls", 518, 50, 0, 64, .5f, 0);
            StageUI.Paint(_guide, Ink);
            StageUI.Label(StageUI.Rect(_guide, "Keys", 490, 44),
                "A / D  左右移动　　　单击建筑或人物走近互动", 22, Paper);

            _panel = StageUI.Rect(_root, "Interaction", 810, 125, 0, 92, .5f, 0);
            StageUI.Paint(_panel, Ink);
            StageUI.Paint(StageUI.Rect(_panel, "Edge", 4, 125, 2, 0, 0), Accent);
            _title = StageUI.Label(StageUI.Rect(_panel, "Name", 485, 38, -130, 31), "", 23, Accent, true);
            _title.alignment = TextAnchor.MiddleLeft;
            _description = StageUI.Label(StageUI.Rect(_panel, "Description", 750, 62, 3, -17), "", 24, Paper);
            _description.alignment = TextAnchor.MiddleLeft;
            var close = StageUI.Label(StageUI.Rect(_panel, "Dismiss", 210, 32, 270, 30),
                "E / 单击  关闭", 18, new Color32(207, 213, 216, 255));
            close.alignment = TextAnchor.MiddleRight;
            HideText();
            SetVisible(false);
        }

        public void SetVisible(bool value)
        {
            if (_root && _root.gameObject.activeSelf != value) _root.gameObject.SetActive(value);
        }
        public void Dispose() { if (_root) Object.Destroy(_root.gameObject); }

        public bool HitsMarker(CampusPoint point, Vector2 screen)
        {
            var m = _markers[point];
            return m.Root.gameObject.activeInHierarchy &&
                (RectTransformUtility.RectangleContainsScreenPoint(m.Root, screen) ||
                 (m.Tag.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(m.Tag, screen)));
        }

        public void ShowText(CampusPoint point)
        {
            _title.text = point.Title;
            _description.text = point.Description;
            _panel.gameObject.SetActive(true);
        }

        public void HideText() => _panel.gameObject.SetActive(false);

        public void Draw(bool visible, bool guide, bool reading, CampusPoint target, CampusPoint hover, CampusPoint near)
        {
            SetVisible(visible);
            if (!visible) return;
            _guide.gameObject.SetActive(guide && !reading);
            CampusPoint highlighted = target ? target : hover ? hover : near;
            foreach (var pair in _markers)
            {
                var p = pair.Key;
                var m = pair.Value;
                if (!p || !p.isActiveAndEnabled || reading)
                {
                    m.Root.gameObject.SetActive(false);
                    continue;
                }

                var screen = _view.WorldToScreenPoint(p.Marker);
                var area = _view.pixelRect;
                float inset = 22 * _root.lossyScale.x;
                bool shown = screen.z > 0 && area.Contains(screen) &&
                    screen.x >= area.xMin + inset && screen.x <= area.xMax - inset;
                m.Root.gameObject.SetActive(shown);
                if (!shown) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, null, out var xy);
                m.Root.anchoredPosition = xy;
                bool highlight = p == highlighted;
                m.Core.color = highlight ? Accent : Paper;
                m.Tag.gameObject.SetActive(highlight);
                if (!highlight) continue;
                float margin = Mathf.Max(0, _root.rect.width * .5f - m.Tag.rect.width * .5f - 12);
                m.Tag.anchoredPosition = new Vector2(Mathf.Clamp(xy.x, -margin, margin) - xy.x, 49);
                m.Caption.text = p == near && !target ? m.Prompt : p.Title;
            }
        }
    }
}
