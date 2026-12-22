using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace University.Exam
{
    public sealed class SlotView
    {
        public string Key;
        public RectTransform Root;
        public Image Border, Fill;
        public TMP_Text Label;
        public float Width, Height;
        public string Value;
        internal string Skin;
    }

    public sealed class TokenView
    {
        public string Kind, Value;
        public RectTransform Root;
        public Image Border, Fill;
        public TMP_Text Label;
        internal string Skin;
        internal bool Pressed;
        internal Vector2 LabelOrigin;
    }

    public sealed class ButtonView
    {
        public string Id, Style;
        public RectTransform Root;
        public Image Border, Fill;
        public TMP_Text Label;
        public float Width, Height;
    }

    public enum SlotState { Normal, Hover, Selected, Locked }
    public enum OutputVisual { None, Running, Paused, Success, Failure }

    /// <summary>考试关界面（按美术新稿）：标题栏只有题签，浅色分区栏，执行区/代码区/输出区，字块在键盘上。</summary>
    public sealed partial class ExamUI : System.IDisposable
    {
        public const float ScreenX = 384f, ScreenY = 100f, ScreenW = 1139f, ScreenH = 616f;
        public const float RoadScale = .795f, RoadOriginX = 28f, RoadOriginY = 90f;
        public const float MazeOriginX = 120f, MazeOriginY = 96f, MazeCellSize = 26f;
        public const int MazeW = 15, MazeH = 11;
        public const int MaxRoadSegments = 12, MaxPathSegments = 72, MaxQueueChips = 24;
        public const string EmptyMark = "···";

        // —— 配色（取自新设计稿）——
        static readonly Color ContentBg = new Color32(233, 237, 245, 255);
        static readonly Color SubBar = new Color32(219, 227, 241, 255);
        static readonly Color SubText = new Color32(46, 82, 136, 255);
        static readonly Color SubHint = new Color32(80, 99, 128, 255);
        static readonly Color Divider = new Color32(201, 211, 228, 255);
        static readonly Color PanelFill = new Color32(255, 255, 255, 255);
        static readonly Color PanelBorder = new Color32(201, 211, 228, 255);
        static readonly Color Ink = new Color32(30, 51, 82, 255);
        static readonly Color Keyword = new Color32(179, 87, 95, 255);
        static readonly Color LineNo = new Color32(147, 163, 186, 255);
        static readonly Color TxtSoft = new Color32(76, 94, 121, 255);
        static readonly Color TxtTiny = new Color32(83, 101, 128, 255);
        static readonly Color OutTitle = new Color32(35, 72, 127, 255);
        static readonly Color TabOnFill = new Color32(232, 237, 246, 255);
        static readonly Color TabOffFill = new Color32(29, 90, 216, 255);
        static readonly Color TabOffLine = new Color32(21, 72, 186, 255);
        static readonly Color SlotFill = new Color32(211, 225, 250, 255);
        static readonly Color SlotBorder = new Color32(140, 169, 222, 255);
        static readonly Color SlotText = new Color32(23, 51, 92, 255);
        static readonly Color SlotEmptyFill = new Color32(242, 244, 249, 255);
        static readonly Color SlotEmptyBorder = new Color32(214, 221, 234, 255);
        static readonly Color SlotEmptyText = new Color32(162, 176, 196, 255);
        static readonly Color SlotPickFill = new Color32(250, 223, 163, 255);
        static readonly Color SlotPickBorder = new Color32(226, 161, 58, 255);
        static readonly Color SlotPickText = new Color32(139, 90, 16, 255);
        static readonly Color SlotLockFill = new Color32(230, 233, 239, 255);
        static readonly Color SlotLockBorder = new Color32(198, 207, 221, 255);
        static readonly Color SlotLockText = new Color32(92, 106, 128, 255);
        static readonly Color BtnLightBorder = new Color32(47, 107, 196, 255);
        static readonly Color BtnLightFill = new Color32(255, 255, 255, 255);
        static readonly Color BtnLightHover = new Color32(238, 245, 255, 255);
        static readonly Color BtnLightText = new Color32(30, 88, 176, 255);
        static readonly Color BtnPrimaryBorder = new Color32(23, 69, 143, 255);
        static readonly Color BtnPrimaryFill = new Color32(31, 95, 191, 255);
        static readonly Color BtnPrimaryHover = new Color32(46, 115, 219, 255);
        static readonly Color BtnLockFill = new Color32(198, 207, 221, 255);
        static readonly Color BtnLockBorder = new Color32(174, 185, 204, 255);
        static readonly Color BtnLockText = new Color32(140, 151, 168, 255);
        static readonly Color KeyFace = new Color32(92, 120, 172, 255);
        static readonly Color KeyFaceHover = new Color32(107, 136, 190, 255);
        static readonly Color KeyLip = new Color32(44, 58, 87, 255);
        static readonly Color KeyGold = new Color32(242, 199, 102, 255);
        static readonly Color KeyGoldLip = new Color32(156, 116, 32, 255);
        static readonly Color KeyGoldText = new Color32(58, 44, 18, 255);
        static readonly Color KeyLockFace = new Color32(59, 71, 99, 255);
        static readonly Color KeyLockLip = new Color32(35, 44, 66, 255);
        static readonly Color KeyLockText = new Color32(141, 151, 172, 255);

        readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        readonly Dictionary<int, Sprite> _rounded = new Dictionary<int, Sprite>();
        TMP_FontAsset _font;
        GameObject _canvasObject;
        RectTransform _screen;

        public RectTransform RoadRoot, SearchRoot, RoadKeysRoot, SearchKeysRoot;
        readonly Image[] _tabBorder = new Image[2];
        readonly Image[] _tabFill = new Image[2];
        readonly Image[] _outputIcons = new Image[2];
        readonly OutputVisual[] _outputVisuals = new OutputVisual[2];
        public readonly TMP_Text[] TabLabels = new TMP_Text[2];
        public readonly RectTransform[] TabRoots = new RectTransform[2];

        public TMP_Text OutputTitle, OutputDetail, OutputHint;
        readonly TMP_Text[] _outTitle = new TMP_Text[2];
        readonly TMP_Text[] _outDetail = new TMP_Text[2];
        readonly TMP_Text[] _outHint = new TMP_Text[2];
        public TMP_Text RoadSelected, SearchMetrics;
        public readonly Dictionary<string, SlotView> RoadSlots = new Dictionary<string, SlotView>();
        public readonly Dictionary<string, SlotView> SearchSlots = new Dictionary<string, SlotView>();
        public readonly List<TokenView> RoadTokens = new List<TokenView>();
        public readonly List<TokenView> SearchTokens = new List<TokenView>();
        public readonly List<ButtonView> RoadButtons = new List<ButtonView>();
        public readonly List<ButtonView> SearchButtons = new List<ButtonView>();

        public RectTransform DragGhost;
        public TMP_Text DragGhostLabel;
        public readonly Image[] RoadDashes = new Image[MaxRoadSegments * 5];
        public readonly Image[] RoadInk = new Image[MaxRoadSegments];
        public Image RoadClearBox, RoadPencil;
        public RectTransform RoadCharacter;
        Image _roadActor;
        readonly Sprite[] _sideFrames = new Sprite[3];
        const float ActorScale = 44f / 326f;
        Vector2 _lastActorFeet;
        bool _actorInitialized;
        float _walkDistance;
        public readonly Image[] MazeCells = new Image[MazeW * MazeH];
        public readonly TMP_Text[] MazeCoords = new TMP_Text[MazeW * MazeH];
        public readonly Image[] MazePathLines = new Image[MaxPathSegments];
        public Image MazeCurrent;
        public readonly Image[] QueueChips = new Image[MaxQueueChips];
        public readonly TMP_Text[] QueueChipLabels = new TMP_Text[MaxQueueChips];
        public Vector2 QueueOrigin = new Vector2(120f, 436f);
        public TMP_Text RoadOutputHint => OutputHint;

        public TMP_Text SearchFocus;
        string _focusedCell;
        public RectTransform DesignRoot { get; private set; }
        public RectTransform Screen => _screen;

        float _codeIndent = 24f;
        static readonly Rect ExecutionBounds = new Rect(14, 86, 630, 384);
        public Vector2 WorldToScreen(float wx, float wy) =>
            new Vector2(RoadOriginX + wx * RoadScale, RoadOriginY + wy * RoadScale);

        public ExamUI(Transform parent, TMP_FontAsset font)
        {
            _font = font ? font : throw new System.ArgumentNullException(nameof(font));
            _canvasObject = new GameObject("ExamCanvas", typeof(Canvas), typeof(CanvasScaler));
            _canvasObject.transform.SetParent(parent, false);
            var canvas = _canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            var scaler = _canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            // Expand 使用宽高较小的缩放因子，设计画面始终完整显示。
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var canvasRect = (RectTransform)_canvasObject.transform;
            var bars = Solid(canvasRect, "Letterbox", 0, 0, 0, 0, new Color32(15, 20, 30, 255));
            bars.rectTransform.anchorMin = Vector2.zero;
            bars.rectTransform.anchorMax = Vector2.one;
            bars.rectTransform.offsetMin = bars.rectTransform.offsetMax = Vector2.zero;
            DesignRoot = Node(canvasRect, "Design1920x1080", 0, 0, 1920, 1080);
            DesignRoot.anchorMin = DesignRoot.anchorMax = new Vector2(.5f, .5f);
            DesignRoot.pivot = new Vector2(.5f, .5f);
            DesignRoot.anchoredPosition = Vector2.zero;
            Icon(DesignRoot, "LabMonitor", "Exam_LabMonitor_Clean", 0, 0, 1920, 1080);
            Icon(DesignRoot, "Keyboard", "Exam_Keyboard", 0, 0, 1920, 1080);

            RoadKeysRoot = Node(DesignRoot, "RoadKeys", 0, 0, 1920, 1080);
            SearchKeysRoot = Node(DesignRoot, "SearchKeys", 0, 0, 1920, 1080);

            _screen = Node(DesignRoot, "Screen", ScreenX, ScreenY, ScreenW, ScreenH);
            // 不透明屏幕底板：网页圆角和半透明边缘下面也不会透出占位色。
            Solid(_screen, "OpaqueScreenBacking", -2, -2, ScreenW + 4, ScreenH + 4, ContentBg);
            Icon(_screen, "PageBase", "Exam_PageBase", 0, 0, ScreenW, ScreenH);

            BuildTitleBar();
            RoadRoot = Node(_screen, "Road", 0, 0, ScreenW, ScreenH);
            SearchRoot = Node(_screen, "Search", 0, 0, ScreenW, ScreenH);
            BuildRoad();
            BuildSearch();
            BuildKeys();
            BuildDragGhost(_screen);
        }

        // ———————————————————————————— 基础工具 ————————————————————————————

        static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        TMP_FontAsset UIFont => _font;

        Sprite Load(string name)
        {
            if (_sprites.TryGetValue(name, out var sp)) return sp;
            sp = Resources.Load<Sprite>("Exam/" + name);
            if (!sp) Debug.LogWarning("[Exam] 缺少素材 Exam/" + name);
            _sprites[name] = sp;
            return sp;
        }

        // 运行时生成圆角九宫格图，避免依赖没切边的素材
        Sprite Round(int radius)
        {
            radius = Mathf.Max(2, radius);
            if (_rounded.TryGetValue(radius, out var sp)) return sp;
            int size = radius * 2 + 2;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            float half = size * .5f, inner = half - radius;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + .5f - half), py = Mathf.Abs(y + .5f - half);
                    float qx = Mathf.Max(0f, px - inner), qy = Mathf.Max(0f, py - inner);
                    float d = Mathf.Sqrt(qx * qx + qy * qy) - radius;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(.5f - d) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(pixels);
            tex.Apply();
            sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            _rounded[radius] = sp;
            return sp;
        }

        Image Box(RectTransform parent, string name, float x, float y, float w, float h, float radius,
            Color color, out Image fillImage)
        {
            var rt = Node(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Round(Mathf.RoundToInt(radius));
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            fillImage = img;
            return img;
        }

        // 双层牌：外圈描边 + 内填色（键盘键的“厚度”由 bottomInset 留出）
        void Plate(RectTransform root, float w, float h, float radius, Color borderColor, Color fillColor,
            float bottomInset, out Image border, out Image fill)
        {
            var bRt = Node(root, "Border", 0, 0, w, h);
            border = bRt.gameObject.AddComponent<Image>();
            border.sprite = Round(Mathf.RoundToInt(radius));
            border.type = Image.Type.Sliced;
            border.color = borderColor;
            border.raycastTarget = false;

            var fRt = Node(root, "Fill", 2, 2, w - 4, h - 4 - bottomInset);
            fill = fRt.gameObject.AddComponent<Image>();
            fill.sprite = Round(Mathf.RoundToInt(Mathf.Max(2f, radius - 1)));
            fill.type = Image.Type.Sliced;
            fill.color = fillColor;
            fill.raycastTarget = false;
        }

        Image Icon(RectTransform parent, string name, string sprite, float x, float y, float w, float h)
        {
            var rt = Node(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Load(sprite);
            img.raycastTarget = false;
            return img;
        }

        Image Solid(RectTransform parent, string name, float x, float y, float w, float h, Color color)
        {
            var rt = Node(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        TMP_Text Label(RectTransform parent, string name, float x, float y, float w, float h, string value,
            int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false, bool wrap = false)
        {
            var rt = Node(parent, name, x, y, w, h);
            var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = UIFont;
            text.fontSharedMaterial = UIFont.material;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.color = color;
            text.alignment = Alignment(anchor);
            text.raycastTarget = false;
            text.richText = false;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.enableAutoSizing = false;
            return text;
        }

        static TextAlignmentOptions Alignment(TextAnchor anchor)
        {
            switch (anchor)
            {
                case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
                case TextAnchor.MiddleCenter: return TextAlignmentOptions.Midline;
                case TextAnchor.MiddleRight: return TextAlignmentOptions.MidlineRight;
                default: return TextAlignmentOptions.MidlineLeft;
            }
        }

        // ———————————————————————————— 标题栏与题签 ————————————————————————————

        // 网页原图1152×620：蓝栏不透明范围为顶部第1至47行（不含外框）。
        const float TitleTop = ScreenH / 620f;
        const float TitleHeight = 47f * ScreenH / 620f;
        const float TitleBottom = TitleTop + TitleHeight;

        void BuildTitleBar()
        {
            for (int i = 0; i < 2; i++)
            {
                // 使用无透明留白的派生底板，两个可见边缘直接相接。
                // 首签底板延伸至蓝栏左缘，内容和第二签位置不变。
                float leftExtension = i == 0 ? 10f - 5f * ScreenW / 1152f : 0f;
                var root = Node(_screen, "Tab" + i, 10 + i * 228 - leftExtension,
                    TitleTop, 228 + leftExtension, TitleHeight);
                var border = root.gameObject.AddComponent<Image>();
                border.sprite = Load("Exam_Tab_Flush_Default");
                border.type = Image.Type.Simple;
                border.color = Color.white;
                border.raycastTarget = false;
                var icon = Icon(root, "Icon", "Exam_TabIcon", 16 + leftExtension, (TitleHeight - 26f) * .5f, 20, 26);
                icon.color = new Color(1f, 1f, 1f, .92f);
                var label = Label(root, "Label", 46 + leftExtension, 0, 166, TitleHeight, ExamData.TabLabels[i], 22,
                    Color.white, TextAnchor.MiddleLeft, true);
                _tabBorder[i] = border;
                TabLabels[i] = label;
                TabRoots[i] = root;
            }
        }

        // ———————————————————————————— 公共：分区栏与背景 ————————————————————————————

        void BuildShared(RectTransform p, string index)
        {
            Solid(p, "ContentBg", 0, TitleBottom, ScreenW, ScreenH - TitleBottom, ContentBg);
            Solid(p, "SubBar", 0, TitleBottom, ScreenW, 78f - TitleBottom, SubBar);
            Solid(p, "Divider", 650, 48, 2, 568, Divider);
            Label(p, "PaneLeft", 16, 48, 120, 30, "执行区", 22, SubText, TextAnchor.MiddleLeft, true);
            Label(p, "PaneIndex", 480, 48, 154, 30, index, 20, SubText, TextAnchor.MiddleRight, true);
            Label(p, "PaneRight", 668, 48, 100, 30, "代码区", 22, SubText, TextAnchor.MiddleLeft, true);
            Label(p, "PaneHint", 876, 48, 250, 30, "填入词库，调试程序", 20, SubHint, TextAnchor.MiddleRight);
        }

        void BuildOutput(RectTransform p, int tab)
        {
            var panel = Node(p, "Output", 14, 504, 630, 104);
            Box(panel, "Border", 0, 0, 630, 104, 8, PanelBorder, out _);
            Box(panel, "Fill", 2, 2, 626, 100, 7, PanelFill, out _);
            panel.gameObject.AddComponent<RectMask2D>();
            Label(panel, "Cap", 16, 4, 120, 24, "输出区", 20, TxtTiny);
            _outTitle[tab] = Label(panel, "Title", 16, 24, 340, 40, "", 26, OutTitle, TextAnchor.MiddleLeft, true);
            _outHint[tab] = Label(panel, "Hint", 362, 6, 250, 58, "", 19, TxtSoft, TextAnchor.MiddleRight, false, true);
            _outDetail[tab] = Label(panel, "Detail", 16, 66, 596, 30, "", 19, TxtSoft);
            // 结果反馈不使用无限溢出；原字号保留，正常短文案完整显示。
            _outTitle[tab].overflowMode = TextOverflowModes.Truncate;
            _outHint[tab].overflowMode = TextOverflowModes.Truncate;
            _outDetail[tab].overflowMode = TextOverflowModes.Truncate;
            _outputIcons[tab] = Icon(panel, "ResultIcon", "Exam_Run_Running", 16, 30, 26, 26);
            _outputIcons[tab].rectTransform.pivot = new Vector2(.5f, .5f);
            _outputIcons[tab].rectTransform.anchoredPosition = new Vector2(29, -43);
            _outputIcons[tab].gameObject.SetActive(false);
            if (tab == 0) { OutputTitle = _outTitle[0]; OutputHint = _outHint[0]; OutputDetail = _outDetail[0]; }
        }

        // ———————————————————————————— 第一题：铅笔画路 ————————————————————————————

        void BuildRoad()
        {
            var p = RoadRoot;
            BuildShared(p, "01 / 02");
            var frame = Node(p, "Visual", ExecutionBounds.x, ExecutionBounds.y, ExecutionBounds.width, ExecutionBounds.height);
            Box(frame, "Paper", 0, 0, ExecutionBounds.width, ExecutionBounds.height, 8, PanelFill, out _);
            frame.gameObject.AddComponent<RectMask2D>();
            Icon(frame, "Skyline", "Exam_Road_Background_Fill", 0, 0, ExecutionBounds.width, ExecutionBounds.height);
            BuildRoadTiles(frame);
            Vector2 flag = WorldToScreen(650, 158) - new Vector2(14, 86);
            Icon(frame, "Flag", "Exam_Flag", flag.x, flag.y, 24 * RoadScale, 38 * RoadScale);

            var effectsClip = Node(p, "RoadEffectsClip", ExecutionBounds.x, ExecutionBounds.y,
                ExecutionBounds.width, ExecutionBounds.height);
            effectsClip.gameObject.AddComponent<RectMask2D>();
            var effects = Node(effectsClip, "WorldCoordinates", -ExecutionBounds.x, -ExecutionBounds.y, ScreenW, ScreenH);
            for (int i = 0; i < RoadDashes.Length; i++)
            {
                var line = Solid(effects, "Dash" + i, 0, 0, 0, 2, ExamData.PredictionLine);
                line.rectTransform.pivot = new Vector2(0, .5f);
                line.gameObject.SetActive(false);
                RoadDashes[i] = line;
            }
            for (int i = 0; i < RoadInk.Length; i++)
            {
                var line = Solid(effects, "Ink" + i, 0, 0, 0, 5, ExamData.DrawnLine);
                line.rectTransform.pivot = new Vector2(0, .5f);
                line.gameObject.SetActive(false);
                RoadInk[i] = line;
            }
            var box = Solid(effects, "Clearance", 0, 0, 10, 10, ExamData.ClearTint);
            box.rectTransform.pivot = new Vector2(.5f, .5f);
            box.gameObject.SetActive(false);
            RoadClearBox = box;

            RoadPencil = Solid(effects, "Pencil", 0, 0, 3, 22, new Color32(173, 125, 72, 255));
            RoadPencil.rectTransform.pivot = new Vector2(.5f, 1f);
            RoadPencil.rectTransform.localRotation = Quaternion.Euler(0, 0, -28f);
            RoadPencil.gameObject.SetActive(false);

            var character = Node(effects, "Character", 0, 0, 280 * ActorScale, 356 * ActorScale);
            _sideFrames[0] = Load("Exam_Side_Idle");
            _sideFrames[1] = Load("Exam_Side_Walk1");
            _sideFrames[2] = Load("Exam_Side_Walk2");
            _roadActor = Icon(character, "Sprite", "Exam_Side_Idle", 0, 0, 280 * ActorScale, 356 * ActorScale);
            RoadCharacter = character;

            BuildOutput(p, 0);
            BuildCodeArea(p, RoadSlots, "代码编辑区");
            float y = 92f;
            y = CodeLine(p, RoadSlots, 1, 0, y, "重复", "count", "次：", 116, false);
            y = CodeLine(p, RoadSlots, 2, 1, y, "如果", "condition1", "：", 176, true);
            y = CodeLine(p, RoadSlots, 3, 2, y, null, "action1", null, 128, false);
            y = CodeLine(p, RoadSlots, 4, 1, y, "否则如果", "condition2", "：", 176, true);
            y = CodeLine(p, RoadSlots, 5, 2, y, null, "action2", null, 128, false);
            y = CodeLine(p, RoadSlots, 6, 1, y, "否则如果", "condition3", "：", 176, true);
            y = CodeLine(p, RoadSlots, 7, 2, y, null, "action3", null, 128, false);
            y = CodeLine(p, RoadSlots, 8, 1, y, "否则：", null, null, 0, true);
            y = CodeLine(p, RoadSlots, 9, 2, y, null, "fallback", null, 128, false);

            BuildOperationArea(p, RoadButtons, false);
        }

        public void UpdateRoadActor(float worldX, float worldY, bool walking)
        {
            Vector2 feet = new Vector2(worldX, worldY);
            float distance = _actorInitialized ? Vector2.Distance(feet, _lastActorFeet) : 0f;
            _actorInitialized = true;
            _lastActorFeet = feet;
            Vector2 p = WorldToScreen(worldX, worldY);
            RoadCharacter.anchoredPosition = new Vector2(p.x - 140 * ActorScale, -p.y + 340 * ActorScale);
            if (!walking)
            {
                _walkDistance = 0f;
                _roadActor.sprite = _sideFrames[0];
                return;
            }
            // 位移驱动：暂停不移动就保持当前帧，单步也不依赖真实时间。
            if (distance <= .0001f) return;
            _walkDistance += distance;
            int step = Mathf.FloorToInt(_walkDistance / 16f) % 4;
            _roadActor.sprite = _sideFrames[step == 0 ? 1 : step == 2 ? 2 : 0];
        }

        // 用瓦片铺起点楼、出口楼（底部楼房瓦片）和悬空货箱（顶部货箱）
        void BuildRoadTiles(RectTransform parent)
        {
            TiledBlock(parent, "StartTower", ExamData.StartPlatform, "Exam_Tile_Light", "Exam_Tile_Dark", 18, 17);
            TiledBlock(parent, "GoalTower", ExamData.GoalPlatform, "Exam_Tile_Light", "Exam_Tile_Dark", 18, 17);
            int index = 0;
            foreach (var b in ExamData.Obstacles)
            {
                TiledBlock(parent, "Crate" + index, b, "Exam_Crate", "Exam_Crate", 46, 32);
                index++;
            }
        }

        void TiledBlock(RectTransform parent, string name, Rect world, string lightSprite, string darkSprite,
            float naturalWidth, float naturalHeight)
        {
            var root = Node(parent, name, 0, 0, 0, 0);
            Vector2 topLeft = WorldToScreen(world.x, world.y) - new Vector2(14, 86);
            float w = world.width * RoadScale, h = world.height * RoadScale;
            int cols = Mathf.Max(1, Mathf.RoundToInt(world.width / naturalWidth));
            int rows = Mathf.Max(1, Mathf.RoundToInt(world.height / naturalHeight));
            float cw = w / cols, ch = h / rows;
            int darkCols = Mathf.CeilToInt(cols * .5f);
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    bool dark = c < darkCols;
                    string tile = dark ? darkSprite : lightSprite;
                    // 交接面本身是亮面左缘的衔接瓦片，替换第一列亮面，不改变网格宽高。
                    if (lightSprite == "Exam_Tile_Light" && darkSprite == "Exam_Tile_Dark" && c == darkCols)
                        tile = "Exam_Tile_Join";
                    Icon(root, "T" + r + "_" + c, tile,
                        topLeft.x + c * cw, topLeft.y + r * ch, cw + .3f, ch + .3f);
                }
        }

        // ———————————————————————————— 第二题：搜索寻路 ————————————————————————————

        void BuildSearch()
        {
            var p = SearchRoot;
            BuildShared(p, "02 / 02");
            var visual = Node(p, "Visual", 14, 86, 630, 414);
            Box(visual, "Paper", 0, 0, 630, 414, 8, PanelFill, out _);
            Label(p, "QueueCaption", 28, 388, 120, 24, "待探索列表", 19, TxtSoft);
            SearchFocus = Label(p, "FocusCell", 154, 388, 474, 24, "指向格子查看坐标", 19, Ink);

            float ox = MazeOriginX, oy = MazeOriginY, cell = MazeCellSize;
            for (int row = 0; row < MazeH; row++)
                for (int col = 0; col < MazeW; col++)
                {
                    int i = row * MazeW + col;
                    var img = Solid(p, "Cell" + i, ox + col * cell, oy + row * cell, cell - .5f, cell - .5f,
                        ExamData.MazeOpen);
                    MazeCells[i] = img;
                }
            Icon(p, "StartMark", "Exam_Maze_Start", ox + cell * .66f, oy + cell * .74f, cell * .68f, cell);
            Icon(p, "GoalMark", "Exam_Maze_Goal", ox + 13 * cell + cell * .66f, oy + 9 * cell + cell * .74f,
                cell * .68f, cell);

            for (int i = 0; i < MazePathLines.Length; i++)
            {
                var line = Solid(p, "Path" + i, 0, 0, 0, 5, ExamData.MazePath);
                line.rectTransform.pivot = new Vector2(0, .5f);
                line.gameObject.SetActive(false);
                MazePathLines[i] = line;
            }
            var current = Solid(p, "CurrentCell", 0, 0, cell * .8f, cell * .8f, new Color(183, 128, 44, .35f));
            current.gameObject.SetActive(false);
            MazeCurrent = current;

            QueueOrigin = new Vector2(28f, 416f);
            for (int i = 0; i < QueueChips.Length; i++)
            {
                var chip = Solid(p, "Chip" + i, 0, 0, 46, 26, new Color32(240, 240, 232, 255));
                QueueChips[i] = chip;
                QueueChipLabels[i] = Label(chip.rectTransform, "Text", 0, 0, 46, 26, "", 20,
                    ExamData.InkText, TextAnchor.MiddleCenter);
                chip.gameObject.SetActive(false);
            }
            SearchMetrics = Label(p, "Metrics", 28, 474, 602, 24, "", 19, TxtSoft);

            BuildOutput(p, 1);
            BuildCodeArea(p, SearchSlots, "固定程序 / 填中文字段");
            float y = 92f;
            y = CodeLine(p, SearchSlots, 1, 0, y, "把起点放入列表，并记录起点", null, null, 0, false);
            y = CodeLine(p, SearchSlots, 2, 0, y, "当列表不为空：", null, null, 0, true);
            y = CodeLine(p, SearchSlots, 3, 1, y, "从", "take", "取出当前位置", 124, false);
            y = CodeLine(p, SearchSlots, 4, 1, y, "如果当前位置是出口：", null, null, 0, true);
            y = CodeLine(p, SearchSlots, 5, 2, y, "结束搜索", null, null, 0, false);
            y = CodeLine(p, SearchSlots, 6, 1, y, "按", "order", "检查邻居：", 180, false);
            y = CodeLine(p, SearchSlots, 7, 2, y, "如果可通行并且尚未记录：", null, null, 0, true);
            y = CodeLine(p, SearchSlots, 8, 3, y, "记录它来自当前位置", null, null, 0, false);
            y = CodeLine(p, SearchSlots, 9, 3, y, "将它加入", "put", null, 124, false);

            BuildOperationArea(p, SearchButtons, true);
        }

        void BuildCodeArea(RectTransform p, Dictionary<string, SlotView> slots, string caption)
        {
            var panel = Node(p, "CodePanel", 652, 80, 476, 536);
            Box(panel, "Border", 0, 0, 476, 536, 8, PanelBorder, out _);
            Box(panel, "Fill", 2, 2, 472, 532, 7, PanelFill, out _);
            Solid(p, "LineNumberRule", 690, 92, 1, 396, Divider);
            // 四个空格的实际排版宽度，正文、缺口与每层缩进共用相同字体大小。
            if (_font.characterLookupTable.TryGetValue(32, out var space))
                _codeIndent = space.glyph.metrics.horizontalAdvance * 24f / _font.faceInfo.pointSize * 4f;
            if (_codeIndent < 1f) _codeIndent = 24f;
            for (int i = 1; i <= 3; i++)
                Solid(p, "IndentGuide" + i, 700 + i * _codeIndent - 4, 132, 1, 320,
                    new Color32(235, 239, 245, 255));
        }

        // ———————————————————————————— 代码行 ————————————————————————————

        float CodeLine(RectTransform p, Dictionary<string, SlotView> slots, int number, int indent, float y,
            string before, string slotKey, string after, float slotWidth, bool keyword)
        {
            const float lineHeight = 40f;
            float x = 700f + indent * _codeIndent;
            Label(p, "Ln" + number, 657, y, 28, lineHeight, number.ToString("00"), 18, LineNo, TextAnchor.MiddleCenter);
            if (!string.IsNullOrEmpty(before))
            {
                var t = Label(p, "Kw" + number, x, y, 1120 - x, lineHeight, before, 24, keyword ? Keyword : Ink);
                x += t.GetPreferredValues(before).x;
            }
            if (slotKey != null)
            {
                var slot = MakeSlot(p, slotKey, x + 5, y + 4, slotWidth, 32);
                slots[slotKey] = slot;
                x += slotWidth + 9;
            }
            if (!string.IsNullOrEmpty(after)) Label(p, "Af" + number, x + 3, y, 1120 - x - 3, lineHeight, after, 24, Ink);
            return y + lineHeight;
        }

        SlotView MakeSlot(RectTransform parent, string key, float x, float y, float w, float h)
        {
            var root = Node(parent, "Slot_" + key, x, y, w, h);
            var border = Box(root, "SelectionEdge", 0, 0, w, h, 7, Color.clear, out _);
            var fill = Icon(root, "ArtSlot", "Exam_Slot_Fit_Locked", 1.5f, 0, w - 3, h);
            fill.type = Image.Type.Sliced;
            fill.pixelsPerUnitMultiplier = 2f;
            var label = Label(root, "Label", 6, 0, w - 12, h, "", 24, SlotText, TextAnchor.MiddleCenter);
            return new SlotView { Key = key, Root = root, Border = border, Fill = fill, Label = label,
                Width = w, Height = h, Skin = "Exam_Slot_Fit_Locked" };
        }

        // 两题共用同一排布：轻量调试操作在上，编辑撤销与主要运行动作在下。
        void BuildOperationArea(RectTransform parent, List<ButtonView> buttons, bool search)
        {
            Solid(parent, "OperationDivider", 690, 472, 428, 1, Divider);
            AddButton(parent, buttons, search ? "s_step" : "road_step", "单步", "debug", 690, 482, 100, 40);
            AddButton(parent, buttons, search ? "s_pause" : "road_pause", "暂停", "debug", 802, 482, 100, 40);
            AddButton(parent, buttons, search ? "predict" : "road_predict", "预测：开", "debug", 914, 482, 204, 40);
            AddButton(parent, buttons, search ? "s_undo" : "undo", "撤销填词", "light", 690, 540, 200, 56);
            AddButton(parent, buttons, search ? "s_run" : "run", search ? "运行搜索" : "运行验证", "primary", 902, 540, 216, 56);
        }

        void AddButton(RectTransform p, List<ButtonView> list, string id, string label, string style,
            float x, float y, float w, float h)
        {
            var root = Node(p, "Button_" + id, x, y, w, h);
            float inset = style == "key" ? 6f : 0f;
            Plate(root, w, h, style == "key" ? 8 : 10, BtnPrimaryBorder, BtnPrimaryFill, inset,
                out var border, out var fill);
            var text = Label(root, "Label", 0, style == "key" ? -2 : 0, w, h, label, style == "debug" ? 20 : 24,
                Color.white, TextAnchor.MiddleCenter, true);
            list.Add(new ButtonView { Id = id, Style = style, Root = root, Border = border, Fill = fill, Label = text, Width = w, Height = h });
        }

        // ———————————————————————————— 键盘区（字块与运行键） ————————————————————————————

        // 108 配列分区词库键盘见 ExamUI.Keyboard.cs。
        void BuildKeys()
        {
            BuildVocabularyKeyboard(RoadKeysRoot, false);
            BuildVocabularyKeyboard(SearchKeysRoot, true);
        }

        TokenView _ghostToken;

        public void PositionDragGhost(TokenView token, Vector2 pointer, Vector2 grabPoint)
        {
            if (_ghostToken != token)
            {
                _ghostToken = token;
                DragGhostLabel.text = token.Label.text;
                DragGhostLabel.fontSize = token.Label.fontSize;
                DragGhostLabel.fontStyle = token.Label.fontStyle;
                float width = Mathf.Max(token.Root.rect.width, DragGhostLabel.GetPreferredValues(token.Label.text).x + 28f);
                DragGhost.sizeDelta = new Vector2(width, Mathf.Max(44f, token.Root.rect.height));
            }
            // 抓取点就是悬浮块的 pivot：没有固定偏移，也不因拿起词块而跳到指针另一侧。
            grabPoint = new Vector2(Mathf.Clamp01(grabPoint.x), Mathf.Clamp01(grabPoint.y));
            DragGhost.pivot = grabPoint;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_screen, pointer, null, out var local);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_screen, Vector2.zero, null, out var lower);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_screen,
                new Vector2(UnityEngine.Screen.width, UnityEngine.Screen.height), null, out var upper);
            Vector2 size = DragGhost.sizeDelta;
            DragGhost.anchoredPosition = new Vector2(
                Mathf.Clamp(local.x, lower.x + size.x * grabPoint.x + 8f,
                    upper.x - size.x * (1f - grabPoint.x) - 8f),
                Mathf.Clamp(local.y, lower.y + size.y * grabPoint.y + 8f,
                    upper.y - size.y * (1f - grabPoint.y) - 8f));
        }

        void BuildDragGhost(RectTransform parent)
        {
            DragGhost = Node(parent, "DragGhost", 0, 0, 130, 44);
            DragGhost.pivot = new Vector2(.5f, .5f);
            var bg = DragGhost.gameObject.AddComponent<Image>();
            bg.sprite = Round(8);
            bg.type = Image.Type.Sliced;
            bg.color = KeyGold;
            bg.raycastTarget = false;
            DragGhostLabel = Label(DragGhost, "Label", 14, 0, 102, 44, "", 24, KeyGoldText, TextAnchor.MiddleCenter, true);
            var labelRect = DragGhostLabel.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(14, 0);
            labelRect.offsetMax = new Vector2(-14, 0);
            DragGhost.gameObject.SetActive(false);
        }

        // ———————————————————————————— 对外更新接口 ————————————————————————————

        public void SetTab(int index, bool active, bool hover)
        {
            string name = active ? "Exam_Tab_Flush_Selected" : hover ? "Exam_Tab_Flush_Hover" : "Exam_Tab_Flush_Default";
            var sprite = Load(name);
            if (_tabBorder[index].sprite != sprite) _tabBorder[index].sprite = sprite;
            _tabBorder[index].color = Color.white;
            TabLabels[index].color = active || hover ? Ink : Color.white;
        }

        public void SetSlot(SlotView slot, SlotState state, string text, bool showPick)
        {
            bool empty = string.IsNullOrEmpty(text) || text == EmptyMark;
            bool gold = state == SlotState.Selected && showPick;
            bool locked = state == SlotState.Locked;
            string skin = gold ? "Exam_Slot_Fit_Selected"
                : locked || empty ? "Exam_Slot_Fit_Locked" : "Exam_Slot_Fit_Normal";
            if (slot.Skin != skin)
            {
                slot.Skin = skin;
                slot.Fill.sprite = Load(skin);
            }
            slot.Fill.color = Color.white;
            slot.Border.color = locked ? Color.clear
                : state == SlotState.Selected ? SlotPickBorder
                : state == SlotState.Hover ? new Color32(96, 132, 205, 255) : Color.clear;
            slot.Label.color = gold ? SlotPickText
                : locked ? SlotLockText : empty ? SlotLockText : Color.white;
            slot.Label.text = text ?? "";
            slot.Value = empty || showPick ? null : text;
        }

        public void SetToken(TokenView token, bool hover, bool selected, bool locked, bool pressed = false)
        {
            string skin = locked ? "Exam_Button_Locked"
                : selected ? (pressed ? "Exam_Key_SelectedPressed" : "Exam_Key_Selected")
                : pressed ? "Exam_Key_BluePressed"
                : hover ? "Exam_Key_BlueHover" : "Exam_Key_BlueNormal";
            if (token.Skin != skin)
            {
                token.Skin = skin;
                token.Fill.sprite = Load(skin);
            }
            token.Fill.color = Color.white;
            token.Border.color = !locked && (hover || selected || pressed)
                ? new Color32(247, 203, 102, 255) : Color.clear;
            token.Label.color = locked ? new Color32(132, 141, 160, 255)
                : selected ? KeyGoldText : Color.white;
            bool down = pressed && !locked;
            if (token.Pressed != down)
            {
                token.Pressed = down;
                token.Label.rectTransform.anchoredPosition = token.LabelOrigin + (down ? Vector2.down * 4f : Vector2.zero);
            }
        }

        public void SetButton(ButtonView button, bool hover, bool pressed, bool locked)
        {
            switch (button.Style)
            {
                case "key":
                    button.Fill.color = locked ? KeyLockFace : hover || pressed ? KeyGold : KeyFace;
                    button.Border.color = locked ? KeyLockLip : hover || pressed ? KeyGoldLip : KeyLip;
                    button.Label.color = locked ? KeyLockText : hover || pressed ? KeyGoldText : Color.white;
                    break;
                case "debug":
                case "light":
                    button.Fill.color = locked ? BtnLockFill : hover || pressed ? BtnLightHover : BtnLightFill;
                    button.Border.color = locked ? BtnLockBorder : BtnLightBorder;
                    button.Label.color = locked ? BtnLockText : BtnLightText;
                    break;
                default:
                    button.Fill.color = locked ? BtnLockFill : pressed ? BtnPrimaryBorder : hover ? BtnPrimaryHover : BtnPrimaryFill;
                    button.Border.color = locked ? BtnLockBorder : BtnPrimaryBorder;
                    button.Label.color = locked ? BtnLockText : Color.white;
                    break;
            }
        }

        public Vector2 MazeCenter(string cell)
        {
            SearchPuzzle.Split(cell, out int x, out int y);
            return new Vector2(MazeOriginX + (x + .5f) * MazeCellSize,
                MazeOriginY + (y + .5f) * MazeCellSize);
        }

        public void UpdateMazeFocus(Vector2 pointer, string current)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_screen, pointer, null, out var local);
            int x = Mathf.FloorToInt((local.x - MazeOriginX) / MazeCellSize);
            int y = Mathf.FloorToInt((-local.y - MazeOriginY) / MazeCellSize);
            string focus = x >= 0 && x < MazeW && y >= 0 && y < MazeH
                ? "指向 (" + x + "," + y + ")" + (SearchPuzzle.IsOpen(x, y) ? " · 通路" : " · 墙体")
                : !string.IsNullOrEmpty(current) ? "当前检查 (" + current + ")" : "指向格子查看坐标";
            if (focus == _focusedCell) return;
            _focusedCell = focus;
            SearchFocus.text = focus;
        }

        public void SetOutput(int tab, string title, string detail, string hint, OutputVisual visual = OutputVisual.None)
        {
            _outTitle[tab].text = title ?? "";
            _outDetail[tab].text = detail ?? "";
            _outHint[tab].text = hint ?? "";
            bool show = visual != OutputVisual.None;
            var icon = _outputIcons[tab];
            if (icon.gameObject.activeSelf != show) icon.gameObject.SetActive(show);
            if (_outputVisuals[tab] != visual)
            {
                _outputVisuals[tab] = visual;
                icon.rectTransform.localRotation = Quaternion.identity;
                icon.sprite = Load(visual == OutputVisual.Success ? "Exam_Run_Success"
                    : visual == OutputVisual.Failure ? "Exam_Run_Failed" : "Exam_Run_Running");
                var titleRect = _outTitle[tab].rectTransform;
                titleRect.anchoredPosition = new Vector2(show ? 52 : 16, -24);
                titleRect.sizeDelta = new Vector2(show ? 560 : 340, 40);
                var hintRect = _outHint[tab].rectTransform;
                hintRect.anchoredPosition = new Vector2(show ? 164 : 362, show ? 0 : -6);
                hintRect.sizeDelta = new Vector2(show ? 448 : 250, show ? 28 : 58);
            }
        }

        public void AnimateOutputIcons(float deltaTime)
        {
            for (int i = 0; i < _outputIcons.Length; i++)
                if (_outputVisuals[i] == OutputVisual.Running && _outputIcons[i].gameObject.activeInHierarchy)
                    _outputIcons[i].rectTransform.Rotate(0, 0, -180f * deltaTime);
        }

        public static void SetLine(Image image, float x1, float y1, float x2, float y2, float thickness)
        {
            var rt = image.rectTransform;
            float dx = x2 - x1, dy = y2 - y1;
            float len = Mathf.Sqrt(dx * dx + dy * dy);
            rt.anchoredPosition = new Vector2(x1, -y1);
            rt.sizeDelta = new Vector2(len, thickness);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-dy, dx) * Mathf.Rad2Deg);
        }

        public void Dispose()
        {
            DestroyOwned(_canvasObject);
            foreach (var pair in _rounded)
            {
                var sprite = pair.Value;
                if (!sprite) continue;
                DestroyOwned(sprite.texture);
                DestroyOwned(sprite);
            }
            _rounded.Clear();
        }

        static void DestroyOwned(Object value)
        {
            if (!value) return;
            if (Application.isPlaying) Object.Destroy(value);
            else Object.DestroyImmediate(value);
        }
    }
}
