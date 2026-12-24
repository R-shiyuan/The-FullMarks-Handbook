using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using University.Factory;

namespace University.EditorTools
{
    public static class FactoryPlayChecks
    {
        const string Menu="Tools/流水线见习/自检运行输入与现场通关";
        [MenuItem(Menu,true)] static bool CanRun()=>EditorApplication.isPlaying&&!EditorApplication.isPaused;
        [MenuItem(Menu,false,22)] static void Verify()=>Debug.Log(Run());
        public static string Run()
        {
            if(!CanRun())throw new InvalidOperationException("请在流水线见习场景Play后执行。");
            var d=UnityEngine.Object.FindFirstObjectByType<FactoryDirector>();if(!d||d.UI==null)throw new InvalidOperationException("当前不是工厂试玩。");
            var settings=InputSystem.settings;var oldFocus=settings.backgroundBehavior;var oldRouting=settings.editorInputBehaviorInPlayMode;var oldKeyboard=Keyboard.current;var oldMouse=Mouse.current;
            Keyboard keyboard=null;Mouse mouse=null;int checks=0;
            void Check(bool ok,string label){checks++;if(!ok)throw new InvalidOperationException("Factory play: "+label);}
            void Refresh(){d.UI.Refresh(d.Session,1);Canvas.ForceUpdateCanvases();}
            void Command(string id){d.Command(id);Refresh();}
            void Press(params Key[] keys){InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));InputSystem.Update();d.SendMessage("Update");Refresh();}
            void Click(string id)
            {
                var rt=d.UI.Buttons[id];
                var clip=d.UI.Sheet.GetComponentsInChildren<RectTransform>().FirstOrDefault(t=>t.name=="ScrollViewport");
                if(clip&&rt.IsChildOf(clip))
                {
                    var scrollPoint=RectTransformUtility.WorldToScreenPoint(null,clip.TransformPoint(clip.rect.center));
                    for(int i=0;i<30;i++)
                    {
                        var local=clip.InverseTransformPoint(rt.TransformPoint(rt.rect.center));float half=rt.rect.height*.5f+6;
                        if(local.y<=clip.rect.yMax-half&&local.y>=clip.rect.yMin+half)break;
                        InputSystem.QueueStateEvent(mouse,new MouseState{position=scrollPoint,scroll=new Vector2(0,local.y>clip.rect.yMax-half?120:-120)});InputSystem.Update();d.SendMessage("Update");Refresh();
                    }
                }
                var point=RectTransformUtility.WorldToScreenPoint(null,rt.TransformPoint(rt.rect.center));
                Check(rt.gameObject.activeInHierarchy&&d.UI.ButtonAt(point,d.Session)==id,"visible pointer target "+id);
                InputSystem.QueueStateEvent(mouse,new MouseState{position=point,buttons=1});InputSystem.Update();d.SendMessage("Update");
                InputSystem.QueueStateEvent(mouse,new MouseState{position=point});InputSystem.Update();d.SendMessage("Update");Refresh();
            }
            void Walk(Vector2 target)
            {
                var s=d.Session;int frames=0;
                while(Vector2.Distance(s.Player,target)>3&&frames++<1800){var delta=target-s.Player;s.Tick(Mathf.Min(1f/60,delta.magnitude/235),delta);}
                Check(Vector2.Distance(s.Player,target)<=3,"walk to "+target);Refresh();
            }
            void Terminal(int area)
            {
                Walk(FactoryLayout.Terminals[area]);Press(Key.F);Press();Check(d.Session.Panel==FactoryPanel.Terminal&&d.Session.Area==area,"onsite F terminal "+area);
            }
            try
            {
                settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                keyboard=InputSystem.AddDevice<Keyboard>("FactoryCheckKeyboard");mouse=InputSystem.AddDevice<Mouse>("FactoryCheckMouse");keyboard.MakeCurrent();mouse.MakeCurrent();
                d.SendMessage("OnApplicationFocus",true);
                var s=d.Session;s.Reset();s.Crt=true;Refresh();Click(d.UI.UsesPrototypeSkin?"receive":"action");for(int i=0;i<60&&!s.Started;i++){s.Tick(1f/120,Vector2.zero);Refresh();}Check(s.CanMove,"pointer receives order after full animation");
                var start=s.Player;Press(Key.W);Check(s.Player.y<start.y,"keyboard W movement");if(d.UI.UsesPrototypeSkin)Check(d.UI.Root.Find("Keycap0").GetComponent<UnityEngine.UI.Image>().color==new Color32(189,0,24,255),"W key feedback held");Press();if(d.UI.UsesPrototypeSkin)Check(d.UI.Root.Find("Keycap0").GetComponent<UnityEngine.UI.Image>().color==new Color32(248,249,250,255),"W key feedback released");Press(Key.M);Press();Check(!s.Overview,"keyboard M view");Press(Key.P);Press();Check(s.Panel==FactoryPanel.Pause,"keyboard pause");Press(Key.P);Press();Check(s.Panel==FactoryPanel.None,"keyboard resume");
                Press(Key.W);d.SendMessage("OnApplicationFocus",false);Refresh();
                Check(s.Panel==FactoryPanel.Pause,"focus loss pauses live session");
                if(d.UI.UsesPrototypeSkin)Check(d.UI.Root.Find("Keycap0").GetComponent<UnityEngine.UI.Image>().color==new Color32(248,249,250,255),"focus loss clears held key feedback");
                d.SendMessage("OnApplicationFocus",true);Press();Press(Key.P);Press();Check(s.Panel==FactoryPanel.None,"focus regain preserves explicit resume");
                // Actual new-input-system text events, not direct draft assignment.
                Walk(new Vector2(1000,735));Press(Key.F);Press();Check(s.Model.Power,"onsite breaker F");
                Terminal(0);Click("toggle");Click("machine1");Click("toggle");Click("machine2");if(d.UI.UsesPrototypeSkin){Click("field0");Check(d.UI.ReplicaDropdownOpen,"pointer opens scanner dropdown");Click("option1");Check(!d.UI.ReplicaDropdownOpen,"pointer selects scanner fragile");}else Command("inc0");Click("toggle");Check(s.Model.Settings.ScanField==1,"scanner fragile saved on toggle");Click("close");
                Walk(new Vector2(1000,515));Terminal(1);
                if(d.UI.UsesPrototypeSkin)
                {
                    Click("field0");Click("option2");Click("field1");Click("option3");Click("field2");InputSystem.QueueTextEvent(keyboard,'2');InputSystem.Update();Press(Key.Enter);Press();Check(s.Draft.SortField==2&&s.Draft.Operator==3&&s.Draft.Value=="2","visible numeric weight condition");
                    Click("field0");Click("option0");Click("field2");Click("option1");Check(s.Draft.SortField==0&&s.Draft.Value=="metal","visible type comparison options");
                    Click("field0");Click("option1");Click("field1");Click("option1");Click("field1");Click("option0");Click("field2");Click("option0");
                    Check(d.UI.Buttons["field2"].GetComponentInChildren<TMPro.TMP_Text>().text=="是","boolean display is localized");
                    Click("field3");Click("option1");Click("field4");Click("option0");Click("save");
                    Check(s.Model.Settings.SortField==1&&s.Model.Settings.Yes==1&&s.Model.Settings.No==0,"both branch destinations saved through visible controls");
                }
                Click("toggle");Click("machine1");
                if(d.UI.UsesPrototypeSkin){Click("field0");Click("option1");Click("field2");Click("option0");}
                Click("field1");InputSystem.QueueTextEvent(keyboard,'2');InputSystem.Update();Press(Key.Enter);Press();Check(s.Draft.Count1==2&&d.UI.EditingRow<0,"typed assembly count + Enter");Click("toggle");Check(s.Model.Settings.Count1==2&&s.Model.Settings.Take1==1&&s.Model.Settings.Take2==0,"reverse recipe saved on toggle");Click("close");
                Walk(new Vector2(1185,700));Terminal(3);Click("field0");foreach(char ch in "160")InputSystem.QueueTextEvent(keyboard,ch);InputSystem.Update();Press(Key.Enter);Press();Click("toggle");Check(s.Model.Settings.TransportSpeed==160,"typed speed saved");Click("close");
                Walk(new Vector2(1000,885));Terminal(2);Click("toggle");Click("close");
                Check(Array.TrueForAll(s.Model.Machines,on=>on),"all seven machines enabled onsite");
                // Same live session; no entity injection, position teleport, stock refill, or acceptance bypass.
                for(int i=0;i<6400&&s.Model.Accepted<30;i++)s.Tick(.0625f,Vector2.zero);
                Check(s.Model.Accepted==30&&s.Model.Rejected==0,"30 naturally produced undamaged orders");Check(s.Panel==FactoryPanel.None,"no automatic completion");
                Terminal(2);
                if(d.UI.UsesPrototypeSkin)
                {
                    int ReceiptLines()=>d.UI.Sheet.GetComponentsInChildren<TMPro.TMP_Text>().Count(t=>t.text.StartsWith("实际收到：",StringComparison.Ordinal));
                    foreach(bool crt in new[]{false,true})
                    {
                        s.Crt=crt;Click("logs");Check(ReceiptLines()==1,"latest audit starts expanded with CRT "+crt);
                        Click("audit0");Check(ReceiptLines()==0,"pointer collapses audit with CRT "+crt);
                        Click("audit0");Check(ReceiptLines()==1,"pointer expands audit with CRT "+crt);
                        Click("program");Check(!d.UI.Buttons["audit0"].gameObject.activeInHierarchy,"program hides audit targets with CRT "+crt);
                    }
                }
                Click("deliver");Check(s.Panel==FactoryPanel.Complete,"pointer confirms onsite delivery");Command("action");Terminal(2);Check(d.UI.Buttons["close"].gameObject.activeInHierarchy,"terminal close restored after completion");Command("close");s.Selected=s.Model.Audits[0].Id;Command("trace");Check(s.Panel==FactoryPanel.Trace,"full trace opens");Command("close");
                foreach(bool crt in new[]{false,true})
                {
                    s.Crt=crt;s.SetView(true);Refresh();
                    for(int i=0;i<25;i++){var world=new Vector2(100+i%5*450,100+i/5*300);var local=d.UI.Graphic.LocalFromWorld(world);var screen=RectTransformUtility.WorldToScreenPoint(null,d.UI.Graphic.transform.TransformPoint(local));Check(Vector2.Distance(world,d.UI.Graphic.ScreenToWorld(screen))<.03f,"CRT inverse mapping "+crt+" "+i);}
                }
                return "流水线见习："+checks+" 项运行检查通过；真实键鼠事件、现场步行配置、30/30合格且0异常、现场确认与CRT逆坐标。";
            }
            finally
            {
                if(keyboard!=null)InputSystem.RemoveDevice(keyboard);if(mouse!=null)InputSystem.RemoveDevice(mouse);oldKeyboard?.MakeCurrent();oldMouse?.MakeCurrent();
                settings.backgroundBehavior=oldFocus;settings.editorInputBehaviorInPlayMode=oldRouting;d.Session.Reset();d.SendMessage("OnApplicationFocus",Application.isFocused);d.UI.CancelNumber(d.Session);Refresh();
            }
        }
    }
}
