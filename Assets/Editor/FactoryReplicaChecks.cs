using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using University.Factory;

namespace University.EditorTools
{
    public static class FactoryReplicaChecks
    {
        [MenuItem("Tools/流水线见习/自检原型复刻交互",false,22)]
        public static void Verify()=>Debug.Log(Run());
        public static string Run()
        {
            int checks=0;
            void Check(bool ok,string label){checks++;if(!ok)throw new InvalidOperationException("Factory replica: "+label);}
            var skin=AssetDatabase.LoadAssetAtPath<FactorySkin>("Assets/Art/Factory/PrototypeV9/FactorySkin.asset");
            Check(skin&&skin.Atlas&&skin.Body&&skin.BodyBold&&skin.Display&&skin.Mono&&skin.Terminal,"skin resources");
            Check(skin.Floors.Length==4&&skin.Devices.Length==10&&skin.Terminals.Length==4&&skin.Breakers.Length==2,"art layers");
            var owner=new GameObject("FactoryReplicaVerification");owner.hideFlags=HideFlags.HideAndDontSave;
            try
            {
                var ui=new FactoryUI(owner.transform,skin.Body,skin);var s=new FactorySession();
                void Refresh(){ui.Refresh(s,1);Canvas.ForceUpdateCanvases();}
                Refresh();
                Check(ui.Buttons["receive"].gameObject.activeInHierarchy,"order receive button");
                Check(ui.Root.GetComponentsInChildren<TMP_Text>().Any(t=>t.name=="OrderTitle"&&t.text=="实验套件分拣与配送"),"paper title");
                s.Receive();for(int i=0;i<10;i++)s.Tick(.05f,Vector2.zero);Refresh();Check(s.Started&&s.Panel==FactoryPanel.None,"receive transition");
                s.Player=FactoryLayout.Terminals[0];s.Interact();Refresh();Check(s.Panel==FactoryPanel.Terminal,"open from physical terminal");
                ui.EditField(0,0,s);Check(ui.EditingRow==0,"numeric focus");ui.Type('4',s);Check(ui.NumberBuffer=="4","replace selected numeric value");Check(ui.CommitNumber(s)&&s.Draft.Glass==4,"numeric commit");
                s.SwitchMachine(2);Refresh();Check(s.Model.Settings.Glass==4,"machine switch commits current machine");
                ui.EditField(0,0,s);Check(ui.ReplicaDropdownOpen,"scanner dropdown opens");
                Check(ui.ReplicaCommand("option0",s)&&s.Draft.ScanField==0,"scanner option chooses type");Refresh();Check(!ui.ReplicaDropdownOpen,"dropdown closes after choice");
                ui.EditField(0,0,s);ui.ReplicaDropdownKey(1,false,s);ui.ReplicaDropdownKey(0,true,s);Check(s.Draft.ScanField==1,"dropdown keyboard selection");Refresh();
                ui.EditField(0,0,s);ui.ReplicaDropdownKey(0,false,s);Check(!ui.ReplicaDropdownOpen,"escape closes dropdown only");
                s.Close();Check(s.Model.Settings.ScanField==2,"close discards unsaved scanner draft");
                s.Player=FactoryLayout.Terminals[1];s.Interact();Refresh();
                ui.EditField(0,0,s);ui.ReplicaCommand("option2",s);Refresh();Check(s.Draft.SortField==2&&s.Draft.Value=="1"&&s.Draft.Operator==0,"typed weight condition");
                ui.EditField(1,0,s);ui.ReplicaCommand("option3",s);Refresh();Check(s.Draft.Operator==3,"weight less-than choice");
                ui.EditField(2,0,s);ui.Type('2',s);Check(ui.CommitNumber(s)&&s.Draft.Value=="2","typed weight comparison");Refresh();
                ui.EditField(0,0,s);ui.ReplicaCommand("option0",s);Refresh();Check(s.Draft.SortField==0&&s.Draft.Operator==0&&s.Draft.Value=="glass","type change resets incompatible condition");
                for(int machine=0;machine<7;machine++)
                {
                    s.Panel=FactoryPanel.Terminal;s.Machine=machine;s.Area=FactoryLayout.MachineArea[machine];s.Draft=s.Model.Settings.Copy();s.View=0;s.UiRevision++;Refresh();
                    Check(ui.Buttons["toggle"].gameObject.activeInHierarchy,"machine "+machine+" toggle");Check(ui.Buttons["save"].gameObject.activeInHierarchy==(machine!=6),"machine "+machine+" save visibility");
                    Check(ui.Sheet.rect.width==1056&&ui.Modal.rect.width==1194.5f,"terminal left-side scope "+machine);
                    s.View=1;s.UiRevision++;Refresh();Check(!ui.Buttons["toggle"].gameObject.activeInHierarchy,"logs hides machine toggle "+machine);
                    s.View=2;s.UiRevision++;Refresh();Check(!ui.Buttons["field0"].gameObject.activeInHierarchy,"help hides input "+machine);
                }
                s.Manual(0);Refresh();for(int i=0;i<6;i++)
                {ui.ReplicaCommand("manualTab"+i,s);Refresh();Check(s.ManualPage==i&&ui.Buttons["manualTab"+i].gameObject.activeInHierarchy,"manual tab "+i);Check(ui.Buttons["manualTab"+i].GetComponentInChildren<TMP_Text>().textWrappingMode==TextWrappingModes.NoWrap,"manual tab stays on one line "+i);}
                Check(ui.Sheet.rect.width==1440&&ui.Modal.rect.width==1600,"manual full-screen scope");
                s.Reset();s.Receive();for(int i=0;i<10;i++)s.Tick(.05f,Vector2.zero);s.Model.SetPower(true);for(int i=0;i<7;i++)s.Model.ToggleMachine(i);
                var cfg=s.Model.Settings.Copy();cfg.ScanField=0;s.Model.Configure(2,cfg);cfg.Count1=2;s.Model.Configure(4,cfg);cfg.TransportSpeed=160;s.Model.Configure(5,cfg);
                for(int i=0;i<3200;i++)s.Model.Tick(.0625f);
                Check(s.Model.Accepted==30&&s.Model.Rejected==0,"natural production remains correct");
                s.Player=FactoryLayout.Terminals[2];s.OpenTerminal(2);s.View=1;s.UiRevision++;Refresh();
                var clip=ui.Sheet.GetComponentsInChildren<RectTransform>().First(t=>t.name=="ScrollViewport");var content=ui.Sheet.GetComponentsInChildren<RectTransform>().First(t=>t.name=="ScrollContent");
                Vector2 point=RectTransformUtility.WorldToScreenPoint(null,clip.TransformPoint(clip.rect.center));
                Check(!ui.Buttons["save"].gameObject.activeInHierarchy&&ui.Buttons["deliver"].sizeDelta==new Vector2(96,47),"receiver footer matches prototype in logs");
                int ReceiptLines()=>ui.Sheet.GetComponentsInChildren<TMP_Text>().Count(t=>t.text.StartsWith("实际收到：",StringComparison.Ordinal));
                Check(ReceiptLines()==1,"latest audit alone is expanded by default");
                Check(ui.Buttons["audit29"].gameObject.activeInHierarchy,"all 30 audit disclosure targets exist");
                Check(ui.Sheet.GetComponentsInChildren<TMP_Text>().Any(t=>t.text.StartsWith("验收：配比符合 · 完整性符合。原料编号：",StringComparison.Ordinal)),"audit includes composition and integrity verdicts");
                var firstAudit=ui.Buttons["audit0"];Vector2 auditPoint=RectTransformUtility.WorldToScreenPoint(null,firstAudit.TransformPoint(firstAudit.rect.center));
                Check(ui.ButtonAt(auditPoint,s)=="audit0","audit summary pointer target");
                float initialHeight=content.rect.height;
                ui.ReplicaCommand("audit0",s);Refresh();Check(ReceiptLines()==0&&content.rect.height<initialHeight,"latest audit can collapse");
                ui.ReplicaCommand("audit1",s);Refresh();ui.ReplicaCommand("audit0",s);Refresh();
                Check(ReceiptLines()==2&&content.rect.height>initialHeight,"audits expand independently");
                Check(content.rect.height>clip.rect.height,"all audit records retained in scroll content");Check(ui.ScrollReplica(point,-600,s)&&content.anchoredPosition.y>0,"logs scroll without pagination");
                float scrollBefore=content.anchoredPosition.y;ui.ReplicaCommand("audit0",s);Refresh();
                Check(Mathf.Abs(content.anchoredPosition.y-scrollBefore)<.01f,"disclosure preserves valid scroll offset");
                Check(ui.ButtonAt(auditPoint,s)!="audit0","clipped audit cannot receive a stale pointer hit");
                s.View=0;s.UiRevision++;Refresh();Check(content.anchoredPosition.y==0,"view change resets scroll");
                Check(!ui.Buttons["audit0"].gameObject.activeInHierarchy,"program hides disclosure targets");
                s.View=1;s.UiRevision++;Refresh();Check(ReceiptLines()==1,"returning to logs restores default latest disclosure");
                ui.ReplicaCommand("audit-1",s);ui.ReplicaCommand("audit30",s);ui.ReplicaCommand("auditinvalid",s);Refresh();
                Check(ReceiptLines()==1,"invalid disclosure commands are ignored");
                s.View=0;s.UiRevision++;Refresh();
                s.Finish();Refresh();Check(s.Panel==FactoryPanel.Complete&&ui.Buttons["action"].gameObject.activeInHierarchy,"physical confirmation complete page");
                var kicker=ui.Sheet.GetComponentsInChildren<TMP_Text>().First(t=>t.name=="Kicker");
                Check(kicker.font==skin.Body&&kicker.text=="订单验收 / 001","completion uses CJK font for its eyebrow");
                ui.Hover(null);Check(ui.Buttons["secondary"].GetComponent<UnityEngine.UI.Image>().color==FactoryUI.Paper,"completion secondary has paper background");
                s.Continue();Refresh();s.OpenTerminal(2);Refresh();
                Check(ui.Buttons["close"].gameObject.activeInHierarchy,"terminal close restored after completion");
                Check(ui.Sheet.rect.width==1056&&ui.Sheet.rect.height==738,"terminal geometry restored after completion");
                Check(kicker.font==skin.Terminal&&kicker.text=="现场控制终端","terminal header restored after completion");
                Check(ui.Buttons["save"].sizeDelta==new Vector2(96,47),"terminal footer restored after completion");
                foreach(var size in new[]{new Vector2(1280,720),new Vector2(1920,1080),new Vector2(1024,768),new Vector2(2560,1080)})
                {
                    float scale=Mathf.Min(size.x/1600,size.y/900);Check(1600*scale<=size.x+.01f&&900*scale<=size.y+.01f,"design frame fits "+size);
                }
            }
            finally {UnityEngine.Object.DestroyImmediate(owner);}
            return "流水线见习："+checks+" 项原型复刻交互检查通过（7机台、6手册标签、下拉与键入、滚动记录、自然生产与现场交付）。不代表逐像素视觉验收。";
        }
    }
}
