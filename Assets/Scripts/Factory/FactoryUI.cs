using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace University.Factory
{
    // Persistent code-built UI. The Director owns pointer/keyboard input, as in other project scenes.
    public sealed partial class FactoryUI : IDisposable
    {
        public RectTransform Root,Viewport,Modal,Sheet,OrderCard;
        public FactoryGraphic Graphic;
        public readonly Dictionary<string,RectTransform> Buttons=new Dictionary<string,RectTransform>();
        readonly Dictionary<string,TMP_Text> _captions=new Dictionary<string,TMP_Text>();
        readonly Dictionary<string,Image> _fills=new Dictionary<string,Image>();
        readonly TMP_FontAsset _font;readonly GameObject _canvas;
        readonly FactorySkin _skin;
        RectTransform _intro,_introCard,_signal;
        readonly Image[] _segments=new Image[15];
        readonly TMP_Text[] _areaLabels=new TMP_Text[4];
        readonly Image[] _areaFills=new Image[4];
        TMP_Text _audit,_lastAudit;
        CanvasGroup _introGroup;
        TMP_Text _power,_camtag,_count,_region,_materials,_detail,_notice,_prompt,_title,_subtitle,_body,_error,_state;
        RectTransform _tabs,_views,_fields,_footer,_content;
        readonly TMP_Text[] _rowLabels=new TMP_Text[8];
        readonly RectTransform[] _rows=new RectTransform[8];
        readonly string[] _keys=new string[8];
        GameObject _raster;
        readonly List<TMP_Text> _worldLabels=new List<TMP_Text>();
        readonly List<Vector2> _worldPositions=new List<Vector2>();
        readonly List<float> _worldSizes=new List<float>();
        FactoryPanel _lastPanel=(FactoryPanel)(-1);int _lastRevision=-1,_machine=-1,_view=-1,_manual=-1;float _clock;
        readonly StringBuilder _builder=new StringBuilder(2048);
        public bool UsesPrototypeSkin=>_skin;
        public int EditingRow {get;private set;}=-1;
        public string NumberBuffer {get;private set;}="";
        public static readonly Color Ink=new Color32(32,40,50,255),Red=new Color32(192,0,22,255),Paper=new Color32(242,243,246,255),Muted=new Color32(97,108,122,255),TerminalInk=new Color32(18,12,20,255),TerminalText=new Color32(255,222,230,255);
        public FactoryUI(Transform owner,TMP_FontAsset font,FactorySkin skin=null)
        {
            _skin=skin;_font=skin&&skin.Body?skin.Body:font;_canvas=new GameObject("FactoryCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));_canvas.transform.SetParent(owner,false);
            var canvas=_canvas.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=60;
            var scaler=_canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            Root=Make((RectTransform)_canvas.transform,"FactoryDesign",1600,900,0,0);Root.anchorMin=Root.anchorMax=new Vector2(.5f,.5f);Root.pivot=new Vector2(.5f,.5f);Root.anchoredPosition=Vector2.zero;Paint(Root,new Color32(232,234,240,255));
            Text(Root,"Brand","分拣中心 / 现场监测",12,Red,120,44,10,16);
            Button(Root,"power","",150,44,129,16);_fills["power"].color=new Color32(37,45,55,255);Text(Buttons["power"],"PowerIcon","⏻",27,new Color32(255,91,112,255),30,40,10,1);Text(Buttons["power"],"PowerLabel","总电源",10,Paper,62,16,46,4);_power=Text(Buttons["power"],"PowerState","未通电",11,Paper,65,20,46,18);
            Button(Root,"overview","全景 ▣",68,42,934,17);Button(Root,"near","近景",48,42,1006,17);Button(Root,"return","⌖ 返回 ▣",88,42,1058,17);Button(Root,"menu","☰",38,42,1150,17);
            Viewport=Make(Root,"FactoryViewport",1178,762,10,71);Paint(Viewport,new Color32(220,225,233,255));Viewport.gameObject.AddComponent<RectMask2D>();
            var world=Make(Viewport,"NativeFactory",1178,762,0,0);Graphic=world.gameObject.AddComponent<FactoryGraphic>();Graphic.Skin=skin;Graphic.raycastTarget=false;
            if(!skin)for(int i=0;i<4;i++)WorldLabel(FactoryLayout.Areas[i],new Vector2(i%2*1000+300,i/2*700+75),30,Red);
            if(!skin)for(int i=0;i<8;i++){var r=FactoryLayout.Machines[i];WorldLabel(i<3?FactoryLayout.MachineNames[i]:i==3?"A 槽":i==4?"B 槽":i==5?"组合机":i==6?"验收机":"不合格品回收",r.center+new Vector2(0,r.height*.5f+28),20,Ink);}
            if(!skin)WorldLabel("分拣机",FactoryLayout.Visual(new Vector2(700,270))+new Vector2(0,70),20,Ink);
            if(!skin)WorldLabel("运输机",new Vector2(1300*2000f/1400,950),20,Ink);
            if(!skin)WorldLabel("总电闸",FactoryLayout.Breaker+new Vector2(0,90),21,Red);
            var camPanel=Make(Viewport,"CameraTagBackground",130,29,18,15);Paint(camPanel,new Color32(241,242,244,232));Paint(Make(camPanel,"Accent",3,29,0,0),Red);_camtag=Text(camPanel,"CameraTag","全景 / 01–04",12,Ink,480,29,12,0);
            var promptBackground=Make(Viewport,"InteractionBackground",740,42,230,678);Paint(promptBackground,new Color32(32,40,50,230));
            _prompt=Text(promptBackground,"Interaction","",19,TerminalText,740,42,0,0,TextAlignmentOptions.Center);
            Button(Viewport,"left","◀",40,48,8,340);Button(Viewport,"right","▶",40,48,1152,340);Button(Viewport,"up","▲",48,40,576,46);Button(Viewport,"down","▼",48,40,576,690);
            var side=Make(Root,"OrderAndContext",392,880,1198,10);Paint(side,new Color32(247,248,250,255));Paint(Make(side,"Accent",392,5,0,0),Red);
            Button(side,"order","生产工单 / 001                                          ＋",342,25,24,13);
            Text(side,"OrderName","实验套件",32,Ink,342,48,24,41).fontStyle=FontStyles.Bold;
            Kit(side,342,108,24,95);
            _materials=Text(side,"MaterialSpec","材质规格                                      每份套件",11,Ink,342,25,24,211);
            Spec(side,"玻璃件","×2","2 kg / 件","易碎",24,242,342,true);Spec(side,"金属件","×1","1 kg / 件","非易碎",24,296,342,false);
            Text(side,"Risk","玻璃超速转弯会破损 · 带速规范见手册",11,Red,342,24,24,350);
            Text(side,"Quality","✓ 配比正确 · 完整无破损",12,Ink,342,25,24,372);Text(side,"ProgressLabel","合格交付",12,Muted,342,25,24,399);
            _count=Text(side,"Accepted","00",110,Red,115,112,24,422);if(skin)_count.font=skin.Display;
            var total=Text(side,"Total","/30",22,Muted,120,40,132,481);if(skin)total.font=skin.Display;
            for(int i=0;i<15;i++)_segments[i]=Paint(Make(side,"Progress"+i,20,10,24+i*23,540),new Color32(200,203,211,255));
            Rule(side,24,563,342);_region=Text(side,"RegionStatus","区域状态",13,Ink,342,25,24,576);
            for(int i=0;i<4;i++){float x=24+i%2*174,y=607+i/2*68;var cell=Make(side,"Region"+i,169,63,x,y);_areaFills[i]=Paint(cell,Color.clear);Paint(Make(cell,"Line",169,1,0,0),Muted);_areaLabels[i]=Text(cell,"RegionLabel",(i==2?"04":i==3?"03":(i+1).ToString("00")),30,Red,120,40,6,2);if(skin)_areaLabels[i].font=skin.Display;Text(cell,"RegionName",FactoryLayout.Areas[i],11,Ink,155,20,6,41);}
            Rule(side,24,751,342);Text(side,"AuditLabel","验收概况",13,Ink,342,25,24,764);_audit=Text(side,"AuditCount","合格 0                                         异常 0",12,Ink,342,25,24,790);_lastAudit=Text(side,"LastAudit","",11,Muted,342,25,24,815);
            _detail=Text(side,"MaterialDetail","",12,Ink,342,220,24,840);Button(side,"trace","完整追踪记录",210,32,24,1066);Button(side,"untrack","×",28,28,338,840);
            Paint(Make(Root,"RateBackground",176,44,10,843),new Color32(38,43,53,255));Button(Root,"pause","Ⅱ",42,36,14,847);for(int i=0;i<3;i++)Button(Root,"speed"+i,"×"+(1<<i),40,36,56+i*42,847);
            string[] keys={"W","A","S","D","移动","F","交互","M","视角","R","返回人物","P","暂停"};float keyX=481;for(int i=0;i<keys.Length;i++){bool cap=keys[i].Length==1;var k=Text(Root,"Key"+i,keys[i],11,Ink,cap?20:keys[i].Length*12,25,keyX,852,TextAlignmentOptions.Center);if(cap){var bg=Make(Root,"Keycap"+i,20,25,keyX,852);Paint(bg,i==5?Red:new Color32(248,249,250,255));bg.SetSiblingIndex(k.transform.GetSiblingIndex());k.color=i==5?Color.white:Ink;}keyX+=cap?23:keys[i].Length*12+8;}
            Button(Root,"manual","? 手册",51,36,1137,847);Button(Root,"crt","CRT",1,1,-10,-10);Visible("crt",false);
            _notice=Text(Viewport,"Notice","",12,Ink,760,36,18,675);
            Modal=Make(Root,"Overlay",1600,900,0,0);Paint(Modal,new Color32(18,19,26,220));
            Sheet=Make(Modal,"TerminalSheet",1200,804,200,48);Sheet.pivot=new Vector2(.5f,.5f);Sheet.anchoredPosition=new Vector2(800,-450);Paint(Sheet,TerminalInk);Paint(Make(Sheet,"TopSignal",1200,3,0,0),Red);
            OrderCard=Make(Sheet,"OrderSignalCard",1200,804,0,0); // transition scale applies to this content root
            _title=Text(OrderCard,"Title","",34,TerminalText,980,54,44,28);Button(OrderCard,"close","关闭 Esc",118,42,1040,24);Button(OrderCard,"modalCrt","CRT 开",118,38,1040,76);
            _subtitle=Text(OrderCard,"Subtitle","",18,new Color32(255,119,145,255),1100,36,44,88);
            _tabs=Make(OrderCard,"Machines",1112,48,44,132);for(int i=0;i<3;i++)Button(_tabs,"machine"+i,"",350,44,i*370,0);
            _views=Make(OrderCard,"Views",1112,44,44,190);Button(_views,"program","本机程序",150,40,0,0);Button(_views,"logs","区域日志",150,40,164,0);Button(_views,"help","操作说明",150,40,328,0);
            _content=Make(OrderCard,"Content",1112,460,44,246);
            _state=Text(_content,"MachineState","",21,TerminalText,860,36,0,0);Button(_content,"toggle","开启本机",180,38,930,0);
            _fields=Make(_content,"Fields",1112,396,0,54);
            for(int i=0;i<8;i++){var r=_rows[i]=Make(_fields,"Field"+i,1112,42,0,i*46);_rowLabels[i]=Text(r,"Name","",18,TerminalText,400,40,0,0);Button(r,"dec"+i,"−",46,38,420,0);Button(r,"field"+i,"",532,38,474,0);Button(r,"inc"+i,"+",46,38,1020,0);}
            _body=Text(_content,"Body","",20,TerminalText,1112,456,0,0,TextAlignmentOptions.TopLeft);
            _footer=Make(OrderCard,"Footer",1112,64,44,720);Button(_footer,"save","保存程序",190,44,0,0);Button(_footer,"deliver","确认交付",190,44,206,0);Button(_footer,"spec","完整设备规范",190,44,412,0);Button(_footer,"previous","上一页",128,44,700,0);Button(_footer,"next","下一页",128,44,842,0);Button(_footer,"action","",250,44,0,0);Button(_footer,"secondary","",250,44,272,0);
            _error=Text(OrderCard,"TerminalError","",17,new Color32(255,133,156,255),1096,28,44,770);
            var raster=Make(Sheet,"CRTRaster",1200,804,0,0);_raster=raster.gameObject;var effect=raster.gameObject.AddComponent<FactoryRaster>();effect.raycastTarget=false;
            _intro=Make(Root,"OrderOverlay",1600,900,0,0);Paint(_intro,new Color32(32,36,45,153));_introGroup=_intro.gameObject.AddComponent<CanvasGroup>();
            _introCard=Make(_intro,"ProductionOrder",820,540,390,180);Paint(_introCard,new Color32(240,240,244,255));Paint(Make(_introCard,"TopRed",820,7,0,0),Red);
            Text(_introCard,"Eyebrow","生产工单 / 001",11,Red,400,20,37,40);Text(_introCard,"Center","分拣中心",11,Red,200,20,583,40,TextAlignmentOptions.Right);
            var heading=Text(_introCard,"OrderTitle","实验套件分拣与配送",42,Ink,746,60,37,64);heading.fontStyle=FontStyles.Bold;if(skin)heading.font=skin.BodyBold;
            var left=Make(_introCard,"OrderLeft",271,320,37,130);Paint(left,new Color32(226,227,233,255));
            var big=Text(left,"Big30","30",145,Red,240,155,14,6);if(skin)big.font=skin.Display;
            Text(left,"Target","目标交付数量 / 份",14,Ink,240,28,14,149).fontStyle=FontStyles.Bold;Kit(left,243,100,14,193);
            for(int x=3;x<270;x+=6)for(int y=303;y<320;y+=6)Paint(Make(left,"Dot",1.3f,1.3f,x,y),new Color32(181,9,32,112));
            Text(_introCard,"SpecHeading","每份套件 · 材料规格",14,Ink,451,26,332,130).fontStyle=FontStyles.Bold;
            var glass=Make(_introCard,"GlassSpec",221,84,332,166);Paint(glass,new Color32(225,227,233,255));Paint(Make(glass,"Line",221,2,0,0),Red);Text(glass,"GlassText","玻璃件 ×2\n2 kg / 件\n易碎",14,Ink,203,72,9,9);
            var metal=Make(_introCard,"MetalSpec",222,84,561,166);Paint(metal,new Color32(225,227,233,255));Paint(Make(metal,"Line",222,2,0,0),Red);Text(metal,"MetalText","金属件 ×1\n1 kg / 件\n非易碎",14,Ink,204,72,9,9);
            Rule(_introCard,332,265,451);Text(_introCard,"Acceptance","验收要求\n材料类型与数量正确，运输后完整无破损。仅合格套件计入订单进度。",14,Ink,451,65,332,278);
            Text(_introCard,"OrderHint","接通总电闸后，各机台独立开启。调试顺序由你决定。",11,Muted,451,40,332,327);
            Button(_introCard,"receive","接收工单　›",124,38,659,466);_signal=Make(_intro,"DisconnectSignal",820,2,390,449);Paint(_signal,Color.white);_signal.gameObject.SetActive(false);
            if(_skin)ConfigureReplica();
        }
        void Rule(RectTransform parent,float x,float y,float width)=>Paint(Make(parent,"Rule",width,1,x,y),new Color32(174,179,191,255));
        void Kit(RectTransform parent,float w,float h,float x,float y)
        {
            var rt=Make(parent,"MaterialsIllustration",w,h,x,y);Paint(rt,new Color32(225,228,234,255));if(!_skin)return;var raw=Make(rt,"OriginalKit",w,h,0,0).gameObject.AddComponent<RawImage>();raw.texture=_skin.Atlas;raw.uvRect=_skin.Kit;raw.raycastTarget=false;var fit=raw.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=260f/120f;
        }
        void Spec(RectTransform parent,string name,string count,string weight,string fragile,float x,float y,float width,bool glass)
        {
            Paint(Make(parent,"SpecMark",5,22,x,y+5),glass?new Color32(158,188,201,255):new Color32(166,161,149,255));Text(parent,"SpecName",name,13,Ink,width-60,25,x+16,y).fontStyle=FontStyles.Bold;Text(parent,"SpecCount",count,18,Ink,55,25,x+width-55,y,TextAlignmentOptions.Right);Text(parent,"SpecWeight",weight,12,Muted,width-75,25,x+16,y+24);Text(parent,"SpecFragility",fragile,12,glass?Red:Muted,75,25,x+width-75,y+24,TextAlignmentOptions.Right);Rule(parent,x,y+49,width);
        }
        void WorldLabel(string text,Vector2 position,float size,Color color)
        {
            var label=Text(Viewport,"WorldLabel",text,(int)size,color,400,58,0,0,TextAlignmentOptions.Center);
            _worldLabels.Add(label);_worldPositions.Add(position);_worldSizes.Add(size);
        }
        void UpdateWorldLabels(FactorySession s)
        {
            var r=Graphic.rectTransform.rect;
            for(int i=0;i<_worldLabels.Count;i++)
            {
                var label=_worldLabels[i];var p=Graphic.LocalFromWorld(_worldPositions[i]);
                float width=400*Graphic.Zoom,height=Mathf.Max(32,_worldSizes[i]*1.65f)*Graphic.Zoom;
                label.rectTransform.sizeDelta=new Vector2(width,height);label.fontSize=_worldSizes[i]*Graphic.Zoom;
                label.rectTransform.anchoredPosition=new Vector2(p.x-r.xMin-width*.5f,p.y-r.yMax+height*.5f);
                label.gameObject.SetActive(p.x+width*.5f>r.xMin&&p.x-width*.5f<r.xMax&&p.y>r.yMin&&p.y-height<r.yMax);
            }
        }
        public static RectTransform Make(RectTransform parent,string name,float w,float h,float x,float y){var rt=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;rt.SetParent(parent,false);rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(0,1);rt.sizeDelta=new Vector2(w,h);rt.anchoredPosition=new Vector2(x,-y);return rt;}
        public static Image Paint(RectTransform rt,Color c){var i=rt.gameObject.AddComponent<Image>();i.color=c;i.raycastTarget=false;return i;}
        TMP_Text Text(RectTransform parent,string name,string text,int size,Color c,float w,float h,float x,float y,TextAlignmentOptions align=TextAlignmentOptions.Left)
        {var t=Make(parent,name,w,h,x,y).gameObject.AddComponent<TextMeshProUGUI>();t.font=_skin&&Sheet&&parent.IsChildOf(Sheet)?_skin.Terminal:_font;t.text=text;t.fontSize=size;t.color=c;t.alignment=align;t.enableAutoSizing=false;t.textWrappingMode=TextWrappingModes.Normal;t.overflowMode=_skin?TextOverflowModes.Overflow:TextOverflowModes.Truncate;t.richText=false;t.raycastTarget=false;return t;}
        void Button(RectTransform parent,string id,string label,float w,float h,float x,float y){var rt=Make(parent,id,w,h,x,y);Buttons.Add(id,rt);bool dark=Sheet&&parent.IsChildOf(Sheet);bool primary=id=="receive"||id=="overview"||id=="speed1";_fills.Add(id,Paint(rt,dark?new Color32(24,13,21,255):primary?Red:new Color32(232,234,240,255)));var color=dark?TerminalText:primary?Color.white:Ink;_captions.Add(id,Text(rt,"Text",label,dark?18:13,color,w-12,h,6,0,TextAlignmentOptions.Center));if(id=="order"){_fills[id].color=Color.clear;_captions[id].color=Red;_captions[id].fontSize=11;}}
        public bool Hit(RectTransform rt,Vector2 screen)
        {
            if(!rt.gameObject.activeInHierarchy)return false;
            if(_skin&&rt.IsChildOf(Sheet)&&_surface&&_surface.gameObject.activeSelf&&_surface.Crt)
            {
                var curve=rt.GetComponent<FactoryTerminalCurve>();
                if(curve&&curve.Warp)screen=curve.UnwarpScreen(screen);
            }
            return RectTransformUtility.RectangleContainsScreenPoint(rt,screen,null);
        }
        public string ButtonAt(Vector2 p,FactorySession s){if(_skin)return ReplicaButtonAt(p,s);foreach(var b in Buttons){if(s.Panel==FactoryPanel.Order){if(!b.Value.IsChildOf(_intro))continue;}else if(s.Panel!=FactoryPanel.None&&!b.Value.IsChildOf(Modal))continue;if(Hit(b.Value,p))return b.Key;}return null;}
        void Caption(string key,string text){if(_captions[key].text!=text)_captions[key].text=text;}
        void Visible(string key,bool visible)=>Buttons[key].gameObject.SetActive(visible);
        public void Hover(string id){if(_skin){ReplicaHover(id);return;}foreach(var b in _fills){bool dark=Sheet&&b.Value.transform.IsChildOf(Sheet);bool active=b.Key=="receive"||b.Key=="overview"||b.Key=="speed1";b.Value.color=b.Key=="order"?Color.clear:b.Key=="power"?new Color32(37,45,55,255):dark?(b.Key==id?new Color32(88,34,51,255):new Color32(24,13,21,255)):active?Red:b.Key==id?new Color32(212,214,222,255):new Color32(232,234,240,255);}}
        void Row(int index,string key,string title,string value){_keys[index]=key;_rows[index].gameObject.SetActive(true);_rowLabels[index].text=title;Caption("field"+index,value);}
        public bool CommitNumber(FactorySession s)
        {
            if(EditingRow<0)return true;string key=_keys[EditingRow];
            bool decimalField=key=="value";if(!double.TryParse(NumberBuffer,NumberStyles.Float,CultureInfo.InvariantCulture,out double n)||double.IsNaN(n)||double.IsInfinity(n)||(!decimalField&&n!=Math.Floor(n))){s.Error="请输入有效"+(decimalField?"数字":"整数");return false;}
            if(decimalField&&(n<-1000||n>1000)){s.Error="比较值范围为−1000～1000";return false;}
            if(!decimalField&&((key=="speed"&&(n<80||n>360))||(key!="speed"&&(n<1||n>4)))){s.Error=key=="speed"?"带速范围为80～360":"数量范围为1～4";return false;}
            Assign(s.Draft,key,n);EditingRow=-1;s.Error="";s.UiRevision++;return true;
        }
        public void Type(char ch,FactorySession s){if(EditingRow<0)return;if(_skin&&_replaceReplicaNumber&&(ch=='\b'||ch=='-'||ch=='.'||ch>='0'&&ch<='9')){NumberBuffer="";_replaceReplicaNumber=false;}if(ch=='\b'){if(NumberBuffer.Length>0)NumberBuffer=NumberBuffer.Substring(0,NumberBuffer.Length-1);}else if((ch>='0'&&ch<='9')||ch=='-'||ch=='.'){if(NumberBuffer.Length<12)NumberBuffer+=ch;}else return;Caption("field"+EditingRow,NumberBuffer+" ▏");}
        public void CancelNumber(FactorySession s){EditingRow=-1;if(_skin)CloseReplicaDropdown();s.UiRevision++;}
        static void Assign(FactoryModel.Config c,string key,double n){int v=(int)n;switch(key){case "glass":c.Glass=v;break;case "metal":c.Metal=v;break;case "count1":c.Count1=v;break;case "count2":c.Count2=v;break;case "speed":c.TransportSpeed=v;break;case "value":c.Value=n.ToString(CultureInfo.InvariantCulture);break;}}
        static double Number(FactoryModel.Config c,string key)=>key=="glass"?c.Glass:key=="metal"?c.Metal:key=="count1"?c.Count1:key=="count2"?c.Count2:key=="speed"?c.TransportSpeed:double.Parse(c.Value,CultureInfo.InvariantCulture);
        public void EditField(int row,int step,FactorySession s)
        {
            if(_skin){ReplicaField(row,step,s);return;}
            if(!CommitNumber(s)||row<0||row>=8||_keys[row]==null)return;var c=s.Draft;string key=_keys[row];
            bool numeric=key=="glass"||key=="metal"||key=="count1"||key=="count2"||key=="speed"||(key=="value"&&c.SortField==2);
            if(numeric){double n=Number(c,key);if(step==0){EditingRow=row;NumberBuffer="";Caption("field"+row,"输入数值，Enter 确认 ▏");return;}n=Math.Max(key=="value"?-1000:key=="speed"?80:1,Math.Min(key=="value"?1000:key=="speed"?360:4,n+step));Assign(c,key,n);}
            else {int direction=step<0?-1:1;switch(key){case "scan":c.ScanField=(c.ScanField+direction+3)%3;break;case "sort":c.SortField=(c.SortField+direction+3)%3;c.Operator=0;c.Value=c.SortField==0?"glass":c.SortField==1?"true":"1";break;case "op":c.Operator=(c.Operator+direction+(c.SortField==2?4:2))%(c.SortField==2?4:2);break;case "value":c.Value=c.SortField==0?(c.Value=="glass"?"metal":"glass"):(c.Value=="true"?"false":"true");break;case "yes":c.Yes=1-c.Yes;break;case "no":c.No=1-c.No;break;case "take1":c.Take1=1-c.Take1;break;case "take2":c.Take2=1-c.Take2;break;}}
            s.Error="";s.UiRevision++;
        }
        string TimeEntry(FactoryModel.Entry e)=>e.Time.ToString("0.0")+"s · "+e.Kind+"  "+e.Text;
        public void Refresh(FactorySession s,float dt)
        {
            _replicaRefreshDelta=dt;
            Graphic.Session=s;Graphic.Refresh(dt);UpdateWorldLabels(s);UpdateOrderAnimation(s);_clock+=dt;bool rebuild=_lastPanel!=s.Panel||_lastRevision!=s.UiRevision||_machine!=s.Machine||_view!=s.View||_manual!=s.ManualPage;
            if(rebuild){_lastPanel=s.Panel;_lastRevision=s.UiRevision;_machine=s.Machine;_view=s.View;_manual=s.ManualPage;if(_skin)RenderReplicaPanel(s);else RenderPanel(s);}
            if(_skin)UpdateTerminalBoot(s,dt);
            if(_clock<.14f&&!rebuild){if(_skin)UpdateReplicaFrame(s);return;}_clock=0;var m=s.Model;
            int enabledMachines=0;foreach(bool on in m.Machines)if(on)enabledMachines++;
            _power.text=_skin?(m.Power?"已通电":"未通电")+" · "+enabledMachines+"/7":(m.Power?"已通电":"未通电")+" · "+enabledMachines+"/7 台";_count.text=m.Accepted.ToString("00");for(int i=0;i<15;i++)_segments[i].color=i<m.Accepted/2f?Red:new Color32(200,203,211,255);for(int i=0;i<4;i++)_areaFills[i].color=i==s.PlayerRegion?new Color32(192,0,22,16):Color.clear;if(!_skin)_audit.text="合格 "+m.Accepted+"                                         异常 "+m.Rejected;_lastAudit.text=m.Audits.Count==0?"":m.Audits[0].Id+" · "+(m.Audits[0].Ok?"通过":"异常");
            _camtag.text=s.Overview?"全景 / 01–04":(s.ViewRegion==2?"04":s.ViewRegion==3?"03":(s.ViewRegion+1).ToString("00"))+" / "+FactoryLayout.Areas[s.ViewRegion]+(s.Remote>=0?" · 异区观察":" · 人物跟随");
            _builder.Clear();_builder.Append(s.Overview?"区域状态":"本区机台").Append('\n');
            if(s.Overview){for(int i=0;i<4;i++){_builder.Append(i==s.PlayerRegion?"› ":"  ").Append(i==2?"04":i==3?"03":(i+1).ToString("00")).Append(' ').Append(FactoryLayout.Areas[i]).Append('\n');}}
            else foreach(int k in FactoryLayout.AreaMachines[s.ViewRegion])_builder.Append(FactoryLayout.MachineNames[k]).Append("：").Append(m.MachineState(k)).Append('\n');
            _builder.Append("A槽 ").Append(m.Bins[0].Count).Append("/10   B槽 ").Append(m.Bins[1].Count).Append("/10\n合格 ").Append(m.Accepted).Append("　异常 ").Append(m.Rejected);_region.text=s.Overview?"区域状态":"本区机台";
            if(!_skin){_builder.Clear();if(s.Selected!=null&&m.History.TryGetValue(s.Selected,out var cargo)){_builder.Append("物料详情 / ").Append(cargo.Id).Append('\n').Append(cargo.Box?"套件 玻璃×"+cargo.Glass+" / 金属×"+cargo.Metal:FactoryModel.Material(cargo.Type)+" · "+cargo.Weight+" kg · "+(cargo.Fragile?"易碎":"非易碎")).Append("\n已扫描：");foreach(var pair in cargo.Data)_builder.Append(pair.Key==3?"件数":FactoryModel.FieldName(pair.Key)).Append('=').Append(FactoryModel.ValueName(pair.Value)).Append(' ');if(cargo.Data.Count==0)_builder.Append("未读取");_builder.Append("\n阶段：").Append(cargo.Trace.Count>0?cargo.Trace[cargo.Trace.Count-1].Text:"暂无记录");_detail.text=_builder.ToString();}else _detail.text="点击在途物料，查看实际属性、扫描数据和追踪记录。";}
            _notice.text=s.MessageTime>0?s.Message:m.Accepted>=30?"订单已达标 · 前往04终端确认交付":"";
            var near=s.Nearby();_prompt.transform.parent.gameObject.SetActive(near.HasValue);if(near.HasValue){var t=near.Value;_prompt.text="F  "+(t.Kind==0?(m.Power?"断开":"接通")+"电源":t.Kind==1?"查看 "+t.Name:"清理 "+t.Name+" · "+s.CleanupCount(t)+" 件");_prompt.transform.parent.SetAsLastSibling();}
            foreach(string id in new[]{"left","right","up","down"})Visible(id,!s.Overview&&s.CanMove);if(!s.Overview&&s.CanMove){int r=s.ViewRegion;Visible("left",r%2==1);Visible("right",r%2==0);Visible("up",r>=2);Visible("down",r<2);}
            Caption("crt",s.Crt?"CRT 开":"CRT 关");Caption("modalCrt",s.Crt?"CRT 开":"CRT 关");Visible("trace",s.Selected!=null);Visible("untrack",s.Selected!=null);Caption("pause",_skin?(s.Paused?"▶":"Ⅱ"):s.Paused?"继续 P":"暂停 P");_raster.SetActive(s.Crt&&s.Panel!=FactoryPanel.Complete&&s.Panel!=FactoryPanel.Restart&&s.Panel!=FactoryPanel.Pause);
            if(s.Panel==FactoryPanel.Terminal){_state.text=(_skin?FactoryLayout.MachineNames[s.Machine]:FactoryLayout.MachineNames[s.Machine]+"  /  "+m.MachineState(s.Machine));_error.text=s.Error;}
            if(_skin)UpdateReplicaFrame(s);
        }
        void RenderPanel(FactorySession s)
        {
            _intro.gameObject.SetActive(s.Panel==FactoryPanel.Order);Modal.gameObject.SetActive(s.Panel!=FactoryPanel.None&&s.Panel!=FactoryPanel.Order);if(s.Panel==FactoryPanel.None||s.Panel==FactoryPanel.Order)return;
            foreach(string id in new[]{"save","deliver","previous","next","action","secondary","toggle","spec"})Visible(id,false);
            _tabs.gameObject.SetActive(false);_views.gameObject.SetActive(false);_fields.gameObject.SetActive(false);_state.gameObject.SetActive(false);_body.gameObject.SetActive(true);_error.text="";_body.rectTransform.anchoredPosition=Vector2.zero;_body.rectTransform.sizeDelta=new Vector2(1112,456);
            Visible("close",s.Panel!=FactoryPanel.Order);_subtitle.text="";
            if(s.Panel==FactoryPanel.Order){_title.text="生产工单 / 001   实验套件分拣与配送";_subtitle.text="分拣中心 · 接收工单后前往中央总电闸";_body.text="目标交付数量\n\n30 份实验套件\n\n每份材料规格\n玻璃件 ×2　　2 kg / 件　易碎\n金属件 ×1　　1 kg / 件　非易碎\n\n材料类型与数量正确，运输后完整无破损。仅合格品计入订单进度。\n\nWASD 移动 · 靠近设备按 F · 各机台独立配置与启停";Visible("action",true);Caption("action","接收工单　›");return;}
            if(s.Panel==FactoryPanel.Terminal){RenderTerminal(s);return;}
            if(s.Panel==FactoryPanel.Trace){_title.text="物料追踪 / "+s.Selected;_subtitle.text="实际属性与已扫描数据分开显示 · 模拟已暂停";RenderTrace(s);return;}
            if(s.Panel==FactoryPanel.Manual){_title.text="设备手册 / "+ManualTitles[s.ManualPage];_subtitle.text="模拟已暂停 · 说明不自动修改程序";_body.text=ManualText[s.ManualPage];Visible("previous",true);Visible("next",true);return;}
            if(s.Panel==FactoryPanel.Pause){_title.text="现场暂停";_body.text="程序、在途物料、料槽与已交付数量均保留。\n\n继续后恢复运行。\n\nWASD 移动，F 现场操作，M 切换全景/近景，R 返回人物。\n生产倍率只影响模拟，不改变人物移动速度。";Visible("action",true);Caption("action","继续");Visible("secondary",true);Caption("secondary","重新开始订单");return;}
            if(s.Panel==FactoryPanel.Restart){_title.text="重新开始本次订单？";_body.text="当前物料、机台程序和本次订单进度将清空。\n\n不会修改其他关卡或全局存档。";Visible("action",true);Caption("action","确认重开");Visible("secondary",true);Caption("secondary","取消");return;}
            _title.text="订单验收 / 001   订单已完成";_body.text="30 / 30\n\n30份实验套件已完整交付。共验收 "+(s.Model.Accepted+s.Model.Rejected)+" 份，其中 "+s.Model.Rejected+" 份未通过。\n\n本场景尚未接入剧情、宝典、星星结算或全局存档。";Visible("action",true);Caption("action","继续观察");Visible("secondary",true);Caption("secondary","重新调试");
        }
        static string Slot(int n)=>n==0?"A 槽":"B 槽";
        void RenderTerminal(FactorySession s)
        {
            var m=s.Model;var c=s.Draft;_title.text=(s.Area==2?"04":s.Area==3?"03":(s.Area+1).ToString("00"))+" / "+FactoryLayout.Areas[s.Area];_subtitle.text="模拟已暂停 / 总电源："+(m.Power?"已接通":"未接通")+"  ·  保存只更新当前机台";
            _tabs.gameObject.SetActive(true);var group=FactoryLayout.AreaMachines[s.Area];for(int i=0;i<3;i++){Visible("machine"+i,i<group.Length);if(i<group.Length)Caption("machine"+i,(group[i]==s.Machine?"› ":"")+FactoryLayout.MachineNames[group[i]]+" · "+(m.Machines[group[i]]?"开":"关"));}
            _views.gameObject.SetActive(true);Caption("program",(s.View==0?"› ":"")+"本机程序");Caption("logs",(s.View==1?"› ":"")+"区域日志");
            Visible("spec",true);if(s.View==2){_body.text=ManualText[s.Area==0?2:s.Area==1?3:s.Area==3?4:5];return;}
            if(s.View==1){RenderLogs(s);return;}
            _state.gameObject.SetActive(true);Visible("toggle",true);Caption("toggle",m.Machines[s.Machine]?"关闭本机":"开启本机");Visible("save",s.Machine!=6);Visible("deliver",s.Area==2);Caption("deliver",m.Accepted>=30?"确认交付":"尚未达标 "+m.Accepted+"/30");
            _fields.gameObject.SetActive(true);for(int i=0;i<8;i++){_rows[i].gameObject.SetActive(false);_keys[i]=null;}
            _body.rectTransform.anchoredPosition=new Vector2(0,-54);_body.rectTransform.sizeDelta=new Vector2(1112,396);
            switch(s.Machine){case 0:case 1:Row(0,s.Machine==0?"glass":"metal","每周期（2.1秒）投料件数",(s.Machine==0?c.Glass:c.Metal).ToString());_body.text="\n\n开启后持续供料；关闭只停止新物品产生。\n进料带满时自动等待，有空间后继续。\n\n"+(s.Machine==0?"玻璃件：2 kg / 件，易碎。":"金属件：1 kg / 件，非易碎。");break;
                case 2:Row(0,"scan","输出字段",FactoryModel.FieldName(c.ScanField));_body.text="\n\n仅输出所选字段。已经离开扫描位的货物保留旧数据；选择字段不会限制分拣机的可选字段。\n\n类型：玻璃件 / 金属件\n易碎：是 / 否\n重量：数字（kg）";break;
                case 3:Row(0,"sort","如果：读取字段",FactoryModel.FieldName(c.SortField));Row(1,"op","比较",new[]{"等于","不等于","大于","小于"}[c.Operator]);Row(2,"value","比较值",FactoryModel.ValueName(c.Value));Row(3,"yes","成立：送往",Slot(c.Yes));Row(4,"no","否则：送往",Slot(c.No));_body.text="\n\n\n\n\n\n\n\n\n\nA/B槽不预设类型。字段缺失时停在入口，不执行否则；去向已确定的货物不会重新分流。";break;
                case 4:Row(0,"take1","第1行：从",Slot(c.Take1));Row(1,"count1","取件数量",c.Count1.ToString());Row(2,"take2","第2行：从",Slot(c.Take2));Row(3,"count2","取件数量",c.Count2.ToString());_body.text="\n\n\n\n\n\n\n\n第3行：组合成一箱，送往运输区，再回到第1行。\n缺料保留已取物料；已开始批次沿用原程序。\n当前已取 "+(m.CurrentWork?.Parts.Count??0)+"件，正在装箱："+(m.Assembly?.Id??"无");break;
                case 5:Row(0,"speed","带速（单位/秒）",c.TransportSpeed.ToString());_body.text="\n\n单条运输带；每箱在入口取得本次运输速度。\n速度影响送达时间和转弯震动。已进入的箱子保持原速度。\n关闭运输机时带上物料停止，交接处排队。\n\n查阅完整设备手册可了解易碎物料运输规范。";break;
                case 6:_body.text="实验套件 ×30\n每箱玻璃件×2、金属件×1，完整送达。\n\n验收标准固定，关闭验收机时箱子在末端等待。\n重新开启后继续验收。\n\n合格："+m.Accepted+"/30　异常："+m.Rejected+"\n待回收："+m.Rejects.Count+" 箱";break;}
            _body.text=_body.text.TrimStart('\n');
            int rowCount=s.Machine==3?5:s.Machine==4?4:s.Machine==6?0:1;
            _body.rectTransform.anchoredPosition=new Vector2(0,-54-rowCount*46);
            _body.rectTransform.sizeDelta=new Vector2(1112,Mathf.Max(80,396-rowCount*46));
        }
        void RenderTrace(FactorySession s)
        {
            _builder.Clear();if(s.Selected==null||!s.Model.History.TryGetValue(s.Selected,out var cargo)){_body.text="记录已淘汰。";return;}
            _builder.Append(cargo.Box?"套件 · 玻璃×"+cargo.Glass+" / 金属×"+cargo.Metal:FactoryModel.Material(cargo.Type)+" · "+cargo.Weight+" kg · "+(cargo.Fragile?"易碎":"非易碎")).Append("\n已扫描数据：");
            foreach(var pair in cargo.Data)_builder.Append(pair.Key==3?"件数":FactoryModel.FieldName(pair.Key)).Append('=').Append(FactoryModel.ValueName(pair.Value)).Append(' ');
            if(cargo.Data.Count==0)_builder.Append("未读取");_builder.Append("\n\n");
            int pages=Mathf.Max(1,Mathf.CeilToInt(cargo.Trace.Count/5f));s.LogPage=Mathf.Clamp(s.LogPage,0,pages-1);_builder.Append("追踪记录 ").Append(s.LogPage+1).Append('/').Append(pages).Append("\n\n");
            for(int i=s.LogPage*5;i<Mathf.Min(cargo.Trace.Count,(s.LogPage+1)*5);i++)_builder.Append(cargo.Trace[i].Time.ToString("0.0")).Append("s · ").Append(cargo.Trace[i].Text).Append("\n\n");
            _body.text=_builder.ToString();Visible("previous",true);Visible("next",true);
        }
        void RenderLogs(FactorySession s)
        {
            var m=s.Model;_builder.Clear();var lines=new List<string>();
            if(s.Area==2){foreach(var a in m.Audits)lines.Add((a.Ok?"通过":"异常")+"  "+a.Id+" / "+a.Time.ToString("0.0")+"s\n实际收到：玻璃 "+a.Glass+"/2 · 金属 "+a.Metal+"/1 · 破损 "+a.Damaged+"\n原料编号："+string.Join("、",a.Parts));}
            foreach(var e in m.Logs[s.Area])lines.Add(TimeEntry(e));int perPage=s.Area==2?2:4;int pages=Mathf.Max(1,Mathf.CeilToInt(lines.Count/(float)perPage));s.LogPage=Mathf.Clamp(s.LogPage,0,pages-1);_builder.Append("区域日志  ").Append(s.LogPage+1).Append('/').Append(pages).Append("\n\n");
            if(lines.Count==0)_builder.Append("本区尚无处理记录。");for(int i=s.LogPage*perPage;i<Mathf.Min(lines.Count,(s.LogPage+1)*perPage);i++)_builder.Append(lines[i]).Append("\n\n");_body.text=_builder.ToString();Visible("previous",true);Visible("next",true);
        }
        public static readonly string[] ManualTitles={"现场操作","物料规格与工单","供料与扫描","分流与组合","运输调度","交付与清理"};
        public static readonly string[] ManualText={
            "WASD / 方向键移动；M切换全景/近景，R返回人物。\n近景边缘箭头可观察邻区，异区观察不能远程操作。\n\n靠近总电闸按F接通/断开。断电保留物料、程序和验收数量。\n各机台开关独立，靠近区域终端按F配置；终端与手册暂停模拟。\n\n靠近带段、料槽、组合台或回收箱按F，只清理对应对象。\n×1/×2/×4只影响生产，不改变人物移动速度。P暂停/继续。\n点击在途物料查看实际属性、已扫描数据与追踪记录。\nCRT可关闭；菜单重新开始需要确认。",
            "生产工单 / 001\n目标：实验套件 ×30\n\n每箱玻璃件 ×2、金属件 ×1，完整无破损。\n玻璃件：2 kg / 件，易碎。\n金属件：1 kg / 件，非易碎。\n\n只有合格品计入进度。实际属性与已扫描数据是不同的信息；\n程序只能读取扫描器实际输出的字段。",
            "供料机：周期2.1秒，投料数量1～4。进料上限16件，满时等待。\n关闭只停止新物品产生，在途物品继续运行。\n\n扫描器：仅输出一个所选字段：类型、重量、易碎。\n已经扫描的物料保留旧数据，不因修改选项而重新扫描。\n\n类型与易碎：只能等于/不等于。\n重量：可等于/不等于/大于/小于，比较值填写数字。\n\n终端数字可点数值后键入，Enter确认；也可使用左右微调。",
            "分拣：只读取已扫描数据。缺少字段时停在入口，不执行否则。\n已确定去向的货物不重新分流。A/B槽均无预设类型，各容量10件。\n\n组合：两条取料语句依次执行，每条取1～4件。\n缺料停在当前行，保留已经取出的物料。装箱后送往运输区，\n再返回第一行；已开始取料的批次使用原程序。\n\n更新从下一箱生效；没有开始取料的空批次可更新。\n走近组合台按F可清理当前工作，不影响其他库存与订单累计。",
            "单条运输带；每箱进入运输带时记录当时速度。\n修改带速只对之后进入的箱子生效，范围80～360。\n关闭运输机时带上物料停止，交接处排队。\n\n易碎物料运输规范\n含玻璃件的套件需要低速运输；带速超过180时，\n转弯震动会造成玻璃破损。请观察在途物料和验收反馈。\n\n修改程序不会修复已破损或已按旧速度进入的箱子。",
            "验收要求固定：玻璃×2、金属×1，完整无破损。\n关闭验收机时箱子在末端等待，开启后继续。\n\n累计30份合格套件后停止供料，现场与未完成物料保留。\n必须走到04终端确认交付，不会自动跳关。\n\n不合格箱进入回收记录，不计入30份。\n局部清理只清理所选带段、料槽、组合台或回收箱；\n不会清空整个工厂，也不会扣除已验收数量。"};
        public void Dispose(){DisposeTerminalCrt();if(_canvas){if(Application.isPlaying)UnityEngine.Object.Destroy(_canvas);else UnityEngine.Object.DestroyImmediate(_canvas);}}
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FactoryRaster : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();var r=rectTransform.rect;for(float y=r.yMin;y<r.yMax;y+=4){int n=vh.currentVertCount;var c=new Color32(0,0,0,45);vh.AddVert(new Vector2(r.xMin,y),c,Vector2.zero);vh.AddVert(new Vector2(r.xMin,y+1),c,Vector2.zero);vh.AddVert(new Vector2(r.xMax,y+1),c,Vector2.zero);vh.AddVert(new Vector2(r.xMax,y),c,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}}
    }
}
