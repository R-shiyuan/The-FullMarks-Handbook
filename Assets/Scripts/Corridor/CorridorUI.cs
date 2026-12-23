using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace University.Corridor
{
    public enum CorridorPanel { None, Welcome, Pause, Help, Records, Restart, Exit }

    // Code-built UI, like the other project scenes. Input is deliberately handled by the Director.
    public sealed class CorridorUI : IDisposable
    {
        public const float DesignWidth=1600, DesignHeight=900;
        public readonly RectTransform Root, Stage, Toolbar, Overlay;
        public readonly CorridorGraphic Graphic, Actor;
        int _shownStars=-1,_shownEditing=-2,_shownAngle=-1,_shownPosition=-1;
        readonly TMP_Text _posterLabel,_windowLabel;
        Vector2 _viewportSize;
        public readonly Dictionary<string, RectTransform> Buttons=new Dictionary<string, RectTransform>();
        readonly Dictionary<string,Image> _buttonImages=new Dictionary<string,Image>();
        readonly Dictionary<string,TMP_Text> _buttonTexts=new Dictionary<string,TMP_Text>();
        public readonly RectTransform AngleTrack,PositionTrack;
        readonly RectTransform _angleFill,_positionFill,_angleKnob,_positionKnob,_positionRow;
        readonly TMP_Text _objective,_stars,_context,_door,_toast,_angleValue,_positionValue,_controls,_title,_body,_recordHint,_intro;
        readonly RectTransform _contextRoot;
        readonly TMP_FontAsset _font;
        readonly GameObject _canvas;
        static readonly Color Ink=new Color32(15,27,36,246);
        static readonly Color Soft=new Color32(164,189,190,255);
        static readonly Color Text=new Color32(225,234,225,255);
        static readonly Color Gold=new Color32(236,206,143,255);
        readonly Image _modalBg;
        public CorridorPanel Panel { get; private set; }
        public bool RecordNotification;
        int _recordCount, _bookCount;

        public CorridorUI(Transform owner,TMP_FontAsset font)
        {
            _font=font;
            _canvas=new GameObject("CorridorCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            _canvas.transform.SetParent(owner,false);
            var canvas=_canvas.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=60;
            var scaler=_canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            Root=Make((RectTransform)_canvas.transform,"DesignRoot",1600,900,0,0);
            Stretch(Root);
            Stage=Make(Root,"WorldViewport",0,0,0,0);Stretch(Stage);Stage.gameObject.AddComponent<RectMask2D>();
            var drawing=Make(Stage,"PlaceholderWorld",0,0,0,0);Stretch(drawing);drawing.gameObject.AddComponent<Canvas>();
            Graphic=drawing.gameObject.AddComponent<CorridorGraphic>();Graphic.raycastTarget=false;
            var actor=Make(Stage,"Actor",0,0,0,0);Stretch(actor);actor.gameObject.AddComponent<Canvas>();
            Actor=actor.gameObject.AddComponent<CorridorGraphic>();Actor.ActorOnly=true;Actor.raycastTarget=false;
            _door=Label(Stage,"MeetingSign","分享会",18,Text,72,32,112,858);
            _posterLabel=Label(Stage,"PosterLabel","天文社海报",17,Gold,150,30,0,0,TextAlignmentOptions.Center);
            _windowLabel=Label(Stage,"WindowLabel","打开的窗户",17,Soft,150,30,0,0,TextAlignmentOptions.Center);
            _contextRoot=Make(Stage,"InteractionPrompt",270,42,0,0);_contextRoot.gameObject.AddComponent<Canvas>();Paint(_contextRoot,Ink);
            _context=Label(_contextRoot,"Label","",20,Gold,254,38,8,2,TextAlignmentOptions.Center);
            _objective=Label(Root,"Objective","目的地\n上层分享会",22,Text,220,72,30,30);
            _stars=Label(Root,"Stars","星星  0 / 5",19,Gold,180,30,30,114);
            Button(Root,"menu","菜单  Esc",140,44,1430,28);
            Button(Root,"records","记录  J",140,44,1430,822);
            _recordHint=Label(Root,"RecordHint","",17,Gold,180,46,1390,764,TextAlignmentOptions.Right);
            _toast=Label(Root,"Toast","",21,Text,940,44,330,658,TextAlignmentOptions.Center);
            _intro=Label(Root,"IntroSkip","F 跳过镜头",18,Soft,300,34,650,82,TextAlignmentOptions.Center);
            Anchor(Buttons["menu"],new Vector2(1,1),new Vector2(1,1),new Vector2(-30,-28));
            Anchor(Buttons["records"],new Vector2(1,0),new Vector2(1,0),new Vector2(-30,28));
            Anchor(_recordHint.rectTransform,new Vector2(1,0),new Vector2(1,0),new Vector2(-30,82));
            Anchor(_toast.rectTransform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,196));
            Anchor(_intro.rectTransform,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-82));
            Toolbar=Make(Root,"MirrorControls",1000,154,0,0);Toolbar.gameObject.AddComponent<Canvas>();
            Anchor(Toolbar,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,24));Paint(Toolbar,Ink);
            Paint(Make(Toolbar,"Accent",3,126,0,14),Gold);
            Label(Toolbar,"Heading","镜面调整",22,Gold,150,34,22,10);
            _controls=Label(Toolbar,"Keys","",17,Soft,670,32,190,12);
            Label(Toolbar,"AngleLabel","角度",19,Text,72,32,22,56);
            AngleTrack=Track(Toolbar,"Angle",540,14,100,66,out _angleFill,out _angleKnob);
            _angleValue=Label(Toolbar,"AngleValue","",19,Gold,72,32,650,56);
            Button(Toolbar,"minus","−1°",60,36,728,52);Button(Toolbar,"plus","+1°",60,36,796,52);
            _positionRow=Make(Toolbar,"CartControls",730,40,22,100);
            Label(_positionRow,"PositionLabel","推移",19,Text,72,32,0,2);
            PositionTrack=Track(_positionRow,"Position",540,14,78,12,out _positionFill,out _positionKnob);
            _positionValue=Label(_positionRow,"PositionValue","",18,Soft,90,32,632,2);
            Button(Toolbar,"undo","撤销 Z",108,38,870,56);Button(Toolbar,"release","松开 F",108,38,870,104);
            Overlay=Make(Root,"ModalOverlay",0,0,0,0);Stretch(Overlay);_modalBg=Paint(Overlay,new Color32(3,9,15,218));
            var sheet=Make(Overlay,"Sheet",840,620,0,0);Anchor(sheet,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero);Paint(sheet,Ink);Paint(Make(sheet,"Accent",4,548,0,36),Gold);
            _title=Label(sheet,"Title","",30,Gold,744,54,48,32);
            _body=Label(sheet,"Body","",22,Text,744,400,48,108,TextAlignmentOptions.TopLeft);
            Button(sheet,"primary","开始探索",196,48,48,530);
            Button(sheet,"secondary","操作说明",196,48,270,530);
            Button(sheet,"tertiary","重新开始",196,48,492,530);
            Show(CorridorPanel.Welcome,null);
        }
        public static RectTransform Make(RectTransform parent,string name,float w,float h,float x,float y)
        {
            var rt=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;rt.SetParent(parent,false);
            rt.anchorMin=rt.anchorMax=new Vector2(0,1);rt.pivot=new Vector2(0,1);rt.sizeDelta=new Vector2(w,h);rt.anchoredPosition=new Vector2(x,-y);return rt;
        }
        static void Stretch(RectTransform rt)
        {
            rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.pivot=new Vector2(0,1);rt.offsetMin=rt.offsetMax=Vector2.zero;
        }
        static void Anchor(RectTransform rt,Vector2 anchor,Vector2 pivot,Vector2 position)
        {
            rt.anchorMin=rt.anchorMax=anchor;rt.pivot=pivot;rt.anchoredPosition=position;
        }
        public void ConfigureViewport(CorridorModel m)
        {
            var size=Stage.rect.size;
            if(size.x<=0||size.y<=0||size==_viewportSize)return;
            _viewportSize=size;m.CameraHeight=CorridorModel.Width*size.y/size.x;
            m.CameraY=Mathf.Clamp(m.CameraY,0,Mathf.Max(0,CorridorModel.Height-m.CameraHeight));
        }
        static Image Paint(RectTransform rt,Color color){var i=rt.gameObject.AddComponent<Image>();i.color=color;i.raycastTarget=false;return i;}
        TMP_Text Label(RectTransform parent,string name,string text,int size,Color color,float w,float h,float x,float y,TextAlignmentOptions align=TextAlignmentOptions.Left)
        {
            var t=Make(parent,name,w,h,x,y).gameObject.AddComponent<TextMeshProUGUI>();t.font=_font;t.text=text;
            t.fontSize=size;t.color=color;t.alignment=align;t.enableAutoSizing=false;t.textWrappingMode=TextWrappingModes.Normal;
            t.overflowMode=TextOverflowModes.Overflow;t.raycastTarget=false;t.richText=false;return t;
        }
        void Button(RectTransform parent,string id,string label,float w,float h,float x,float y)
        {
            var rt=Make(parent,id,w,h,x,y);Buttons.Add(id,rt);_buttonImages.Add(id,Paint(rt,new Color32(42,64,73,255)));
            _buttonTexts.Add(id,Label(rt,"Text",label,20,Text,w-12,h,6,0,TextAlignmentOptions.Center));
        }
        RectTransform Track(RectTransform parent,string name,float w,float h,float x,float y,out RectTransform fill,out RectTransform knob)
        {
            var hit=Make(parent,name+"Slider",w,34,x,y-10);Paint(Make(hit,"Track",w,4,0,15),new Color32(72,94,100,255));
            fill=Make(hit,"Fill",0,4,0,15);Paint(fill,Gold);knob=Make(hit,"Handle",12,22,-6,6);Paint(knob,Text);return hit;
        }
        public bool Hit(RectTransform rt,Vector2 screen)=>rt!=null&&rt.gameObject.activeInHierarchy&&RectTransformUtility.RectangleContainsScreenPoint(rt,screen,null);
        public string ButtonAt(Vector2 screen)
        {
            foreach(var b in Buttons)if(Hit(b.Value,screen))return b.Key;
            return null;
        }
        public float SliderValue(RectTransform track,Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(track,screen,null,out var p);return Mathf.Clamp01((p.x-track.rect.xMin)/track.rect.width);
        }
        public void Hover(string id,string pressed)
        {
            foreach(var pair in _buttonImages)pair.Value.color=pair.Key==pressed?new Color32(103,107,77,255):pair.Key==id?new Color32(67,88,91,255):new Color32(42,64,73,255);
        }
        void Slider(RectTransform fill,RectTransform knob,RectTransform track,float value)
        {
            fill.sizeDelta=new Vector2(track.rect.width*value,4);knob.anchoredPosition=new Vector2(track.rect.width*value-6,-6);
        }
        void ModalButton(string id,string text,bool visible){Buttons[id].gameObject.SetActive(visible);_buttonTexts[id].text=text;}
        public void Show(CorridorPanel panel,CorridorModel m)
        {
            Panel=panel;Overlay.gameObject.SetActive(panel!=CorridorPanel.None);
            if(panel==CorridorPanel.None)return;
            ModalButton("primary","返回",true);ModalButton("secondary","操作说明",false);ModalButton("tertiary","重新开始",false);
            switch(panel)
            {
                case CorridorPanel.Welcome:
                    _title.text="循光 · 回廊";
                    _body.text="分享会在楼上。\n\n沿着光照亮的路向上走，靠近镜子时按 F 操作。转动镜面，试着接通下一段道路。\n\nA / D 移动　W / S 攀爬　空格跳跃\n\n掉入黑暗会回到最近的落脚点，已调整的光路保留。";
                    ModalButton("primary","开始探索",true);ModalButton("secondary","操作说明",true);break;
                case CorridorPanel.Pause:
                    _title.text="已暂停";_body.text="回廊暂时安静下来。\n\n继续后会保留当前位置与光路。";
                    ModalButton("primary","继续",true);ModalButton("secondary","操作说明",true);ModalButton("tertiary","重新开始",true);break;
                case CorridorPanel.Help:
                    _title.text="操作说明";
                    _body.text="探索\nA / D 或左右键移动；W / S 或上下键攀爬；空格跳跃。\n\n镜子\nF 操作 / 松开，Q / E 转动，Shift 慢调；带轮镜座用 A / D 推移。也可拖动底部滑条、点击微调按钮；Z 撤销调整。\n\n光与记录\n只能在亮处行动。薄平台不挡光，实墙阻挡人和光。星星无需集齐；收集经验星星会更新宝典。J 查看记录，Esc / P 暂停。出口需按 F 确认。";break;
                case CorridorPanel.Records:
                    RecordNotification=false;
                    _title.text="探索记录";
                    _body.text="满分宝典\n"+(m.Book.Count==0?"尚未记录新的经验。":string.Join("\n",m.Book.ConvertAll(x=>"• "+x)))+
                        "\n\n日记\n"+(m.Diary.Count==0?"尚未记录新的见闻。":string.Join("\n",m.Diary.ConvertAll(x=>"• "+x)));break;
                case CorridorPanel.Restart:
                    _title.text="重新开始这一关？";_body.text="当前位置、镜面调整、本轮星星和记录将重置。\n\n这只影响本关的试玩状态，不修改其它关卡或全局存档。";
                    ModalButton("primary","取消",true);ModalButton("secondary","确认重开",true);break;
                case CorridorPanel.Exit:
                    bool a=m.Route=="A";_title.text=a?"抵达分享会":"月光之外";
                    _body.text=(a?"门后的分享会即将开始。你沿着照亮的道路，来到了这里。\n\n本轮已完成回廊探索，此处预留分享会剧情。":"你顺着月光来到外部开口，选择走向观星区域。\n\n本轮只做到这处入口，尚未接入观星玩法。")+"\n\n已收集星星："+m.Stars.Count+" / 5\n本轮记录仅保存在当前试玩中，未写入全局存档。";
                    ModalButton("primary","查看记录",true);ModalButton("tertiary","重新开始",true);break;
            }
        }
        public void Refresh(CorridorModel m,float dt)
        {
            ConfigureViewport(m);
            Graphic.Model=m;Graphic.Refresh(dt);Actor.Model=m;Actor.Refresh(dt);
            if(_shownStars!=m.Stars.Count){_shownStars=m.Stars.Count;_stars.SetText("星星  {0} / 5",_shownStars);}
            bool editing=m.CanPlay&&m.Editing>=0&&Panel==CorridorPanel.None;
            Toolbar.gameObject.SetActive(editing);
            if(editing)
            {
                var mirror=m.Mirrors[m.Editing];_positionRow.gameObject.SetActive(mirror.Cart);
                _controls.text=mirror.Cart?"Q / E 转动 · A / D 推移 · Shift 慢调":"Q / E 转动 · Shift 慢调 · 鼠标可拖动滑条";
                int angle=Mathf.RoundToInt(mirror.Angle*10),position=Mathf.RoundToInt(mirror.X*10);
                bool objectChanged=_shownEditing!=m.Editing;
                if(objectChanged||angle!=_shownAngle){_angleValue.SetText("{0:0.0}°",mirror.Angle);Slider(_angleFill,_angleKnob,AngleTrack,mirror.Angle/360);_shownAngle=angle;}
                if(mirror.Cart&&(objectChanged||position!=_shownPosition)){
                    _positionValue.SetText("{0:0} / {1:0}",mirror.X-mirror.Min,mirror.Max-mirror.Min);
                    Slider(_positionFill,_positionKnob,PositionTrack,(mirror.X-mirror.Min)/(mirror.Max-mirror.Min));_shownPosition=position;
                }
                _shownEditing=m.Editing;
                _buttonImages["undo"].color=m.CanUndo?new Color32(42,64,73,255):new Color32(24,37,43,255);
            }
            int near=m.NearMirror();
            bool prompt=m.CanPlay&&m.Editing<0&&Panel==CorridorPanel.None&&(m.Endpoint()!=null||(near>=0&&Mathf.Abs(m.Player.y-m.Mirrors[near].Floor)<8));
            _contextRoot.gameObject.SetActive(prompt);
            if(prompt)
            {
                Vector2 p=m.Player;string end=m.Endpoint();
                if(end!=null){_context.text=end=="A"?"F  进入分享会":"F  向外看";p=end=="A"?new Vector2(129,870):new Vector2(CorridorUpperLayout.MoonX,245);}
                else{var mirror=m.Mirrors[near];p=new Vector2(mirror.X,mirror.Y-68);_context.text=mirror.Concealed&&!mirror.Active?"F  查看物件":"F  操作镜子";}
                float scale=Stage.rect.width/CorridorModel.Width;
                float x=Mathf.Clamp(p.x*scale-135,8,Stage.rect.width-278),y=Mathf.Clamp((p.y-m.CameraY)*scale-42,8,Stage.rect.height-50);
                _contextRoot.anchoredPosition=new Vector2(x,-y);
            }
            float worldScale=Stage.rect.width/CorridorModel.Width;
            WorldLabel(_posterLabel,CorridorUpperLayout.PosterX,875,m,worldScale,true);
            WorldLabel(_windowLabel,CorridorUpperLayout.WindowX,794,m,worldScale,true);
            _door.rectTransform.anchoredPosition=new Vector2(129*worldScale-36,-(854-m.CameraY)*worldScale);
            _door.gameObject.SetActive(854>=m.CameraY&&854<m.CameraY+m.CameraHeight);
            _toast.text=m.ToastTime>0&&Panel==CorridorPanel.None?m.Toast:"";
            _intro.gameObject.SetActive(m.Intro>0&&Panel==CorridorPanel.None);
            int records=m.Book.Count+m.Diary.Count;
            if(records<_recordCount)RecordNotification=false;
            else if(m.Book.Count>_bookCount&&Panel!=CorridorPanel.Records)RecordNotification=true;
            _recordCount=records;_bookCount=m.Book.Count;
            _recordHint.text=RecordNotification?"有新记录":"";
            Buttons["menu"].gameObject.SetActive(m.Running&&m.Route==null&&Panel==CorridorPanel.None);
            Buttons["records"].gameObject.SetActive(m.Running&&m.Route==null&&Panel==CorridorPanel.None);
            _objective.gameObject.SetActive(Panel==CorridorPanel.None);_stars.gameObject.SetActive(Panel==CorridorPanel.None);
            _recordHint.gameObject.SetActive(Panel==CorridorPanel.None);
        }
        void WorldLabel(TMP_Text label,float x,float y,CorridorModel m,float scale,bool useLandingLight=false)
        {
            label.rectTransform.anchoredPosition=new Vector2(x*scale-75,-(y-m.CameraY)*scale);
            label.gameObject.SetActive(y>=m.CameraY&&y<m.CameraY+m.CameraHeight&&m.LitAt(new Vector2(x,useLandingLight?CorridorUpperLayout.FloorY-18:y+18)));
        }
        public void Dispose(){if(_canvas)UnityEngine.Object.Destroy(_canvas);}
    }
}
