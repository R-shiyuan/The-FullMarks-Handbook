using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static University.StageUI;
using static University.Handbook.HandbookRecords;

namespace University.Handbook
{
    // 所有纸面元素都以半页中心为原点，整页一起弯曲，翻页时不截屏、不重建对象。
    internal sealed class HandbookPage
    {
        public static readonly Color Stock = new Color32(251,250,244,255);
        public static readonly Color Print = new Color32(48,61,65,255);
        public static readonly Color Pencil = new Color32(93,110,112,255);
        public static readonly Color Accent = new Color32(49,91,94,255);
        static readonly Color Rule = new Color32(202,208,202,255);
        public readonly RectTransform Root;
        public readonly RectTransform[] Choices = new RectTransform[3];
        readonly int _side;
        readonly Image _paper, _divider;
        readonly Text _kicker, _date, _title, _footer;
        readonly Text[] _lines = new Text[6], _labels = new Text[3];
        readonly Image[] _ruling = new Image[6], _bars = new Image[3];
        readonly RawImage _sketch;
        readonly List<PaperBend> _bends = new();
        readonly bool _moving;

        public HandbookPage(Transform parent, int side, Texture atlas, bool moving)
        {
            _side = side;
            _moving = moving;
            Root = Rect(parent, side < 0 ? "左页" : "右页", 520, 620, side*260);
            _paper = Paint(Rect(Root, "纸", 520, 620), Stock);
            _kicker = Type("栏目", 204, 36, -102, 257, 19, Accent, true);
            _date = Type("日期", 204, 36, 102, 257, 18, Pencil);
            _date.alignment = TextAnchor.MiddleRight;
            _divider = Paint(Rect(Root, "页眉线", 408, 2, 0, 226), Rule);
            _title = Type("标题", 414, 70, 0, 164, 36, Print, true);
            _sketch = Rect(Root, "插图", 400, 100, 0, 42).gameObject.AddComponent<RawImage>();
            _sketch.texture = atlas;
            _sketch.raycastTarget = false;
            for (int i = 0; i < 6; i++)
            {
                float y = (side < 0 ? -64 : 79) - i * 52;
                _ruling[i] = Paint(Rect(Root, "横线", 408, 1.5f, 0, y-23), Rule);
                _lines[i] = Type("记录", 404, 46, 0, y, 23, Print);
            }
            for (int i = 0; i < 3; i++)
            {
                float y = 58 - i*78;
                Choices[i] = Rect(Root, "方向", 408, 61, 0, y);
                _bars[i] = Paint(Choices[i], Rule);
                _labels[i] = Type("选项", 367, 48, 0, y, 23, Print);
                _labels[i].text = "○     " + Goals[i];
            }
            _footer = Type("页脚", 410, 35, 0, -264, 17, Pencil);
            _footer.alignment = side < 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            foreach (Graphic g in Root.GetComponentsInChildren<Graphic>())
            {
                if (!moving && g != _paper) continue;
                var bend = g.gameObject.AddComponent<PaperBend>();
                _bends.Add(bend);
                bend.Configure(null, g == _paper);
            }
        }

        Text Type(string name, float w, float h, float x, float y, int size, Color color, bool bold = false)
        {
            var label = Label(Rect(Root,name,w,h,x,y), "", size, color, bold);
            label.alignment = TextAnchor.MiddleLeft;
            return label;
        }

        public void Show(HandbookRecords records, int index, PaperPose pose = null, bool cover = false)
        {
            Root.gameObject.SetActive(true);
            Spread item = records[index];
            bool left = _side < 0;
            bool choose = !cover && !left && index == 0 && records.Goal < 0;
            _paper.color = cover ? new Color32(71,87,91,255) : Stock;
            _divider.enabled = _kicker.enabled = _date.enabled = _footer.enabled = !cover;
            _kicker.text = left ? Years[item.Year] + "   /   " + SectionNames[(int)item.Tab] : "满 分 宝 典";
            _date.text = left ? item.Date : "";
            _title.text = cover ? "满 分 宝 典" : left ? item.Title :
                (index == 0 && !choose ? "我最初的方向" : item.Heading);
            _title.color = cover ? Stock : Print;
            _title.alignment = cover ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            _footer.text = ((index*2) + (left ? 1 : 2)).ToString("00");
            _sketch.enabled = !cover && left && _sketch.texture != null;
            _sketch.uvRect = new Rect((item.Sketch % 2)*.5f, .75f - item.Sketch/2 * .25f, .5f, .25f);
            string words = left ? item.Note : index == 0 && records.Goal >= 0 ?
                "毕业时，我想去" + Goals[records.Goal] + "。" : item.Detail;
            string[] lines = words.Split('\n');
            for (int i = 0; i < _lines.Length; i++)
            {
                bool show = !choose && !cover && (!left || i < 3);
                _ruling[i].enabled = show;
                _lines[i].text = show && i < lines.Length ? lines[i] : "";
            }
            for (int i = 0; i < 3; i++)
                _bars[i].enabled = _labels[i].enabled = choose;
            Highlight(-1);
            if (_moving)
                for (int i = 0; i < _bends.Count; i++)
                    _bends[i].Configure(pose, i == 0);
        }

        public void Highlight(int hovered)
        {
            for (int i = 0; i < 3; i++)
            {
                _bars[i].color = i == hovered ? Accent : new Color32(230,235,230,255);
                _labels[i].color = i == hovered ? Stock : Print;
            }
        }

        public void Refresh()
        {
            foreach (var bend in _bends) bend.Refresh();
        }
    }
}
