using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using University.Moon;

namespace University.EditorTools
{
    public static class MoonPlayChecks
    {
        public static bool Running {get;private set;}
        public static string LastResult {get;private set;}
        [MenuItem("Tools/把月亮留在纸上/自检运行输入照片与作品",true)]
        static bool CanRun()=>EditorApplication.isPlaying&&!EditorApplication.isPaused&&!Running;
        [MenuItem("Tools/把月亮留在纸上/自检运行输入照片与作品")]
        static async void MenuRun(){try{Debug.Log(await Run());}catch(Exception e){Debug.LogException(e);}}
        public static async Task<string> Run()
        {
            if(!CanRun())throw new InvalidOperationException("请在大三B场景Play后运行，检查约需数秒并会还原现场。");
            var d=UnityEngine.Object.FindFirstObjectByType<MoonDirector>();if(!d||d.UI==null)throw new InvalidOperationException("当前不是大三B试玩。");
            Running=true;LastResult="运行中";int checks=0;
            var model=d.Model;var ui=d.UI;string backup=JsonUtility.ToJson(new MoonSave{state=model.S,photos=model.Photos,logs=model.Logs});
            string panel=model.Panel;int selected=model.Selected,photoId=model.PhotoId;float last=model.LastShutter;string notice=model.Notice;float noticeTime=model.NoticeTime,receiptTime=model.ReceiptTime;var changed=model.Changed;bool enabled=d.enabled;
            byte[] disk=File.Exists(MoonDirector.SavePath)?File.ReadAllBytes(MoonDirector.SavePath):null;
            var settings=InputSystem.settings;var focus=settings.backgroundBehavior;var routing=settings.editorInputBehaviorInPlayMode;var oldKeyboard=Keyboard.current;var oldMouse=Mouse.current;Keyboard keyboard=null;Mouse mouse=null;
            void Check(bool ok,string label){checks++;if(!ok)throw new InvalidOperationException("Moon play: "+label);}
            void Refresh(){ui.Refresh(0,false);Canvas.ForceUpdateCanvases();}
            void Update(){d.SendMessage("Update");Refresh();}
            void Key(params UnityEngine.InputSystem.Key[] keys){InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));InputSystem.Update();Update();}
            RectTransform Target(string name)=>ui.Root.GetComponentsInChildren<RectTransform>(true).Last(t=>t.name==name&&t.gameObject.activeInHierarchy);
            Vector2 Center(string name){var r=Target(name);return RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center));}
            float WheelInput(float steps)=>steps/MoonDirector.ScrollSteps(1);
            void MouseAt(Vector2 point,bool held=false,float scroll=0){InputSystem.QueueStateEvent(mouse,new MouseState{position=point,buttons=(ushort)(held?1:0),scroll=new Vector2(0,scroll)});InputSystem.Update();Update();}
            void Click(string name,string expected=null)
            {
                var p=Center(name);Check(ui.Hit(p)==(expected??name),"visible target "+name);MouseAt(p,true);MouseAt(p);
            }
            void ScrollTo(string name)
            {
                var viewport=Target("ScrollViewport");var p=RectTransformUtility.WorldToScreenPoint(null,viewport.TransformPoint(viewport.rect.center));
                for(int i=0;i<80;i++){var r=Target(name);var q=viewport.InverseTransformPoint(r.TransformPoint(r.rect.center));float half=r.rect.height/2+3;if(q.y<viewport.rect.yMax-half&&q.y>viewport.rect.yMin+half)return;MouseAt(p,false,q.y>viewport.rect.yMax-half?WheelInput(1):-WheelInput(1));}
                throw new InvalidOperationException("Could not scroll to "+name);
            }
            void Walk(Vector2 target)
            {
                Check(model.RouteTo(target),"click path available "+target);for(int i=0;i<3600&&model.Path!=null&&model.Path.Count>0;i++)model.Tick(1f/60,Vector2.zero,false);Check(Vector2.Distance(new Vector2(model.S.playerX,model.S.playerY),target)<3.1f,"follow connected roofs "+target);Refresh();
            }
            try
            {
                d.enabled=false;model.Changed=null;settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                keyboard=InputSystem.AddDevice<Keyboard>("MoonCheckKeyboard");mouse=InputSystem.AddDevice<Mouse>("MoonCheckMouse");keyboard.MakeCurrent();mouse.MakeCurrent();d.SendMessage("OnApplicationFocus",true);
                ui.ResetPhotoCache();model.Reset();Refresh();Click("begin");Check(model.S.started,"begin via mouse");var oldY=model.S.playerY;Key(UnityEngine.InputSystem.Key.W);Key();Check(model.S.playerY<oldY,"W follows screen direction");Key(UnityEngine.InputSystem.Key.P);Key();Check(model.S.paused,"P pauses");float frozen=model.S.t;model.Tick(.05f,Vector2.one,true);Check(model.S.t==frozen,"pause freezes scene");Key(UnityEngine.InputSystem.Key.P);Key();Check(!model.S.paused,"P resumes");
                Walk(MoonModel.Stations[0]);Key(UnityEngine.InputSystem.Key.F);Key();Check(model.S.mode=="scope"&&model.S.station==0,"F enters nearby telescope");
                Click("shutter");Check(model.Photos.Count==1&&!model.Photos[0].good,"undersized trial retained");Check(model.Photos[0].data.Length>1000,"trial image saved");
                var slider=Center("zoom");var sr=Target("zoom");Vector2 slidePoint=RectTransformUtility.WorldToScreenPoint(null,sr.TransformPoint(new Vector3(sr.rect.xMin+8+280*(2.5f-.8f)/3.8f,sr.rect.center.y)));MouseAt(slidePoint,true);MouseAt(slidePoint);Check(Mathf.Abs(model.S.zoom-2.5f)<.03f,"slider maps pixel layout");
                var wheelPoint=RectTransformUtility.WorldToScreenPoint(null,ui.Root.TransformPoint(Vector3.zero));MouseAt(wheelPoint,false,WheelInput(-1));Check(Mathf.Abs(model.S.zoom-2.5f*Mathf.Exp(.26f))<.04f,"one wheel notch increases zoom about 30 percent");MouseAt(wheelPoint,false,WheelInput(1));Check(Mathf.Abs(model.S.zoom-2.5f)<.04f,"opposite wheel notch restores zoom");MouseAt(wheelPoint,false,WheelInput(-30));Check(model.S.zoom==4.6f,"wheel upper clamp");MouseAt(wheelPoint,false,WheelInput(30));Check(model.S.zoom==.8f,"wheel lower clamp");MouseAt(wheelPoint);model.S.zoom=2.5f;
                Texture2D covered=null,withoutMoon=null;
                try
                {
                    var blocked=new MoonModel();blocked.S.mode="scope";blocked.S.index=1;blocked.S.station=0;blocked.S.zoom=2.5f;blocked.S.views[0]=new MoonView(790,325);
                    Check(blocked.Assess().blocked>.9f,"moon is behind west building");covered=MoonGraphic.CapturePhoto(ui.Graphic.Skin,blocked);
                    blocked.S.index=0;withoutMoon=MoonGraphic.CapturePhoto(ui.Graphic.Skin,blocked);
                    var first=covered.GetPixels32();var second=withoutMoon.GetPixels32();int difference=0;
                    for(int y=160;y<240;y++)for(int x=200;x<300;x++){int n=y*500+x;difference=Mathf.Max(difference,Mathf.Abs(first[n].r-second[n].r),Mathf.Abs(first[n].g-second[n].g),Mathf.Abs(first[n].b-second[n].b));}
                    Check(difference<=1,"opaque building hides moon in 8000 actual photo pixels");
                }
                finally{MoonGraphic.Release(covered);MoonGraphic.Release(withoutMoon);}
                Key(UnityEngine.InputSystem.Key.F);Key();Check(model.S.mode=="roof","F leaves scope");Key(UnityEngine.InputSystem.Key.N);Key();Check(model.Panel=="schedule","N opens night summary");Click("close");Check(model.Panel=="","close summary");
                d.SendMessage("OnApplicationFocus",false);Check(model.S.paused,"focus loss pauses");d.SendMessage("OnApplicationFocus",true);Key(UnityEngine.InputSystem.Key.P);Key();
                var reference=JsonUtility.FromJson<MoonChecks.Reference>(File.ReadAllText("Docs/Prototypes/JuniorMoon-v5-checkpoints.json"));
                for(int index=0;index<6;index++)
                {
                    if(index>0){Check(model.S.index==index,"advance index "+index);}
                    if(index==3){Check(model.Weather=="overcast","fourth night thick clouds");model.S.mode="roof";Key(UnityEngine.InputSystem.Key.N);Key();Click("defer");Check(model.Transitioning,"deferral transition begins");for(int frame=0;frame<140;frame++)model.Tick(.05f,Vector2.zero,false);Refresh();Check(model.S.defer==1&&model.Weather=="clear","deferral clears thick clouds");}
                    var point=reference.Checkpoints.First(p=>p.index==index&&p.defer==(index==3?1:0)&&p.ok&&p.zoom==2.5f);
                    Walk(MoonModel.Stations[point.station]);Key(UnityEngine.InputSystem.Key.F);Key();Check(model.S.station==point.station&&model.S.mode=="scope","onsite telescope "+index);
                    // Framing and observing time are checkpoint-driven; shutter/input and actual rendered photo are not bypassed.
                    model.S.t=point.t;model.LastShutter=-999;model.S.views[point.station]=new MoonView(point.x,point.y);model.S.zoom=point.zoom;Refresh();Key(UnityEngine.InputSystem.Key.Space);Key();
                    var photo=model.Photos.Last();Check(photo.good&&photo.index==index,"real capture accepted "+index);var texture=ui.PhotoTexture(photo);Check(texture&&texture.width==500&&texture.height==410,"photo dimensions "+index);Check(texture.GetPixels32().Any(c=>c.r>60),"photo contains visible image "+index);
                    Key(UnityEngine.InputSystem.Key.F);Key();Key(UnityEngine.InputSystem.Key.N);Key();Click("advance");Check(model.Transitioning,"night transition "+index);Check(model.TransitionHadPhoto,"old-night copy retained "+index);for(int frame=0;frame<140;frame++)model.Tick(.05f,Vector2.zero,false);Refresh();
                }
                Check(model.Panel=="assembly"&&model.Count==6,"six visits open assembly");Check(model.Photos.Count==7,"trial and all accepted photos retained");
                for(int i=0;i<6;i++)
                {
                    var photo=model.Photos.First(p=>p.good&&p.index==i);string pick="Photo"+photo.id;ScrollTo(pick);Click(pick,"pick:"+photo.id);ScrollTo("Slot"+i);await Task.Delay(380);Click("Slot"+i,"slot:"+i);Check(model.S.slots[i]==photo.id,"place selected photo "+i);
                }
                Check(model.AssemblyCheck(out _),"chronological composition valid");ScrollTo("Slot0");await Task.Delay(380);Click("Slot0","slot:0");await Task.Delay(380);Click("Slot1","slot:1");Check(!model.AssemblyCheck(out _),"wrong order rejected");await Task.Delay(380);Click("Slot1","slot:1");await Task.Delay(380);Click("Slot0","slot:0");Check(model.AssemblyCheck(out _),"swap restores chronology");
                ScrollTo("Slot0");var a=Center("Slot0");var b=Center("Slot2");MouseAt(a,true);MouseAt(a+new Vector2(20,0),true);MouseAt(b,true);MouseAt(b);Check(model.S.slots[2]==model.Photos.First(p=>p.good&&p.index==0).id,"drag swaps occupied slots");MouseAt(b,true);MouseAt(b+new Vector2(20,0),true);MouseAt(a,true);MouseAt(a);Check(model.AssemblyCheck(out _),"drag restores order");
                ScrollTo("WorkTitle");Click("WorkTitle","title");foreach(char c in "测试")InputSystem.QueueTextEvent(keyboard,c);InputSystem.Update();Update();Check(model.S.title.EndsWith("测试",StringComparison.Ordinal),"title receives text input");Key(UnityEngine.InputSystem.Key.Enter);Key();
                ScrollTo("finish");Click("finish");Check(model.S.finished&&model.Panel=="work","finish after actual arrangement");Check(ui.Work&&ui.Work.width==1800&&ui.Work.height==1100,"export composition dimensions");
                d.SendMessage("QueueAutoSave");d.SendMessage("QueueAutoSave");var previousTitle=model.S.title;model.S.title+="保存";d.Save();
                var saved=JsonUtility.FromJson<MoonSave>(File.ReadAllText(MoonDirector.SavePath));Check(saved.state.title==model.S.title&&saved.state.title!=previousTitle,"explicit save waits for older background save without overwriting latest state");Check(saved.state.finished&&saved.photos.Count==7&&saved.state.slots.SequenceEqual(model.S.slots),"disk roundtrip state photos slots");foreach(var photo in saved.photos){var im=new Texture2D(2,2);try{Check(im.LoadImage(Convert.FromBase64String(photo.data))&&im.width==500&&im.height==410,"persisted photo decoded "+photo.id);}finally{MoonGraphic.Release(im);}}
                d.SendMessage("Restore");Check(!model.S.started&&model.S.finished&&model.Photos.Count==7,"reload independent progress shows continue screen");Check(model.S.slots.SequenceEqual(saved.state.slots)&&model.S.title==saved.state.title,"reload preserves arrangement and title");model.Begin();Check(model.S.started&&model.S.finished&&model.S.mode=="roof","resume completed work returns to roof");ui.ResetPhotoCache();model.Touch();Refresh();ui.BuildWork();Check(ui.Work&&ui.Work.width==1800,"rebuild work from restored JPEG photos");
                d.Command("close");Walk(new Vector2(40,202));Key(UnityEngine.InputSystem.Key.F);Key();Check(model.S.exited&&model.Panel=="exit","completed rooftop exit");
                LastResult="大三B："+checks+" 项运行检查通过；真实键鼠、连廊步行、试拍、六阶段实拍、厚云改期、跨夜、照片整理与拖放、作品生成、磁盘往返和离场。构图与观测时刻使用原型检查点，不代表真人完整通关。";return LastResult;
            }
            catch{LastResult="检查未通过，已还原现场；请查看异常。";throw;}
            finally
            {
                if(keyboard!=null)InputSystem.RemoveDevice(keyboard);if(mouse!=null)InputSystem.RemoveDevice(mouse);oldKeyboard?.MakeCurrent();oldMouse?.MakeCurrent();settings.backgroundBehavior=focus;settings.editorInputBehaviorInPlayMode=routing;
                var restored=JsonUtility.FromJson<MoonSave>(backup);ui.ResetPhotoCache();model.S=restored.state;model.Photos=restored.photos;model.Logs=restored.logs;model.Panel=panel;model.Selected=selected;model.PhotoId=photoId;model.LastShutter=last;model.Notice=notice;model.NoticeTime=noticeTime;model.ReceiptTime=receiptTime;model.Transitioning=false;model.Path=null;model.Changed=changed;model.Touch();bool paused=restored.state.paused;d.enabled=enabled;d.SendMessage("OnApplicationFocus",Application.isFocused);model.S.paused=paused;Refresh();
                if(disk==null){if(File.Exists(MoonDirector.SavePath))File.Delete(MoonDirector.SavePath);}else File.WriteAllBytes(MoonDirector.SavePath,disk);Running=false;
            }
        }
    }
}
