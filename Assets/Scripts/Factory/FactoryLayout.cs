using System;
using System.Collections.Generic;
using UnityEngine;

namespace University.Factory
{
    // Approved v9: logical route lengths intentionally differ from their display-space mapping.
    public static class FactoryLayout
    {
        public const float Width=2000, Height=1400;
        public static readonly string[] Areas={"进料与扫描","分流与组合","订单交付","运输调度"};
        public static readonly string[] MachineNames={"玻璃供料机","金属供料机","扫描器","分拣机","组合机","运输机","验收机"};
        public static readonly int[] MachineArea={0,0,0,1,1,3,2};
        public static readonly int[][] AreaMachines={new[]{0,1,2},new[]{3,4},new[]{6},new[]{5}};
        public static readonly Vector2[] Terminals={new Vector2(815,515),new Vector2(1185,515),new Vector2(815,885),new Vector2(1185,885)};
        public static readonly Vector2 Breaker=new Vector2(1000,700), Start=new Vector2(1000,830);
        public static readonly Vector2[][] Routes={
            new[]{new Vector2(140,205),new Vector2(360,205),new Vector2(360,270),new Vector2(470,270),new Vector2(700,270)},
            new[]{new Vector2(140,335),new Vector2(360,335),new Vector2(360,270),new Vector2(470,270),new Vector2(700,270)},
            new[]{new Vector2(700,270),new Vector2(760,270),new Vector2(760,185),new Vector2(895,185)},
            new[]{new Vector2(700,270),new Vector2(760,270),new Vector2(760,365),new Vector2(895,365)},
            new[]{new Vector2(1110,275),new Vector2(1280,275)},
            new[]{new Vector2(1280,275),new Vector2(1490,275),new Vector2(1490,700),new Vector2(1310,700),new Vector2(1310,790),new Vector2(1000,790)}
        };
        static readonly Vector2[] Original={new Vector2(140,205),new Vector2(360,205),new Vector2(360,270),new Vector2(470,270),new Vector2(700,270),new Vector2(140,335),new Vector2(360,335),new Vector2(760,270),new Vector2(760,185),new Vector2(895,185),new Vector2(760,365),new Vector2(895,365),new Vector2(1110,275),new Vector2(1280,275),new Vector2(1490,275),new Vector2(1490,700),new Vector2(1310,700),new Vector2(1310,790),new Vector2(1000,790)};
        static readonly Vector2[] Display={new Vector2(140,210),new Vector2(325,210),new Vector2(325,335),new Vector2(475,335),new Vector2(790,335),new Vector2(140,460),new Vector2(325,460),new Vector2(875,335),new Vector2(875,210),new Vector2(1010,210),new Vector2(875,460),new Vector2(1010,460),new Vector2(1190,335),new Vector2(1190,755),new Vector2(1300,755),new Vector2(1300,1090),new Vector2(1040,1090),new Vector2(1040,1210),new Vector2(410,1210)};
        public sealed class Belt { public int Route,Segment,Area; public Vector2 A,B; public string Name; }
        public static readonly List<Belt> Belts=new List<Belt>();
        public static readonly int[][] BeltIds=new int[6][];
        public static readonly float[] Lengths=new float[6];
        public static readonly Rect[] Machines=new Rect[8];
        static FactoryLayout()
        {
            var raw=new[]{new Rect(75,157,130,106),new Rect(75,407,130,106),new Rect(420,278,110,114),new Rect(950,158,120,104),new Rect(950,408,120,104),new Rect(1120,278,140,114),new Rect(350,1155,120,110),new Rect(145,965,100,100)};
            for(int i=0;i<raw.Length;i++){var r=raw[i];r.x=r.center.x*Width/1400-r.width*.5f;Machines[i]=r;}
            for(int r=0;r<6;r++)
            {
                var path=Routes[r];BeltIds[r]=new int[path.Length-1];
                for(int s=0;s<path.Length-1;s++)
                {
                    Lengths[r]+=Vector2.Distance(path[s],path[s+1]);int found=-1;
                    for(int i=0;i<Belts.Count;i++){var b=Belts[i];if((b.A==path[s]&&b.B==path[s+1])||(b.B==path[s]&&b.A==path[s+1])){found=i;break;}}
                    if(found<0){found=Belts.Count;int area=r<2?0:r<4?1:3;Belts.Add(new Belt{Route=r,Segment=s,Area=area,A=path[s],B=path[s+1],Name=(area==0?"进料带":area==1?"分流带":"运输带")+" · "+(found+1).ToString("00")});}
                    BeltIds[r][s]=found;
                }
            }
        }
        public static Vector2 Visual(Vector2 p){for(int i=0;i<Original.Length;i++)if(Original[i]==p)return new Vector2(Display[i].x*Width/1400,Display[i].y);throw new ArgumentException("Unknown route node");}
        public static Vector2 Point(int route,float distance,bool visual=false)
        {
            var path=Routes[route];for(int i=1;i<path.Length;i++){float len=Vector2.Distance(path[i-1],path[i]);if(distance<=len||i==path.Length-1){float t=Mathf.Clamp01(distance/len);return Vector2.Lerp(visual?Visual(path[i-1]):path[i-1],visual?Visual(path[i]):path[i],t);}distance-=len;}return path[path.Length-1];
        }
        public static float Along(int route,Vector2 p)
        {
            var path=Routes[route];float offset=0,result=0,error=float.PositiveInfinity;
            for(int i=1;i<path.Length;i++){var a=path[i-1];var v=path[i]-a;float len=v.magnitude,t=Mathf.Clamp01(Vector2.Dot(p-a,v)/v.sqrMagnitude);float d=Vector2.Distance(p,a+v*t);if(d<error){error=d;result=offset+t*len;}offset+=len;}return error<3?result:-1;
        }
        public static int BeltAt(int route,float distance){var p=Routes[route];for(int i=1;i<p.Length;i++){float n=Vector2.Distance(p[i-1],p[i]);if(distance<=n||i==p.Length-1)return BeltIds[route][i-1];distance-=n;}return -1;}
        public static float SegmentDistance(Vector2 p,Vector2 a,Vector2 b){var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude));}
        public static bool CanStand(Vector2 p){if(p.x<35||p.x>1965||p.y<40||p.y>1365)return false;foreach(var r in Machines)if(p.x>r.x-15&&p.x<r.xMax+15&&p.y>r.y-15&&p.y<r.yMax+15)return false;return true;}
        public static int Region(Vector2 p)=>(p.x>=1000?1:0)+(p.y>=700?2:0);
    }
}
