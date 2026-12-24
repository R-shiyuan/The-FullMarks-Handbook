using System;
using UnityEngine;
using UnityEngine.UI;

namespace University.Factory
{
    // Native vector scenery. Inverse radial mapping matches ScreenToWorld for interaction.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FactoryGraphic : MaskableGraphic
    {
        [NonSerialized] public FactorySession Session;
        [NonSerialized] public FactorySkin Skin;
        public override Texture mainTexture=>Skin&&Skin.Atlas?Skin.Atlas:base.mainTexture;
        public int MeshBuildCount {get;private set;}
        public float Zoom {get;private set;}
        Vector2 _center,_size;Rect _rect;float _lastTime=-1;int _revision=-1;
        Vector2 _lastPlayer,_lastCamera;bool _overview,_crt;float _lastZoom,_feedbackClock;int _uiRevision=-1;
        public void Refresh(float dt)
        {
            if(Session==null)return;var r=rectTransform.rect;float target=Mathf.Min(r.width/(Session.Overview?2040:1080),r.height/(Session.Overview?1440:790));
            Zoom=Zoom<=0?target:Mathf.Lerp(Zoom,target,1-Mathf.Exp(-dt*8));
            bool pulse=Session.Started&&!Session.Model.Power;
            if(pulse)_feedbackClock+=Mathf.Max(0,dt);
            if(pulse||_uiRevision!=Session.UiRevision||_size!=r.size||_lastPlayer!=Session.Player||_lastCamera!=Session.Camera||_lastTime!=Session.Model.Time||_revision!=Session.Model.Revision||_overview!=Session.Overview||_crt!=Session.Crt||Mathf.Abs(_lastZoom-Zoom)>.00001f)
            {SetVerticesDirty();_uiRevision=Session.UiRevision;_size=r.size;_lastPlayer=Session.Player;_lastCamera=Session.Camera;_lastTime=Session.Model.Time;_revision=Session.Model.Revision;_overview=Session.Overview;_crt=Session.Crt;_lastZoom=Zoom;}
        }
        public Vector2 LocalFromWorld(Vector2 world)
        {
            var r=rectTransform.rect;Vector2 p=(world-Session.Camera)*Zoom;var half=r.size*.5f;
            if(Session.Crt&&half.x>0&&half.y>0){var q=new Vector2(p.x/half.x,p.y/half.y);var z=q;for(int i=0;i<6;i++)z=q*((1+.92f*.032f)/(1+.032f*z.sqrMagnitude));p=new Vector2(z.x*half.x,z.y*half.y);}
            return new Vector2(r.center.x+p.x,r.center.y-p.y);
        }
        public Vector2 ScreenToWorld(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,screen,null,out var p);var r=rectTransform.rect;var q=new Vector2((p.x-r.center.x)/(r.width*.5f),-(p.y-r.center.y)/(r.height*.5f));
            if(Session.Crt)q*= (1+.032f*q.sqrMagnitude)/(1+.92f*.032f);
            return Session.Camera+new Vector2(q.x*r.width*.5f,q.y*r.height*.5f)/Mathf.Max(.001f,Zoom);
        }
        Vector2 SolidUV=>Skin?Skin.White.center:Vector2.zero;
        void Quad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {int n=vh.currentVertCount;vh.AddVert(LocalFromWorld(a),color,SolidUV);vh.AddVert(LocalFromWorld(b),color,SolidUV);vh.AddVert(LocalFromWorld(c),color,SolidUV);vh.AddVert(LocalFromWorld(d),color,SolidUV);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}
        void Box(VertexHelper vh,float x,float y,float w,float h,Color c)
        {Quad(vh,new Vector2(x,y),new Vector2(x,y+h),new Vector2(x+w,y+h),new Vector2(x+w,y),c);}
        void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,Color color)
        {var v=b-a;var normal=new Vector2(-v.y,v.x).normalized*width*.5f;int steps=Mathf.Max(1,Mathf.CeilToInt(v.magnitude/80));for(int i=0;i<steps;i++){var p=a+v*(i/(float)steps);var q=a+v*((i+1)/(float)steps);Quad(vh,p-normal,p+normal,q+normal,q-normal,color);}}
        void Ring(VertexHelper vh,Vector2 p,float radius,float width,Color c)
        {for(int i=0;i<32;i++){float a=i*Mathf.PI/16,b=(i+1)*Mathf.PI/16;Line(vh,p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,p+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*radius,width,c);}}
        void Disc(VertexHelper vh,Vector2 p,float radius,Color color)
        {int n=vh.currentVertCount;vh.AddVert(LocalFromWorld(p),color,SolidUV);for(int i=0;i<=20;i++){float a=i*Mathf.PI/10;vh.AddVert(LocalFromWorld(p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius),color,SolidUV);}for(int i=0;i<20;i++)vh.AddTriangle(n,n+i+1,n+i+2);}
        void Corners(VertexHelper vh,Vector2 center,float w,float h,float length)
        {
            for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)
            {
                var p=center+new Vector2(x*w*.5f,y*h*.5f);
                Line(vh,p,p-new Vector2(x*length,0),2,Red);
                Line(vh,p,p-new Vector2(0,y*length),2,Red);
            }
        }
        void Picture(VertexHelper vh,Rect world,Rect uv,int columns=1,int rows=1)
        {
            for(int y=0;y<rows;y++)for(int x=0;x<columns;x++)
            {
                float x0=x/(float)columns,x1=(x+1f)/columns,y0=y/(float)rows,y1=(y+1f)/rows;
                int n=vh.currentVertCount;
                vh.AddVert(LocalFromWorld(new Vector2(world.x+world.width*x0,world.y+world.height*y0)),Color.white,new Vector2(uv.x+uv.width*x0,uv.yMax-uv.height*y0));
                vh.AddVert(LocalFromWorld(new Vector2(world.x+world.width*x0,world.y+world.height*y1)),Color.white,new Vector2(uv.x+uv.width*x0,uv.yMax-uv.height*y1));
                vh.AddVert(LocalFromWorld(new Vector2(world.x+world.width*x1,world.y+world.height*y1)),Color.white,new Vector2(uv.x+uv.width*x1,uv.yMax-uv.height*y1));
                vh.AddVert(LocalFromWorld(new Vector2(world.x+world.width*x1,world.y+world.height*y0)),Color.white,new Vector2(uv.x+uv.width*x1,uv.yMax-uv.height*y0));
                vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
        }
        static readonly Rect[] DeviceCrops={new Rect(115,135,175,175),new Rect(115,385,175,175),new Rect(610,260,145,180),new Rect(1075,270,155,165),new Rect(1355,125,175,170),new Rect(1355,375,175,170),new Rect(1610,260,185,185),new Rect(1795,830,135,150),new Rect(505,1135,170,175),new Rect(210,945,140,160)};
        void DrawPrototype(VertexHelper vh)
        {
            var s=Session;var m=s.Model;Picture(vh,new Rect(0,0,2000,1400),Skin.Floors[s.PlayerRegion],30,22);
            var near=s.Nearby();
            for(int i=0;i<FactoryLayout.Belts.Count;i++)
            {
                var belt=FactoryLayout.Belts[i];var a=FactoryLayout.Visual(belt.A);var b=FactoryLayout.Visual(belt.B);var v=b-a;float len=v.magnitude;var d=v/len;var normal=new Vector2(-d.y,d.x);float half=38f/6;
                float offset=m.Time*26%15;
                for(float x=-20+offset;x<len+20;x+=15)
                {
                    float p=Mathf.Clamp(x,0,len),q=Mathf.Clamp(x+5,0,len),r=Mathf.Clamp(x+5-half*2,0,len),t=Mathf.Clamp(x-half*2,0,len);
                    Quad(vh,a+d*p-normal*half,a+d*t+normal*half,a+d*r+normal*half,a+d*q-normal*half,Steel);
                }
                for(float x=9;x<len-9;x+=44)Line(vh,a+d*x-normal*(half+8),a+d*Mathf.Min(x+32,len-9)-normal*(half+8),.9f,m.Power?Red:new Color32(164,109,118,255));
                for(float x=35;x<len-15;x+=90){var p=a+d*x-normal*(half+8);Line(vh,p-d*5-normal*3,p,1.4f,Red);Line(vh,p,p-d*5+normal*3,1.4f,Red);}
                if(near.HasValue&&near.Value.Kind==3&&near.Value.Index==i)Line(vh,a,b,1.8f,Red);
            }
            for(int i=0;i<DeviceCrops.Length;i++)Picture(vh,DeviceCrops[i],Skin.Devices[i],3,3);
            Vector2[] status={new Vector2(135,290),new Vector2(135,540),new Vector2(624.6f,414),new Vector2(1088.6f,406),new Vector2(1642,413),new Vector2(1812.14f,949),new Vector2(529.7f,1286)};
            for(int i=0;i<7;i++){var p=status[i];Color c=!m.Power||!m.Machines[i]?new Color32(139,146,157,255):m.Waits[i]!=null?new Color32(183,134,57,255):new Color32(80,132,106,255);Box(vh,p.x-4,p.y-7,8,8,c);}
            var gate=FactoryLayout.Visual(new Vector2(700,270));float angle=m.LastGate==1?.55f:-.55f;Line(vh,gate,gate+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*28,8,Red);
            if(m.Power&&m.Machines[2]){var center=FactoryLayout.Machines[2].center;float off=Mathf.Sin(m.Time*3)*20;Line(vh,center+new Vector2(off,-34),center+new Vector2(off,34),2,Red);}
            var assembler=FactoryLayout.Machines[5].center;var parts=m.CurrentWork?.Parts;
            if(parts!=null)for(int i=0;i<Mathf.Min(parts.Count,6);i++){var p=assembler+new Vector2(13+i%3*14,i/3*14);Picture(vh,new Rect(p.x-6,p.y-6,12,12),parts[i].Type==0?Skin.Glass:Skin.Metal);}
            if(m.Assembly!=null)Box(vh,assembler.x-58,assembler.y+49,116*(1-m.AssemblyRemaining/1.2f),4,Red);
            var rejects=FactoryLayout.Machines[7].center;for(int i=0;i<Mathf.Min(m.Rejects.Count,9);i++)Box(vh,rejects.x-32+i%3*23,rejects.y-32+i/3*23,18,18,new Color32(175,139,145,255));
            Ring(vh,new Vector2(1110*2000f/1400,970),67,1,new Color32(104,116,132,136));
            for(int b=0;b<2;b++){var center=FactoryLayout.Machines[3+b].center;var bin=m.Bins[b];for(int j=0;j<bin.Count;j++){var p=center+new Vector2(-42+j%5*21,-21+j/5*31);Picture(vh,new Rect(p.x-10,p.y-10,20,20),bin[j].Type==0?Skin.Glass:Skin.Metal);}}
            for(int i=0;i<4;i++)
            {
                var p=FactoryLayout.Terminals[i];bool close=Vector2.Distance(s.Player,p)<140;
                if(close)Disc(vh,p,78,new Color32(185,0,23,12));
                Picture(vh,new Rect(p.x-82,p.y-86,164,180),Skin.Terminals[i],4,4);
                if(close)Ring(vh,p,78,2,new Color32(185,0,23,255));
                if(near.HasValue&&near.Value.Kind==1&&near.Value.Index==i)Corners(vh,p,68,56,13);
            }
            Picture(vh,new Rect(900,600,200,210),Skin.Breakers[m.Power?1:0],5,5);
            if(!m.Power&&s.Started)Ring(vh,FactoryLayout.Breaker,94+4*Mathf.Sin(_feedbackClock*2),1.5f,new Color32(185,0,23,96));
            if(near.HasValue&&near.Value.Kind==0)Corners(vh,FactoryLayout.Breaker,64,58,12);
            foreach(var e in m.Entities){var p=FactoryLayout.Point(e.Route,e.Distance,true);if(e.Box){if(e.Shaking)p.x+=Mathf.Sin(m.Time*55)*2;Box(vh,p.x-21,p.y-16,42,32,new Color32(181,173,155,255));Box(vh,p.x-17,p.y-12,34,24,new Color32(215,208,189,255));Box(vh,p.x-5,p.y-15,10,30,new Color32(233,227,211,255));}else Picture(vh,new Rect(p.x-16,p.y-16,32,32),e.Type==0?Skin.Glass:Skin.Metal);if(e.Id==s.Selected)Ring(vh,p,29,1.6f,Red);}
            var player=s.Player;Disc(vh,player+new Vector2(3,5),14,new Color32(34,44,59,48));Box(vh,player.x-9,player.y-7,18,18,Dark);Box(vh,player.x-12,player.y-6,4,12,Steel);Box(vh,player.x+8,player.y-6,4,12,Steel);Box(vh,player.x-7,player.y+10,5,7,Dark);Box(vh,player.x+2,player.y+10,5,7,Dark);Disc(vh,player+new Vector2(0,-7),7,new Color32(209,210,206,255));Box(vh,player.x-6,player.y,12,3,Red);Ring(vh,player,s.Overview?35:22,1.15f,Red);
        }
        static readonly Color Red=new Color32(190,0,24,255),Steel=new Color32(105,119,135,255),Dark=new Color32(39,49,61,255),Paper=new Color32(239,242,246,255);
        void Shell(VertexHelper vh,Rect r)
        {Box(vh,r.x+6,r.y+8,r.width,r.height,new Color32(35,45,57,38));Box(vh,r.x,r.y,r.width,r.height,Steel);Box(vh,r.x+2,r.y+2,r.width-4,r.height-4,new Color32(206,215,224,255));Box(vh,r.x+5,r.y+5,r.width-10,3,Color.white);for(int i=0;i<4;i++)Box(vh,r.x+8,r.yMax-22+i*4,r.width*.3f,1,Steel);}
        void Cargo(VertexHelper vh,Vector2 p,int type,float s)
        {Box(vh,p.x-s,p.y-s,s*2,s*2,type==0?new Color32(115,155,177,255):new Color32(143,132,110,255));Box(vh,p.x-s+2,p.y-s+2,s*2-4,s*2-4,type==0?new Color32(188,220,231,255):new Color32(218,210,187,255));Line(vh,p+new Vector2(-s+3,-s+3),p+new Vector2(-s+3,s-3),2,Color.white);if(type==1)Line(vh,p+new Vector2(-s+4,0),p+new Vector2(s-4,0),2,Steel);}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(Session==null||Zoom<=0)return;MeshBuildCount++;var s=Session;var m=s.Model;_rect=rectTransform.rect;
            if(Skin){DrawPrototype(vh);return;}
            Box(vh,0,0,2000,1400,new Color32(242,243,246,255));
            for(int x=0;x<=2000;x+=30)Line(vh,new Vector2(x,0),new Vector2(x,1400),x%150==0?1:.5f,new Color32(130,143,158,(byte)(x%150==0?55:23)));
            for(int y=0;y<=1400;y+=30)Line(vh,new Vector2(0,y),new Vector2(2000,y),y%150==0?1:.5f,new Color32(130,143,158,(byte)(y%150==0?55:23)));
            for(int r=0;r<4;r++){float x=r%2*1000+24,y=r/2*700+26;var c=r==s.PlayerRegion?Red:Steel;
                Line(vh,new Vector2(x,y),new Vector2(x+952,y),1,c);Line(vh,new Vector2(x,y),new Vector2(x,y+648),1,c);Line(vh,new Vector2(x+952,y),new Vector2(x+952,y+648),1,c);Line(vh,new Vector2(x,y+648),new Vector2(x+952,y+648),1,c);
                for(int j=0;j<10;j++)Box(vh,x+20+j*85,y+10,56,9,new Color32(170,181,194,100));}
            Box(vh,980,0,40,1400,new Color32(250,251,252,110));Box(vh,0,680,2000,40,new Color32(250,251,252,110));Ring(vh,FactoryLayout.Breaker,283,1,Steel);Ring(vh,FactoryLayout.Breaker,262,1,new Color32(160,35,59,100));
            var near=s.Nearby();
            for(int i=0;i<FactoryLayout.Belts.Count;i++)
            {var belt=FactoryLayout.Belts[i];var a=FactoryLayout.Visual(belt.A);var b=FactoryLayout.Visual(belt.B);var v=b-a;float len=v.magnitude;var d=v.normalized;
                Line(vh,a,b,15,new Color32(205,212,221,255));Line(vh,a,b,2,new Color32(152,165,180,255));
                // Original v9 stripe motion uses simulation time, with transport paused locally.
                float off=m.Time*26%15;bool moving=m.Power&&(belt.Route!=5||m.Machines[5])&&!s.Paused&&s.Panel==FactoryPanel.None;
                for(float n=off;n<len;n+=22){var p=a+d*n;var normal=new Vector2(-d.y,d.x);Line(vh,p-normal*5,p+normal*5+d*3,2,Steel);}
                Line(vh,a+new Vector2(-d.y,d.x)*-15,b+new Vector2(-d.y,d.x)*-15,.8f,Red);
                if(moving){float n=m.Time*40%len;Line(vh,a+d*Mathf.Max(0,n-18),a+d*n,3,Red);}
                if(near.HasValue&&near.Value.Kind==3&&near.Value.Index==i)Line(vh,a,b,2,Red);
            }
            for(int i=0;i<8;i++)
            {var r=FactoryLayout.Machines[i];Shell(vh,r);int key=i<3?i:i==5?4:i==6?6:-1;
                if(key>=0){Color col=!m.Power||!m.Machines[key]?Steel:m.Waits[key]!=null?(Color)new Color32(190,137,47,255):new Color32(80,132,106,255);Box(vh,r.x,r.yMax+8,8,8,col);}
                if(i<2){Box(vh,r.x+8,r.y+8,r.width-16,r.height-20,Dark);for(int j=0;j<8;j++)Cargo(vh,new Vector2(r.x+22+j%4*29,r.y+22+j/4*35),i,8);}
                else if(i==2){Box(vh,r.x+8,r.y+20,r.width-16,r.height-40,Dark);if(m.Power&&m.Machines[2])Line(vh,new Vector2(r.center.x+Mathf.Sin(m.Time*3)*20,r.y+18),new Vector2(r.center.x+Mathf.Sin(m.Time*3)*20,r.yMax-18),3,Red);}
                else if(i==3||i==4){var bin=m.Bins[i-3];for(int j=0;j<10;j++){var p=r.center+new Vector2(-42+j%5*21,-21+j/5*31);Box(vh,p.x-9,p.y-12,18,24,Steel);if(j<bin.Count)Cargo(vh,p,bin[j].Type,8);}Box(vh,r.x-7,r.y-9,27,23,Red);}
                else if(i==5){Box(vh,r.center.x+3,r.center.y-10,49,45,new Color32(209,199,181,255));var work=m.CurrentWork?.Parts;if(work!=null)for(int j=0;j<work.Count;j++)Cargo(vh,r.center+new Vector2(13+j%3*14,j/3*14),work[j].Type,5);Line(vh,r.center+new Vector2(-33,-24),r.center+new Vector2(18,1),12,Dark);if(m.Assembly!=null)Box(vh,r.x,r.yMax+3,r.width*(1-m.AssemblyRemaining/1.2f),4,Red);}
                else if(i==6){Ring(vh,r.center,25,1,Steel);Line(vh,r.center-Vector2.one*20,r.center+Vector2.one*20,1,Red);}
                else for(int j=0;j<Mathf.Min(m.Rejects.Count,9);j++)Box(vh,r.x+8+j%3*25,r.y+8+j/3*25,20,20,new Color32(175,139,145,255));
            }
            var sorter=FactoryLayout.Visual(new Vector2(700,270));Disc(vh,sorter,35,Steel);Disc(vh,sorter,25,Dark);Ring(vh,sorter,42,1,Steel);Line(vh,sorter,sorter+new Vector2(24,m.LastGate==1?15:-15),7,Red);
            var transport=new Vector2(1300*2000f/1400,885);for(int i=0;i<4;i++)Box(vh,transport.x-30,transport.y-31+i*17,60,12,Steel);
            for(int i=0;i<4;i++){var p=FactoryLayout.Terminals[i];Ring(vh,p,78,1,Red);Box(vh,p.x-58,p.y-49,116,87,Dark);Box(vh,p.x-50,p.y-38,100,52,new Color32(12,18,25,255));for(int j=0;j<9;j++)Box(vh,p.x-45+j*10,p.y+23,7,6,Paper);Box(vh,p.x-64,p.y+51,128,24,Red);}
            var power=FactoryLayout.Breaker;Disc(vh,power,90,Paper);Ring(vh,power,81,1,Red);Disc(vh,power,57,Dark);Ring(vh,power,30,5,m.Power?new Color32(142,213,174,255):new Color32(255,74,96,255));Line(vh,power+new Vector2(0,-35),power,6,m.Power?Color.green:Red);
            foreach(var e in m.Entities){var p=FactoryLayout.Point(e.Route,e.Distance,true);if(e.Box){if(e.Shaking)p.x+=Mathf.Sin(m.Time*55)*2;Box(vh,p.x-21,p.y-16,42,32,new Color32(181,173,155,255));Box(vh,p.x-5,p.y-15,10,30,new Color32(233,227,211,255));if(e.Shaking)Ring(vh,p,28,1,Red);}else Cargo(vh,p,e.Type,13);if(e.Id==s.Selected)Ring(vh,p,29,2,Red);}
            var player=s.Player;Disc(vh,player+new Vector2(3,5),14,new Color32(34,44,59,48));Box(vh,player.x-9,player.y-7,18,23,Dark);Disc(vh,player+new Vector2(0,-7),7,new Color32(209,210,206,255));Box(vh,player.x-6,player.y,12,3,Red);Ring(vh,player,s.Overview?35:22,1,Red);Line(vh,player+s.Facing*26,player+s.Facing*36,3,Red);
        }
    }
}
