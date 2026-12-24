using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace University.Factory
{
    public sealed class FactoryDirector : MonoBehaviour
    {
        [SerializeField] TMP_FontAsset interfaceFont;
        [SerializeField] FactorySkin prototypeSkin;
        public FactorySession Session {get;private set;}
        public FactoryUI UI {get;private set;}
        string _pressed;Keyboard _keyboard;bool _focusLost;
        void Start()
        {
            if(!interfaceFont){Debug.LogError("大三A未配置中文字体。",this);enabled=false;return;}
            Session=new FactorySession();UI=new FactoryUI(transform,interfaceFont,prototypeSkin);UI.Refresh(Session,1);
        }
        void OnDisable(){Unsubscribe();if(Session!=null&&Session.CanMove)Session.Pause();_pressed=null;if(Session!=null)UI?.UpdateKeyFeedback(null,Session);}
        void OnDestroy(){Unsubscribe();UI?.Dispose();}
        void Unsubscribe(){if(_keyboard!=null)_keyboard.onTextInput-=TextInput;_keyboard=null;}
        void TextInput(char c){if(UI!=null&&Session.Panel==FactoryPanel.Terminal)UI.Type(c,Session);}
        void OnApplicationFocus(bool focus)
        {
            _focusLost=!focus;
            if(!focus){_pressed=null;if(Session!=null){if(Session.CanMove)Session.Pause();UI?.UpdateKeyFeedback(null,Session);}}
        }
        public void Command(string id)
        {
            var s=Session;if(s==null)return;
            if(UI.ReplicaCommand(id,s))return;
            if(id=="crt"||id=="modalCrt"){s.Crt=!s.Crt;s.UiRevision++;return;}
            if(s.OrderCut>=0)return;
            if(id=="close"){if(s.Panel==FactoryPanel.Complete)s.Continue();else if(s.Panel==FactoryPanel.Restart){s.Panel=FactoryPanel.Pause;s.UiRevision++;}else s.Close();UI.CancelNumber(s);return;}
            if(id=="receive")id="action";
            if(id=="action")
            {
                switch(s.Panel){case FactoryPanel.Order:s.Receive();break;case FactoryPanel.Pause:s.Pause();break;case FactoryPanel.Restart:s.Reset();break;case FactoryPanel.Complete:s.Continue();break;}return;
            }
            if(id=="secondary"){s.Panel=s.Panel==FactoryPanel.Restart?FactoryPanel.Pause:FactoryPanel.Restart;s.UiRevision++;return;}
            if(s.Panel==FactoryPanel.Trace){if(id=="previous"||id=="next"){s.LogPage=Mathf.Max(0,s.LogPage+(id=="next"?1:-1));s.UiRevision++;}return;}
            if(s.Panel==FactoryPanel.Terminal)
            {
                if(id=="spec"){if(UI.CommitNumber(s))s.Manual(s.Area==0?2:s.Area==1?3:s.Area==3?4:5);return;}
                if(id.StartsWith("field")||id.StartsWith("dec")||id.StartsWith("inc")){bool field=id.StartsWith("field");int index=int.Parse(id.Substring(field?5:3));UI.EditField(index,field?0:id.StartsWith("dec")?-1:1,s);return;}
                if(id=="previous"||id=="next"){s.LogPage=Mathf.Max(0,s.LogPage+(id=="next"?1:-1));s.UiRevision++;return;}
                if(id=="program"||id=="logs"||id=="help"){if(!UI.CommitNumber(s))return;s.View=id=="program"?0:id=="logs"?1:2;s.UiRevision++;return;}
                if(!UI.CommitNumber(s))return;
                if(id.StartsWith("machine")){int i=int.Parse(id.Substring(7));var group=FactoryLayout.AreaMachines[s.Area];if(i<group.Length)s.SwitchMachine(group[i]);}
                else if(id=="toggle")s.ToggleMachine();else if(id=="save")s.Save();else if(id=="deliver")s.Finish();return;
            }
            if(s.Panel==FactoryPanel.Manual){if(id=="previous"||id=="next"){s.ManualPage=(s.ManualPage+(id=="next"?1:5))%6;s.UiRevision++;}return;}
            if(s.Panel!=FactoryPanel.None)return;
            switch(id){case "overview":s.SetView(true);break;case "near":s.SetView(false);break;case "return":s.SetView(false);break;
                case "trace":if(s.Selected!=null){s.Panel=FactoryPanel.Trace;s.LogPage=0;s.UiRevision++;}break;case "untrack":s.Selected=null;s.UiRevision++;break;
                case "pause":case "menu":s.Pause();break;case "manual":s.Manual();break;case "order":s.Manual(1);break;
                case "power":if(s.Nearby()?.Kind==0)s.Interact();else{s.SetView(true);s.Tell("总电闸位于中央，靠近后按 F 操作");}break;
                case "left":s.MoveView(-1,0);break;case "right":s.MoveView(1,0);break;case "up":s.MoveView(0,-1);break;case "down":s.MoveView(0,1);break;
                default:if(id.StartsWith("speed")){s.Speed=1<<int.Parse(id.Substring(5));s.UiRevision++;}break;}
        }
        void Update()
        {
            if(UI==null)return;var k=Keyboard.current;if(k!=_keyboard){Unsubscribe();_keyboard=k;if(k!=null)k.onTextInput+=TextInput;}
            Vector2 movement=Vector2.zero;var s=Session;
            if(k!=null)
            {
                if(UI.ReplicaDropdownOpen)
                {
                    if(k.escapeKey.wasPressedThisFrame)UI.ReplicaDropdownKey(0,false,s);
                    else if(k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame)UI.ReplicaDropdownKey(0,true,s);
                    else if(k.downArrowKey.wasPressedThisFrame)UI.ReplicaDropdownKey(1,false,s);
                    else if(k.upArrowKey.wasPressedThisFrame)UI.ReplicaDropdownKey(-1,false,s);
                }
                else if(k.escapeKey.wasPressedThisFrame){if(UI.EditingRow>=0)UI.CancelNumber(s);else if(s.Panel==FactoryPanel.None)s.Pause();else Command("close");}
                else if(UI.EditingRow>=0){if(k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame)UI.CommitNumber(s);}
                else if(s.Panel==FactoryPanel.Pause&&k.pKey.wasPressedThisFrame)s.Pause();
                else if(s.Panel==FactoryPanel.None)
                {
                    if(k.pKey.wasPressedThisFrame)s.Pause();if(k.mKey.wasPressedThisFrame)s.SetView(!s.Overview);if(k.rKey.wasPressedThisFrame)s.SetView(false);if(k.fKey.wasPressedThisFrame)s.Interact();
                    movement=new Vector2((k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0),(k.sKey.isPressed||k.downArrowKey.isPressed?1:0)-(k.wKey.isPressed||k.upArrowKey.isPressed?1:0));
                }
            }
            UI.UpdateKeyFeedback(_focusLost?null:k,s);
            var mouse=Mouse.current;
            if(mouse!=null)
            {
                var point=mouse.position.ReadValue();string hover=UI.ButtonAt(point,s);UI.Hover(hover);
                if(mouse.leftButton.wasPressedThisFrame){UI.ReplicaPointerDown(point,s);_pressed=hover;}
                UI.ReplicaPointerDrag(point,mouse.leftButton.isPressed);
                if(mouse.leftButton.wasReleasedThisFrame)
                {
                    if(_pressed!=null&&hover==_pressed)Command(hover);
                    else if(_pressed==null&&hover==null&&s.Started&&s.Panel==FactoryPanel.None&&UI.Hit(UI.Viewport,point))
                    {var world=UI.Graphic.ScreenToWorld(point);float best=32;s.Selected=null;foreach(var e in s.Model.Entities){float d=Vector2.Distance(world,FactoryLayout.Point(e.Route,e.Distance,true));if(d<best){best=d;s.Selected=e.Id;}}s.UiRevision++;}
                    _pressed=null;
                }
                if(mouse.scroll.ReadValue().y!=0&&!UI.ScrollReplica(point,mouse.scroll.ReadValue().y,s)&&s.Panel==FactoryPanel.Terminal&&s.View==1){s.LogPage=Mathf.Max(0,s.LogPage+(mouse.scroll.ReadValue().y<0?1:-1));s.UiRevision++;}
            }
            s.Tick(Mathf.Min(Time.unscaledDeltaTime,.05f),movement);UI.Refresh(s,Time.unscaledDeltaTime);
        }
    }
}
