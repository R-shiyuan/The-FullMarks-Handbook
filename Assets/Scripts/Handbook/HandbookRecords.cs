using System.Collections.Generic;

namespace University.Handbook
{
    // 目录由已取得的记录推导。一个条目就是一整个跨页，收获跟随对应事件。
    internal sealed class HandbookRecords
    {
        public enum Section { Moments, Feelings, Keepsakes }
        public static readonly string[] SectionNames = { "经历", "心情", "收藏" };
        public static readonly string[] Years = { "大一", "大二", "大三", "大四" };
        public static readonly string[] Goals = { "考研", "考公", "找工作" };

        internal sealed class Spread
        {
            public readonly int Year, Sketch;
            public readonly Section Tab;
            public readonly string Date, Title, Note, Heading, Detail;
            public Spread(int year, Section tab, int sketch, string date, string title, string note,
                string heading, string detail)
            {
                Year = year;
                Tab = tab;
                Sketch = sketch;
                Date = date;
                Title = title;
                Note = note;
                Heading = heading;
                Detail = detail;
            }
        }

        readonly List<Spread> _entries = new();
        public Spread this[int index] => _entries[index];
        public bool Owned => _entries.Count > 0;
        public int Goal { get; private set; } = -1;
        public bool Unread { get; set; }
        public bool Preview { get; }

        public HandbookRecords(bool preview)
        {
            Preview = preview;
            if (!preview) return;
            Receive();
            // 只在直接预览校园时提供可反复试翻的样张。正式流程不写入未来经历。
            _entries.Add(new Spread(0, Section.Moments, 1, "01 月 08 日", "第一次上机考试",
                "机房里只剩下敲键盘的声音。\n这一次，程序终于跑通了。", "这次的收获",
                "铅笔画路　　　★ ★ ★\n搜索寻路　　　★ ★ ☆\n\n换了队列的顺序，走过的路也变了。"));
            _entries.Add(new Spread(0, Section.Moments, 2, "01 月 10 日", "消息，即将抵达",
                "刚走出教学楼，手机又响了。\n班级群里，大家都在聊寒假的打算。", "走出人群以后",
                "关掉了消息提醒。\n\n回去的路上，终于听见了\n操场那边传来的歌声。"));
            _entries.Add(new Spread(0, Section.Feelings, 7, "第一学期", "第一次期末",
                "焦虑　　疲惫　　期待", "想留给自己的话",
                "大家好像都知道下一步该往哪儿走。\n\n我能不能先休息一晚？"));
            _entries.Add(new Spread(1, Section.Moments, 4, "04 月 16 日", "循光",
                "等月光穿过回廊，\n镜面上的光点连成了一条线。", "回廊的另一端",
                "转动最后一面镜子，\n光落到了出口的方向。\n\n那边是通往屋顶的楼梯。"));
            _entries.Add(new Spread(1, Section.Moments, 5, "04 月 16 日", "第一次屋顶观星",
                "晚上九点，天终于晴了。\n我们在水箱后面找到了观测台。", "今晚的收获",
                "留下了三张照片。\n\n其中一张，还拍到了\n从楼顶慢慢划过的亮点。"));
            _entries.Add(new Spread(1, Section.Feelings, 3, "春季学期", "抬起头的那一刻",
                "好奇　　惊喜", "想留给自己的话",
                "小时候，我们总跑去山头数星星。\n\n今晚抬头的时候，\n突然又想起了那个地方。"));
            _entries.Add(new Spread(1, Section.Keepsakes, 5, "04 月 16 日", "屋顶的夜空",
                "教学楼屋顶　　21:08", "云后的星群",
                "第一张观测照片。\n\n等了好久，云终于散开了。"));
        }

        public void Receive()
        {
            if (Owned) return;
            _entries.Add(new Spread(0, Section.Moments, 0, "09 月 01 日", "我的大学四年",
                "新生咨询亭前，\n我收到了一本空白的《满分宝典》。", "毕业时，我想……", ""));
            Unread = true;
        }

        public void WriteGoal(int goal)
        {
            if (Goal >= 0 || goal < 0 || goal >= Goals.Length) return;
            Goal = goal;
            if (!Preview)
                _entries.Add(new Spread(0, Section.Moments, 7, "09 月 01 日", "新生咨询亭",
                    "第一页，写下了我自己的方向。", "那天听见的话", "“这一次……\n\n你自己填吧，我帮你记着。”"));
        }

        public int First(int year, Section tab = Section.Moments)
            => _entries.FindIndex(s => s.Year == year && s.Tab == tab);

        public int Count(Spread entry)
        {
            int count = 0;
            foreach (var item in _entries)
                if (item.Year == entry.Year && item.Tab == entry.Tab) count++;
            return count;
        }

        public int Adjacent(int index, int direction)
        {
            int target = index + direction;
            if (target < 0 || target >= _entries.Count) return -1;
            var a = _entries[index];
            var b = _entries[target];
            return a.Year == b.Year && a.Tab == b.Tab ? target : -1;
        }
    }
}
