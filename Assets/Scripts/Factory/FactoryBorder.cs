using UnityEngine;
using UnityEngine.UI;

namespace University.Factory
{
    // Real inset strokes rather than an Outline of a filled rectangle.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FactoryBorder : MaskableGraphic
    {
        public float Thickness=1;
        void Quad(VertexHelper vh,float x,float y,float w,float h)
        {
            int n=vh.currentVertCount;
            vh.AddVert(new Vector3(x,y),color,Vector2.zero);vh.AddVert(new Vector3(x,y+h),color,Vector2.zero);
            vh.AddVert(new Vector3(x+w,y+h),color,Vector2.zero);vh.AddVert(new Vector3(x+w,y),color,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
        Matrix4x4 _lastMatrix;float _lastCanvasScale=-1;
        readonly Vector3[] _corners=new Vector3[4];
        void LateUpdate()
        {
            var matrix=rectTransform.localToWorldMatrix;float scale=canvas?canvas.scaleFactor:1;
            if(matrix!=_lastMatrix||!Mathf.Approximately(scale,_lastCanvasScale))
            {_lastMatrix=matrix;_lastCanvasScale=scale;SetVerticesDirty();}
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;if(r.width<=0||r.height<=0)return;
            var camera=canvas&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            rectTransform.GetWorldCorners(_corners);
            Vector2 bottomLeft=RectTransformUtility.WorldToScreenPoint(camera,_corners[0]);
            Vector2 topRight=RectTransformUtility.WorldToScreenPoint(camera,_corners[2]);
            Vector2 topLeft=RectTransformUtility.WorldToScreenPoint(camera,_corners[1]);
            float sx=Vector2.Distance(topLeft,topRight)/r.width,sy=Vector2.Distance(bottomLeft,topLeft)/r.height;
            if(sx<.0001f||sy<.0001f)return;
            float tx=Mathf.Max(1,Mathf.Round(Thickness*sx))/sx,ty=Mathf.Max(1,Mathf.Round(Thickness*sy))/sy;
            // Every edge lies on the physical pixel grid, inset from the fill and parent masks.
            // The factory controls are axis-aligned; retain a minimum pixel width for rotated users too.
            if(Mathf.Abs(topLeft.x-bottomLeft.x)<.01f&&topRight.x>bottomLeft.x&&topRight.y>bottomLeft.y)
            {
                var min=new Vector2(Mathf.Ceil(bottomLeft.x-.001f),Mathf.Ceil(bottomLeft.y-.001f));
                var max=new Vector2(Mathf.Floor(topRight.x+.001f),Mathf.Floor(topRight.y+.001f));
                if(max.x<=min.x||max.y<=min.y)return;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,min,camera,out var localMin);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,max,camera,out var localMax);
                r=Rect.MinMaxRect(localMin.x,localMin.y,localMax.x,localMax.y);
            }
            tx=Mathf.Min(tx,r.width*.5f);ty=Mathf.Min(ty,r.height*.5f);
            Quad(vh,r.xMin,r.yMin,r.width,ty);Quad(vh,r.xMin,r.yMax-ty,r.width,ty);
            Quad(vh,r.xMin,r.yMin+ty,tx,r.height-ty*2);Quad(vh,r.xMax-tx,r.yMin+ty,tx,r.height-ty*2);
        }
    }
}
