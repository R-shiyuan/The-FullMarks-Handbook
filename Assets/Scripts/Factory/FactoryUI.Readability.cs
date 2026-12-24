using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace University.Factory
{
    public sealed partial class FactoryUI
    {
        RectTransform _scrollTrack,_scrollThumb;
        CanvasGroup _orderCardFade;
        TMP_Text _promptKey,_auditRejected;
        float _sideScrollHeight=880;
        bool _dragScroll;
        readonly Image[] _keyFills=new Image[8];
        readonly TMP_Text[] _keyLabels=new TMP_Text[8];
        readonly float[] _keyFlashUntil=new float[8];
        static readonly int[] KeyLabelIndices={0,1,2,3,5,7,9,11};
        static readonly Key[] FeedbackKeys={Key.W,Key.A,Key.S,Key.D,Key.F,Key.M,Key.R,Key.P};
        float _replicaLiveClock,_replicaRefreshDelta;
        sealed class ControlGroup
        {
            public RectTransform Rect;
            public Vector2 Position;
        }
        readonly System.Collections.Generic.List<ControlGroup> _controlGroups=new System.Collections.Generic.List<ControlGroup>();
        void ConfigureControlGroups()
        {
            foreach(var pair in Buttons)
            {
                if(!pair.Value.IsChildOf(Sheet)||pair.Key.StartsWith("field",System.StringComparison.Ordinal)||pair.Key.StartsWith("dec",System.StringComparison.Ordinal)||pair.Key.StartsWith("inc",System.StringComparison.Ordinal)||pair.Key.StartsWith("option",System.StringComparison.Ordinal)||pair.Key.StartsWith("audit",System.StringComparison.Ordinal))continue;
                _controlGroups.Add(new ControlGroup{Rect=pair.Value});
            }
            foreach(var row in _rows)_controlGroups.Add(new ControlGroup{Rect=row});
            foreach(var text in new[]{_title,_terminalNumber,_kicker,_subtitle,_state})_controlGroups.Add(new ControlGroup{Rect=text.rectTransform});
            CaptureControlGroups();
        }
        void RestoreControlGroups()
        {
            foreach(var group in _controlGroups){group.Rect.localScale=Vector3.one;group.Rect.anchoredPosition=group.Position;}
        }
        bool _controlGroupsDirty=true,_controlsWarped;
        float _controlScroll=float.NaN;
        void CaptureControlGroups()
        {
            foreach(var group in _controlGroups)group.Position=group.Rect.anchoredPosition;
            _controlGroupsDirty=true;
        }
        void UpdateControlGroups(bool warp)
        {
            if(!_controlGroupsDirty&&_controlsWarped==warp&&Mathf.Approximately(_controlScroll,_scroll))return;
            _controlGroupsDirty=false;_controlsWarped=warp;_controlScroll=_scroll;
            RestoreControlGroups();if(!warp)return;
            var r=Sheet.rect;
            foreach(var group in _controlGroups)
            {
                var rt=group.Rect;if(!rt.gameObject.activeInHierarchy)continue;
                var center=Sheet.InverseTransformPoint(rt.TransformPoint(rt.rect.center));
                float x=(center.x-r.center.x)/(r.width*.5f),y=(center.y-r.center.y)/(r.height*.5f);
                if(Mathf.Abs(y)>1.1f)continue;
                float rr=x*x+y*y,scale=1-.025f*rr*.35f;
                var shift=new Vector3(-x*rr*.025f*r.width*.5f,-y*rr*.025f*r.height*.5f);
                var localShift=rt.parent.InverseTransformVector(Sheet.TransformVector(shift));
                rt.anchoredPosition=group.Position+(Vector2)localShift+rt.rect.center*(1-scale);
                rt.localScale=new Vector3(scale,scale,1);
            }
        }

        void ConfigureReadability()
        {
            // Fixed typographic roles: compact controls do not inherit TMP's tall CJK line boxes.
            foreach(var pair in _captions)
            {
                pair.Value.textWrappingMode=TextWrappingModes.NoWrap;
                pair.Value.alignment=TextAlignmentOptions.Midline;
                if(pair.Key=="order")pair.Value.alignment=TextAlignmentOptions.MidlineLeft;
                if(pair.Key!="order"&&pair.Key!="crt")Border(Buttons[pair.Key],pair.Value.transform.IsChildOf(Sheet)?Edge:new Color32(160,165,177,255),.5f);
            }
            var powerLabel=Buttons["power"].Find("PowerLabel").GetComponent<TMP_Text>();
            Place(powerLabel.rectTransform,46,3,94,15);powerLabel.fontSize=10;powerLabel.alignment=TextAlignmentOptions.MidlineLeft;powerLabel.textWrappingMode=TextWrappingModes.NoWrap;
            Place(_power.rectTransform,46,18,98,20);_power.fontSize=11;_power.alignment=TextAlignmentOptions.MidlineLeft;_power.textWrappingMode=TextWrappingModes.NoWrap;
            _materials.text="材质规格";
            RText((RectTransform)_materials.transform.parent,"SpecPerKit","每份套件",11,Muted,256,211,110,25).alignment=TextAlignmentOptions.MidlineRight;
            Place(_audit.rectTransform,24,790,162,25);_audit.textWrappingMode=TextWrappingModes.NoWrap;
            _auditRejected=RText((RectTransform)_audit.transform.parent,"AuditRejected","异常 0",12,Ink,204,790,162,25);
            _auditRejected.alignment=TextAlignmentOptions.MidlineRight;
            // Display-face side bearings extend left of TMP's nominal origin. Reserve real ink space.
            Place(_count.rectTransform,38,416,128,114);
            var total=_count.transform.parent.Find("Total").GetComponent<TMP_Text>();Place(total.rectTransform,176,481,120,40);
            _sideDetail.sizeDelta=new Vector2(342,600);
            Place(_detail.rectTransform,0,36,342,550);
            _scrollTrack=Make(OrderCard,"ScrollTrack",5,307,1007,314);Paint(_scrollTrack,new Color32(87,51,64,100));
            _scrollThumb=Make(_scrollTrack,"ScrollThumb",5,60,0,0);Paint(_scrollThumb,new Color32(173,66,84,255));
            _scrollTrack.gameObject.SetActive(false);
            var prompt=(RectTransform)_prompt.transform.parent;
            _prompt.fontSize=15;_prompt.alignment=TextAlignmentOptions.MidlineLeft;
            _prompt.textWrappingMode=TextWrappingModes.NoWrap;
            var keyBox=Make(prompt,"FKey",23,23,14,9);Paint(keyBox,new Color32(189,0,24,255));Border(keyBox,new Color32(255,209,221,255),.5f);
            _promptKey=RText(keyBox,"KeyLabel","F",15,Color.white,0,0,23,23,_skin.Mono);_promptKey.alignment=TextAlignmentOptions.Midline;
            _introCard.pivot=new Vector2(.5f,.5f);_introCard.anchoredPosition=new Vector2(800,-450);
            _signal.pivot=new Vector2(.5f,.5f);_signal.anchoredPosition=new Vector2(800,-450);
            _orderCardFade=_introCard.gameObject.AddComponent<CanvasGroup>();
            var glow=_signal.gameObject.AddComponent<Shadow>();glow.effectColor=new Color32(255,105,143,150);glow.effectDistance=new Vector2(0,3);
            for(int i=0;i<8;i++)
            {
                _keyLabels[i]=Root.Find("Key"+KeyLabelIndices[i]).GetComponent<TMP_Text>();
                _keyFills[i]=Root.Find("Keycap"+KeyLabelIndices[i]).GetComponent<Image>();
                Border(_keyFills[i].rectTransform,new Color32(135,146,159,255),.5f);
            }
        }
        void UpdateSidebarDetail(FactorySession s)
        {
            bool selected=s.Selected!=null&&s.Model.History.TryGetValue(s.Selected,out _);
            _sideDetail.gameObject.SetActive(selected);
            if(selected)
            {
                var e=s.Model.History[s.Selected];_builder.Clear();
                _builder.Append("物料详情 / ").Append(e.Id).Append('\n')
                    .Append(e.Box?"套件 · 玻璃×"+e.Glass+" / 金属×"+e.Metal:FactoryModel.Material(e.Type)+" · "+e.Weight+" kg · "+(e.Fragile?"易碎":"非易碎"))
                    .Append("\n\n已扫描数据\n");
                foreach(var kv in e.Data)_builder.Append(FactoryModel.FieldName(kv.Key)).Append('=').Append(FactoryModel.ValueName(kv.Value)).Append(' ');
                if(e.Data.Count==0)_builder.Append("未读取");_builder.Append("\n\n");
                for(int i=System.Math.Max(0,e.Trace.Count-8);i<e.Trace.Count;i++)_builder.Append("· ").Append(e.Trace[i].Text).Append("\n\n");
                _detail.text=_builder.ToString();
                float height=Mathf.Ceil(_detail.GetPreferredValues(_detail.text,342,0).y)+8;
                Place(_detail.rectTransform,0,36,342,height);
                Place(Buttons["trace"],0,height+48,210,32);
                _sideDetail.sizeDelta=new Vector2(342,height+92);
                _sideScrollHeight=840+_sideDetail.rect.height+16;
            }
            else _sideScrollHeight=880;
            var side=(RectTransform)_count.transform.parent;
            side.sizeDelta=new Vector2(392,_sideScrollHeight);
            side.anchoredPosition=new Vector2(0,Mathf.Clamp(side.anchoredPosition.y,0,Mathf.Max(0,_sideScrollHeight-_sideScrollClip.rect.height)));
        }
        void UpdateScrollIndicator()
        {
            if(!_scrollTrack)return;
            bool visible=Modal.gameObject.activeSelf&&_surface.gameObject.activeSelf&&_scrollHeight>_scrollClip.rect.height+1;
            _scrollTrack.gameObject.SetActive(visible);
            if(!visible){_dragScroll=false;return;}
            float height=_scrollClip.rect.height;
            Place(_scrollTrack,_scrollClip.anchoredPosition.x+_scrollClip.rect.width+4,-_scrollClip.anchoredPosition.y,5,height);
            float thumb=Mathf.Max(28,height*height/_scrollHeight);
            Place(_scrollThumb,0,(height-thumb)*_scroll/(_scrollHeight-height),5,thumb);
        }
        public void ReplicaPointerDrag(Vector2 point,bool held)
        {
            if(!_skin||!_dragScroll)return;
            if(!held){_dragScroll=false;return;}
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_scrollTrack,point,null,out var p);
            float thumb=_scrollThumb.rect.height;
            _scroll=Mathf.Clamp01((-p.y-thumb*.5f)/Mathf.Max(1,_scrollTrack.rect.height-thumb))*Mathf.Max(0,_scrollHeight-_scrollClip.rect.height);
            _scrollContent.anchoredPosition=new Vector2(0,_scroll);CloseReplicaDropdown();UpdateScrollIndicator();
        }
        void UpdatePromptLayout(FactorySession s,FactorySession.Interaction target)
        {
            string text=target.Kind==0?(s.Model.Power?"断开":"接通")+"电源":target.Kind==1?"查看 "+target.Name:"清理 "+target.Name+" · "+s.CleanupCount(target)+" 件";
            if(_prompt.text!=text)_prompt.text=text;
            float width=Mathf.Min(Viewport.rect.width*.95f,Mathf.Ceil(_prompt.GetPreferredValues(text).x)+65);
            float height=41;
            var p=Graphic.LocalFromWorld(target.Position);var rect=Graphic.rectTransform.rect;
            Place((RectTransform)_prompt.transform.parent,Mathf.Clamp(p.x-rect.xMin-width*.5f,4,Viewport.rect.width-width-4),Mathf.Clamp(rect.yMax-p.y-63,54,Viewport.rect.height-75),width,height);
            Place(_prompt.rectTransform,45,0,width-59,height);
        }
        public void UpdateKeyFeedback(Keyboard keyboard,FactorySession s)
        {
            if(!_skin)return;
            bool gameplay=s.Started&&(s.Panel==FactoryPanel.None||s.Panel==FactoryPanel.Pause);
            float now=Time.unscaledTime;
            for(int i=0;i<8;i++)
            {
                var key=keyboard==null?null:keyboard[FeedbackKeys[i]];
                bool held=gameplay&&i<4&&key!=null&&key.isPressed;
                if(gameplay&&i>=4&&key!=null&&key.wasPressedThisFrame)_keyFlashUntil[i]=now+.18f;
                if(!gameplay||keyboard==null)_keyFlashUntil[i]=0;
                bool active=held||gameplay&&i>=4&&now<_keyFlashUntil[i];
                Color fill=active||i==4?new Color32(189,0,24,255):new Color32(248,249,250,255);
                Color ink=active||i==4?Color.white:Ink;
                if(_keyFills[i].color!=fill)_keyFills[i].color=fill;
                if(_keyLabels[i].color!=ink)_keyLabels[i].color=ink;
            }
        }
        void UpdateOrderAnimation(FactorySession s)
        {
            if(!_skin)return;
            _introGroup.alpha=1;
            if(s.OrderCut<0)
            {
                _introCard.localScale=Vector3.one;_introCard.anchoredPosition=new Vector2(800,-450);_orderCardFade.alpha=1;
                _intro.GetComponent<Image>().color=new Color32(32,36,45,153);_signal.gameObject.SetActive(false);return;
            }
            float card=Mathf.Clamp01(s.OrderCut/.25f),time=Mathf.Clamp01(s.OrderCut/.4f);
            float x=card<.12f?Mathf.Lerp(0,-3,card/.12f):card<.24f?Mathf.Lerp(-3,2,(card-.12f)/.12f):card<.28f?Mathf.Lerp(2,0,(card-.24f)/.04f):0;
            float sy=card<.28f?1:card<.64f?Mathf.Lerp(1,.32f,(card-.28f)/.36f):card<.8f?Mathf.Lerp(.32f,.015f,(card-.64f)/.16f):Mathf.Lerp(.015f,.002f,(card-.8f)/.2f);
            _introCard.anchoredPosition=new Vector2(800+x,-450);_introCard.localScale=new Vector3(card<.24f?1:1.005f,sy,1);
            _orderCardFade.alpha=card<.8f?1:1-(card-.8f)/.2f;
            float shade=time<.45f?1:1-(time-.45f)/.55f;var c=new Color32(32,36,45,153);c.a=(byte)(153*shade);_intro.GetComponent<Image>().color=c;
            _signal.gameObject.SetActive(time>=.48f);
            float line=time<.69f?Mathf.Lerp(1,.96f,Mathf.InverseLerp(.52f,.69f,time)):time<.86f?Mathf.Lerp(.96f,.012f,(time-.69f)/.17f):Mathf.Lerp(.012f,0,(time-.86f)/.14f);
            _signal.localScale=new Vector3(line,1,1);
            _signal.GetComponent<Image>().color=new Color(1,1,1,time<.52f?Mathf.InverseLerp(.48f,.52f,time):time<.86f?1:1-(time-.86f)/.14f);
        }
    }
}
