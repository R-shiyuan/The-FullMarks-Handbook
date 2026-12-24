using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace University.Factory
{
    // Native, independently interactive layers. Positions at 1600x900 follow the v9 DOM measurements.
    public sealed partial class FactoryUI
    {
        RectTransform _scrollClip,_scrollContent,_dropdown,_replicaCopy,_sideContext,_sideDetail,_sideScrollClip;
        TMP_Text _terminalNumber,_kicker,_sideLive;
        FactoryTerminalSurface _surface;
        readonly List<TMP_Text> _copy=new List<TMP_Text>();
        readonly List<GameObject> _copyPanels=new List<GameObject>();
        readonly FactorySymbol[] _selectArrows=new FactorySymbol[8];
        readonly FactorySymbol[] _auditArrows=new FactorySymbol[30];
        readonly bool[] _auditOpen=new bool[30];
        FactorySymbol _crtCheck,_pauseSymbol;
        FactorySymbol Symbol(RectTransform parent,string name,FactorySymbol.Shape shape,float x,float y,float w,float h,Color color)
        {
            var symbol=Make(parent,name,w,h,x,y).gameObject.AddComponent<FactorySymbol>();symbol.Symbol=shape;symbol.color=color;symbol.raycastTarget=false;return symbol;
        }
        readonly Dictionary<string,Color> _replicaColors=new Dictionary<string,Color>();
        readonly List<FactoryTerminalCurve> _curves=new List<FactoryTerminalCurve>();
        float _scroll,_scrollHeight=306;
        int _dropRow=-1,_dropCount;
        string _dropKey;
        FactoryPanel _scrollPanel=(FactoryPanel)(-1);int _scrollMachine=-1,_scrollView=-1,_scrollManual=-1;
        readonly string[] _fieldHints={
            "类型：物品的类别。比较值从“玻璃件、金属件”中选择。",
            "易碎：玻璃件为“是”，金属件为“否”。这是真实属性；分拣程序需要扫描器实际读取它。",
            "重量（kg）：玻璃包装件单件2 kg，金属包装件单件1 kg。扫描后才能供程序读取；比较值填写数字。"};
        static readonly Color Edge=new Color32(173,66,84,255),Dim=new Color32(192,170,181,255),Hi=new Color32(255,83,106,255);

        static void Place(RectTransform rt,float x,float y,float w,float h)
        {rt.pivot=new Vector2(0,1);rt.anchorMin=rt.anchorMax=new Vector2(0,1);rt.localScale=Vector3.one;rt.sizeDelta=new Vector2(w,h);rt.anchoredPosition=new Vector2(x,-y);}
        static void Border(RectTransform rt,Color color,float width=1)
        {
            var outline=rt.GetComponent<Outline>();if(outline)outline.enabled=false;
            var frame=rt.Find("Frame") as RectTransform;
            if(!frame){frame=Make(rt,"Frame",rt.rect.width,rt.rect.height,0,0);frame.anchorMin=Vector2.zero;frame.anchorMax=Vector2.one;frame.pivot=new Vector2(.5f,.5f);frame.offsetMin=frame.offsetMax=Vector2.zero;}
            var graphic=frame.GetComponent<FactoryBorder>()??frame.gameObject.AddComponent<FactoryBorder>();
            graphic.color=color;graphic.Thickness=Mathf.Max(1,width);graphic.raycastTarget=false;frame.SetAsLastSibling();
        }
        TMP_Text RText(RectTransform p,string name,string text,int size,Color color,float x,float y,float w,float h,TMP_FontAsset font=null)
        {
            var t=Text(p,name,text,size,color,w,h,x,y,TextAlignmentOptions.TopLeft);
            if(font)t.font=font;t.overflowMode=TextOverflowModes.Overflow;t.extraPadding=true;
            return t;
        }
        void PositionButton(string id,float x,float y,float w,float h,int size=16)
        {Place(Buttons[id],x,y,w,h);Place(_captions[id].rectTransform,7,0,w-14,h);_captions[id].fontSize=size;_captions[id].alignment=TextAlignmentOptions.Midline;}
        bool _replaceReplicaNumber;
        int _dropSelection;
        public bool ReplicaDropdownOpen=>_skin&&_dropRow>=0;
        public void ReplicaDropdownKey(int direction,bool choose,FactorySession s)
        {
            if(!ReplicaDropdownOpen)return;
            if(choose){ChooseReplicaOption(_dropSelection,s);return;}
            if(direction==0){CloseReplicaDropdown();return;}
            _dropSelection=(_dropSelection+direction+_dropCount)%_dropCount;ReplicaHover("option"+_dropSelection);
        }
        public void ReplicaPointerDown(Vector2 point,FactorySession s)
        {
            if(!_skin)return;
            if(_scrollTrack&&_scrollTrack.gameObject.activeInHierarchy&&Hit(_scrollTrack,point))_dragScroll=true;
            if(_dropRow>=0&&!Hit(_dropdown,point)&&!Hit(Buttons["field"+_dropRow],point))CloseReplicaDropdown();
            if(EditingRow>=0&&!Hit(Buttons["field"+EditingRow],point))CommitNumber(s);
        }
        readonly TMP_Text[] _liveMachineStates=new TMP_Text[7];
        readonly TMP_Text[] _liveBinCounts=new TMP_Text[2];
        TMP_Text _liveRejectCount,_liveSpeed,_liveInput;
        static readonly Vector2[] StatusPositions={new Vector2(135,290),new Vector2(135,540),new Vector2(624.6f,414),new Vector2(1088.6f,406),new Vector2(1642,413),new Vector2(1812.14f,949),new Vector2(529.7f,1286)};
        void AddLiveWorldLabel(string text,Vector2 position,int size,TMP_FontAsset font,out TMP_Text result)
        {
            WorldLabel(text,position,size,Ink);result=_worldLabels[_worldLabels.Count-1];result.font=font;result.alignment=TextAlignmentOptions.Midline;
        }
        void ConfigureReplica()
        {
            // Glyph bounds alignment avoids clipping from the CJK font's larger typographic line box.
            Border(_introCard,Red,.5f);Caption("close","ESC 返回现场");Caption("pause","");
            _pauseSymbol=Symbol(Buttons["pause"],"PauseSymbol",FactorySymbol.Shape.Pause,12,8,18,20,Paper);
            Caption("menu","");Symbol(Buttons["menu"],"MenuSymbol",FactorySymbol.Shape.Menu,9,10,20,22,Ink);
            Buttons["power"].Find("PowerIcon").GetComponent<TMP_Text>().text="";
            Symbol(Buttons["power"],"PowerSymbol",FactorySymbol.Shape.Power,10,8,29,30,new Color32(255,74,96,255));
            Caption("overview","全景 M");Caption("return","返回 R");
            foreach(var t in Root.GetComponentsInChildren<TMP_Text>(true))if(t.fontStyle==FontStyles.Bold&&t.font==_skin.Body){t.font=_skin.BodyBold;t.fontStyle=FontStyles.Normal;}
            foreach(var id in new[]{"pause","speed0","speed1","speed2"}){_captions[id].font=_skin.Mono;_captions[id].color=Paper;_replicaColors[id]=new Color32(38,43,53,255);}
            PositionButton("order",24,13,342,25,11);_captions["order"].alignment=TextAlignmentOptions.MidlineLeft;
            _sideScrollClip=null;
            for(int i=0;i<7;i++)AddLiveWorldLabel("",StatusPositions[i]+new Vector2(68,12),13,_skin.Body,out _liveMachineStates[i]);
            for(int i=0;i<2;i++){var r=FactoryLayout.Machines[3+i];AddLiveWorldLabel("0/10",r.center+new Vector2(0,r.height*.5f+16),23,_skin.Display,out _liveBinCounts[i]);}
            var rejects=FactoryLayout.Machines[7];AddLiveWorldLabel("回收 0",rejects.center+new Vector2(0,68),17,_skin.Body,out _liveRejectCount);
            AddLiveWorldLabel("300",new Vector2(1110*2000f/1400,965),47,_skin.Display,out _liveSpeed);
            AddLiveWorldLabel("当前带速",new Vector2(1110*2000f/1400,933),15,_skin.Body,out var speedLabel);
            AddLiveWorldLabel("单位 / 秒",new Vector2(1110*2000f/1400,1000),12,_skin.Body,out var speedUnit);
            AddLiveWorldLabel("进料缓存",new Vector2(250*2000f/1400+55,565),17,_skin.Body,out var cacheLabel);
            AddLiveWorldLabel("0/16",new Vector2(250*2000f/1400+45,598),43,_skin.Display,out _liveInput);
            foreach(var t in Root.GetComponentsInChildren<TMP_Text>(true))
            {if(t.alignment==TextAlignmentOptions.Left)t.alignment=TextAlignmentOptions.MidlineLeft;else if(t.alignment==TextAlignmentOptions.Center)t.alignment=TextAlignmentOptions.Midline;t.extraPadding=true;}
            _count.alignment=TextAlignmentOptions.MidlineLeft;Place(_count.rectTransform,24,418,115,110);
            var big=_introCard.Find("OrderLeft/Big30").GetComponent<TMP_Text>();big.alignment=TextAlignmentOptions.MidlineLeft;
            Place(big.rectTransform,14,0,240,155);
            var heading=_introCard.Find("OrderTitle").GetComponent<TMP_Text>();heading.fontStyle=FontStyles.Normal;heading.alignment=TextAlignmentOptions.MidlineLeft;
            var side=(RectTransform)_count.transform.parent;
            _sideScrollClip=Make(Root,"SidebarViewport",392,880,1198,10);Paint(_sideScrollClip,new Color32(247,248,250,255));_sideScrollClip.gameObject.AddComponent<RectMask2D>();
            side.SetParent(_sideScrollClip,false);Place(side,0,0,392,1500);_sideScrollClip.SetSiblingIndex(Modal.GetSiblingIndex());
            _sideContext=Make(side,"MachineContext",342,145,24,607);_sideLive=RText(_sideContext,"ContextCopy","",12,Ink,0,0,342,145);
            _sideDetail=Make(side,"TrackedMaterial",342,600,24,840);_detail.transform.SetParent(_sideDetail,false);Place(_detail.rectTransform,0,0,342,550);_detail.alignment=TextAlignmentOptions.TopLeft;
            Buttons["untrack"].SetParent(_sideDetail,false);Place(Buttons["untrack"],314,0,28,28);Buttons["trace"].SetParent(_sideDetail,false);Place(Buttons["trace"],0,550,210,32);
            // The sidebar itself scrolls when tracking adds content, as in the browser prototype.
            _sideDetail.gameObject.SetActive(false);
            _notice.alignment=TextAlignmentOptions.MidlineLeft;Place(_notice.rectTransform,18,666,760,34);
            Place((RectTransform)_prompt.transform.parent,300,420,420,41);_prompt.alignment=TextAlignmentOptions.Midline;
            PositionButton("right",1130,340,40,48);PositionButton("down",565,704,48,40);
            Modal.GetComponent<Image>().color=new Color32(18,19,26,199);
            Sheet.GetComponent<Image>().enabled=false;
            _surface=Make(Sheet,"PhosphorSurface",1056,738,0,0).gameObject.AddComponent<FactoryTerminalSurface>();_surface.raycastTarget=false;_surface.transform.SetAsFirstSibling();
            Sheet.Find("TopSignal").gameObject.SetActive(false);
            _kicker=RText(OrderCard,"Kicker","现场控制终端",13,Hi,59,55,600,24,_skin.Terminal);
            _terminalNumber=RText(OrderCard,"TerminalNumber","01",59,Hi,59,76,82,72,_skin.Terminal);
            _title.fontSize=38;_title.alignment=TextAlignmentOptions.MidlineLeft;
            Place(_title.rectTransform,144,77,670,64);PositionButton("close",853,59,140,47,19);Visible("modalCrt",false);
            Place(_subtitle.rectTransform,49,151,956,29);_subtitle.fontSize=16;_subtitle.color=Dim;
            Place(_tabs,49,195,956,48);Place(_views,49,254,956,50);
            for(int i=0;i<3;i++)PositionButton("machine"+i,i*172,0,i==2?132:168,48,19);
            PositionButton("program",8,0,86,42);PositionButton("logs",98,0,86,42);PositionButton("help",188,0,86,42);
            var viewLine=Make(_views,"Divider",956,1,0,49);Paint(viewLine,Edge);
            _scrollClip=Make(OrderCard,"ScrollViewport",956,307,49,314);_scrollClip.gameObject.AddComponent<RectMask2D>();
            _scrollContent=Make(_scrollClip,"ScrollContent",956,307,0,0);_content.SetParent(_scrollContent,false);Place(_content,0,0,956,307);
            Place(_state.rectTransform,8,0,785,64);_state.fontSize=19;_state.alignment=TextAlignmentOptions.MidlineLeft;
            PositionButton("toggle",845,6,99,47,19);Rule(_content,0,63,950);
            Place(_fields,0,0,956,600);_replicaCopy=Make(_content,"ProgramCopy",956,1000,0,0);_replicaCopy.SetAsFirstSibling();
            _body.gameObject.SetActive(false);
            Place(_footer,49,631,956,56);Rule(_footer,0,0,956);PositionButton("save",846,2,96,47,19);PositionButton("deliver",710,2,128,47,19);PositionButton("spec",0,2,214,47,16);
            PositionButton("action",846,2,96,47,19);PositionButton("secondary",700,2,136,47,19);
            Place(_error.rectTransform,49,690,950,26);_error.fontSize=16;
            for(int i=0;i<8;i++){Visible("dec"+i,false);Visible("inc"+i,false);_rows[i].gameObject.SetActive(false);_rowLabels[i].fontSize=16;_rowLabels[i].alignment=TextAlignmentOptions.MidlineLeft;_selectArrows[i]=Symbol(Buttons["field"+i],"SelectArrow",FactorySymbol.Shape.Chevron,0,10,14,20,TerminalText);_selectArrows[i].gameObject.SetActive(false);}
            _dropdown=Make(OrderCard,"SelectionMenu",180,200,0,0);Paint(_dropdown,new Color32(16,12,20,255));Border(_dropdown,Hi);
            for(int i=0;i<4;i++)Button(_dropdown,"option"+i,"",180,36,0,i*36);_dropdown.gameObject.SetActive(false);
            for(int i=0;i<6;i++)Button(OrderCard,"manualTab"+i,ManualTitles[i],i==1?125:134,36,49+i*140,176);
            PositionButton("modalCrt",49,132,250,35);Caption("modalCrt","电子屏幕效果");_crtCheck=Symbol(Buttons["modalCrt"],"CRTCheck",FactorySymbol.Shape.Check,8,9,16,16,TerminalText);
            Place(_raster.GetComponent<RectTransform>(),0,0,1056,738);_raster.transform.SetAsLastSibling();
            foreach(var p in _fills){_replicaColors[p.Key]=p.Value.color;if(p.Value.transform.IsChildOf(Sheet))Border(p.Value.rectTransform,Edge);}
            for(int i=0;i<30;i++)
            {
                Button(_replicaCopy,"audit"+i,"",950,27,0,0);
                _auditArrows[i]=Symbol(Buttons["audit"+i],"Disclosure",FactorySymbol.Shape.Play,0,6,14,16,TerminalText);
                _auditArrows[i].rectTransform.pivot=new Vector2(.5f,.5f);_auditArrows[i].rectTransform.anchoredPosition=new Vector2(7,-14);
                Buttons["audit"+i].gameObject.SetActive(false);
            }
            ConfigureReadability();
            ConfigureControlGroups();
            ConfigureTerminalCrt();
            ConfigureTerminalBoot();
        }
        static void DestroyReplicaObject(GameObject target)
        {
            if(!target)return;target.SetActive(false);
            if(Application.isPlaying)UnityEngine.Object.Destroy(target);else UnityEngine.Object.DestroyImmediate(target);
        }
        void ClearReplicaCopy()
        {
            foreach(var text in _copy)if(text)DestroyReplicaObject(text.gameObject);_copy.Clear();
            foreach(var panel in _copyPanels)DestroyReplicaObject(panel);_copyPanels.Clear();
        }
        void CopyPanel(float x,float y,float w,float h,Color color,bool border=false)
        {
            var rt=Make(_replicaCopy,"ProgramPanel",w,h,x,y);Paint(rt,color);if(border)Border(rt,Edge);rt.SetAsFirstSibling();_copyPanels.Add(rt.gameObject);
        }
        TMP_Text Copy(string text,float x,float y,float w=950,float h=60,int size=19,Color? color=null)
        {var t=RText(_replicaCopy,"Text",text,size,color??TerminalText,x,y,w,h,_skin.Terminal);_copy.Add(t);return t;}
        void SetScrollHeight(float height)
        {_scrollHeight=Mathf.Max(_scrollClip.rect.height,height);_scrollContent.sizeDelta=new Vector2(_scrollClip.rect.width,_scrollHeight);_scroll=Mathf.Clamp(_scroll,0,Mathf.Max(0,_scrollHeight-_scrollClip.rect.height));_scrollContent.anchoredPosition=new Vector2(0,_scroll);UpdateScrollIndicator();}
        void RenderReplicaPanel(FactorySession s)
        {
            _crtTextDirty=true;
            RestoreControlGroups();
            CloseReplicaDropdown();
            bool enteringLogs=s.Panel==FactoryPanel.Terminal&&s.View==1&&(_scrollPanel!=s.Panel||_scrollMachine!=s.Machine||_scrollView!=s.View);
            if(enteringLogs){Array.Clear(_auditOpen,0,_auditOpen.Length);_auditOpen[0]=true;}
            if(_scrollPanel!=s.Panel||_scrollMachine!=s.Machine||_scrollView!=s.View||_scrollManual!=s.ManualPage)_scroll=0;
            _scrollPanel=s.Panel;_scrollMachine=s.Machine;_scrollView=s.View;_scrollManual=s.ManualPage;
            _intro.gameObject.SetActive(s.Panel==FactoryPanel.Order);Modal.gameObject.SetActive(s.Panel!=FactoryPanel.None&&s.Panel!=FactoryPanel.Order);
            for(int i=0;i<30;i++)Visible("audit"+i,false);
            if(s.Panel==FactoryPanel.None||s.Panel==FactoryPanel.Order)return;
            ClearReplicaCopy();_body.gameObject.SetActive(false);_terminalNumber.gameObject.SetActive(false);_kicker.gameObject.SetActive(true);
            foreach(string id in new[]{"save","deliver","spec","previous","next","action","secondary","toggle","modalCrt"})Visible(id,false);
            for(int i=0;i<6;i++)Visible("manualTab"+i,false);
            _tabs.gameObject.SetActive(false);_views.gameObject.SetActive(false);_fields.gameObject.SetActive(false);_state.gameObject.SetActive(false);
            for(int i=0;i<8;i++){_rows[i].gameObject.SetActive(false);_keys[i]=null;}
            _subtitle.text="";_error.text="";_surface.gameObject.SetActive(true);Sheet.GetComponent<Image>().enabled=false;Visible("close",true);
            foreach(Transform child in _footer)if(child.name=="Rule")child.gameObject.SetActive(true);
            foreach(Transform child in _content)if(child.name=="Rule")child.gameObject.SetActive(s.Panel==FactoryPanel.Terminal&&s.View==0);
            Place(_kicker.rectTransform,59,55,600,24);_title.font=_skin.Terminal;_title.fontSize=38;_title.color=TerminalText;
            _kicker.font=_skin.Terminal;_kicker.color=Hi;
            foreach(var id in new[]{"action","secondary","close"}){_captions[id].font=_skin.Terminal;_captions[id].color=TerminalText;}
            PositionButton("save",846,2,96,47,19);PositionButton("deliver",710,2,128,47,19);PositionButton("spec",0,2,214,47,16);
            Place(Modal,0,0,s.Panel==FactoryPanel.Terminal?1194.5f:1600,900);
            Place(Sheet,s.Panel==FactoryPanel.Terminal?69.7f:80,s.Panel==FactoryPanel.Terminal?81:81, s.Panel==FactoryPanel.Terminal?1056:1440,738);
            Place(OrderCard,0,0,Sheet.rect.width,738);Place(_surface.rectTransform,0,0,Sheet.rect.width,738);Place(_raster.GetComponent<RectTransform>(),0,0,Sheet.rect.width,738);
            Place(_title.rectTransform,49,52,Sheet.rect.width-260,76);PositionButton("close",Sheet.rect.width-202,49,140,47,19);
            Place(_scrollClip,49,225,Sheet.rect.width-98,400);Place(_content,0,0,_scrollClip.rect.width,1000);Place(_fields,0,0,_scrollClip.rect.width,800);Place(_replicaCopy,0,0,_scrollClip.rect.width,1500);
            Place(_footer,49,631,Sheet.rect.width-98,56);_footer.gameObject.SetActive(true);_kicker.text="设备资料库";Caption("close",s.Panel==FactoryPanel.Terminal?"ESC 返回现场":"ESC 返回");
            if(s.Panel==FactoryPanel.Terminal)
            {
                _kicker.text="现场控制终端";_terminalNumber.gameObject.SetActive(true);_terminalNumber.text=s.Area==2?"04":s.Area==3?"03":(s.Area+1).ToString("00");
                _title.text=FactoryLayout.Areas[s.Area];Place(_title.rectTransform,144,77,670,64);PositionButton("close",853,59,140,47,19);
                _subtitle.text="模拟已暂停  /  总电源："+(s.Model.Power?"已接通":"未接通");
                Place(_scrollClip,49,314,956,307);Place(_content,0,0,956,1000);Place(_fields,0,0,956,800);
                _tabs.gameObject.SetActive(true);_views.gameObject.SetActive(true);
                var group=FactoryLayout.AreaMachines[s.Area];float x=8;
                for(int i=0;i<3;i++){Visible("machine"+i,i<group.Length);if(i<group.Length){string name=FactoryLayout.MachineNames[group[i]]+" · "+(s.Model.Machines[group[i]]?"开":"关");Caption("machine"+i,name);float w=group[i]<2?168:132;PositionButton("machine"+i,x,0,w,48,19);x+=w+4;}}
                Visible("save",s.Machine!=6);Visible("deliver",s.Area==2);Caption("deliver","确认交付");
                if(s.Area==2)PositionButton("deliver",846,2,96,47,19);
                if(s.View==0)RenderReplicaProgram(s);else if(s.View==1)RenderReplicaLogs(s);else RenderReplicaHelp(s,s.Area==0?2:s.Area==1?3:s.Area==3?4:5,true);
            }
            else if(s.Panel==FactoryPanel.Manual)
            {
                _title.text="操作手册";Visible("modalCrt",true);
                PositionButton("close",1287,49,106,47,19);PositionButton("modalCrt",49,132,260,35,19);
                float tabX=49;for(int i=0;i<6;i++){Visible("manualTab"+i,true);Caption("manualTab"+i,ReplicaManualTitles[i]);float width=i==2||i==3?82:72;PositionButton("manualTab"+i,tabX,176,width,36,13);_captions["manualTab"+i].textWrappingMode=TextWrappingModes.NoWrap;tabX+=width+6;}
                Place(_scrollClip,49,226,1342,462);RenderReplicaHelp(s,s.ManualPage,false);_footer.gameObject.SetActive(false);
            }
            else if(s.Panel==FactoryPanel.Trace){_title.text="物料追踪 / "+s.Selected;_kicker.text="实际属性 / 已扫描数据";RenderReplicaTrace(s);}
            else if(s.Panel==FactoryPanel.Complete)RenderCompletionPaper(s);
            else RenderReplicaSimple(s);
            _dropdown.SetAsLastSibling();_raster.transform.SetAsLastSibling();
            foreach(string id in new[]{"save","deliver","spec"})if(Buttons[id].gameObject.activeSelf){var rt=Buttons[id];PositionButton(id,rt.anchoredPosition.x,12,rt.rect.width,47,19);}
            UpdateScrollIndicator();
            CaptureControlGroups();
        }
        void ReplicaRow(int row,string key,string title,string value,float x,float y,float labelWidth,float inputWidth=100)
        {
            _keys[row]=key;_rows[row].gameObject.SetActive(true);Place(_rows[row],x,y,labelWidth+inputWidth+8,42);
            _rowLabels[row].text=title;Place(_rowLabels[row].rectTransform,0,0,labelWidth,42);
            bool dropdown=value.EndsWith(" ▾",StringComparison.Ordinal);if(dropdown)value=value.Substring(0,value.Length-2);
            PositionButton("field"+row,labelWidth+8,0,inputWidth,42,16);Caption("field"+row,value);
            _selectArrows[row].gameObject.SetActive(dropdown);Place(_selectArrows[row].rectTransform,inputWidth-20,10,14,20);
            _rowLabels[row].textWrappingMode=TextWrappingModes.NoWrap;
            _captions["field"+row].alignment=TextAlignmentOptions.MidlineLeft;
            Place(_captions["field"+row].rectTransform,10,0,inputWidth-(dropdown?34:20),42);
        }
        void RenderReplicaProgram(FactorySession s)
        {
            var m=s.Model;var c=s.Draft;_fields.gameObject.SetActive(true);_state.gameObject.SetActive(true);Visible("toggle",true);
            _state.text=FactoryLayout.MachineNames[s.Machine];Caption("toggle",m.Machines[s.Machine]?"关闭本机":"开启本机");
            Copy(m.MachineState(s.Machine),690,15,140,45,16,Dim).alignment=TextAlignmentOptions.MidlineRight;
            switch(s.Machine)
            {
                case 0:case 1:
                    Copy("开启后持续供料；关闭只停止产生新物品，在途物品继续运行。",0,87);
                    ReplicaRow(0,s.Machine==0?"glass":"metal","每周期（2.1秒）投料件数",(s.Machine==0?c.Glass:c.Metal).ToString(),5,140,182,84);
                    Copy((s.Machine==0?"玻璃包装件：2 kg / 件，易碎。":"金属包装件：1 kg / 件，不易碎。")+"\n缓冲区满时自动等待，有空间后继续。",14,211,920,74,16,Dim);SetScrollHeight(285);break;
                case 2:
                    ReplicaRow(0,"scan","输出字段",FactoryModel.FieldName(c.ScanField)+" ▾",5,91,72,126);
                    Copy(_fieldHints[c.ScanField],14,155,916,65,16,Dim);
                    Copy("读取下一件经过扫描位的货物。已离开的货物保留旧数据；选择字段不会限制分拣机的可选字段。",0,239,950,80,16,Dim);SetScrollHeight(330);break;
                case 3:
                    CopyPanel(0,83,950,321,new Color32(12,9,16,255),true);CopyPanel(14,132,1,190,Edge);CopyPanel(14,337,1,51,Edge);
                    Copy("每当入口有货物时：",14,91,910,32,19);Copy("如果",26,147,50,42,19);ReplicaRow(0,"sort","读取字段",FactoryModel.FieldName(c.SortField)+" ▾",84,140,68,132);
                    Copy(_fieldHints[c.SortField],28,205,895,60,16,Dim);
                    ReplicaRow(1,"op","比较",new[]{"等于","不等于","大于","小于"}[c.Operator]+" ▾",28,270,38,100);
                    ReplicaRow(2,"value",c.SortField==2?"比较值（数字）":"比较值",(c.SortField==1?(c.Value=="true"?"是":"否"):FactoryModel.ValueName(c.Value))+(c.SortField==2?"":" ▾"),212,270,c.SortField==2?112:54,112);
                    ReplicaRow(3,"yes","成立：送往",Slot(c.Yes)+" ▾",c.SortField==2?472:414,270,88,84);
                    Copy("否则",26,339,50,42,19);ReplicaRow(4,"no","送往",Slot(c.No)+" ▾",84,332,38,84);
                    Copy("A/B槽不预设物料类型。未读取字段时停在入口，不执行否则；去向已确定的货物不会重新分流。",0,424,950,80,16,Dim);SetScrollHeight(512);break;
                case 4:
                    CopyPanel(0,83,950,245,new Color32(12,9,16,255),true);
                    Copy("持续执行：",14,91,910,32,19);Copy("第1行",26,144,64,42,19);ReplicaRow(0,"take1","从",Slot(c.Take1)+" ▾",114,140,22,84);ReplicaRow(1,"count1","取件数量",c.Count1.ToString(),350,140,72,84);
                    Copy("第2行",26,211,64,42,19);ReplicaRow(2,"take2","从",Slot(c.Take2)+" ▾",114,207,22,84);ReplicaRow(3,"count2","取件数量",c.Count2.ToString(),350,207,72,84);
                    Copy("第3行：组合成一箱，送往运输区，再回到第1行。",26,278);
                    Copy("当前："+m.MachineState(4)+"\n已取物料："+(m.CurrentWork?.Parts.Count??0)+" 件\n正在装箱："+(m.Assembly?.Id??"无"),14,345,920,110,16,Dim);
                    Copy("缺料停在当前行，保留已取物料。当前一箱沿用开始时的程序；修改从下一箱开始生效。可走近组合台F清理当前工作。",0,475,950,90,16,Dim);SetScrollHeight(570);break;
                case 5:
                    Copy("单条运输带；每箱在入口取得本次运输速度。",0,87);
                    ReplicaRow(0,"speed","带速（单位/秒）",c.TransportSpeed.ToString(),5,140,128,84);
                    Copy("速度影响送达时间和转弯震动。已进入的箱子保持原速度。关闭运输机时带上物料停止，交接处排队。",0,214,950,95,16,Dim);SetScrollHeight(320);break;
                case 6:
                    Copy("实验套件 × 30",0,90,230,45,26);Copy("每箱玻璃件×2、金属件×1，完整送达。",250,98,700,45,16);
                    Copy("验收标准固定。关闭验收机时箱子在末端等待；重新开启继续验收。",0,161);
                    Copy("验收机："+m.MachineState(6)+"；合格 "+m.Accepted+"/30，异常 "+m.Rejected+"；待回收 "+m.Rejects.Count+" 箱",14,231,920,65,16,Dim);SetScrollHeight(315);break;
            }
        }
        void RenderReplicaLogs(FactorySession s)
        {
            float y=0;var m=s.Model;
            _builder.Clear();
            if(s.Area==0)
            {
                int input=0;foreach(var e in m.Entities)if(e.Stage==0)input++;
                _builder.Append("进料带 ").Append(input).Append(" 件；");
                for(int i=0;i<3;i++){if(i>0)_builder.Append(" / ");_builder.Append(FactoryLayout.MachineNames[i]).Append('：').Append(m.MachineState(i));}
            }
            else if(s.Area==1)
            {
                for(int bin=0;bin<2;bin++){_builder.Append(bin==0?"A槽 ":"；B槽 ");foreach(var e in m.Bins[bin])_builder.Append(FactoryModel.Material(e.Type)).Append('、');_builder.Append(" [").Append(m.Bins[bin].Count).Append("/10]");}
                _builder.Append("；分拣：").Append(m.MachineState(3)).Append("；组合：").Append(m.MachineState(4)).Append("；已取料 ");
                if(m.CurrentWork==null||m.CurrentWork.Parts.Count==0)_builder.Append("无");else foreach(var e in m.CurrentWork.Parts)_builder.Append(FactoryModel.Material(e.Type)).Append('、');
            }
            else if(s.Area==3)
            {
                int pending=0,transport=0;foreach(var e in m.Entities){if(e.Stage==2)pending++;if(e.Stage==3)transport++;}
                _builder.Append("交接 ").Append(pending).Append("箱；运输带 ").Append(transport).Append("箱；运输机：").Append(m.MachineState(5));
            }
            else _builder.Append("验收机：").Append(m.MachineState(6)).Append("；合格 ").Append(m.Accepted).Append("/30，异常 ").Append(m.Rejected).Append("；待回收 ").Append(m.Rejects.Count).Append("箱");
            var summary=Copy(_builder.ToString(),14,9,920,60,16,new Color32(229,202,210,255));
            float summaryHeight=Mathf.Max(44,summary.GetPreferredValues(summary.text,920,0).y+18);
            CopyPanel(0,0,950,summaryHeight,new Color32(67,28,41,57));CopyPanel(0,0,1,summaryHeight,Hi);y=summaryHeight+22;
            if(s.Area==2)
            {
                Copy("验收记录",0,y+8,950,40,22);y+=74;
                for(int i=0;i<m.Audits.Count&&i<30;i++)
                {
                    var a=m.Audits[i];string id="audit"+i;Visible(id,true);PositionButton(id,0,y,950,27,16);Caption(id,"");
                    _auditArrows[i].rectTransform.localRotation=Quaternion.Euler(0,0,_auditOpen[i]?-90:0);
                    Copy(a.Ok?"通过":"异常",17,y,38,27,16,a.Ok?new Color32(149,201,169,255):new Color32(255,131,150,255));
                    Copy(a.Id+" · "+a.Time.ToString("0.0")+"s",56,y,880,27,16);y+=27;
                    if(_auditOpen[i])
                    {
                        y+=16;Copy("实际收到：玻璃 "+a.Glass+"/2 · 金属 "+a.Metal+"/1 · 破损 "+a.Damaged,0,y,950,27,16,new Color32(201,194,205,255));y+=42;
                        string result="验收：配比"+(a.Glass==2&&a.Metal==1?"符合":"不符")+" · 完整性"+(a.Damaged==0?"符合":"不符")+"。原料编号："+string.Join("、",a.Parts);
                        var text=Copy(result,0,y,950,60,16,new Color32(201,194,205,255));y+=Mathf.Max(27,text.GetPreferredValues(result,950,0).y)+16;
                    }
                    CopyPanel(0,y+10,950,1,new Color32(87,51,64,255));y+=21;
                }
                if(m.Audits.Count==0){Copy("尚无套件抵达。",0,y,950,36,16,Dim);y+=50;}Copy("区域事件",0,y+16,950,40,22);y+=66;
            }
            if(m.Logs[s.Area].Count==0&&s.Area!=2){Copy("本区尚无处理记录。",0,y,950,40,16,Dim);y+=48;}
            foreach(var e in m.Logs[s.Area])
            {
                var time=Copy(e.Time.ToString("0.0")+"s · "+e.Kind,0,y+8,115,60,16,new Color32(255,131,150,255));
                var text=Copy(e.Text,125,y+8,825,60,16,TerminalText);
                float height=Mathf.Max(time.GetPreferredValues(time.text,115,0).y,text.GetPreferredValues(e.Text,825,0).y)+16;
                CopyPanel(0,y+height,950,1,new Color32(87,51,64,255));y+=height+1;
            }
            SetScrollHeight(y);
        }
        void RenderReplicaHelp(FactorySession s,int page,bool local)
        {
            RenderSectionedManual(page,local);
        }
        void RenderReplicaTrace(FactorySession s)
        {
            if(s.Selected==null||!s.Model.History.TryGetValue(s.Selected,out var e)){Copy("记录已淘汰。",0,0);SetScrollHeight(100);return;}
            Copy(e.Box?"套件 · 玻璃×"+e.Glass+" / 金属×"+e.Metal:FactoryModel.Material(e.Type)+" · "+e.Weight+" kg · "+(e.Fragile?"易碎":"非易碎"),0,0);
            _builder.Clear();_builder.Append("已扫描数据：");foreach(var kv in e.Data)_builder.Append(FactoryModel.FieldName(kv.Key)).Append('=').Append(FactoryModel.ValueName(kv.Value)).Append(' ');if(e.Data.Count==0)_builder.Append("未读取");Copy(_builder.ToString(),0,55,_scrollClip.rect.width,65,16,Dim);
            float y=140;foreach(var line in e.Trace){Copy(line.Time.ToString("0.0")+"s · "+line.Text,0,y,_scrollClip.rect.width,65,16,Dim);y+=75;}SetScrollHeight(y);
        }
        void RenderReplicaSimple(FactorySession s)
        {
            bool complete=s.Panel==FactoryPanel.Complete;
            _surface.gameObject.SetActive(false);Sheet.GetComponent<Image>().enabled=true;Sheet.GetComponent<Image>().color=Paper;
            Place(Sheet,390,250,820,400);Place(OrderCard,0,0,820,400);_kicker.color=Red;_kicker.text=complete?"订单验收 / 001":"现场控制";Place(_kicker.rectTransform,37,35,600,25);
            _title.color=Ink;_title.font=_skin.BodyBold;_title.text=complete?"订单已完成":s.Panel==FactoryPanel.Restart?"重新开始本次订单？":"现场暂停";Place(_title.rectTransform,37,65,746,70);
            Place(_scrollClip,37,150,746,130);Place(_replicaCopy,0,0,746,160);_footer.gameObject.SetActive(false);
            string copy=complete?"30 / 30\n30份实验套件已完整交付。共验收 "+(s.Model.Accepted+s.Model.Rejected)+" 份，其中 "+s.Model.Rejected+" 份未通过。":s.Panel==FactoryPanel.Restart?"当前物料、机台程序和本次订单进度将清空。\n不会修改其他关卡或全局存档。":"程序、在途物料、料槽与已交付数量均保留。\n继续后恢复运行。";
            Copy(copy,0,0,746,140,18,Ink).font=_skin.Body;
            // Buttons remain direct children of their footer; place the footer at the paper card's bottom.
            _footer.gameObject.SetActive(true);Place(_footer,37,318,746,50);Visible("action",true);Visible("secondary",true);
            PositionButton("action",622,0,124,37,14);PositionButton("secondary",490,0,124,37,14);Caption("action",complete?"继续观察":s.Panel==FactoryPanel.Restart?"确认重开":"继续");Caption("secondary",complete?"重新调试":s.Panel==FactoryPanel.Restart?"取消":"重新开始订单");
            foreach(var id in new[]{"action","secondary","close"}){_captions[id].font=_skin.Body;_captions[id].color=id=="action"?Color.white:Ink;}
            Visible("close",!complete);PositionButton("close",690,20,95,35,13);SetScrollHeight(130);
        }
        public bool ReplicaCommand(string id,FactorySession s)
        {
            if(!_skin)return false;
            if(id.StartsWith("audit",StringComparison.Ordinal))
            {
                if(s.Panel==FactoryPanel.Terminal&&s.Area==2&&s.View==1&&int.TryParse(id.Substring(5),out int index)&&index>=0&&index<s.Model.Audits.Count&&index<_auditOpen.Length)
                {_auditOpen[index]=!_auditOpen[index];s.UiRevision++;}
                return true;
            }
            if(id.StartsWith("option",StringComparison.Ordinal)){ChooseReplicaOption(int.Parse(id.Substring(6)),s);return true;}
            if(id.StartsWith("manualTab",StringComparison.Ordinal)){if(!CommitNumber(s))return true;s.ManualPage=int.Parse(id.Substring(9));s.UiRevision++;return true;}
            return false;
        }
        void ReplicaField(int row,int step,FactorySession s)
        {
            if(row<0||row>=8||_keys[row]==null||!CommitNumber(s))return;string key=_keys[row];var c=s.Draft;
            bool numeric=key=="glass"||key=="metal"||key=="count1"||key=="count2"||key=="speed"||(key=="value"&&c.SortField==2);
            if(numeric){CloseReplicaDropdown();if(step==0){EditingRow=row;NumberBuffer=Number(c,key).ToString(System.Globalization.CultureInfo.InvariantCulture);_replaceReplicaNumber=true;Caption("field"+row,NumberBuffer+" ▏");return;}Assign(c,key,Math.Max(key=="value"?-1000:key=="speed"?80:1,Math.Min(key=="value"?1000:key=="speed"?360:4,Number(c,key)+step)));s.UiRevision++;return;}
            if(_dropRow==row){CloseReplicaDropdown();return;}
            _dropRow=row;_dropKey=key;string[] options=key=="scan"||key=="sort"?new[]{"类型","易碎","重量（kg）"}:key=="op"?(c.SortField==2?new[]{"等于","不等于","大于","小于"}:new[]{"等于","不等于"}):key=="value"?(c.SortField==0?new[]{"玻璃件","金属件"}:new[]{"是","否"}):new[]{"A 槽","B 槽"};
            _dropCount=options.Length;_dropSelection=0;var field=Buttons["field"+row];var corners=new Vector3[4];field.GetWorldCorners(corners);var p=OrderCard.InverseTransformPoint(corners[0]);
            float y=-p.y,x=p.x;if(y+options.Length*36>620)y-=42+options.Length*36;
            Place(_dropdown,x,y,Mathf.Max(122,field.rect.width),options.Length*36);_dropdown.gameObject.SetActive(true);_dropdown.SetAsLastSibling();
            for(int i=0;i<4;i++){Visible("option"+i,i<options.Length);if(i<options.Length){PositionButton("option"+i,0,i*36,_dropdown.rect.width,36,16);Caption("option"+i,options[i]);}}
        }
        void ChooseReplicaOption(int value,FactorySession s)
        {
            if(_dropRow<0||value<0||value>=_dropCount)return;var c=s.Draft;
            switch(_dropKey){case "scan":c.ScanField=value;break;case "sort":c.SortField=value;c.Operator=0;c.Value=value==0?"glass":value==1?"true":"1";break;case "op":c.Operator=value;break;case "value":c.Value=c.SortField==0?(value==0?"glass":"metal"):(value==0?"true":"false");break;case "yes":c.Yes=value;break;case "no":c.No=value;break;case "take1":c.Take1=value;break;case "take2":c.Take2=value;break;}
            CloseReplicaDropdown();s.Error="";s.UiRevision++;
        }
        void CloseReplicaDropdown(){_dropRow=-1;_dropKey=null;if(_dropdown)_dropdown.gameObject.SetActive(false);}
        string ReplicaButtonAt(Vector2 p,FactorySession s)
        {
            if(_dropdown&&_dropdown.gameObject.activeInHierarchy){for(int i=0;i<_dropCount;i++)if(Hit(Buttons["option"+i],p))return "option"+i;}
            foreach(var b in Buttons)
            {
                if(b.Key.StartsWith("option",StringComparison.Ordinal)||b.Key.StartsWith("dec",StringComparison.Ordinal)||b.Key.StartsWith("inc",StringComparison.Ordinal))continue;
                if(s.Panel==FactoryPanel.Order){if(!b.Value.IsChildOf(_intro))continue;}
                else if(s.Panel!=FactoryPanel.None&&!b.Value.IsChildOf(Modal))continue;
                if(b.Value.IsChildOf(_scrollClip)&&!Hit(_scrollClip,p))continue;
                if(Hit(b.Value,p))return b.Key;
            }
            return null;
        }
        void ReplicaHover(string id)
        {
            foreach(var kv in _fills)
            {
                string key=kv.Key;bool dark=kv.Value.transform.IsChildOf(Sheet)&&_surface.gameObject.activeSelf;
                Color color=dark?new Color32(24,13,21,255):_replicaColors.TryGetValue(key,out var c)?c:Paper;
                bool active=key=="save"||key=="deliver"||key=="action"||key=="receive"||key=="overview"&&_lastOverview||key=="near"&&!_lastOverview||key=="speed"+_speedIndex||key=="program"&&_view==0||key=="logs"&&_view==1||key=="help"&&_view==2||key=="manualTab"+_manual;
                if(key.StartsWith("machine",StringComparison.Ordinal)&&int.TryParse(key.Substring(7),out int slot)&&_activeMachineSlot==slot)active=true;
                if(dark)color=active?new Color32(76,25,39,255):color;
                else if(key=="pause"||key.StartsWith("speed",StringComparison.Ordinal)){color=active?Red:new Color32(38,43,53,255);_captions[key].color=Paper;}
                else if(key=="action"||key=="receive")color=Red;
                else if(key=="secondary"||key=="close"&&kv.Value.transform.IsChildOf(Sheet))color=Paper;
                if(key==id)color=dark?new Color32(88,34,51,255):key=="action"||key=="receive"?new Color32(168,0,20,255):new Color32(212,214,222,255);
                if(key.StartsWith("audit",StringComparison.Ordinal)){kv.Value.color=Color.clear;continue;}
                if(key=="order")color=Color.clear;kv.Value.color=color;
                if(dark)_captions[key].color=TerminalText;
            }
        }
        bool _lastOverview;int _speedIndex,_activeMachineSlot;
        void UpdateReplicaFrame(FactorySession s)
        {
            _lastOverview=s.Overview;_speedIndex=s.Speed==4?2:s.Speed==2?1:0;_activeMachineSlot=Array.IndexOf(FactoryLayout.AreaMachines[s.Area],s.Machine);
            // Model-driven labels use the caller's unscaled refresh interval, not Editor wall time.
            _replicaLiveClock+=_replicaRefreshDelta;
            bool refreshLive=_replicaLiveClock>=.14f;if(refreshLive)_replicaLiveClock=0;
            if(refreshLive)
            {
            for(int i=0;i<7;i++){_liveMachineStates[i].text=s.Overview?"":s.Model.MachineState(i);}
            for(int i=0;i<2;i++)_liveBinCounts[i].text=s.Model.Bins[i].Count+"/10";
            _liveRejectCount.text="回收 "+s.Model.Rejects.Count;_liveSpeed.text=s.Model.Settings.TransportSpeed.ToString();int input=0;foreach(var cargo in s.Model.Entities)if(cargo.Stage==0)input++;_liveInput.text=input+"/16";
            }
            if(s.Nearby() is FactorySession.Interaction target)UpdatePromptLayout(s,target);
            UpdateControlGroups(s.Crt&&_surface.gameObject.activeSelf);
            _surface.Crt=s.Crt;
            if(_surface.gameObject.activeSelf){_title.color=TerminalText;_title.font=_skin.Terminal;_kicker.color=Hi;}
            if(s.Panel==FactoryPanel.Manual){Caption("modalCrt","电子屏幕效果");_crtCheck.Checked=s.Crt;}
            Caption("pause","");_pauseSymbol.Symbol=s.Paused?FactorySymbol.Shape.Play:FactorySymbol.Shape.Pause;
            for(int i=0;i<4;i++){_areaFills[i].gameObject.SetActive(s.Overview);}
            _sideContext.gameObject.SetActive(!s.Overview);
            if(refreshLive)
            {
                _audit.text="合格 "+s.Model.Accepted;_auditRejected.text="异常 "+s.Model.Rejected;
                if(!s.Overview){_builder.Clear();foreach(int machine in FactoryLayout.AreaMachines[s.ViewRegion])_builder.Append(FactoryLayout.MachineNames[machine]).Append("：").Append(s.Model.MachineState(machine)).Append("\n\n");_sideLive.text=_builder.ToString();_sideLive.rectTransform.sizeDelta=new Vector2(342,Mathf.Max(145,_sideLive.GetPreferredValues(_sideLive.text,342,0).y+6));}
                UpdateSidebarDetail(s);
            }
            if(s.Panel==FactoryPanel.Terminal){_state.text=FactoryLayout.MachineNames[s.Machine];_error.text=s.Error;}
            UpdateTerminalCrt(s);
        }
        public bool ScrollReplica(Vector2 point,float delta,FactorySession s)
        {
            if(!_skin)return false;
            if(s.Panel!=FactoryPanel.None&&s.Panel!=FactoryPanel.Order&&Hit(_scrollClip,point))
            {_scroll=Mathf.Clamp(_scroll-delta*.35f,0,Mathf.Max(0,_scrollHeight-_scrollClip.rect.height));_scrollContent.anchoredPosition=new Vector2(0,_scroll);CloseReplicaDropdown();UpdateScrollIndicator();return true;}
            var side=(RectTransform)_count.transform.parent;
            if(s.Panel==FactoryPanel.None&&Hit(_sideScrollClip,point)&&s.Selected!=null)
            {float max=Mathf.Max(0,_sideScrollHeight-_sideScrollClip.rect.height);float y=Mathf.Clamp(side.anchoredPosition.y-delta*.35f,0,max);side.anchoredPosition=new Vector2(0,y);return true;}
            return false;
        }
    }
}
