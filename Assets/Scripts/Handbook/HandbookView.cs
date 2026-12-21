using UnityEngine;
using UnityEngine.UI;
using static University.StageUI;
using static University.Handbook.HandbookRecords;
using static University.Handbook.HandbookPage;

namespace University.Handbook
{
    internal sealed class HandbookView
    {
        public readonly RectTransform Root, Bar, Open, Menu, Book, Close, Options, Continue, Read, Previous, Next;
        public readonly RectTransform[] Tabs = new RectTransform[3], YearsIndex = new RectTransform[4];
        public readonly CanvasGroup Window;
        public readonly HandbookPage Left, Right;
        public readonly PaperPose Pose = new();
        readonly HandbookPage _turnLeft, _turnRight;
        readonly RectTransform _tools, _leftBoard, _bookmark;
        readonly Text _counter;
        readonly PageShadow _shadow;
        readonly Image _veil;
        readonly HandbookRecords _data;
        static readonly Color Dark = new Color32(36,49,53,245);
        static readonly Color Slip = new Color32(195,207,203,255);

        public HandbookView(HandbookRecords records)
        {
            _data = records;
            Root = Rect(null, "满分宝典");
            var canvas = Root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 350;
            var scaler = Root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600,900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            Bar = Rect(Root, "常驻入口", 240, 62, -154, -60, 1, 1);
            Open = Rect(Bar, "宝典入口", 168, 58, -34, 0);
            Paint(Open, Dark);
            Label(Rect(Open, "名称", 116, 50, 19), "满分宝典", 23, Stock, true);
            for (int s = -1; s <= 1; s+=2)
            {
                var leaf = Rect(Open, "书页", 14, 21, -51 + s*8, 0);
                leaf.localRotation = Quaternion.Euler(0,0,s*8);
                Paint(leaf, Stock);
            }
            _bookmark = Rect(Open, "新记录", 8, 20, -44, 9);
            Paint(_bookmark, Gold);
            Menu = Rect(Bar, "系统菜单", 63, 58, 85);
            Paint(Menu, Dark);
            for (int i = -1; i <= 1; i++) Paint(Rect(Menu, "菜单线", 26, 3, 0, i*8), Stock);

            _veil = Paint(Rect(Root, "背景遮罩"), new Color(.045f,.075f,.095f,.56f));
            Book = Rect(Root, "双页",1040,620,0,-8);
            Window = Book.gameObject.AddComponent<CanvasGroup>();
            _tools = Rect(Book, "索引",1040,620);
            for (int i = 0; i < Tabs.Length; i++)
                Tabs[i] = Button(_tools, SectionNames[i], 120, 61, -439+i*126, 344);
            for (int i = 0; i < YearsIndex.Length; i++)
                YearsIndex[i] = Button(_tools, Years[i], 98, 65, 574, 216-i*73);
            _counter = Label(Rect(_tools, "组数",140,42,0,-374), "", 23, Stock,true);
            Previous = Button(_tools,"‹   上一页",134,49,-169,-373);
            Next = Button(_tools,"下一页   ›",134,49,169,-373);
            Label(Rect(_tools,"操作",590,35,0,-417), "拖动页边翻页    ·    A / D 翻页    ·    B 合上", 18,Stock);
            if (_data.Preview)
                Label(Rect(_tools, "样张标识",180,40,433,345), "翻页预览",19,Stock).alignment = TextAnchor.MiddleRight;

            _leftBoard = Board(-1);
            Board(1);
            Texture atlas = Resources.Load<Texture2D>("HandbookSketches");
            Left = new HandbookPage(Book,-1,atlas,false);
            Right = new HandbookPage(Book,1,atlas,false);
            _shadow = Rect(Book,"页下投影",1040,620).gameObject.AddComponent<PageShadow>();
            _shadow.Pose = Pose;
            _shadow.raycastTarget = false;
            _turnLeft = new HandbookPage(Book,-1,atlas,true);
            _turnRight = new HandbookPage(Book,1,atlas,true);
            Close = Rect(Root,"合上",126,54,-98,-57,1,1);
            Paint(Close,Dark);
            Label(Rect(Close, "标题"), "×   合上",22,Stock);
            Options = Rect(Root,"系统菜单",414,321);
            Paint(Options,Dark);
            Label(Rect(Options,"暂停",300,55,0,99),"已暂停",30,Stock,true);
            Continue = Button(Options,"继续游戏",320,60,0,12);
            Read = Button(Options,"打开满分宝典",320,60,0,-67);
            Label(Rect(Options,"取消",300,36,0,-128),"Esc  返回",18,Slip);
            Hide();
        }

