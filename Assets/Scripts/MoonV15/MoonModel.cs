using System;
using University.Moon;
using System.Collections.Generic;
using UnityEngine;

namespace University.MoonV15
{
    [Serializable] public sealed class MoonView { public float x,y; public MoonView(float x,float y){this.x=x;this.y=y;} }
    [Serializable] public sealed class MoonState
    {
        public bool started,paused,finished,nightHadShot,exited,openingSeen;
        public int index,defer,minimumDay=3,station;
        public float t,playerX=420,playerY=235,zoom=1.05f,velocity;
        public string mode="roof",phase="observe",title="这些夜晚的月亮";
        public bool[] accepted=new bool[6];
        public int[] slots={-1,-1,-1,-1,-1,-1};
        public MoonView[] views={new MoonView(490,330),new MoonView(850,275),new MoonView(1140,335)};
    }
    [Serializable] public sealed class MoonPhoto
    {
        public int id,index,day,station; public string time,reason,data; public float phase;
        public bool good; public float cropX,cropY,cropRX,cropRY;
    }
    [Serializable] public sealed class MoonLog { public string date,text; }
    [Serializable] public sealed class MoonSave { public MoonState state; public List<MoonPhoto> photos; public List<MoonLog> logs; }
    public sealed class MoonVisit
    {
        public int day;public string time,name,shape,weather,forecast,entry; public float phase;public Vector2 moon,motion;
        public MoonVisit(int day,string time,string name,string shape,float phase,float x,float y,string weather,string forecast,string entry,float motionX=0,float motionY=0)
        {motion=new Vector2(motionX,motionY);this.day=day;this.time=time;this.name=name;this.shape=shape;this.phase=phase;moon=new Vector2(x,y);this.weather=weather;this.forecast=forecast;this.entry=entry;}
    }
    public struct MoonAssessment { public bool ok,contained;public string reason;public float blocked,clouded,glare,r,px,py; }
    public sealed class MoonModel
    {
        public static readonly MoonVisit[] Visits=MoonV15Data.Visits;
        public static readonly Vector2[] Stations=MoonV15Data.Stations;
        public static readonly string[] StationNames=MoonV15Data.StationNames;
        public static readonly Vector2[] Ranges=MoonV15Data.Ranges;
        public static readonly Rect[] Floors=MoonV15Data.Floors;
        public static readonly Rect[] Props=MoonV15Data.Props;
        public MoonState S=new MoonState(); public List<MoonPhoto> Photos=new List<MoonPhoto>();public List<MoonLog> Logs=new List<MoonLog>();
        public string Panel="",Notice="";public int Selected=-1,PhotoId;public int Revision;public float NoticeTime,ReceiptTime;public bool Transitioning;
        public float TransitionTime;public bool TransitionAdvance,TransitionHadPhoto,TransitionFinal;public float LastShutter=-999;public List<Vector2> Path;
        public Action Changed,ViewReset;public Action<MoonPhoto> Capture;public Action Completed;
        public MoonVisit Visit=>Visits[S.index];public int Day=>Mathf.Max(Visit.day+S.defer,S.minimumDay);
        public float ActualPhase=>Mathf.Clamp(Visit.phase+Mathf.Min(S.defer,3)*.025f,.02f,.97f);
        public string Weather=>Visit.weather=="overcast"&&S.defer>0?"clear":Visit.weather;
        public string WeatherLabel=>Weather=="overcast"?"厚云覆盖":Weather=="drifting"?"流云经过":"天空晴朗";
        public string Forecast=>Visit.weather=="overcast"&&S.defer>0?"改期后的天空晴朗，月亮仍接近圆满，可以补上这次记录。":Visit.forecast;
        public string Clock {get{var a=Visit.time.Split(':');int minutes=int.Parse(a[0])*60+int.Parse(a[1])+Mathf.FloorToInt(S.t/10);return ((minutes/60)%24).ToString("00")+":"+(minutes%60).ToString("00");}}
        public string Date=>"观测第 "+Day+" 天 · "+Clock;
        public Vector2 Moon=>new Vector2(Mathf.Clamp(Visit.moon.x+S.t*Visit.motion.x,110,1500),Mathf.Clamp(Visit.moon.y+S.t*Visit.motion.y,115,465));
        public bool All {get{foreach(bool a in S.accepted)if(!a)return false;return true;}}
        public int Count {get{int n=0;foreach(bool a in S.accepted)if(a)n++;return n;}}
        public bool Active=>S.started&&Panel==""&&!S.paused&&!Transitioning&&!S.exited;
        public static Vector2 Project(float x,float y)=>new Vector2(465+(x-y)*.86f,120+(x+y)*.43f);
        public static Vector2 Unproject(Vector2 p)=>new Vector2(((p.x-465)/.86f+(p.y-120)/.43f)/2,((p.y-120)/.43f-(p.x-465)/.86f)/2);
        // Unity floats accumulate a few ULPs at shared roof edges; keep tolerance below 0.001 logical pixel.
        public static bool FloorAt(float x,float y){const float epsilon=.0001f;foreach(var r in Floors)if(x>=r.xMin-epsilon&&x<=r.xMax+epsilon&&y>=r.yMin-epsilon&&y<=r.yMax+epsilon)return true;return false;}
        static readonly Vector2[] Footprint={Vector2.zero,new Vector2(-10,-10),new Vector2(-10,10),new Vector2(10,-10),new Vector2(10,10)};
        public static bool Walkable(float x,float y)
        {foreach(var o in Footprint)if(!FloorAt(x+o.x,y+o.y))return false;foreach(var r in Props)if(x>r.x-10&&x<r.xMax+10&&y>r.y-10&&y<r.yMax+10)return false;foreach(var s in Stations)if(Vector2.Distance(new Vector2(x,y),s)<18)return false;return true;}
        public bool RouteTo(Vector2 goal)
        {
            foreach(var s in Stations)if(Vector2.Distance(goal,s)<22){var g=MoonRoofWorld.Approach(Array.IndexOf(Stations,s));if(Walkable(g.x,g.y))goal=g;break;}
            if(!Walkable(goal.x,goal.y)){Tell("那里没有可走的屋面，请沿连廊前往其他楼顶。");return false;}
            var start=new Vector2Int(Mathf.FloorToInt(S.playerX/10+.5f),Mathf.FloorToInt(S.playerY/10+.5f));var target=new Vector2Int(Mathf.FloorToInt(goal.x/10+.5f),Mathf.FloorToInt(goal.y/10+.5f));
            if(!Walkable(target.x*10,target.y*10))return false;
            var queue=new List<Vector2Int>{start};var prev=new Dictionary<Vector2Int,Vector2Int>{{start,start}};bool found=false;
            var dirs=new[]{Vector2Int.right,Vector2Int.left,Vector2Int.up,Vector2Int.down};
            for(int i=0;i<queue.Count&&i<8000;i++){var n=queue[i];if(n==target){found=true;break;}foreach(var d in dirs){var q=n+d;if(!prev.ContainsKey(q)&&Walkable(q.x*10,q.y*10)){prev.Add(q,n);queue.Add(q);}}}
            if(!found){Tell("需要沿屋面和连廊绕过去。");return false;}Path=new List<Vector2>();for(var n=target;;n=prev[n]){Path.Add(new Vector2(n.x*10,n.y*10));if(n==start)break;}Path.Reverse();Path.Add(goal);return true;
        }
        public void ClampView(){var v=S.views[S.station];var r=Ranges[S.station];v.x=Mathf.Clamp(v.x,r.x,r.y);v.y=Mathf.Clamp(v.y,70,600);}
        public static Rect Obstacle(int station)=>MoonV15Data.Obstacles[station][0];
        public static bool Obstructed(float x,float y,int station){foreach(var b in MoonV15Data.Obstacles[station])if(x>b.x&&x<b.xMax&&y>b.y)return true;return false;}
        public static float LightAt(float x,float y,int station)=>station==2?Mathf.Clamp01(1-Mathf.Pow((x-1380)/145,2)-Mathf.Pow((y-240)/155,2)):0;
        public Vector4[] Clouds(){if(Weather!="drifting")return Array.Empty<Vector4>();var c=Visit.moon;float off=S.t*9;return new[]{new Vector4(c.x+off,c.y+4,175,65),new Vector4(c.x+off+190,c.y+18,120,52)};}
        public float CloudAt(float x,float y){if(Weather=="overcast")return 1;float a=0;foreach(var c in Clouds()){float q=Mathf.Pow((x-c.x)/c.z,2)+Mathf.Pow((y-c.y)/c.w,2);if(q<1)a=Mathf.Max(a,.94f*Mathf.Min(1,(1-q)*4));}return a;}
        public MoonAssessment Assess()
        {
            var m=Moon;var cam=S.views[S.station];float b=0,c=0,g=0,n=0;
            for(int iy=-4;iy<=4;iy++)for(int ix=-4;ix<=4;ix++){if(ix*ix+iy*iy>16)continue;float x=m.x+ix*35f/4,y=m.y+iy*35f/4;n++;if(Obstructed(x,y,S.station))b++;c+=CloudAt(x,y);g+=LightAt(x,y,S.station);}
            float px=(m.x-cam.x)*S.zoom,py=(m.y-cam.y)*S.zoom,r=35*S.zoom;bool contained=Mathf.Abs(px)+r<210&&Mathf.Abs(py)+r<172;string reason="";
            if(!contained)reason="月亮没有完整留在中央拍摄框里，照片切掉了一部分轮廓。";
            else if(r<57)reason="月亮还很小，照片里难以看清这次的月相。";
            else if(r>143)reason="放得太大，留给月亮周围的空间有些局促。";
            else if(b/n>.08f)reason="照片里有楼体边缘，挡住了月亮的轮廓。";
            else if(g/n>.24f)reason="照明灯的散光淹没了月面细节。可以去别的楼顶比较同一方向。";
            else if(c/n>.16f)reason=Weather=="overcast"?"厚云把月亮藏住了。这次快门没有留下可辨认的月相。":"移动的云盖住了部分月亮，轮廓暂时不完整。";
            return new MoonAssessment{ok=reason=="",reason=reason,blocked=b/n,clouded=c/n,glare=g/n,r=r,px=px,py=py,contained=contained};
        }
        public void Touch(){Revision++;}public void Tell(string text){Notice=text;NoticeTime=6.5f;Touch();}
        public void Record(string text){Logs.Add(new MoonLog{date=Date,text=text});if(Logs.Count>100)Logs.RemoveRange(0,Logs.Count-100);}
        public void Save()=>Changed?.Invoke();
        public void Begin(){S.started=true;S.exited=false;if(S.finished){S.mode="roof";S.phase="done";Tell("作品已经完成。可以继续在屋顶活动，或从楼梯口离开。");}else if(S.phase=="assembly"){S.mode="roof";OpenAssembly();}else{if(Logs.Count==0)Record(Visit.entry);Tell(Visit.entry+" 靠近设备按 F。");}Touch();Save();}
        public int Nearby(){int best=-1;float d=65;for(int i=0;i<3;i++){float q=Vector2.Distance(new Vector2(S.playerX,S.playerY),Stations[i]);if(q<d){best=i;d=q;}}return best;}
        public bool AtExit=>S.mode=="roof"&&Vector2.Distance(new Vector2(S.playerX,S.playerY),MoonV15Data.Exit)<65;
        public void Interact(){if(!Active)return;if(S.mode=="scope"){S.mode="roof";Tell("离开了目镜。");}else if(AtExit){if(S.finished){S.exited=true;Open("exit");Save();Completed?.Invoke();}else if(S.phase=="assembly")OpenAssembly();else EndNight();}else{int best=Nearby();if(best<0){Tell("走近固定观测台，按 F 接入。");return;}S.station=best;ClampView();S.mode="scope";Path=null;}Touch();}
        public MoonPhoto TakePhoto()
        {
            if(!Active||S.phase!="observe")return null;if(S.mode!="scope"){Tell("先走近观测台，按 F 接入固定设备。");return null;}if(S.t-LastShutter<.5f)return null;LastShutter=S.t;var q=Assess();int id=1;foreach(var p in Photos)id=Math.Max(id,p.id+1);
            var photo=new MoonPhoto{id=id,index=S.index,day=Day,time=Clock,phase=ActualPhase,good=q.ok,reason=q.reason,station=S.station,cropX=(220+q.px)*500/440,cropY=(182+q.py)*410/364,cropRX=q.r*500/440,cropRY=q.r*410/364};
            Capture?.Invoke(photo);Photos.Add(photo);if(Photos.Count>48){int i=Photos.FindIndex(p=>!p.good);if(i<0)i=Photos.FindIndex(p=>Photos.FindAll(o=>o.index==p.index).Count>1);Photos.RemoveAt(i);}
            S.nightHadShot=true;if(q.ok){S.accepted[S.index]=true;Record("拍下了"+Visit.name+"，留下一张可用于作品的照片。");}else Record(q.reason);NoticeTime=0;ReceiptTime=6.5f;Touch();Save();return photo;
        }
        public void Open(string panel){Panel=panel;Path=null;S.velocity=0;ReceiptTime=0;Touch();}
        public void Close(){S.exited=false;Panel="";if(S.phase=="assembly"||S.finished)S.mode="roof";Touch();Save();}
        public void EndNight(){if(!Active||S.mode!="roof")return;if(S.finished)Open("work");else if(S.phase=="assembly")OpenAssembly();else Open("schedule");}
        public void StartTransition(bool advance){if(Transitioning)return;Transitioning=true;TransitionTime=0;TransitionAdvance=advance;TransitionHadPhoto=S.accepted[S.index];TransitionFinal=advance&&S.index==5&&TransitionHadPhoto;Close();Path=null;ReceiptTime=NoticeTime=0;Touch();}
        public void ChangeVisit(int index,int defer=0){S.index=index;S.defer=defer;S.t=0;S.mode="roof";S.playerX=420;S.playerY=235;Path=null;S.paused=false;S.nightHadShot=false;LastShutter=-999;S.minimumDay=Mathf.Max(S.minimumDay,Visits[index].day+defer);ViewReset?.Invoke();Tell(Visit.entry);Save();}
        public void Advance(){if(!S.accepted[S.index])return;Close();S.minimumDay=Day+1;if(S.index==5){S.phase="assembly";Save();OpenAssembly();return;}ChangeVisit(S.index+1);Record(Visit.entry);}
        public void Defer(){int previous=Day;Record(S.accepted[S.index]?"保留照片，决定换一个日期再看看。":"这次先收起设备，留下未完成记录，改日再来。");Close();S.defer++;S.minimumDay=previous+1;S.t=0;S.mode="roof";S.paused=false;S.playerX=420;S.playerY=235;Path=null;LastShutter=-999;ViewReset?.Invoke();Record("带着之前的记录重新到场。");Tell(Weather=="clear"?"改期回来，天空晴朗了。月亮的外形也略有变化。":"到了新的日期。此前的记录保留，先看看这次的现场。");Save();}
        public MoonPhoto Photo(int id)=>Photos.Find(p=>p.id==id);
        public List<MoonPhoto> Tray(){var p=Photos.FindAll(x=>x.good&&Array.IndexOf(S.slots,x.id)<0);p.Sort((a,b)=>(a.id*17%31).CompareTo(b.id*17%31));return p;}
        public void Place(int id,int slot){if(slot<0||slot>5)return;var p=Photo(id);if(p==null||!p.good)return;int old=Array.IndexOf(S.slots,id),displaced=S.slots[slot];if(old!=slot){if(old>=0)S.slots[old]=displaced;S.slots[slot]=id;}Selected=-1;Touch();Save();}
        public bool AssemblyCheck(out string text){var phases=new HashSet<int>();int previous=-1;foreach(var id in S.slots)if(Photo(id)==null){text="把六张照片放上桌面，选一张照片，再点想放的位置；也可以拖动。";return false;}foreach(var id in S.slots)phases.Add(Photo(id).index);if(phases.Count!=6){text="有两张记录了相近的阶段。可以从记录袋里换一张，留下六种不同的月相。";return false;}foreach(var id in S.slots){var p=Photo(id);if(p.day<previous){text="这些夜晚的先后还没有连起来。照片下方留着拍摄日期，可以再调整顺序。";return false;}previous=p.day;}text="六个不同阶段，已经按拍摄日期连成了这一轮变化。可以给作品起名，叠印保存。";return true;}
        public void OpenAssembly(){if(!All){Tell("先把计划中的月相带回来，再去整理。");return;}S.phase="assembly";Open("assembly");}
        public void Reset(){S=new MoonState();Photos.Clear();Logs.Clear();Panel="";Path=null;Selected=-1;LastShutter=-999;ReceiptTime=0;ViewReset?.Invoke();Tell("每次先看看目标示意，再决定怎样把它拍下来。");Save();}
        public void Tick(float dt,Vector2 input,bool waiting)
        {
            NoticeTime=Mathf.Max(0,NoticeTime-dt);ReceiptTime=Mathf.Max(0,ReceiptTime-dt);
            if(Transitioning){float old=TransitionTime;TransitionTime+=dt;if(old<3.25f&&TransitionTime>=3.25f){if(TransitionAdvance)Advance();else Defer();}if(TransitionTime>=6.75f){Transitioning=false;Touch();}return;}
            if(!Active)return;S.t+=dt*(waiting?7:1);
            if(S.mode=="roof"){
                Vector2 v=Vector2.zero;if(input!=Vector2.zero){Path=null;v=new Vector2(input.x,-input.y);}else if(Path!=null&&Path.Count>0){v=Path[0]-new Vector2(S.playerX,S.playerY);if(v.magnitude<3){Path.RemoveAt(0);v=Vector2.zero;}}
                float len=v.magnitude;float oldX=S.playerX,oldY=S.playerY;S.velocity=0;if(len>0){float travel=Mathf.Min(105*dt,Path!=null?len:float.PositiveInfinity);int steps=Mathf.Max(1,Mathf.CeilToInt(travel/3));v=v/len*travel/steps;for(int i=0;i<steps;i++){float x=S.playerX+v.x,y=S.playerY+v.y;if(Walkable(x,y)){S.playerX=x;S.playerY=y;}else{if(Walkable(x,S.playerY))S.playerX=x;if(Walkable(S.playerX,y))S.playerY=y;}}}
                S.velocity=Vector2.Distance(new Vector2(oldX,oldY),new Vector2(S.playerX,S.playerY))>.01f?105:0;
            }else{var v=S.views[S.station];v.x+=input.x*230/S.zoom*dt;v.y+=input.y*230/S.zoom*dt;ClampView();}
        }
    }
}
