using UnityEngine;
using UnityEngine.UI;

namespace University.Factory
{
    // One screen-aligned effect above every terminal child; never changes hit regions.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FactoryCrtOverlay : MaskableGraphic
    {
        Material _owned;
        readonly System.Collections.Generic.List<Material> _textMaterials=new System.Collections.Generic.List<Material>();
        public void OwnTextMaterial(Material material)=>_textMaterials.Add(material);
        public void RefreshDimensions()=>UpdateDimensions();
        readonly Vector3[] _corners=new Vector3[4];
        Vector2 _pixels,_size;
        public void Configure(Material source)
        {
            if(_owned)DestroyMaterial();
            _owned=source?new Material(source){name="Factory CRT screen instance",hideFlags=HideFlags.HideAndDontSave}:null;
            material=_owned;raycastTarget=false;UpdateDimensions();
        }
        void LateUpdate()=>UpdateDimensions();
        void UpdateDimensions()
        {
            if(!_owned)return;
            var camera=canvas&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            rectTransform.GetWorldCorners(_corners);
            Vector2 a=RectTransformUtility.WorldToScreenPoint(camera,_corners[0]);
            Vector2 b=RectTransformUtility.WorldToScreenPoint(camera,_corners[1]);
            Vector2 c=RectTransformUtility.WorldToScreenPoint(camera,_corners[2]);
            var pixels=new Vector2(Vector2.Distance(b,c),Vector2.Distance(a,b));
            var size=rectTransform.rect.size;
            if(pixels!=_pixels){_pixels=pixels;_owned.SetVector("_PixelSize",new Vector4(pixels.x,pixels.y,0,0));}
            if(size!=_size){_size=size;_owned.SetVector("_PanelSize",new Vector4(size.x,size.y,0,0));}
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;var c=color;
            vh.AddVert(new Vector3(r.xMin,r.yMin),c,new Vector2(0,0));
            vh.AddVert(new Vector3(r.xMin,r.yMax),c,new Vector2(0,1));
            vh.AddVert(new Vector3(r.xMax,r.yMax),c,new Vector2(1,1));
            vh.AddVert(new Vector3(r.xMax,r.yMin),c,new Vector2(1,0));
            vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);
        }
        void DestroyMaterial()
        {
            if(Application.isPlaying)Destroy(_owned);else DestroyImmediate(_owned);
            _owned=null;
        }
        protected override void OnDestroy()
        {
            if(_owned)DestroyMaterial();
            foreach(var textMaterial in _textMaterials)
                if(textMaterial){if(Application.isPlaying)Destroy(textMaterial);else DestroyImmediate(textMaterial);}
            _textMaterials.Clear();base.OnDestroy();
        }
    }
}
