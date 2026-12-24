using UnityEngine;
using UnityEngine.UI;

namespace University.Factory
{
    // Small UI symbols are geometry rather than font glyphs, so embedded subset fonts cannot drop them.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FactorySymbol : MaskableGraphic
    {
        public enum Shape { Chevron, Menu, Power, Check, Pause, Play }
        public Shape Symbol;
        public bool Checked=true;
        void Stroke(VertexHelper vh,Vector2 a,Vector2 b,float width)
        {
            var normal=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;
            int n=vh.currentVertCount;
            vh.AddVert(a-normal,color,Vector2.zero);vh.AddVert(a+normal,color,Vector2.zero);
            vh.AddVert(b+normal,color,Vector2.zero);vh.AddVert(b-normal,color,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;var c=r.center;float w=r.width,h=r.height;
            switch(Symbol)
            {
                case Shape.Chevron:
                    Stroke(vh,c+new Vector2(-w*.3f,h*.12f),c+new Vector2(0,-h*.15f),1.2f);
                    Stroke(vh,c+new Vector2(0,-h*.15f),c+new Vector2(w*.3f,h*.12f),1.2f);break;
                case Shape.Menu:
                    for(int i=-1;i<=1;i++)Stroke(vh,c+new Vector2(-w*.35f,i*h*.25f),c+new Vector2(w*.35f,i*h*.25f),1.3f);break;
                case Shape.Power:
                    float radius=Mathf.Min(w,h)*.35f;
                    for(int i=0;i<30;i++){float a=(40+i*280f/30)*Mathf.Deg2Rad,b=(40+(i+1)*280f/30)*Mathf.Deg2Rad;Stroke(vh,c+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*radius,c+new Vector2(Mathf.Sin(b),Mathf.Cos(b))*radius,1.8f);}
                    Stroke(vh,c+new Vector2(0,h*.45f),c+new Vector2(0,h*.02f),1.8f);break;
                case Shape.Check:
                    var a0=c+new Vector2(-w*.38f,-h*.38f);var a1=c+new Vector2(w*.38f,h*.38f);
                    Stroke(vh,a0,new Vector2(a0.x,a1.y),1);Stroke(vh,new Vector2(a0.x,a1.y),a1,1);
                    Stroke(vh,a1,new Vector2(a1.x,a0.y),1);Stroke(vh,new Vector2(a1.x,a0.y),a0,1);
                    if(Checked){Stroke(vh,c+new Vector2(-w*.25f,0),c+new Vector2(-w*.05f,-h*.22f),1.5f);Stroke(vh,c+new Vector2(-w*.05f,-h*.22f),c+new Vector2(w*.28f,h*.24f),1.5f);}break;
                case Shape.Pause:
                    Stroke(vh,c+new Vector2(-w*.16f,-h*.32f),c+new Vector2(-w*.16f,h*.32f),2);
                    Stroke(vh,c+new Vector2(w*.16f,-h*.32f),c+new Vector2(w*.16f,h*.32f),2);break;
                case Shape.Play:
                    vh.AddVert(c+new Vector2(-w*.25f,-h*.35f),color,Vector2.zero);vh.AddVert(c+new Vector2(-w*.25f,h*.35f),color,Vector2.zero);vh.AddVert(c+new Vector2(w*.35f,0),color,Vector2.zero);vh.AddTriangle(0,1,2);break;
            }
        }
        Shape _last;bool _checked;
        void Update(){if(_last!=Symbol||_checked!=Checked){_last=Symbol;_checked=Checked;SetVerticesDirty();}}
    }
}
