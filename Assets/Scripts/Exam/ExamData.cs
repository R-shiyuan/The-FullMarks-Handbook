using UnityEngine;

namespace University.Exam
{
    // 考试关的全部文案、词库、地图和配色。改题面先改这里。
    public static class ExamData
    {
        public const string WindowTitle = "计算机基础 · 实验考试终端";
        public const string Candidate = "考生 01 ｜ 离线试玩";
        public const string LabFooter = "CAMPUS COMPUTER LAB";

        public static readonly string[] TabLabels = { "铅笔画路", "搜索寻路" };

        // —— 第一题：铅笔画路 ——
        public const string RoadPaneTitle = "示意图 / 路线与出口";
        public const string RoadFile = "01_draw_path";
        public const string RoadBrief = "让同一条判断规则反复检查环境，画出通往高处出口的道路。";
        public const string RoadBriefSub = "主角只会向右行走，可沿斜坡上下移动，没有跳跃能力。";
        public const string RoadNote = "虚线是预测；淡色斜框表示下一段上坡所需的通行空间，绿色畅通、红色受阻。";
        public const string RoadLegend = "虚线：预测　实线：已画路面　深色：实体障碍";

        // 槽位顺序与固定代码一致：次数 / 三组判断与动作 / 否则动作
        public static readonly string[] RoadSlotKeys =
        {
            "count", "condition1", "action1", "condition2", "action2", "condition3", "action3", "fallback"
        };

        public static readonly string[] RoadSlotNames =
        {
            "循环次数", "第一条判断", "第一分支动作", "第二条判断", "第二分支动作", "第三条判断", "第三分支动作", "否则动作"
        };

        public static readonly (string key, string label)[] Conditions =
        {
            ("upBlocked", "上坡通道被挡"), ("upClear", "上坡通道畅通"),
            ("below", "低于出口"), ("above", "高于出口"), ("equal", "与出口同高"),
            ("flatBlocked", "前方平路被挡"), ("downBlocked", "下坡通道被挡"), ("downClear", "下坡通道畅通")
        };

        public static readonly (string key, string label)[] Actions =
        {
            ("flat", "向右画"), ("up", "向右上画"), ("down", "向右下画")
        };

        // 世界坐标与网页原型一致：760 × 470，y 朝下
        public const float WorldWidth = 760f, WorldHeight = 470f;
        public const float StartX = 110f, StartY = 370f, StepX = 52f, ExitY = 202f, GoalX = 630f;
        public const float UpDy = -42f, DownDy = 42f;
        public const float MinX = 30f, MaxX = 735f, CeilingY = 45f, FloorY = 446f;
        public const float ActorHalfWidth = 7f, ActorHeight = 29f;
        public const float WalkSpeed = 140f, PencilSpeed = 3.2f;

        public static readonly Rect[] Obstacles =
        {
            new Rect(130, 80, 76, 242), new Rect(318, 95, 92, 141), new Rect(480, 330, 62, 116)
        };

        public static readonly Rect StartPlatform = new Rect(40, 370, 70, 76);
        public static readonly Rect GoalPlatform = new Rect(630, 202, 90, 244);

        // —— 第二题：搜索寻路 ——
        public const string SearchPaneTitle = "迷宫与搜索过程";
        public const string SearchFile = "02_search_path";
        public const string SearchBrief = "先找到出口，再试着找到更短的路线。";
        public const string SearchBriefSub = "每走一格代价相同。修改列表规则和方向顺序，观察哪些位置先被探索。";
        public const string SearchNote = "坐标写成「列,行」。发现新位置时立刻记录，避免环路中反复加入。找到出口后沿首次记录的来源连接路线。";
        public const string SearchLegend = "搜索展开与待探索位置";

        public static readonly string[] Map =
        {
            "###############",
            "#.#.#.........#",
            "#.#.#.#####.###",
            "#.#...#...#...#",
            "#.#.#.#.#.###.#",
            "#...#...#.....#",
            "###.#.###.###.#",
            "#.....#.....#.#",
            "#..##...#.#.#.#",
            "#.........#...#",
            "###############"
        };

        public const string StartCell = "1,1", GoalCell = "13,9";
        public const int MazeCell = 36, MazeOriginX = 110, MazeOriginY = 28;

        public static readonly string[] SearchSlotKeys = { "take", "put", "order" };
        public static readonly string[] SearchSlotNames = { "取出位置", "加入位置", "邻居检查顺序" };

        public static readonly (string key, string label)[] Positions =
        {
            ("front", "队首"), ("back", "队尾")
        };

        public static readonly string[] Orders = { "rdlu", "drul", "uldr" };
        public static readonly string[] OrderLabels = { "右→下→左→上", "下→右→上→左", "上→左→下→右" };

        // —— 配色（取自网页原型）——
        public static readonly Color32 Paper = new Color32(234, 233, 225, 255);
        public static readonly Color32 InkText = new Color32(49, 64, 79, 255);
        public static readonly Color32 MutedText = new Color32(132, 149, 141, 255);
        public static readonly Color32 Platform = new Color32(100, 127, 126, 255);
        public static readonly Color32 Obstacle = new Color32(64, 92, 102, 255);
        public static readonly Color32 PredictionLine = new Color32(139, 172, 161, 255);
        public static readonly Color32 DrawnLine = new Color32(57, 141, 119, 255);
        public static readonly Color32 ClearTint = new Color32(68, 141, 115, 64);
        public static readonly Color32 BlockedTint = new Color32(180, 90, 78, 56);
        public static readonly Color32 MazeWall = new Color32(64, 89, 101, 255);
        public static readonly Color32 MazeChecked = new Color32(197, 216, 201, 255);
        public static readonly Color32 MazeWaiting = new Color32(181, 213, 223, 255);
        public static readonly Color32 MazeOpen = new Color32(250, 249, 242, 255);
        public static readonly Color32 MazePath = new Color32(54, 143, 124, 255);
        public static readonly Color32 MazeCurrent = new Color32(183, 128, 44, 255);
        public static readonly Color32 MazeCoord = new Color32(154, 174, 169, 255);
        public static readonly Color32 PanelBlue = new Color32(99, 119, 214, 255);
        public static readonly Color32 White = new Color32(255, 255, 255, 255);
    }
}
