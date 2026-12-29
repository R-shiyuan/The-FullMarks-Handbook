using System;
using System.Collections.Generic;
using UnityEngine;

namespace University.Moon
{
    [Serializable] public sealed class MoonView { public float x,y; public MoonView(float x,float y){this.x=x;this.y=y;} }
    [Serializable] public sealed class MoonState
    {
        public bool started,paused,finished,nightHadShot,exited;
        public int index,defer,minimumDay=3,station;
        public float t,playerX=125,playerY=220,zoom=1.05f,velocity;
        public string mode="roof",phase="observe",title="这些夜晚的月亮";
        public bool[] accepted=new bool[6];
        public int[] slots={-1,-1,-1,-1,-1,-1};
        public MoonView[] views={new MoonView(490,300),new MoonView(780,300),new MoonView(650,300)};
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
        public int day;public string time,name,shape,weather,forecast,entry; public float phase;public Vector2 moon;
        public MoonVisit(int day,string time,string name,string shape,float phase,float x,float y,string weather,string forecast,string entry)
        {this.day=day;this.time=time;this.name=name;this.shape=shape;this.phase=phase;moon=new Vector2(x,y);this.weather=weather;this.forecast=forecast;this.entry=entry;}
    }
    public struct MoonAssessment { public bool ok,contained;public string reason;public float blocked,clouded,glare,r,px,py; }
    public sealed class MoonModel
    {
        public static readonly MoonVisit[] Visits={
            new MoonVisit(3,"19:10","初生的弯月","右边亮起的一道细弧",.105f,435,300,"clear","暮色中，西侧天空晴朗。先留下一张完整的弯月。","第一次来到屋顶。三座屋顶通过连廊相通。先在近处的固定设备里熟悉取景。"),
            new MoonVisit(7,"20:05","亮起一半的月亮","右半边明亮，轮廓完整",.25f,790,325,"clear","天空晴朗，月亮还在缓慢升高。观测台之间的视野有重叠，也有各自的建筑遮挡。","又过了几天。月亮比上次更饱满了，原来的设备和倍率都还在。"),
            new MoonVisit(11,"20:35","将圆未圆的月亮","右侧明亮，只缺左边一小块",.38f,1050,235,"drifting","有一片正在移动的云；其余天空留有空隙。","今晚有云。风推动它们，一点点经过月亮所在的方向。"),
            new MoonVisit(15,"21:00","接近圆满的月亮","一整轮明亮、接近圆形的月亮",.5f,470,195,"overcast","今晚厚云覆盖；相邻日期有晴朗机会，仍在本次“接近圆满”的记录范围内。","到了原先安排的圆月观察日，但天空压着一层厚云。"),
            new MoonVisit(22,"04:35","另一侧亮起的一半","左半边明亮，和之前方向不同",.75f,860,225,"drifting","清晨有移动的云，屋顶部分方向仍有建筑遮挡。","这次是清晨。看到月亮亮起的那一侧，已经和最初不同了。"),
            new MoonVisit(26,"05:00","将隐的弯月","左边留下的一道细弧",.88f,675,365,"clear","天边渐亮，月亮较低。沿连廊比较不同位置的视野。","最后一张计划中的记录。再拍到这道弯月，就可以回去摊开所有照片。")};
        public static readonly Vector2[] Stations={new Vector2(180,165),new Vector2(620,155),new Vector2(390,535)};
        public static readonly string[] StationNames={"西楼 · 旧水箱旁","东楼 · 灯塔旁","南楼 · 矮墙旁"};
        public static readonly Vector2[] Ranges={new Vector2(140,1150),new Vector2(420,1460),new Vector2(270,1120)};
        public static readonly Rect[] Floors={new Rect(0,0,300,270),new Rect(420,0,310,270),new Rect(200,390,330,230),new Rect(295,100,130,70),new Rect(220,265,65,130)};
        public static readonly Rect[] Props={new Rect(35,28,72,88),new Rect(445,28,95,80),new Rect(230,420,65,90)};
        public MoonState S=new MoonState(); public List<MoonPhoto> Photos=new List<MoonPhoto>();public List<MoonLog> Logs=new List<MoonLog>();
        public string Panel="",Notice="";public int Selected=-1,PhotoId;public int Revision;public float NoticeTime,ReceiptTime;public bool Transitioning;
        public float TransitionTime;public bool TransitionAdvance,TransitionHadPhoto,TransitionFinal;public float LastShutter=-999;public List<Vector2> Path;
        public Action Changed;public Action<MoonPhoto> Capture;public Action Completed;
        public MoonVisit Visit=>Visits[S.index];public int Day=>Mathf.Max(Visit.day+S.defer,S.minimumDay);
        public float ActualPhase=>Mathf.Clamp(Visit.phase+Mathf.Min(S.defer,3)*.025f,.02f,.97f);
        public string Weather=>Visit.weather=="overcast"&&S.defer>0?"clear":Visit.weather;
        public string WeatherLabel=>Weather=="overcast"?"厚云覆盖":Weather=="drifting"?"流云经过":"天空晴朗";
        public string Forecast=>Visit.weather=="overcast"&&S.defer>0?"改期后的天空晴朗，月亮仍接近圆满，可以补上这次记录。":Visit.forecast;
        public string Clock {get{var a=Visit.time.Split(':');int minutes=int.Parse(a[0])*60+int.Parse(a[1])+Mathf.FloorToInt(S.t/10);return ((minutes/60)%24).ToString("00")+":"+(minutes%60).ToString("00");}}
        public string Date=>"观测第 "+Day+" 天 · "+Clock;
        public Vector2 Moon=>new Vector2(Visit.moon.x,Mathf.Max(170,Visit.moon.y-S.t*(S.index==1?.47f:.06f)));
        public bool All {get{foreach(bool a in S.accepted)if(!a)return false;return true;}}
        public int Count {get{int n=0;foreach(bool a in S.accepted)if(a)n++;return n;}}
        public bool Active=>S.started&&Panel==""&&!S.paused&&!Transitioning&&!S.exited;
        public static Vector2 Project(float x,float y)=>new Vector2(465+(x-y)*.86f,120+(x+y)*.43f);
        public static Vector2 Unproject(Vector2 p)=>new Vector2(((p.x-465)/.86f+(p.y-120)/.43f)/2,((p.y-120)/.43f-(p.x-465)/.86f)/2);
        // Unity floats accumulate a few ULPs at shared roof edges; keep tolerance below 0.001 logical pixel.
        public static bool FloorAt(float x,float y){const float epsilon=.0001f;foreach(var r in Floors)if(x>=r.xMin-epsilon&&x<=r.xMax+epsilon&&y>=r.yMin-epsilon&&y<=r.yMax+epsilon)return true;return false;}
        static readonly Vector2[] Footprint={Vector2.zero,new Vector2(-10,-10),new Vector2(-10,10),new Vector2(10,-10),new Vector2(10,10)};
        public static bool Walkable(float x,float y)
        {foreach(var o in Footprint)if(!FloorAt(x+o.x,y+o.y))return false;foreach(var r in Props)if(x>r.x-10&&x<r.xMax+10&&y>r.y-10&&y<r.yMax+10)return false;return true;}
        public bool RouteTo(Vector2 goal)
        {
            if(!Walkable(goal.x,goal.y)){Tell("那里没有可走的屋面，请沿连廊前往其他楼顶。");return false;}
            var start=new Vector2Int(Mathf.FloorToInt(S.playerX/10+.5f),Mathf.FloorToInt(S.playerY/10+.5f));var target=new Vector2Int(Mathf.FloorToInt(goal.x/10+.5f),Mathf.FloorToInt(goal.y/10+.5f));
            if(!Walkable(target.x*10,target.y*10))return false;
            var queue=new List<Vector2Int>{start};var prev=new Dictionary<Vector2Int,Vector2Int>{{start,start}};bool found=false;
            var dirs=new[]{Vector2Int.right,Vector2Int.left,Vector2Int.up,Vector2Int.down};
            for(int i=0;i<queue.Count&&i<8000;i++){var n=queue[i];if(n==target){found=true;break;}foreach(var d in dirs){var q=n+d;if(!prev.ContainsKey(q)&&Walkable(q.x*10,q.y*10)){prev.Add(q,n);queue.Add(q);}}}
            if(!found){Tell("需要沿屋面和连廊绕过去。");return false;}Path=new List<Vector2>();for(var n=target;;n=prev[n]){Path.Add(new Vector2(n.x*10,n.y*10));if(n==start)break;}Path.Reverse();Path.Add(goal);return true;
        }
        public void ClampView(){var v=S.views[S.station];var r=Ranges[S.station];v.x=Mathf.Clamp(v.x,r.x,r.y);v.y=Mathf.Clamp(v.y,70,600);}
        public static Rect Obstacle(int station)=>station==0?new Rect(665,260,240,520):station==1?new Rect(300,285,340,520):new Rect(960,160,340,600);
        public static bool Obstructed(float x,float y,int station){var b=Obstacle(station);return x>b.x&&x<b.xMax&&y>b.y;}
        public static float LightAt(float x,float y,int station)=>station==1?Mathf.Clamp01(1-Mathf.Pow((x-1070)/190,2)-Mathf.Pow((y-245)/175,2)):0;
        public Vector4[] Clouds(){if(Weather!="drifting")return Array.Empty<Vector4>();var c=Visit.moon;float off=S.t*12%1200;return new[]{new Vector4(c.x+off,c.y+4,175,65),new Vector4(c.x+off+190,c.y+18,120,52)};}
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
        public bool AtExit=>S.finished&&Vector2.Distance(new Vector2(S.playerX,S.playerY),new Vector2(40,202))<60;
        public void Interact(){if(!Active)return;if(S.mode=="scope"){S.mode="roof";Tell("离开了目镜。");}else if(AtExit){S.exited=true;Open("exit");Save();Completed?.Invoke();}else{int best=Nearby();if(best<0){Tell("走近固定观测台，按 F 接入。");return;}S.station=best;ClampView();S.mode="scope";Path=null;}Touch();}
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
        public void ChangeVisit(int index,int defer=0){S.index=index;S.defer=defer;S.t=0;S.mode="roof";S.playerX=125;S.playerY=220;Path=null;S.paused=false;S.nightHadShot=false;LastShutter=-999;S.minimumDay=Mathf.Max(S.minimumDay,Visits[index].day+defer);Tell(Visit.entry);Save();}
        public void Advance(){if(!S.accepted[S.index])return;Close();S.minimumDay=Day+1;if(S.index==5){S.phase="assembly";Save();OpenAssembly();return;}ChangeVisit(S.index+1);Record(Visit.entry);}
        public void Defer(){int previous=Day;Record(S.accepted[S.index]?"保留照片，决定换一个日期再看看。":"这次先收起设备，留下未完成记录，改日再来。");Close();S.defer++;S.minimumDay=previous+1;S.t=0;S.mode="roof";S.paused=false;S.playerX=125;S.playerY=220;Path=null;LastShutter=-999;Record("带着之前的记录重新到场。");Tell(Weather=="clear"?"改期回来，天空晴朗了。月亮的外形也略有变化。":"到了新的日期。此前的记录保留，先看看这次的现场。");Save();}
        public MoonPhoto Photo(int id)=>Photos.Find(p=>p.id==id);
        public List<MoonPhoto> Tray(){var p=Photos.FindAll(x=>x.good&&Array.IndexOf(S.slots,x.id)<0);p.Sort((a,b)=>(a.id*17%31).CompareTo(b.id*17%31));return p;}
        public void Place(int id,int slot){if(slot<0||slot>5)return;var p=Photo(id);if(p==null||!p.good)return;int old=Array.IndexOf(S.slots,id),displaced=S.slots[slot];if(old!=slot){if(old>=0)S.slots[old]=displaced;S.slots[slot]=id;}Selected=-1;Touch();Save();}
        public bool AssemblyCheck(out string text){var phases=new HashSet<int>();int previous=-1;foreach(var id in S.slots)if(Photo(id)==null){text="把六张照片放上桌面，选一张照片，再点想放的位置；也可以拖动。";return false;}foreach(var id in S.slots)phases.Add(Photo(id).index);if(phases.Count!=6){text="有两张记录了相近的阶段。可以从记录袋里换一张，留下六种不同的月相。";return false;}foreach(var id in S.slots){var p=Photo(id);if(p.day<previous){text="这些夜晚的先后还没有连起来。照片下方留着拍摄日期，可以再调整顺序。";return false;}previous=p.day;}text="六个不同阶段，已经按拍摄日期连成了这一轮变化。可以给作品起名，叠印保存。";return true;}
        public void OpenAssembly(){if(!All){Tell("先把计划中的月相带回来，再去整理。");return;}S.phase="assembly";Open("assembly");}
        public void Reset(){S=new MoonState();Photos.Clear();Logs.Clear();Panel="";Path=null;Selected=-1;LastShutter=-999;ReceiptTime=0;Tell("每次先看看目标示意，再决定怎样把它拍下来。");Save();}
        public void Tick(float dt,Vector2 input,bool waiting)
        {
            NoticeTime=Mathf.Max(0,NoticeTime-dt);ReceiptTime=Mathf.Max(0,ReceiptTime-dt);
            if(Transitioning){float old=TransitionTime;TransitionTime+=dt;if(old<3.25f&&TransitionTime>=3.25f){if(TransitionAdvance)Advance();else Defer();}if(TransitionTime>=6.75f){Transitioning=false;Touch();}return;}
            if(!Active)return;S.t+=dt*(waiting?7:1);
            if(S.mode=="roof"){
                Vector2 v=Vector2.zero;if(input!=Vector2.zero){Path=null;v=new Vector2((input.x/.86f+input.y/.43f)/2,(input.y/.43f-input.x/.86f)/2);}else if(Path!=null&&Path.Count>0){v=Path[0]-new Vector2(S.playerX,S.playerY);if(v.magnitude<3){Path.RemoveAt(0);v=Vector2.zero;}}
                float len=v.magnitude;S.velocity=len>0?185:0;if(len>0){float travel=Mathf.Min(185*dt,Path!=null?len:float.PositiveInfinity);int steps=Mathf.Max(1,Mathf.CeilToInt(travel/4));v=v/len*travel/steps;for(int i=0;i<steps;i++){float x=S.playerX+v.x,y=S.playerY+v.y;if(Walkable(x,y)){S.playerX=x;S.playerY=y;}else{if(Walkable(x,S.playerY))S.playerX=x;if(Walkable(S.playerX,y))S.playerY=y;}}}
            }else{var v=S.views[S.station];v.x+=input.x*230/S.zoom*dt;v.y+=input.y*230/S.zoom*dt;ClampView();}
        }
    }
}
