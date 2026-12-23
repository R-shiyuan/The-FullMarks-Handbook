using System;
using System.Collections.Generic;
using UnityEngine;

namespace University.Corridor
{
    // v11 uses top-left coordinates, in pixels. Keep geometry independent of Canvas and input.
    public sealed class CorridorModel
    {
        public const float Width = 1040, ViewHeight = 720, Height = 2420, LightRadius = 96;
        public static readonly Vector2 Source = new Vector2(80, 2240);
        public static readonly Rect[] Rooms = {
            new Rect(30,2110,570,240), new Rect(420,1710,160,640), new Rect(30,1280,980,590),
            new Rect(230,1800,150,245), new Rect(830,920,160,690), new Rect(80,480,960,610), new Rect(CorridorUpperLayout.MoonLeft,100,CorridorUpperLayout.MoonWidth,850)
        };
        public static readonly Rect[] Walls = {
            new Rect(320,1540,100,220), new Rect(600,1660,22,210), new Rect(530,1480,38,180),
            new Rect(780,1620,32,240)
        };
        public static readonly Vector3[] Floors = {
            new Vector3(600,1660,22),new Vector3(40,2280,560),new Vector3(40,1820,520),new Vector3(235,1990,125),
            new Vector3(560,1760,65),new Vector3(640,1700,65),new Vector3(715,1640,65),new Vector3(812,1620,185),
            new Vector3(830,1040,160),new Vector3(80,940,740),new Vector3(CorridorUpperLayout.MoonLeft+10,300,115)
        };
        public struct Ladder
        {
            public float X, Top, Bottom; public bool Moon;
            public Ladder(float x,float top,float bottom,bool moon=false){X=x;Top=top;Bottom=bottom;Moon=moon;}
        }
        public static readonly Ladder[] Ladders = {new Ladder(500,1820,2280),new Ladder(260,1820,1990),new Ladder(910,1040,1620),new Ladder(CorridorUpperLayout.MoonX,300,940,true)};
        public sealed class Mirror
        {
            public float X,Y,Angle,Floor,Length=100,Min,Max;
            public bool Cart,Concealed,Active;
            public Mirror Copy() => (Mirror)MemberwiseClone();
        }
        public static readonly Mirror[] Plates = {
            new Mirror{X=700,Y=1580,Angle=-16.845033763f,Length=140,Active=true},
            new Mirror{X=900,Y=875,Angle=42.71304f,Length=120,Active=true}
        };
        public static readonly Vector2[] StarPositions = {new Vector2(500,2010),new Vector2(605,1720),new Vector2(910,1270),new Vector2(345,900),new Vector2(260,1950)};
        static readonly string[] Lessons = {"把路分成几段，先接通眼前能验证的一段。",null,"同一条光路，从不同位置出发，会遇到不同的遮挡。",null,null};
        public struct Ray
        {
            public Vector2 A,B; public int Hit;
            public float Radius;
            public Ray(Vector2 a,Vector2 b,int hit,float radius){A=a;B=b;Hit=hit;Radius=radius;}
        }
        public struct Input
        {
            public float Horizontal,Vertical,Rotation;
            public bool Slow;
        }
        struct SavedMirror { public float X,Angle; }
        readonly Stack<SavedMirror[]> _history = new Stack<SavedMirror[]>();
        SavedMirror[] _gesture;
        public Mirror[] Mirrors { get; private set; }
        public readonly List<Ray> Rays = new List<Ray>(18);
        public readonly HashSet<int> Stars = new HashSet<int>();
        public readonly List<string> Book = new List<string>();
        public readonly List<string> Diary = new List<string>();
        public Vector2 Player,Safe;
        public float VelocityY,CameraY,Intro,MoonAlpha,ToastTime;
        public bool Grounded,Climbing,Running,Paused,MoonStarted,MoonSeen;
        public string Route,Toast;
        public int Editing = -1;
        public int LightRevision { get; private set; }
        public int RecoveryCount { get; private set; }
        float _coyote,_jumpBuffer;
        public bool CanPlay => Running&&!Paused&&Route==null&&Intro<=0;
        public bool CanUndo => _gesture!=null||_history.Count>0;

