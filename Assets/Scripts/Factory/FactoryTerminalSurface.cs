using UnityEngine;
using UnityEngine.UI;

namespace University.Factory
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FactoryTerminalSurface : MaskableGraphic
    {
        public bool Crt=true;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;const int nx=60,ny=44;
            for(int y=0;y<=ny;y++)for(int x=0;x<=nx;x++)
            {
                float u=x/(float)nx,v=y/(float)ny;float px=u*2-1,py=v*2-1;
                // Rounded glass face, with the same dark radial phosphor falloff as the HTML sheet.
                float radius=Crt?27:0;float lx=Mathf.Lerp(r.xMin,r.xMax,u),ly=Mathf.Lerp(r.yMin,r.yMax,v);
                float edgeY=Mathf.Abs(py)*(r.height*.5f),edgeX=Mathf.Abs(px)*(r.width*.5f);
                if(radius>0&&edgeX>r.width*.5f-radius&&edgeY>r.height*.5f-radius)
                {var corner=new Vector2(Mathf.Sign(px)*(r.width*.5f-radius)+r.center.x,Mathf.Sign(py)*(r.height*.5f-radius)+r.center.y);var delta=new Vector2(lx,ly)-corner;if(delta.magnitude>radius){delta=delta.normalized*radius;lx=corner.x+delta.x;ly=corner.y+delta.y;}}
                float gx=(u-.5f)/.70710678f,gy=((1-v)-.42f)/.82024387f;
                float d=Mathf.Sqrt(gx*gx+gy*gy);
                Color c=!Crt?(Color)new Color32(23,23,30,255):d<.49f?Color.Lerp(new Color32(41,23,30,255),new Color32(24,14,21,255),d/.49f):d<.88f?Color.Lerp(new Color32(24,14,21,255),new Color32(8,7,12,255),(d-.49f)/.39f):Color.Lerp(new Color32(8,7,12,255),new Color32(5,5,9,255),(d-.88f)/.12f);
                vh.AddVert(new Vector3(lx,ly),c,Vector2.zero);
            }
            for(int y=0;y<ny;y++)for(int x=0;x<nx;x++){int a=y*(nx+1)+x;vh.AddTriangle(a,a+nx+1,a+1);vh.AddTriangle(a+1,a+nx+1,a+nx+2);}
            if(Crt)
            {
                const int count=96;int start=vh.currentVertCount;float radius=27;
                for(int i=0;i<count;i++)
                {
                    int corner=i/24;float angle=(-90+corner*90+(i%24)/23f*90)*Mathf.Deg2Rad;
                    var center=new Vector2(corner<2?r.xMax-radius:r.xMin+radius,corner==0||corner==3?r.yMin+radius:r.yMax-radius);
                    var direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                    vh.AddVert(center+direction*radius,new Color32(182,59,81,255),Vector2.zero);
                    vh.AddVert(center+direction*(radius-1),new Color32(182,59,81,255),Vector2.zero);
                }
                for(int i=0;i<count;i++){int a=start+i*2,b=start+(i+1)%count*2;vh.AddTriangle(a,b,a+1);vh.AddTriangle(a+1,b,b+1);}
            }
        }
        bool _wasCrt;
        void Update(){if(_wasCrt!=Crt){_wasCrt=Crt;SetVerticesDirty();}}
    }
    // Warp vertices, not Transform hit regions: controls retain their original layout and stable input targets.
    public sealed class FactoryTerminalCurve : BaseMeshEffect
    {
        public RectTransform Sheet;
        public RectTransform Group;
        public bool Warp=true;
        bool _previous;
        protected override void OnEnable(){base.OnEnable();if(graphic)graphic.SetVerticesDirty();}
        void Update(){if(_previous!=Warp){_previous=Warp;if(graphic)graphic.SetVerticesDirty();}}
        public Vector2 UnwarpScreen(Vector2 screen)
        {
            if(!Warp||!Sheet)return screen;
            var group=Group?Group:(RectTransform)transform;var r=Sheet.rect;
            var center=Sheet.InverseTransformPoint(group.TransformPoint(group.rect.center));
            float x=(center.x-r.center.x)/(r.width*.5f),y=(center.y-r.center.y)/(r.height*.5f),rr=x*x+y*y;
            var offset=new Vector3(-x*rr*.025f*r.width*.5f,-y*rr*.025f*r.height*.5f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Sheet,screen,null,out var p);
            var local=center+((Vector3)p-center-offset)/(1-.025f*rr*.35f);
            return RectTransformUtility.WorldToScreenPoint(null,Sheet.TransformPoint(local));
        }
        public override void ModifyMesh(VertexHelper vh)
        {
            if(!IsActive()||!Warp||!Sheet)return;UIVertex v=default;var r=Sheet.rect;var matrix=Sheet.worldToLocalMatrix*transform.localToWorldMatrix;var inverse=transform.worldToLocalMatrix*Sheet.localToWorldMatrix;
            var rect=Group?Group:(RectTransform)transform;var center=Sheet.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
            float x=(center.x-r.center.x)/(r.width*.5f),y=(center.y-r.center.y)/(r.height*.5f);float rr=x*x+y*y;
            var offset=new Vector3(-x*rr*.025f*r.width*.5f,-y*rr*.025f*r.height*.5f);float scale=1-.025f*rr*.35f;
            for(int i=0;i<vh.currentVertCount;i++)
            {
                vh.PopulateUIVertex(ref v,i);var p=matrix.MultiplyPoint3x4(v.position);p=center+(p-center)*scale+offset;v.position=inverse.MultiplyPoint3x4(p);vh.SetUIVertex(v,i);
            }
        }
    }
}
