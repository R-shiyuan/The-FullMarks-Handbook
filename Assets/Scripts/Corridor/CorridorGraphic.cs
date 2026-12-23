using UnityEngine;
using UnityEngine.UI;

namespace University.Corridor
{
    // Procedural placeholder art. Geometry stays in v11 coordinates; HUD never affects simulation.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CorridorGraphic : MaskableGraphic
    {
        [System.NonSerialized] public CorridorModel Model;
        [System.NonSerialized] public bool ActorOnly;
        public int MeshBuildCount { get; private set; }
        const int Cell=16, Cols=65, Rows=152;
        readonly byte[] _light=new byte[Cols*Rows];
        readonly int[] _rowRevision=new int[Rows];
        CorridorModel _cachedModel;
        int _editing=-2,_stars=-1;
        public long FogCellEvaluations { get; private set; }
        float _camera=float.NaN,_height,_moon=-1;
        Vector2 _player=new Vector2(float.NaN,0),_size;
        bool _climbing;
        Rect _rect;
        float _scale;
        static readonly Unity.Profiling.ProfilerMarker MeshMarker=new Unity.Profiling.ProfilerMarker("Corridor.Mesh");
        static readonly Unity.Profiling.ProfilerMarker FogMarker=new Unity.Profiling.ProfilerMarker("Corridor.Fog");
        static readonly Color Ink=new Color32(3,7,12,255);
        static readonly Color Wall=new Color32(16,28,38,255);
        static readonly Color Steel=new Color32(97,127,134,255);
        public void Refresh(float dt)
        {
            if(Model==null)return;
            bool modelChanged=!ReferenceEquals(_cachedModel,Model);
            if(modelChanged)
            {
                _cachedModel=Model;
                for(int y=0;y<Rows;y++)_rowRevision[y]=-1;
            }
            var size=rectTransform.rect.size;
            bool viewChanged=modelChanged||_camera!=Model.CameraY||_height!=Model.CameraHeight||_size!=size;
            bool changed=viewChanged;
            if(ActorOnly)
            {
                changed|=_player!=Model.Player||_climbing!=Model.Climbing;
                _player=Model.Player;_climbing=Model.Climbing;
            }
            else
            {
                int first=Mathf.Max(0,Mathf.FloorToInt(Model.CameraY/Cell)-1);
                int last=Mathf.Min(Rows,Mathf.CeilToInt((Model.CameraY+Model.CameraHeight)/Cell)+1);
                using(FogMarker.Auto())
                for(int y=first;y<last;y++)
                {
                    // Camera motion does not change illumination. Retain every computed row
                    // until the light revision changes, including rows revisited on landing.
                    if(_rowRevision[y]==Model.LightRevision)continue;
                    for(int x=0;x<Cols;x++)
                    {
                        var p=new Vector2(x*Cell+Cell/2,y*Cell+Cell/2);
                        _light[y*Cols+x]=(byte)(!CorridorModel.Inside(p)?0:
                            CorridorModel.StableAt(p)||Model.BeamAt(p)?1:
                            Model.MoonAlpha>0&&CorridorModel.MoonRegion(p)?2:0);
                    }
                    FogCellEvaluations+=Cols;
                    _rowRevision[y]=Model.LightRevision;changed=true;
                }
                changed|=_editing!=Model.Editing||_stars!=Model.Stars.Count||_moon!=Model.MoonAlpha;
                _editing=Model.Editing;_stars=Model.Stars.Count;_moon=Model.MoonAlpha;
            }
            _camera=Model.CameraY;_height=Model.CameraHeight;_size=size;
            if(changed)SetVerticesDirty();
        }
        Vector2 Point(float x,float y)=>new Vector2(_rect.xMin+x*_scale,_rect.yMax-(y-Model.CameraY)*_scale);
        void Quad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {
            int n=vh.currentVertCount;vh.AddVert(a,color,Vector2.zero);vh.AddVert(b,color,Vector2.zero);
            vh.AddVert(c,color,Vector2.zero);vh.AddVert(d,color,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
        void Box(VertexHelper vh,float x,float y,float w,float h,Color c)
        {
            if(y+h<Model.CameraY||y>Model.CameraY+Model.CameraHeight)return;
            Quad(vh,Point(x,y),Point(x,y+h),Point(x+w,y+h),Point(x+w,y),c);
        }
        void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,Color c)
        {
            if(Mathf.Max(a.y,b.y)+width<Model.CameraY||Mathf.Min(a.y,b.y)-width>Model.CameraY+Model.CameraHeight)return;
            var v=(b-a).normalized;var n=new Vector2(-v.y,v.x)*width*.5f;
            Quad(vh,Point(a.x-n.x,a.y-n.y),Point(a.x+n.x,a.y+n.y),Point(b.x+n.x,b.y+n.y),Point(b.x-n.x,b.y-n.y),c);
        }
        void Circle(VertexHelper vh,float x,float y,float radius,Color c,int segments=14)
        {
            if(y+radius<Model.CameraY||y-radius>Model.CameraY+Model.CameraHeight)return;
            int start=vh.currentVertCount;vh.AddVert(Point(x,y),c,Vector2.zero);
            for(int i=0;i<=segments;i++){float a=i*Mathf.PI*2/segments;vh.AddVert(Point(x+Mathf.Cos(a)*radius,y+Mathf.Sin(a)*radius),c,Vector2.zero);}
            for(int i=0;i<segments;i++)vh.AddTriangle(start,start+i+1,start+i+2);
        }
        static Color StageLight(float y)
        {
            // Keep the acting floor readable without flattening the whole backdrop.
            byte alpha=(byte)Mathf.Lerp(58,86,Mathf.InverseLerp(765,940,y));
            return new Color32(224,218,202,alpha);
        }
        void StageBeam(VertexHelper vh,CorridorModel.Ray ray)
        {
            var direction=(ray.B-ray.A).normalized;
            var normal=new Vector2(-direction.y,direction.x)*ray.Radius;
            var a=ray.A-normal;var b=ray.A+normal;var c=ray.B+normal;var d=ray.B-normal;
            int start=vh.currentVertCount;
            vh.AddVert(Point(a.x,a.y),StageLight(a.y),Vector2.zero);
            vh.AddVert(Point(b.x,b.y),StageLight(b.y),Vector2.zero);
            vh.AddVert(Point(c.x,c.y),StageLight(c.y),Vector2.zero);
            vh.AddVert(Point(d.x,d.y),StageLight(d.y),Vector2.zero);
            vh.AddTriangle(start,start+1,start+2);vh.AddTriangle(start,start+2,start+3);
            BeamCap(vh,ray.A,-direction,ray.Radius);
            BeamCap(vh,ray.B,direction,ray.Radius);
        }
        void BeamCap(VertexHelper vh,Vector2 center,Vector2 outward,float radius)
        {
            if(center.y+radius<Model.CameraY||center.y-radius>Model.CameraY+Model.CameraHeight)return;
            const int segments=24;
            float startAngle=Mathf.Atan2(outward.y,outward.x)-Mathf.PI*.5f;
            int start=vh.currentVertCount;vh.AddVert(Point(center.x,center.y),StageLight(center.y),Vector2.zero);
            for(int i=0;i<=segments;i++)
            {
                float angle=startAngle+i*Mathf.PI/segments;
                var p=center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
                vh.AddVert(Point(p.x,p.y),StageLight(p.y),Vector2.zero);
            }
            for(int i=0;i<segments;i++)vh.AddTriangle(start,start+i+1,start+i+2);
        }
        void MoonWash(VertexHelper vh)
        {
            if(Model.MoonAlpha<=0)return;
            // Disjoint gradient strips: soft edges, with no layered rectangular hot spot.
            const int strips=12;
            float width=CorridorUpperLayout.MoonWidth/strips;
            Color Tint(float t)=>new Color(.43f,.74f,.91f,Model.MoonAlpha*Mathf.Lerp(.04f,.7f,Mathf.Sin(t*Mathf.PI)));
            for(int i=0;i<strips;i++)
            {
                float left=CorridorUpperLayout.MoonLeft+i*width;
                int start=vh.currentVertCount;
                var a=Tint(i/(float)strips);var b=Tint((i+1)/(float)strips);
                vh.AddVert(Point(left,100),a,Vector2.zero);vh.AddVert(Point(left,960),a,Vector2.zero);
                vh.AddVert(Point(left+width,960),b,Vector2.zero);vh.AddVert(Point(left+width,100),b,Vector2.zero);
                vh.AddTriangle(start,start+1,start+2);vh.AddTriangle(start,start+2,start+3);
            }
        }
        void Surface(VertexHelper vh,CorridorModel.Mirror m,float width,Color c)
        {
            float a=m.Angle*Mathf.Deg2Rad;var v=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*m.Length*.5f;
            Line(vh,new Vector2(m.X,m.Y)-v,new Vector2(m.X,m.Y)+v,width,c);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            using(MeshMarker.Auto())Populate(vh);
        }
        void Populate(VertexHelper vh)
        {
            vh.Clear();if(Model==null)return;
            MeshBuildCount++;_rect=rectTransform.rect;_scale=_rect.width/CorridorModel.Width;
            if(ActorOnly){DrawActor(vh);return;}
            Box(vh,0,Model.CameraY,1040,Model.CameraHeight,Ink);
            foreach(var r in CorridorModel.Rooms)
            {
                Box(vh,r.x,r.y,r.width,r.height,new Color32(28,48,57,255));
                for(float y=Mathf.Ceil(r.y/90)*90;y<r.yMax;y+=90)Box(vh,r.x,y,r.width,1,new Color32(38,61,70,255));
            }
            Box(vh,80,815,125,145,new Color32(100,98,63,150));
            foreach(var ray in Model.Rays)
            {
                if(ray.Radius>CorridorModel.LightRadius)StageBeam(vh,ray);
                else Line(vh,ray.A,ray.B,ray.Radius*2,new Color32(239,206,124,42));
                Line(vh,ray.A,ray.B,3,new Color32(243,217,151,255));
            }
            // Cool moonlight is composited after the warm wash, before solid scenery.
            MoonWash(vh);
            foreach(var w in CorridorModel.Walls)
            {
                Box(vh,w.x-2,w.y-2,w.width+4,w.height+4,Steel);Box(vh,w.x,w.y,w.width,w.height,Wall);
            }
            foreach(var l in CorridorModel.Ladders)
            {
                var c=l.Moon?Color.Lerp(Steel,new Color32(181,215,231,255),Model.MoonAlpha):Steel;
                Box(vh,l.X-17,l.Top,3,l.Bottom-l.Top,c);Box(vh,l.X+14,l.Top,3,l.Bottom-l.Top,c);
                for(float y=l.Top+10;y<l.Bottom;y+=24)
                {
                    Box(vh,l.X-16,y,32,3,c);
                    if(l.Moon)Box(vh,l.X-11,y,22,1,new Color(.87f,.95f,1,Model.MoonAlpha*.8f));
                }
            }
            foreach(var f in CorridorModel.Floors){Box(vh,f.x,f.y,f.z,13,new Color32(76,106,115,255));Box(vh,f.x,f.y,f.z,3,new Color32(164,183,174,255));}
            if(Model.MoonAlpha>0)
            {
                Box(vh,CorridorUpperLayout.MoonX-32,CorridorUpperLayout.FloorY,64,3,new Color(.78f,.9f,.98f,Model.MoonAlpha));
                Box(vh,CorridorUpperLayout.MoonX-24,300,48,3,new Color(.78f,.9f,.98f,Model.MoonAlpha));
            }
            Box(vh,183,1808,10,12,Steel);Box(vh,432,1808,12,12,Steel);
            Box(vh,77,1770,49,50,Wall);Box(vh,94,1751,31,19,Steel);Box(vh,345,1792,42,28,Steel);
            Circle(vh,CorridorModel.Source.x,CorridorModel.Source.y,12,new Color32(243,217,151,255));
            foreach(var p in CorridorModel.Plates)
            {
                Surface(vh,p,8,new Color32(203,212,201,255));
                if(p.Y<1000)
                {
                    float tilt=Mathf.Tan(p.Angle*Mathf.Deg2Rad);
                    Box(vh,p.X-35,p.Y-105,3,105-35*tilt,Steel);
                    Box(vh,p.X+32,p.Y-85,3,85+32*tilt,Steel);
                }
                else{Box(vh,p.X-42,p.Y-30,4,65,Steel);Box(vh,p.X+38,p.Y-30,4,65,Steel);}
            }
            for(int i=0;i<Model.Mirrors.Length;i++)
            {
                var m=Model.Mirrors[i];bool selected=Model.Editing==i;
                if(m.Concealed&&!m.Active)
                {
                    Box(vh,m.X-39,m.Y-46,78,77,new Color32(54,70,76,255));
                    Line(vh,new Vector2(m.X-30,m.Y-32),new Vector2(m.X-10,m.Y+20),2,Steel);
                    Line(vh,new Vector2(m.X+5,m.Y-34),new Vector2(m.X+25,m.Y+22),2,Steel);
                    Line(vh,new Vector2(m.X+11,m.Y-16),new Vector2(m.X+29,m.Y-22),3,new Color32(201,198,155,255));
                }
                else
                {
                    Box(vh,m.X-2,m.Y,4,m.Floor-m.Y-11,Steel);Box(vh,m.X-30,m.Floor-12,60,7,Steel);
                    if(selected)Surface(vh,m,12,new Color32(236,191,102,255));
                    Surface(vh,m,6,m.Active?new Color32(223,237,233,255):new Color32(131,150,158,255));
                }
                if(m.Cart){Circle(vh,m.X-23,m.Floor-3,5,new Color32(199,189,156,255));Circle(vh,m.X+23,m.Floor-3,5,new Color32(199,189,156,255));}
            }
            for(int i=0;i<CorridorModel.StarPositions.Length;i++)if(!Model.Stars.Contains(i))
            {
                var p=CorridorModel.StarPositions[i];var c=new Color32(244,213,141,255);
                Quad(vh,Point(p.x,p.y-10),Point(p.x-5,p.y),Point(p.x,p.y+10),Point(p.x+5,p.y),c);
                Quad(vh,Point(p.x-9,p.y),Point(p.x,p.y+4),Point(p.x+9,p.y),Point(p.x,p.y-4),c);
            }
            Box(vh,102,876,54,64,new Color32(206,213,179,255));Box(vh,106,880,46,60,new Color32(48,74,80,255));
            Circle(vh,144,912,2,new Color32(236,202,135,255));
            if(Model.MoonAlpha>0)
            {
                Circle(vh,CorridorUpperLayout.MoonX+23,160,18,new Color(.84f,.92f,.91f,Model.MoonAlpha));
                Box(vh,CorridorUpperLayout.MoonLeft,114,37,4,Steel);Box(vh,CorridorUpperLayout.MoonLeft+86,114,39,4,Steel);
            }
            // Story props are background set dressing only: no collision or extra light source.
            var window=CorridorUpperLayout.WindowRect;
            Box(vh,window.x-5,window.y-5,window.width+10,window.height+10,Steel);
            Box(vh,window.x,window.y,window.width,window.height,new Color32(5,14,22,255));
            Box(vh,window.x-7,window.yMax,window.width+14,5,Steel);
            Quad(vh,Point(window.x,window.y),Point(window.x-22,window.y+12),Point(window.x-22,window.yMax-7),Point(window.x,window.yMax),new Color32(79,114,126,255));
            Quad(vh,Point(window.xMax,window.y),Point(window.xMax+16,window.y+12),Point(window.xMax+16,window.yMax-7),Point(window.xMax,window.yMax),new Color32(79,114,126,255));
            var poster=CorridorUpperLayout.PosterRect;
            Box(vh,poster.x,poster.y,poster.width,poster.height,new Color32(224,217,181,255));
            Box(vh,poster.x+3,poster.y+3,poster.width-6,7,new Color32(69,99,111,255));
            for(int i=0;i<3;i++)Box(vh,poster.x+4,poster.y+15+i*4,poster.width-8-i*3,1,Steel);
            Line(vh,new Vector2(poster.x+6,poster.yMax),new Vector2(poster.x+2,940),2,Steel);
            Line(vh,new Vector2(poster.xMax-6,poster.yMax),new Vector2(poster.xMax-2,940),2,Steel);
            // Fog uses exactly the same occlusion and illumination tests as movement.
            int first=Mathf.Max(0,Mathf.FloorToInt(Model.CameraY/Cell));int last=Mathf.Min(Rows,Mathf.CeilToInt((Model.CameraY+Model.CameraHeight)/Cell));
            for(int y=first;y<last;y++)
            {
                int x=0;
                while(x<Cols)
                {
                    byte light=_light[y*Cols+x];int start=x++;
                    while(x<Cols&&_light[y*Cols+x]==light)x++;
                    if(light==1)continue;
                    var c=Ink;if(light==2)c.a=1-Model.MoonAlpha;
                    Box(vh,start*Cell,y*Cell,(x-start)*Cell+.15f,Cell+.15f,c);
                }
            }
        }
        void DrawActor(VertexHelper vh)
        {
            // Prototype actor: readable placeholder poses, not a claim of finished jump/climb animation.
            float px=Model.Player.x,py=Model.Player.y;
            Circle(vh,px,py-29,7,new Color32(244,230,200,255));
            Box(vh,px-7,py-22,14,18,new Color32(151,201,188,255));
            Line(vh,new Vector2(px-4,py-4),new Vector2(px-6,py),3,new Color32(228,228,204,255));
            Line(vh,new Vector2(px+4,py-4),new Vector2(px+6,py),3,new Color32(228,228,204,255));
            if(Model.Climbing){Line(vh,new Vector2(px-6,py-20),new Vector2(px-14,py-26),3,Steel);Line(vh,new Vector2(px+6,py-18),new Vector2(px+14,py-12),3,Steel);}
        }
    }
}
