using System;
using University.Moon;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace University.MoonV15
{
    public sealed partial class MoonUI : IDisposable
    {
        public readonly RectTransform Root;public readonly MoonGraphic Graphic;
        MoonRoofWorld _world;RawImage _roofView;MoonGraphic _roofSky;RectTransform _mapView,_openingCaption;
        public void AttachWorld(MoonRoofWorld world)
        {
            _world=world;_roofSky=Rect(Root,"RoofSky",new Rect(0,0,1120,680)).gameObject.AddComponent<MoonGraphic>();_roofSky.Skin=_skin;_roofSky.Model=_model;_roofSky.RoofWorld=world;_roofSky.RoofSkyOnly=true;_roofSky.raycastTarget=false;_roofSky.transform.SetSiblingIndex(1);_roofView=Image(Root,"NativeRoof",new Rect(0,0,1120,680),world.Target);_roofView.transform.SetSiblingIndex(2);
            Button(_hud,"map","屋顶地图 · M",new Rect(25,620,120,36));
            _openingCaption=Rect(_overlay,"Arrival",new Rect(78.4f,61.2f,650,120));Label(_openingCaption,"Eyebrow","大三 · 长期观测计划",new Rect(0,0,600,30),12,ColorOf("a6bbc4"));Label(_openingCaption,"Title","把月亮留在纸上",new Rect(0,46,600,55),30,ColorOf("eee6d0"));
            Button(_openingCaption,"skipOpening","跳过 · 空格",new Rect(760,500,130,36));
        }
        readonly TMP_FontAsset _font;readonly MoonSkin _skin;readonly MoonModel _model;
        readonly List<Control> _controls=new List<Control>();readonly Dictionary<int,Texture2D> _photos=new Dictionary<int,Texture2D>();
        RectTransform _hud,_overlay,_modal,_content,_viewport,_transition,_receipt,_near,_scope,_roof,_intro,_pause,_noticeBox;
        TextMeshProUGUI _date,_location,_weather,_speed,_targetName,_targetDesc,_targetState,_count,_endLabel,_hint,_movement,_zoomLabel,_notice,_nearText,_transitionDate,_transitionTarget,_transitionEyebrow;
        readonly RawImage[] _dots=new RawImage[6];readonly Image[] _dotBorders=new Image[6];RawImage _target;Image _sliderFill;RectTransform _knob;
        RawImage _receiptImage;TextMeshProUGUI _receiptTitle,_receiptDetail;
        int _revision=-1,_lastPhoto=-1;float _scroll,_maxScroll;string _panel="",_hover,_focus;Control _pressed;Vector2 _down,_previous;bool _dragging,_slider,_sceneDrag,_wait;float _lastSlotClick=-10;int _lastSlot=-1;
        RectTransform _dragGhost;public Texture2D Work {get;private set;}public bool TitleEditing;public string Focus=>_focus;
        public bool Waiting=>_wait;public Action<string> Command;public Action<float> Wheel;
        static readonly Color Ink=ColorOf("f0ede4"),Dim=ColorOf("b3c2c8"),Gold=ColorOf("e0c58d"),Paper=ColorOf("e6dfcc"),PaperInk=ColorOf("293d3b");
        Sprite _rounded;Texture2D _roundedTexture;
        sealed class Control {public string Id;public RectTransform Rect;public Image Image;public bool Enabled=true;public Color Base,Hover;public string Group;}
        public MoonUI(Transform parent,TMP_FontAsset font,MoonSkin skin,MoonModel model)
        {
            _font=font;_skin=skin;_model=model;
            var go=new GameObject("MoonCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));go.transform.SetParent(parent,false);var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=30;var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1120,680);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            var back=Rect(go.transform,"Letterbox",new Rect(0,0,0,0));back.anchorMin=Vector2.zero;back.anchorMax=Vector2.one;back.sizeDelta=Vector2.zero;Paint(back,ColorOf("050d16"));
            Root=Rect(go.transform,"Stage",new Rect(0,0,1120,680));Root.anchorMin=Root.anchorMax=new Vector2(.5f,.5f);Root.pivot=new Vector2(.5f,.5f);Root.anchoredPosition=Vector2.zero;
            var view=Rect(Root,"WorldViewport",new Rect(0,0,1120,680));view.gameObject.AddComponent<RectMask2D>();Graphic=Rect(view,"World",new Rect(0,0,1120,680)).gameObject.AddComponent<MoonGraphic>();Graphic.Skin=skin;Graphic.Model=model;Graphic.raycastTarget=false;
            BuildHud();_overlay=Rect(Root,"Overlay",new Rect(0,0,1120,680));BuildIntro();BuildPause();BuildTransition();Refresh(0,false);
        }
        public static Color ColorOf(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
        public static RectTransform Rect(Transform parent,string name,Rect r)
        {var t=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;t.SetParent(parent,false);t.anchorMin=t.anchorMax=new Vector2(0,1);t.pivot=new Vector2(0,1);t.anchoredPosition=new Vector2(r.x,-r.y);t.sizeDelta=r.size;return t;}
        Sprite Rounded
        {
            get{if(_rounded)return _rounded;_roundedTexture=new Texture2D(32,32,TextureFormat.RGBA32,false);var a=new Color32[1024];for(int y=0;y<32;y++)for(int x=0;x<32;x++){float dx=Mathf.Max(8-x,x-23),dy=Mathf.Max(8-y,y-23);float d=Mathf.Sqrt(Mathf.Pow(Mathf.Max(0,dx),2)+Mathf.Pow(Mathf.Max(0,dy),2));a[y*32+x]=new Color32(255,255,255,(byte)Mathf.RoundToInt(Mathf.Clamp01(8-d)*255));}_roundedTexture.SetPixels32(a);_roundedTexture.Apply();_rounded=Sprite.Create(_roundedTexture,new Rect(0,0,32,32),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(9,9,9,9));return _rounded;}
        }
        Image Paint(RectTransform r,Color color,bool rounded=false){var image=r.gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;if(rounded){image.sprite=Rounded;image.type=UnityEngine.UI.Image.Type.Sliced;}return image;}
        public TextMeshProUGUI Label(Transform p,string name,string text,Rect r,float size,Color color,TextAlignmentOptions alignment=TextAlignmentOptions.TopLeft,bool bold=false)
        {var t=Rect(p,name,r).gameObject.AddComponent<TextMeshProUGUI>();t.font=_font;t.text=text;t.fontSize=size;t.color=color;t.alignment=alignment;t.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;t.enableAutoSizing=false;t.textWrappingMode=TextWrappingModes.Normal;t.overflowMode=TextOverflowModes.Overflow;t.richText=false;t.raycastTarget=false;t.margin=Vector4.zero;return t;}
        RawImage Image(Transform p,string name,Rect r,Texture texture,Rect? uv=null)
        {var image=Rect(p,name,r).gameObject.AddComponent<RawImage>();image.texture=texture;image.uvRect=uv??new Rect(0,0,1,1);image.raycastTarget=false;return image;}
        RawImage Layer(Transform p,string name,Rect r){var l=_skin.Find(name);return Image(p,name,r,_skin.Atlas,l.UV);}
        Control Button(Transform p,string id,string text,Rect r,bool primary=false,bool paper=false,bool enabled=true,string group=null)
        {
            var rt=Rect(p,id,r);Color border=paper?(primary?ColorOf("315c54"):ColorOf("95a195")):primary?ColorOf("f1dcae"):ColorOf("8da39770");Paint(rt,border,true);
            var inner=Rect(rt,"Face",new Rect(1,1,r.width-2,r.height-2));Color bg=paper?(primary?ColorOf("315c54"):ColorOf("d4d0bc")):primary?ColorOf("e2c992"):ColorOf("10232ee8");var face=Paint(inner,bg,true);
            var label=Label(rt,"Text",text,new Rect(6,0,r.width-12,r.height),12.88f,paper?(primary?ColorOf("f5efd9"):ColorOf("294a44")):primary?ColorOf("1c2a2d"):Ink,TextAlignmentOptions.Midline,primary);label.textWrappingMode=TextWrappingModes.NoWrap;
            if(!enabled){var cg=rt.gameObject.AddComponent<CanvasGroup>();cg.alpha=.42f;}
            var c=new Control{Id=id,Rect=rt,Image=face,Enabled=enabled,Base=bg,Hover=paper?ColorOf(primary?"40746a":"c9c8b3"):ColorOf(primary?"efd9a8":"3a4d58"),Group=group};_controls.Add(c);return c;
        }
        void Region(Transform p,string id,Rect r,string group=null){_controls.Add(new Control{Id=id,Rect=Rect(p,id,r),Group=group});}
        void BuildHud()
        {
            _hud=Rect(Root,"HUD",new Rect(0,0,1120,680));Label(_hud,"Eyebrow","屋顶观测 / 月相计划",new Rect(28,27,350,18),10,ColorOf("b1c6ce"));
            _date=Label(_hud,"Date","",new Rect(28,53,600,36),23,Ink);_location=Label(_hud,"Location","",new Rect(28,91,400,21),12,ColorOf("c0cfd2"));_weather=Label(_hud,"Weather","",new Rect(28,118,100,21),12,ColorOf("dbdac6"));_speed=Label(_hud,"TimeSpeed","",new Rect(119,119,260,20),11,ColorOf("97b3be"));
            Button(_hud,"menu","菜单 ≡",new Rect(1029,24,65,36));Label(_hud,"Objective","本次目标",new Rect(860,99,160,20),11,ColorOf("b5cbc9"));_targetState=Label(_hud,"TargetState","",new Rect(1010,99,82,20),11,Gold,TextAlignmentOptions.TopRight);
            _target=Layer(_hud,"Moon-0-0",new Rect(863.5f,129.5f,46,46));_targetName=Label(_hud,"TargetName","",new Rect(923,129,169,25),16,Ink,TextAlignmentOptions.TopLeft,true);_targetDesc=Label(_hud,"TargetDescription","",new Rect(923,161,155,44),11,ColorOf("b4c6ca"));
            Label(_hud,"RecordName","月相观测记录 · J",new Rect(860,206,190,20),11,ColorOf("c8d6cf"));_count=Label(_hud,"Progress","",new Rect(1035,206,57,20),11,Gold,TextAlignmentOptions.TopRight);Region(_hud,"records",new Rect(860,201,232,64));
            for(int i=0;i<6;i++){var r=Rect(_hud,"Phase"+i,new Rect(860+i*36,232,27,27));_dotBorders[i]=Paint(r,ColorOf("53676b"),true);_dots[i]=Layer(r,"Moon-"+i+"-0",new Rect(3,3,21,21));}
            _near=Rect(_hud,"Nearby",new Rect(0,0,250,42));Paint(_near,ColorOf("0a1823ef"),true);_nearText=Label(_near,"Text","",new Rect(8,0,234,42),12,Ink,TextAlignmentOptions.Midline);Region(_near,"interact",new Rect(0,0,250,42));
            _roof=Rect(_hud,"WalkingFooter",new Rect(0,0,1120,680));_movement=Label(_roof,"Movement","WASD 行走 · 也可点击屋面前往",new Rect(270,630,580,22),12,ColorOf("cbd7d6"),TextAlignmentOptions.Top);var end=Button(_roof,"end","结束今晚 · N",new Rect(872,595,220,42));_endLabel=end.Rect.GetComponentInChildren<TextMeshProUGUI>();_hint=Label(_roof,"NightHint","",new Rect(842,642,250,20),11,ColorOf("9eb5bf"),TextAlignmentOptions.TopRight);
            _scope=Rect(_hud,"CameraControls",new Rect(0,0,1120,680));_zoomLabel=Label(_scope,"ZoomLabel","",new Rect(420,554,280,23),12,Ink,TextAlignmentOptions.Top);var track=Rect(_scope,"Zoom",new Rect(420,589,280,4));Paint(track,ColorOf("697b79"),true);_sliderFill=Paint(Rect(track,"Fill",new Rect(0,0,50,4)),Gold,true);_knob=Rect(track,"Knob",new Rect(0,-5,14,14));Paint(_knob,Gold,true);Region(_scope,"zoom",new Rect(412,578,296,27));Button(_scope,"interact","离开 · F",new Rect(391.5f,614,75.3f,43));Button(_scope,"shutter","拍摄 · 空格",new Rect(480.8f,614,132,43),true);Button(_scope,"wait","按住等待 · T",new Rect(626.8f,614,101.7f,43));
            _noticeBox=Rect(_hud,"Notice",new Rect(302,77,516,46));Paint(_noticeBox,ColorOf("0a1926f2"),true);_notice=Label(_noticeBox,"Copy","",new Rect(12,5,492,36),12,Ink,TextAlignmentOptions.Midline);
            _receipt=Rect(_hud,"Receipt",new Rect(870,320,222,247));Paint(_receipt,ColorOf("ddd5bf"));_receipt.localRotation=Quaternion.Euler(0,0,-1.5f);_receiptImage=Image(_receipt,"Photo",new Rect(8,8,206,143),null);_receiptTitle=Label(_receipt,"Title","",new Rect(10,158,202,23),12,ColorOf("253632"),TextAlignmentOptions.TopLeft,true);_receiptDetail=Label(_receipt,"Detail","",new Rect(10,183,202,46),10,ColorOf("253632"));Label(_receipt,"View","已放入记录袋 · 点击查看",new Rect(10,228,202,17),10,ColorOf("657064"));Region(_receipt,"records",new Rect(0,0,222,247));
        }
        void IntroKeys()
        {
            var keys=Rect(_intro,"Keys",new Rect(78.4f,390.3f,520,22));
            string[] labels={"WASD","F","J"},descriptions={"行走 · M 地图","接入设备","观测记录"};
            float[] positions={0,160,255},widths={36.203125f,18.0625f,18.0625f};
            for(int i=0;i<3;i++)
            {
                var border=Rect(keys,"Key"+i,new Rect(positions[i],2,widths[i],17));Paint(border,ColorOf("b5c1bd70"),true);
                Paint(Rect(border,"Face",new Rect(1,1,widths[i]-2,15)),ColorOf("0b1924"),true);
                Label(border,"Text",labels[i],new Rect(1,0,widths[i]-2,17),11,ColorOf("f1e7c9"),TextAlignmentOptions.Midline);
                Label(keys,"Description"+i,descriptions[i],new Rect(positions[i]+widths[i]+6,0,112,19),12,ColorOf("c5d2d3"));
            }
        }
        void BuildIntro()
        {
            _intro=Rect(_overlay,"Intro",new Rect(0,0,1120,680));Layer(_intro,"IntroShade",new Rect(0,0,1120,680));Label(_intro,"Eyebrow","大三 B / 正后方行走镜头 15",new Rect(78.4f,173.7f,520,20),11,Gold);
            Label(_intro,"Title","把月亮留在纸上",new Rect(78.4f,200,600,54),34,Ink);Label(_intro,"Lead","用不同夜晚拍下的六种月相，最后整理成一张自己的作品。",new Rect(78.4f,275,520,36),14,ColorOf("d3dce0"));Label(_intro,"Description","公共平台连接西侧露台、中部暗台和东侧外沿。不同地点看的是同一片天空，附近楼体、灯光和可转动范围各有差异。走近设备，按 F 接入。",new Rect(78.4f,320,520,59),14,ColorOf("d3dce0"));IntroKeys();Button(_intro,"begin","带上记录袋，走上屋顶",new Rect(78.4f,434.3f,159,40),true);Label(_intro,"Meta","离线试玩 · 六次代表性观测 · 自动保存本版进度",new Rect(78.4f,489.2f,560,20),11,ColorOf("9eb5bf"));
        }
        void BuildPause(){_pause=Rect(_overlay,"Pause",new Rect(0,0,1120,680));Paint(_pause,ColorOf("06111b80"));Label(_pause,"Title","暂 歇",new Rect(360,250,400,55),30,Ink,TextAlignmentOptions.Top);Label(_pause,"Copy","观测时间已暂停",new Rect(360,312,400,30),14,Dim,TextAlignmentOptions.Top);Button(_pause,"resume","继续观察 · P",new Rect(490,357,140,41),true);}
        void BuildTransition(){_transition=Rect(Root,"NightTransition",new Rect(0,0,1120,680));Paint(_transition,ColorOf("07121d"));_transition.gameObject.AddComponent<CanvasGroup>();_transitionEyebrow=Label(_transition,"Eyebrow","",new Rect(160,260,800,30),11,ColorOf("99adb4"),TextAlignmentOptions.Top);_transitionDate=Label(_transition,"Date","",new Rect(100,300,920,60),35,Ink,TextAlignmentOptions.Top);_transitionTarget=Label(_transition,"Target","",new Rect(160,375,800,45),17,ColorOf("c3b994"),TextAlignmentOptions.Top);}
        public Texture2D PhotoTexture(MoonPhoto p){if(p==null)return null;if(_photos.TryGetValue(p.id,out var t))return t;if(string.IsNullOrEmpty(p.data))return null;try{t=new Texture2D(2,2,TextureFormat.RGB24,false);t.LoadImage(Convert.FromBase64String(p.data));_photos.Add(p.id,t);return t;}catch(FormatException){return null;}}
        public void SetPhotoTexture(MoonPhoto p,Texture2D t){if(_photos.TryGetValue(p.id,out var old))MoonGraphic.Release(old);_photos[p.id]=t;_lastPhoto=-1;}
        void PrunePhotoCache(){var gone=new List<int>();foreach(var item in _photos)if(_model.Photo(item.Key)==null)gone.Add(item.Key);foreach(var id in gone){MoonGraphic.Release(_photos[id]);_photos.Remove(id);}}
        public void Refresh(float dt,bool waiting)
        {
            RefreshLayout();var s=_model.S;if(_world!=null){bool roof=s.mode=="roof";_roofView.gameObject.SetActive(roof);_roofSky.gameObject.SetActive(roof);_roofSky.Redraw();Graphic.gameObject.SetActive(!roof);_openingCaption.gameObject.SetActive(_world.Opening);}
            _hud.gameObject.SetActive(s.started&&(_world==null||!_world.Opening));_intro.gameObject.SetActive(!s.started);_pause.gameObject.SetActive(s.started&&s.paused&&_model.Panel==""&&!_model.Transitioning);_scope.gameObject.SetActive(s.mode=="scope");_roof.gameObject.SetActive(s.mode=="roof");
            if(!s.started){var c=_controls.Find(x=>x.Id=="begin");c.Rect.GetComponentInChildren<TextMeshProUGUI>().text=_model.Photos.Count>0||s.t>0?"继续上次的观察":"带上记录袋，走上屋顶";}
            _date.text="第 "+_model.Day+" 天 · "+_model.Clock;_location.text=s.mode=="scope"?MoonModel.StationNames[s.station]+" / 目镜":(_world!=null?_world.Location:"公共平台");_weather.text=_model.WeatherLabel;_speed.text=waiting?"等待中 · 时间加速 7×":"按住 T 加快等待";
            _targetName.text=_model.Visit.name;_targetDesc.text=_model.Visit.shape;_targetState.text=s.finished?"作品已完成":s.accepted[s.index]?"已记录 ✓":"待记录";_count.text=_model.Count+" / 6";_target.uvRect=_skin.Find("Moon-"+s.index+"-0").UV;
            for(int i=0;i<6;i++){_dots[i].color=new Color(1,1,1,s.accepted[i]?1:.45f);_dotBorders[i].color=i==s.index?Gold:s.accepted[i]?ColorOf("a3b8a1"):ColorOf("53676b");}
            _endLabel.text=s.finished?"查看月相作品":s.phase=="assembly"?"展开整理桌":s.accepted[s.index]?"收好照片 / 下一次 · N":"结束今晚 · N";_hint.text=s.finished?"沿楼梯口离开，进入下一段流程":s.accepted[s.index]?"本次目标已记录，可以继续拍摄":"保留记录，也可以改日再来";_movement.text=s.finished?"作品已完成 · 可继续在屋顶活动，或从楼梯口离开":"WASD 行走 · F 设备 · M 地图";
            _zoomLabel.text="倍率 "+s.zoom.ToString("0.0")+"×";float fraction=(s.zoom-.8f)/3.8f;_sliderFill.rectTransform.sizeDelta=new Vector2(280*fraction,4);_knob.anchoredPosition=new Vector2(280*fraction-7,5);
            int near=_model.Nearby();bool exit=_model.AtExit;_near.gameObject.SetActive(_model.Active&&s.mode=="roof"&&(near>=0||exit));if(near>=0||exit){var pos=exit?MoonV15Data.Exit:MoonModel.Stations[near];var p=_world!=null?_world.Project(pos,2.1f):MoonModel.Project(pos.x,pos.y);_near.anchoredPosition=new Vector2(Mathf.Clamp(p.x,110,835)*_pixelScale-125,-(Mathf.Clamp(p.y-76,170,570)*_pixelScale));if(_world!=null&&!_world.InFront(pos,2.1f))_near.gameObject.SetActive(false);_nearText.text=(exit?"楼梯口":MoonModel.StationNames[near])+"   F   "+(exit?(_model.S.finished?"离开屋顶":"结束今晚"):"接入观测");}
            _noticeBox.gameObject.SetActive(_model.NoticeTime>0&&_model.Active);_notice.text=_model.Notice;_receipt.gameObject.SetActive(_model.ReceiptTime>0&&_model.Active);
            if(_model.Photos.Count>0){var photo=_model.Photos[_model.Photos.Count-1];if(photo.id!=_lastPhoto){_lastPhoto=photo.id;_receiptImage.texture=PhotoTexture(photo);_receiptTitle.text=photo.good?"目标照片已记录 ✓":"试拍已保留";_receiptDetail.text=photo.good?"已记录「"+MoonModel.Visits[photo.index].name+"」":photo.reason;}}
            if(_revision!=_model.Revision||_panel!=_model.Panel){bool changed=_panel!=_model.Panel;_revision=_model.Revision;_panel=_model.Panel;PrunePhotoCache();if(changed){_scroll=0;TitleEditing=false;}RebuildModal();}
            _transition.gameObject.SetActive(_model.Transitioning);if(_model.Transitioning){float t=_model.TransitionTime;_transition.GetComponent<CanvasGroup>().alpha=t<.35f?t/.35f:t>5.95f?1-(t-5.95f)/.8f:1;bool next=t>=3.25f;bool finish=_model.TransitionFinal;_transitionEyebrow.text=next?(finish?"六种月相，已经带回":"带着已有的记录，再次来到屋顶"):"本次观测结束";_transitionDate.text=next?(finish?"把这些夜晚放在一起":"第 "+_model.Day+" 天 · "+_model.Clock):(_model.TransitionHadPhoto?"收好今晚的照片":"收好今晚的观测记录");_transitionTarget.text=next?(finish?"整理照片，留下完整的变化":_model.Visit.name):"让这些夜晚，慢慢积累";float alpha=t<2.6f?1:t<3.25f?1-(t-2.6f)/.65f:t<3.85f?(t-3.25f)/.6f:t<5.35f?1:Mathf.Clamp01(1-(t-5.35f)/.6f);_transitionDate.alpha=_transitionTarget.alpha=_transitionEyebrow.alpha=alpha;}
            RefreshWorld();Graphic.Redraw();
        }
        public bool LocalPoint(Vector2 screen,out Vector2 point){RectTransformUtility.ScreenPointToLocalPointInRectangle(Root,screen,null,out var p);point=new Vector2(p.x+560,340-p.y);return point.x>=0&&point.x<=1120&&point.y>=0&&point.y<=680;}
        public string Hit(Vector2 screen)
        {
            if(_model.Transitioning||(_world!=null&&_world.Cutting))return null;
            for(int i=_controls.Count-1;i>=0;i--){var c=_controls[i];if(!c.Enabled||!c.Rect||!c.Rect.gameObject.activeInHierarchy)continue;if(_model.Panel!=""&&c.Group!="modal")continue;if(_model.S.paused&&_model.Panel==""&&!c.Rect.IsChildOf(_pause))continue;if(!RectTransformUtility.RectangleContainsScreenPoint(c.Rect,screen,null))continue;if(c.Group=="modal"&&_viewport&&!RectTransformUtility.RectangleContainsScreenPoint(_viewport,screen,null))continue;return c.Id;}return null;
        }
        public void Pointer(Vector2 screen,bool down,bool held,bool up,float wheel)
        {
            LocalPoint(screen,out var point);_hover=Hit(screen);foreach(var c in _controls)if(c.Image)c.Image.color=c.Id==_hover||c.Id==_focus?c.Hover:c.Base;
            if(_world!=null&&(_world.Cutting||_world.Opening)){if(_world.Opening&&down&&_hover=="skipOpening")Command?.Invoke("skipOpening");return;}
            if(down){_down=_previous=point;_pressed=_controls.FindLast(x=>x.Id==_hover&&x.Rect&&x.Rect.gameObject.activeInHierarchy);_focus=_hover;_dragging=false;_slider=_hover=="zoom";_wait=_hover=="wait"&&_model.Active;_sceneDrag=_hover==null&&_model.Active&&_model.S.mode=="scope";TitleEditing=_hover=="title";if(_slider)SetZoom(PixelPoint(screen).x);}
            if(held){if(_slider)SetZoom(PixelPoint(screen).x);else if(_sceneDrag){var v=_model.S.views[_model.S.station];v.x-=(point.x-_previous.x)/_model.S.zoom;v.y-=(point.y-_previous.y)/_model.S.zoom;_model.ClampView();}else if(_pressed!=null&&(_pressed.Id.StartsWith("pick:")||_pressed.Id.StartsWith("slot:"))&&Vector2.Distance(_down,point)>5){_dragging=true;if(!_dragGhost){int id=PhotoIdFor(_pressed.Id);var photo=_model.Photo(id);if(photo!=null){_model.Selected=id;_dragGhost=Rect(Root,"DraggedPhoto",new Rect(point.x-60,point.y-50,120,100));Image(_dragGhost,"Photo",new Rect(0,0,120,98.4f),PhotoTexture(photo));_dragGhost.gameObject.AddComponent<CanvasGroup>().alpha=.8f;}}if(_dragGhost)_dragGhost.anchoredPosition=new Vector2(point.x-60,-point.y+50);}}
            if(up){_wait=_slider=_sceneDrag=false;if(_dragging){if(_hover!=null&&_hover.StartsWith("slot:")){_model.Place(_model.Selected,int.Parse(_hover.Substring(5)));_lastSlot=-1;}}else if(_pressed!=null&&_hover==_pressed.Id){if(_hover.StartsWith("slot:")){int slot=int.Parse(_hover.Substring(5));if(slot==_lastSlot&&Time.unscaledTime-_lastSlotClick<.35f){_model.S.slots[slot]=-1;_model.Selected=-1;_model.Touch();_model.Save();}else Activate(_hover);_lastSlot=slot;_lastSlotClick=Time.unscaledTime;}else Activate(_hover);}else if(_pressed==null&&_hover==null&&_model.Active&&_model.S.mode=="roof"&&LocalPoint(screen,out point)){if(_world!=null){if(_world.Pick(point,out var map))_model.RouteTo(map);}else _model.RouteTo(MoonModel.Unproject(point));}_pressed=null;_dragging=false;if(_dragGhost){MoonGraphic.Release(_dragGhost.gameObject);_dragGhost=null;}}
            if(wheel!=0){if(_model.Panel!=""&&_viewport){_scroll=Mathf.Clamp(_scroll-wheel*36f,0,_maxScroll);_content.anchoredPosition=new Vector2(30,-26+_scroll);}else if(_model.Active&&_model.S.mode=="scope")_model.S.zoom=Mathf.Clamp(_model.S.zoom*Mathf.Exp(-wheel*.26f),.8f,4.6f);}
            _previous=point;
        }
        int PhotoIdFor(string id)=>id.StartsWith("pick:")?int.Parse(id.Substring(5)):_model.S.slots[int.Parse(id.Substring(5))];
        void SetZoom(float x){_model.S.zoom=Mathf.Clamp(.8f+(x-(_viewWidth/2-140))/280*3.8f,.8f,4.6f);}
        public void Activate(string id){if(id==null)return;if(id.StartsWith("pick:")){_model.Selected=int.Parse(id.Substring(5));_model.Touch();}else if(id.StartsWith("slot:")){int slot=int.Parse(id.Substring(5));if(_model.Selected>=0)_model.Place(_model.Selected,slot);else if(_model.S.slots[slot]>=0){_model.Selected=_model.S.slots[slot];_model.Touch();}}else if(id.StartsWith("return:")){_model.S.slots[int.Parse(id.Substring(7))]=-1;_model.Selected=-1;_model.Touch();_model.Save();}else if(id.StartsWith("photo:")){_model.PhotoId=int.Parse(id.Substring(6));_model.Open("photo");}else if(id=="title")TitleEditing=true;else if(id!="wait"&&id!="zoom")Command?.Invoke(id);}
        public void Tab(bool backwards){var list=_controls.FindAll(c=>c.Enabled&&c.Rect&&c.Rect.gameObject.activeInHierarchy&&(_model.Panel==""?c.Group!="modal":c.Group=="modal"));if(list.Count==0)return;int n=list.FindIndex(c=>c.Id==_focus);n=(n+(backwards?-1:1)+list.Count)%list.Count;_focus=list[n].Id;TitleEditing=_focus=="title";if(list[n].Group=="modal"&&_content){var r=list[n].Rect;Vector3 p=_content.InverseTransformPoint(r.position);float y=-p.y;_scroll=Mathf.Clamp(y-30,0,_maxScroll);_content.anchoredPosition=new Vector2(30,-26+_scroll);}}
        public void Enter(){Activate(_focus);}public void ClearInput(){_wait=_slider=_sceneDrag=false;_pressed=null;if(_dragGhost)MoonGraphic.Release(_dragGhost.gameObject);_dragGhost=null;}
        public void DeleteSelected(){if(_model.Panel!="assembly"||_focus==null||!_focus.StartsWith("slot:"))return;_model.S.slots[int.Parse(_focus.Substring(5))]=-1;_model.Selected=-1;_model.Touch();_model.Save();}
        public void ResetPhotoCache(){ClearInput();foreach(var texture in _photos.Values)MoonGraphic.Release(texture);_photos.Clear();_lastPhoto=-1;_receiptImage.texture=null;InvalidateWork();}
        public void InvalidateWork(){MoonGraphic.Release(Work);Work=null;}
        public void Dispose(){foreach(var t in _photos.Values)MoonGraphic.Release(t);_photos.Clear();MoonGraphic.Release(Work);MoonGraphic.Release(_rounded);MoonGraphic.Release(_roundedTexture);if(Root)MoonGraphic.Release(Root.parent.gameObject);}
    }
}