        public CorridorModel(){Reset();}
        public void Reset()
        {
            Mirrors=new[]{
                new Mirror{X=500,Y=2240,Angle=17,Floor=2280,Concealed=true},
                new Mirror{X=500,Y=1780,Angle=45,Floor=1820},
                new Mirror{X=260,Y=1780,Angle=25,Floor=1820,Cart=true,Min=250,Max=400,Concealed=true},
                new Mirror{X=910,Y=1580,Angle=135,Floor=1620,Concealed=true},
                new Mirror{X=CorridorUpperLayout.UpperMirrorX,Y=1000,Angle=110,Floor=1040}
            };
            Player=Safe=new Vector2(130,2280);Grounded=true;Climbing=false;VelocityY=0;
            Running=Paused=MoonStarted=MoonSeen=false;Route=null;Editing=-1;
            CameraY=1700;Intro=MoonAlpha=ToastTime=_coyote=_jumpBuffer=0;Toast=null;
            Stars.Clear();Book.Clear();Diary.Clear();_history.Clear();_gesture=null;RecoveryCount=0;
            Rebuild();
        }
        public void Start(){if(Route!=null)Reset();if(!Running){Intro=1.85f;CameraY=600;}Running=true;Paused=false;}
        public float CameraHeight = ViewHeight;
        public float CameraTarget => Mathf.Clamp(Player.y-CameraHeight*(470f/720f),0,Height-CameraHeight);
        public void SkipIntro(){Intro=0;CameraY=CameraTarget;UpdateMoon(1.2f);}
        void UpdateMoon(float dt)
        {
            // v11: the return shot has left the upper junction before the moon changes.
            if(!MoonStarted&&Running&&CameraY>980)MoonStarted=true;
            if(MoonStarted&&MoonAlpha<1){MoonAlpha=Mathf.Min(1,MoonAlpha+dt/1.2f);LightRevision++;}
        }
        public void SetPaused(bool paused){Commit();Paused=paused;_jumpBuffer=0;}
        public void Note(string text){Toast=text;ToastTime=3.4f;}
        public static float Normalize(float degrees)=>Mathf.Repeat(degrees,360);
        static bool Contains(Rect r,Vector2 p)=>p.x>=r.xMin&&p.x<=r.xMax&&p.y>=r.yMin&&p.y<=r.yMax;
        public static bool Inside(Vector2 p)
        {
            bool room=false;foreach(var r in Rooms)if(Contains(r,p)){room=true;break;}if(!room)return false;
            foreach(var r in Walls)if(p.x>r.xMin&&p.x<r.xMax&&p.y>r.yMin&&p.y<r.yMax)return false;
            return true;
        }
        static bool Slab(float origin,float direction,float min,float max,ref float lo,ref float hi)
        {
            if(Mathf.Abs(direction)<1e-7f)return origin>=min&&origin<=max;
            float a=(min-origin)/direction,b=(max-origin)/direction;if(a>b){float t=a;a=b;b=t;}
            lo=Mathf.Max(lo,a);hi=Mathf.Min(hi,b);return hi>=lo;
        }
        static bool Interval(Vector2 o,Vector2 d,Rect r,out float lo,out float hi)
        {
            lo=float.NegativeInfinity;hi=float.PositiveInfinity;
            return Slab(o.x,d.x,r.xMin,r.xMax,ref lo,ref hi)&&Slab(o.y,d.y,r.yMin,r.yMax,ref lo,ref hi);
        }
        // At most 7 rooms. Stack-local buffers avoid allocating in fog and movement queries.
        public static float WallDistance(Vector2 o,Vector2 d)
        {
            float end=0;
            for(int pass=0;pass<Rooms.Length;pass++)
            {
                float old=end;
                foreach(var r in Rooms)if(Interval(o,d,r,out float a,out float b)&&a<=end+.05f&&b>=0)end=Mathf.Max(end,b);
                if(end==old)break;
            }
            foreach(var r in Walls)if(Interval(o,d,r,out float a,out float b)&&b>.05f)end=Mathf.Min(end,Mathf.Max(.01f,a));
            return end;
        }
        public static bool ClearLine(Vector2 a,Vector2 b)
        {
            var delta=b-a;float len=delta.magnitude;return len<.01f||WallDistance(a,delta/len)>=len-.1f;
        }
        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        public void Rebuild()
        {
            LightRevision++;Rays.Clear();var o=Source;var d=Vector2.right;int ignore=-1;
            for(int bounce=0;bounce<18;bounce++)
            {
                float length=WallDistance(o,d);int hit=-1;
                for(int i=0;i<Mirrors.Length+Plates.Length;i++)
                {
                    if(i==ignore)continue;var m=i<Mirrors.Length?Mirrors[i]:Plates[i-Mirrors.Length];
                    float angle=m.Angle*Mathf.Deg2Rad;var v=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*m.Length;
                    var delta=new Vector2(m.X,m.Y)-v*.5f-o;float den=Cross(d,v);if(Mathf.Abs(den)<1e-7f)continue;
                    float t=Cross(delta,v)/den,u=Cross(delta,d)/den;
                    if(t>.05f&&t<length&&u>=0&&u<=1){length=t;hit=i;}
                }
                float radius=ignore==Mirrors.Length+1?CorridorUpperLayout.ReflectedLightRadius:LightRadius;
                var end=o+d*length;Rays.Add(new Ray(o,end,hit,radius));if(hit<0)break;
                var surface=hit<Mirrors.Length?Mirrors[hit]:Plates[hit-Mirrors.Length];
                if(hit<Mirrors.Length&&!surface.Active)break;
                float a=surface.Angle*Mathf.Deg2Rad;var n=new Vector2(-Mathf.Sin(a),Mathf.Cos(a));
                d-=2*Vector2.Dot(d,n)*n;o=end+d*.2f;ignore=hit;
            }
        }
        public static bool MoonRegion(Vector2 p)=>p.x>=CorridorUpperLayout.MoonLeft&&p.x<=CorridorUpperLayout.MoonLeft+CorridorUpperLayout.MoonWidth&&p.y>=100&&p.y<=960;
        public static bool StableAt(Vector2 p)=>p.x>=80&&p.x<=205&&p.y>=815&&p.y<=960;
        public bool BeamAt(Vector2 p)
        {
            foreach(var s in Rays)
            {
                var v=s.B-s.A;float t=Mathf.Clamp01(Vector2.Dot(p-s.A,v)/Mathf.Max(.0001f,v.sqrMagnitude));var q=s.A+v*t;
                if((p-q).sqrMagnitude<=s.Radius*s.Radius&&ClearLine(q,p))return true;
            }
            return false;
        }
        public bool LitAt(Vector2 p)=>Inside(p)&&((MoonAlpha>0&&MoonRegion(p))||StableAt(p)||BeamAt(p));
        public bool Allowed(Vector2 feet)
        {
            return Inside(feet+new Vector2(-9,-2))&&Inside(feet+new Vector2(9,-2))&&
                Inside(feet+new Vector2(-9,-33))&&Inside(feet+new Vector2(9,-33))&&LitAt(feet+new Vector2(0,-18));
        }
        public int NearMirror()
        {
            int found=-1;float best=82*82;
            for(int i=0;i<Mirrors.Length;i++){var m=Mirrors[i];float sq=(Player+new Vector2(0,-28)-new Vector2(m.X,m.Y)).sqrMagnitude;if(sq<best){found=i;best=sq;}}
            return found;
        }
        public string Endpoint()
        {
            if(Player.x<180&&Mathf.Abs(Player.y-940)<10)return "A";
            if(Mathf.Abs(Player.x-CorridorUpperLayout.MoonX)<55&&Mathf.Abs(Player.y-300)<10)return "B";
            return null;
        }
        SavedMirror[] Snapshot(){var a=new SavedMirror[Mirrors.Length];for(int i=0;i<a.Length;i++)a[i]=new SavedMirror{X=Mirrors[i].X,Angle=Mirrors[i].Angle};return a;}
        public void Commit()
        {
            if(_gesture==null)return;
            for(int i=0;i<Mirrors.Length;i++)if(Mathf.Abs(_gesture[i].X-Mirrors[i].X)>.001f||Mathf.Abs(_gesture[i].Angle-Mirrors[i].Angle)>.001f){_history.Push(_gesture);break;}
            _gesture=null;
        }
        public void Adjust(float x,float angle)
        {
            if(!CanPlay||Editing<0)return;if(_gesture==null)_gesture=Snapshot();var m=Mirrors[Editing];
            if(m.Cart){m.X=Mathf.Clamp(x,m.Min,m.Max);Player.x=m.X-43;Safe=new Vector2(Player.x,m.Floor);}
            m.Angle=Normalize(angle);Rebuild();
        }
        public void Undo()
        {
            if(!CanPlay)return;Commit();if(_history.Count==0)return;var a=_history.Pop();
            for(int i=0;i<a.Length;i++){Mirrors[i].X=a[i].X;Mirrors[i].Angle=a[i].Angle;}
            if(Editing>=0&&Mirrors[Editing].Cart){Player.x=Mirrors[Editing].X-43;Safe=Player;}
            Rebuild();Note("已撤销调整。");
        }
        public void Interact()
        {
            if(!Running||Paused||Route!=null)return;if(Intro>0){SkipIntro();return;}
            if(Editing>=0){Commit();Editing=-1;Note("已松开镜座。");return;}
            string endpoint=Endpoint();if(endpoint!=null){Commit();Route=endpoint;return;}
            int i=NearMirror();if(i<0)return;var m=Mirrors[i];if(Mathf.Abs(Player.y-m.Floor)>8)return;
            Editing=i;Player.y=m.Floor;Safe=Player;
            if(!m.Active){m.Active=true;Diary.Add("在回廊里发现了一面"+(m.Cart?"装着轮子的镜子。":"可以转动的镜子。"));Note(m.Concealed?"掀开遮布，露出了一面镜子。":"镜座已启用。");}
            if(m.Cart)Player.x=m.X-43;VelocityY=0;Climbing=false;Grounded=true;Rebuild();
        }
        public void Jump(){if(CanPlay&&Editing<0)_jumpBuffer=.15f;}
        public void Recover(){Player=Safe;VelocityY=0;Grounded=true;Climbing=false;RecoveryCount++;Note("回到最近的落脚点，光路保留。");}
        void Collect()
        {
            for(int i=0;i<StarPositions.Length;i++)if(!Stars.Contains(i)&&(Player+new Vector2(0,-18)-StarPositions[i]).sqrMagnitude<900)
            {Stars.Add(i);if(Lessons[i]!=null)Book.Add(Lessons[i]);Note(Lessons[i]!=null?"星星已收集 · 宝典已更新":"星星已收集");}
            // Seeing the moon is not an objective/route notification. Preserve the observation in records only.
            if(MoonAlpha>.95f&&!MoonSeen&&Player.y<1050&&Player.x<770){MoonSeen=true;Diary.Add("上层有一束冷色的光，似乎从建筑外面照进来。");}
        }
        public void Tick(float dt,Input input)
        {
            if(!Running||Paused||Route!=null)return;
            if(Intro>0)
            {
                Intro=Mathf.Max(0,Intro-dt);float t=Mathf.Clamp01((1.85f-Intro-.4f)/1.45f);
                CameraY=Intro>0?Mathf.Lerp(600,CameraTarget,t*t*(3-2*t)):CameraTarget;
                UpdateMoon(dt);return;
            }
            ToastTime=Mathf.Max(0,ToastTime-dt);_jumpBuffer=Mathf.Max(0,_jumpBuffer-dt);
            if(Editing>=0)
            {
                var m=Mirrors[Editing];if(input.Rotation!=0||(input.Horizontal!=0&&m.Cart))Adjust(m.X+input.Horizontal*95*dt,m.Angle+input.Rotation*(input.Slow?9:50)*dt);
                // Pointer gestures are committed by the input layer, not by a zero-keyboard-input frame.
            }
            else
            {
                int li=-1;for(int i=0;i<Ladders.Length;i++){var l=Ladders[i];if(Mathf.Abs(Player.x-l.X)<28&&Player.y>=l.Top-3&&Player.y<=l.Bottom+3){li=i;break;}}
                if(input.Vertical!=0&&li>=0)
                {
                    var l=Ladders[li];float y=Mathf.Clamp(Player.y+input.Vertical*155*dt,l.Top,l.Bottom);
                    if(input.Vertical<0&&Mathf.Abs(y-l.Top)<2)y=l.Top;if(input.Vertical>0&&Mathf.Abs(y-l.Bottom)<2)y=l.Bottom;
                    var p=new Vector2(l.X,y);if(Allowed(p)){Player=p;VelocityY=0;Climbing=true;Grounded=y==l.Top||y==l.Bottom;}
                }
                _coyote=Grounded?.12f:Mathf.Max(0,_coyote-dt);
                if(_jumpBuffer>0&&(_coyote>0||Climbing)){VelocityY=-530;Climbing=Grounded=false;_jumpBuffer=_coyote=0;}
                if(input.Horizontal!=0)
                {
                    var p=Player+new Vector2(input.Horizontal*175*dt,0);
                    if(Allowed(p))Player=p;else if(ToastTime<.1f)Note("前方是墙体或黑暗。");
                    if(Climbing&&(li<0||Mathf.Abs(Player.x-Ladders[li].X)>24)){Climbing=false;VelocityY=0;}
                }
                if(!Climbing)
                {
                    float prev=Player.y;VelocityY+=1300*dt;float ny=prev+VelocityY*dt,land=float.PositiveInfinity;
                    if(VelocityY>=0)foreach(var f in Floors)if(Player.x+9>f.x&&Player.x-9<f.x+f.z&&prev<=f.y+.1f&&ny>=f.y)land=Mathf.Min(land,f.y);
                    if(!float.IsPositiveInfinity(land)){ny=land;VelocityY=0;Grounded=true;}else Grounded=false;
                    var p=new Vector2(Player.x,ny);if(Allowed(p))Player=p;else if(VelocityY<0)VelocityY=0;else Recover();
                }
                if(Grounded)foreach(var m in Mirrors)if(Mathf.Abs(Player.x-m.X)<65&&Mathf.Abs(Player.y-m.Floor)<3){Safe=Player;break;}
                if(Player.y>2370)Recover();Collect();
            }
            float target=CameraTarget;
            CameraY=Mathf.Lerp(CameraY,target,Mathf.Min(1,dt*6));
            if(Mathf.Abs(CameraY-target)<.01f)CameraY=target;
            UpdateMoon(dt);
        }
    }
}