        RectTransform Board(int side)
        {
            var half = Rect(Book,"装订",538,650);
            half.pivot = new Vector2(side < 0 ? 1 : 0, .5f);
            half.anchoredPosition = Vector2.zero;
            for (int j = 4; j > 0; j--)
                Paint(Rect(half,"桌面投影",538+4*j,650+5*j,0,-10-j*3), new Color(0,0,0,.085f));
            Paint(Rect(half, "封底",538,654,0,-6), new Color32(61,77,81,255));
            for (int i = 3; i > 0; i--)
            {
                Paint(Rect(half, "页边",520+i*2,622,(-9+i)*side,-i*4), new Color32(163,169,162,255));
                Paint(Rect(half, "叠纸",520+i*2,619,(-9+i)*side,-i*4+1), new Color32(227,227,217,255));
            }
            return half;
        }

        static RectTransform Button(Transform parent, string name, float w, float h, float x, float y)
        {
            var rt = Rect(parent,name,w,h,x,y);
            Paint(rt,Stock);
            Label(Rect(rt,"文字"),name,22,Print,true);
            return rt;
        }

        public void RefreshBar()
        {
            Open.gameObject.SetActive(_data.Owned);
            _bookmark.gameObject.SetActive(_data.Unread);
        }

        public void Hide()
        {
            _veil.gameObject.SetActive(false);
            Book.gameObject.SetActive(false);
            Close.gameObject.SetActive(false);
            Options.gameObject.SetActive(false);
            Bar.gameObject.SetActive(true);
            RefreshBar();
        }

        public void MenuOnly()
        {
            Hide();
            Bar.gameObject.SetActive(false);
            Options.gameObject.SetActive(true);
            Read.gameObject.SetActive(_data.Owned);
            _veil.gameObject.SetActive(true);
            Veil(1);
        }

        void Veil(float t) => _veil.color = new Color(.045f,.075f,.095f,.56f*t);

        static void Tab(RectTransform tab, bool show, bool selected)
        {
            tab.gameObject.SetActive(show);
            tab.GetComponent<Image>().color = selected ? Stock : Slip;
            tab.GetComponentInChildren<Text>(true).color = selected ? Accent : Print;
        }

        public void AtRest(int index)
        {
            Left.Show(_data,index);
            Right.Show(_data,index);
            _turnLeft.Root.gameObject.SetActive(false);
            _turnRight.Root.gameObject.SetActive(false);
            _shadow.enabled = false;
            _tools.gameObject.SetActive(true);
            _leftBoard.gameObject.SetActive(true);
            _leftBoard.localScale = Vector3.one;
            Close.gameObject.SetActive(true);
            Book.localScale = Vector3.one;
            Window.alpha = 1;
            Veil(1);
            Spread entry = _data[index];
            for (int i=0;i<Tabs.Length;i++)
                Tab(Tabs[i],_data.First(entry.Year,(Section)i)>=0, (int)entry.Tab==i);
            for (int i=0;i<YearsIndex.Length;i++)
                Tab(YearsIndex[i],_data.First(i)>=0, entry.Year==i);
            Previous.gameObject.SetActive(_data.Adjacent(index,-1)>=0);
            Next.gameObject.SetActive(_data.Adjacent(index,1)>=0);
            _counter.text = (index - _data.First(entry.Year,entry.Tab) + 1) + "   /   " + _data.Count(entry);
        }

        public void Begin(int from, int target, bool cover)
        {
            Options.gameObject.SetActive(false);
            Bar.gameObject.SetActive(false);
            Book.gameObject.SetActive(true);
            _veil.gameObject.SetActive(true);
            Pose.Direction = cover || target > from ? 1 : -1;
            Pose.HardCover = cover;
            Pose.Tilt = cover ? 0 : -.65f;
            int early = Mathf.Min(from,target), late = Mathf.Max(from,target);
            Left.Show(_data,early);
            Right.Show(_data,late);
            _turnLeft.Show(_data,late,Pose);
            _turnRight.Show(_data,early,Pose,cover);
            // 外缘在上，内侧的卷曲背面在下。底下两页在整次翻动中保持静止。
            (Pose.Direction > 0 ? _turnRight : _turnLeft).Root.SetAsLastSibling();
            _shadow.enabled = true;
            if (cover)
            {
                Left.Root.gameObject.SetActive(false);
                _tools.gameObject.SetActive(false);
                Close.gameObject.SetActive(false);
            }
        }

        public void Bend(float progress)
        {
            Pose.Progress = progress;
            if (Pose.HardCover)
            {
                float open = Mathf.Max(0,-Mathf.Cos(Mathf.PI * progress));
                _leftBoard.localScale = new Vector3(open,1,1);
                _leftBoard.gameObject.SetActive(open > .001f);
            }
            _turnLeft.Refresh();
            _turnRight.Refresh();
            _shadow.SetVerticesDirty();
        }

        public void Cover(float t)
        {
            float appear = Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.18f));
            Window.alpha = appear;
            // 封面淡入淡出时不画内页，避免两层 Canvas 图文透叠。
            Right.Root.gameObject.SetActive(t >= .18f);
            Veil(appear);
            Book.localScale = Vector3.one * Mathf.Lerp(.92f,1,appear);
            float u = Mathf.InverseLerp(.18f,1,t);
            Bend(Mathf.SmoothStep(0,1,u));
        }
    }
}
