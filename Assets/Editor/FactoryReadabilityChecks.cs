using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using University.Factory;

namespace University.EditorTools
{
    public static class FactoryReadabilityChecks
    {
        [MenuItem("Tools/流水线见习/自检可读性与接单时序",false,23)]
        public static void Verify()=>Debug.Log(Run());
        static Rect Ink(TMP_Text t,RectTransform relative)
        {
            t.ForceMeshUpdate();
            var min=new Vector2(float.PositiveInfinity,float.PositiveInfinity);
            var max=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
            foreach(var c in t.textInfo.characterInfo.Take(t.textInfo.characterCount).Where(c=>c.isVisible))
                foreach(var p in new[]{c.bottomLeft,c.topRight})
                {
                    Vector2 q=relative.InverseTransformPoint(t.rectTransform.TransformPoint(p));
                    min=Vector2.Min(min,q);max=Vector2.Max(max,q);
                }
            return float.IsInfinity(min.x)?Rect.zero:Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        }
        public static string Run()
        {
            int checks=0;
            void Check(bool ok,string label){checks++;if(!ok)throw new InvalidOperationException("Factory readability: "+label);}
            var skin=AssetDatabase.LoadAssetAtPath<FactorySkin>("Assets/Art/Factory/PrototypeV9/FactorySkin.asset");
            var owner=new GameObject("FactoryReadabilityVerification"){hideFlags=HideFlags.HideAndDontSave};
            try
            {
                var ui=new FactoryUI(owner.transform,skin.Body,skin);var s=new FactorySession();
                void Refresh(){ui.Refresh(s,1);Canvas.ForceUpdateCanvases();}
                TMP_Text Text(string name)=>ui.Root.GetComponentsInChildren<TMP_Text>(true).First(t=>t.name==name);
                void Buttons(string page)
                {
                    Refresh();
                    foreach(var pair in ui.Buttons)
                    {
                        if(!pair.Value.gameObject.activeInHierarchy)continue;
                        var caption=pair.Value.GetComponentInChildren<TMP_Text>();
                        if(!caption||string.IsNullOrWhiteSpace(caption.text))continue;
                        var ink=Ink(caption,pair.Value);var r=pair.Value.rect;
                        Check(ink.xMin>=r.xMin-4&&ink.xMax<=r.xMax+4&&ink.yMin>=r.yMin-4&&ink.yMax<=r.yMax+4,page+" caption inside button "+pair.Key+" / "+caption.text);
                    }
                }
                Buttons("order");
                var card=(RectTransform)Text("Big30").transform.parent.parent;
                s.Receive();var scales=new System.Collections.Generic.HashSet<float>();
                for(int i=0;i<48;i++){s.Tick(1f/120,Vector2.zero);ui.Refresh(s,1f/120);scales.Add(card.localScale.y);}
                Check(scales.Count>16,"receive scales update between throttled text refreshes");
                s.Tick(.01f,Vector2.zero);Refresh();Check(s.Started&&s.OrderCut<0,"receive finishes after 0.4 seconds");
                for(int on=0;on<=7;on++)
                {
                    s.Model.SetPower(true);if(on>0)s.Model.ToggleMachine(on-1);Refresh();
                    var power=Text("PowerState");Check(power.text=="已通电 · "+on+"/7","power state "+on);
                    var a=Ink(Text("PowerLabel"),ui.Buttons["power"]);var b=Ink(power,ui.Buttons["power"]);
                    Check(a.yMin>=b.yMax,"power label and state separated "+on);
                }
                for(int machine=0;machine<7;machine++)
                {
                    s.Panel=FactoryPanel.Terminal;s.Machine=machine;s.Area=FactoryLayout.MachineArea[machine];s.Draft=s.Model.Settings.Copy();
                    for(int view=0;view<3;view++){s.View=view;s.UiRevision++;Buttons("machine"+machine+" view"+view);}
                }
                s.Manual();for(int page=0;page<6;page++){s.ManualPage=page;s.UiRevision++;Buttons("manual"+page);}
                foreach(var panel in new[]{FactoryPanel.Pause,FactoryPanel.Restart,FactoryPanel.Complete}){s.Panel=panel;s.UiRevision++;Buttons(panel.ToString());}
                var count=ui.Sheet.GetComponentsInChildren<TMP_Text>().Single(t=>t.text=="30/30");
                var clip=count.GetComponentInParent<RectMask2D>().rectTransform;var digits=Ink(count,clip);
                Check(digits.yMin>=clip.rect.yMin-1&&digits.yMax<=clip.rect.yMax+1,"complete count not clipped");
                var summary=ui.Sheet.GetComponentsInChildren<TMP_Text>().Single(t=>t.text.StartsWith("30份实验套件已完整交付",StringComparison.Ordinal));
                Check(digits.yMin>Ink(summary,clip).yMax,"complete count clear of summary");
                s.Panel=FactoryPanel.None;s.Selected=null;s.Overview=false;s.UiRevision++;
                var cargo=s.Model.Spawn(0);s.Selected=cargo.Id;
                for(int i=0;i<8;i++)cargo.Trace.Add(new FactoryModel.Entry{Text="运输阶段：等待下游腾出空间；已读取类型与易碎属性，物料和程序保持不变。"});
                Refresh();var detail=Text("MaterialDetail");var detailRect=detail.rectTransform;
                Check(detailRect.rect.height>=detail.GetPreferredValues(detail.text,342,0).y,"long tracked detail measured height");
                var trace=ui.Buttons["trace"];var inkDetail=Ink(detail,(RectTransform)trace.parent);
                Check(inkDetail.yMin>trace.anchoredPosition.y,"trace button below full detail");
                var sidebar=Text("Accepted").GetComponentInParent<RectMask2D>().rectTransform;
                Vector2 point=RectTransformUtility.WorldToScreenPoint(null,sidebar.TransformPoint(sidebar.rect.center));
                Check(ui.ScrollReplica(point,-10000,s),"sidebar receives downward scroll");
                var target=sidebar.InverseTransformPoint(trace.TransformPoint(trace.rect.center));
                Check(sidebar.rect.Contains(target),"trace button reachable at content end");
                var audit=Text("AuditCount");var rejected=Text("AuditRejected");
                Check(!audit.text.Contains("   ")&&!rejected.text.Contains("   "),"audit numbers do not use whitespace layout");
                s.Selected=null;Refresh();Check(Text("Accepted").transform.parent.GetComponent<RectTransform>().anchoredPosition.y==0,"untrack resets sidebar offset");
            }
            finally {UnityEngine.Object.DestroyImmediate(owner);}
            return "流水线见习："+checks+" 项可读性与接单时序检查通过（按钮字形、独立验收数字、长详情滚动、完成页裁剪、逐帧缩放）。不代表全界面逐像素或多尺寸视觉验收。";
        }
    }
}
