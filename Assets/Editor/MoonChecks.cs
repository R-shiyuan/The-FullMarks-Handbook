using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using University.Moon;

namespace University.EditorTools
{
    public static class MoonChecks
    {
        [Serializable] public sealed class Reference { public Point[] Checkpoints;public Route[] Routes; }
        [Serializable] public sealed class Point {public int index,defer,station,day;public float t,zoom,x,y,phase,moonX,moonY,blocked,clouded,glare,r,px,py;public bool ok,contained;public string weather,clock,reason;}
        [Serializable] public sealed class Route {public float x,y;public Vector2[] path;}
        public static int LastCount;
        static void Check(bool value,string message){LastCount++;if(!value)throw new InvalidOperationException("Moon v5: "+message);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.001f;
        [MenuItem("Tools/把月亮留在纸上/自检原型与规则")]
        public static void Run()
        {
            LastCount=0;var data=JsonUtility.FromJson<Reference>(File.ReadAllText("Docs/Prototypes/JuniorMoon-v5-checkpoints.json"));
            foreach(var p in data.Checkpoints){var m=new MoonModel();var s=m.S;s.index=p.index;s.defer=p.defer;s.station=p.station;s.t=p.t;s.zoom=p.zoom;s.views[p.station]=new MoonView(p.x,p.y);var q=m.Assess();string label=p.index+"/"+p.defer+"/"+p.station+"/"+p.t+"/"+p.zoom+"/"+p.x;
                Check(Near(m.ActualPhase,p.phase),"phase "+label);Check(m.Day==p.day,"day "+label);Check(m.Clock==p.clock,"clock "+label);Check(m.Weather==p.weather,"weather "+label);Check(Near(m.Moon.x,p.moonX)&&Near(m.Moon.y,p.moonY),"moon "+label);
                Check(q.ok==p.ok,"quality "+label+" Unity="+q.reason+" JS="+p.reason);Check(q.contained==p.contained,"contained "+label);Check(q.reason==p.reason,"reason "+label);Check(Near(q.blocked,p.blocked)&&Near(q.clouded,p.clouded)&&Near(q.glare,p.glare),"occlusion "+label);Check(Near(q.r,p.r)&&Near(q.px,p.px)&&Near(q.py,p.py),"framing "+label);
            }
            foreach(var route in data.Routes){var m=new MoonModel();bool ok=m.RouteTo(new Vector2(route.x,route.y));Check(ok==(route.path!=null&&route.path.Length>0),"route availability "+route.x+","+route.y);if(!ok)continue;Check(m.Path.Count==route.path.Length,"route count");for(int i=0;i<m.Path.Count;i++)Check(Vector2.Distance(m.Path[i],route.path[i])<.001f,"route point "+i);m.Begin();for(int i=0;i<3600&&m.Path.Count>0;i++)m.Tick(1f/60,Vector2.zero,false);Check(Vector2.Distance(new Vector2(m.S.playerX,m.S.playerY),new Vector2(route.x,route.y))<3.1f,"actual route traversal "+route.x+","+route.y);}
            var model=new MoonModel();model.Begin();Check(model.S.started&&model.Logs.Count==1,"begin");model.S.mode="scope";model.S.zoom=2.5f;model.S.views[0]=new MoonView(435,300);Check(model.TakePhoto()?.good==true,"first valid photo");Check(model.TakePhoto()==null,"shutter cooldown");model.Advance();Check(model.S.index==1&&model.Photos.Count==1,"advance retains photos");model.S.index=3;int before=model.Day;model.Defer();Check(model.Day>before&&model.Weather=="clear"&&Near(model.ActualPhase,.525f),"overcast deferral");
            model=new MoonModel();for(int i=0;i<6;i++){model.S.accepted[i]=true;model.Photos.Add(new MoonPhoto{id=i+1,index=i,day=MoonModel.Visits[i].day,time="20:00",good=true});}model.OpenAssembly();Check(model.Panel=="assembly"&&model.Tray().Count==6,"assembly entry");for(int i=0;i<6;i++)model.Place(i+1,i);Check(model.AssemblyCheck(out _),"correct chronological work");model.Place(1,5);Check(model.S.slots[0]==6&&model.S.slots[5]==1,"swap occupied slots");Check(!model.AssemblyCheck(out _),"reject reverse chronology");model.Place(1,0);Check(model.AssemblyCheck(out _),"restore chronological work");model.S.finished=true;model.S.phase="done";model.Panel="";model.S.started=true;model.S.playerX=40;model.S.playerY=202;model.Interact();Check(model.S.exited&&model.Panel=="exit","completed exit");
            var paused=new MoonModel();paused.Begin();paused.S.paused=true;paused.Tick(.05f,Vector2.one,true);Check(paused.S.t==0,"pause freezes time");paused.S.paused=false;paused.Tick(.05f,Vector2.zero,true);Check(Near(paused.S.t,.35f),"wait sevenfold");
            Debug.Log("Moon v5 rules passed: "+LastCount+" checks (2160 original-script observation cases + 6 routes + state flow).");
        }
        [MenuItem("Tools/把月亮留在纸上/打开关卡")]
        public static void Open()
        {
            if(EditorApplication.isPlaying)return;if(!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/JuniorMoon.unity");
        }
    }
}
