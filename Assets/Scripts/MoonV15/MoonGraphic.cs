using System;
using University.Moon;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace University.MoonV15
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MoonGraphic : MaskableGraphic
    {
        public MoonSkin Skin;public MoonModel Model;public MoonRoofWorld RoofWorld;public bool ScopeOnly,RoofSkyOnly;
        readonly List<Vector4> _stars=new List<Vector4>();
        public override Texture mainTexture=>Skin&&Skin.Atlas?Skin.Atlas:Texture2D.whiteTexture;
        static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
        public void Redraw(){SetVerticesDirty();}
        void Quad(VertexHelper vh,Rect r,Rect uv,Color color)
        {
            int n=vh.currentVertCount;float ox=-rectTransform.rect.width*rectTransform.pivot.x,oy=rectTransform.rect.height*(1-rectTransform.pivot.y);
            var v=UIVertex.simpleVert;v.color=color;v.position=new Vector3(ox+r.x,oy-r.y);v.uv0=new Vector2(uv.x,uv.yMax);vh.AddVert(v);
            v.position=new Vector3(ox+r.xMax,oy-r.y);v.uv0=new Vector2(uv.xMax,uv.yMax);vh.AddVert(v);
            v.position=new Vector3(ox+r.xMax,oy-r.yMax);v.uv0=new Vector2(uv.xMax,uv.y);vh.AddVert(v);
            v.position=new Vector3(ox+r.x,oy-r.yMax);v.uv0=new Vector2(uv.x,uv.y);vh.AddVert(v);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
        // Solid geometry must sample inside the white texel, never its transparent atlas gutter.
        void Fill(VertexHelper vh,Rect r,Color color){var uv=Skin.Find("White").UV;Quad(vh,r,new Rect(uv.center,Vector2.zero),color);}
        void Image(VertexHelper vh,string name,Rect r,Color color){var layer=Skin.Find(name);if(layer!=null)Quad(vh,r,layer.UV,color);}
        void Image(VertexHelper vh,string name){var l=Skin.Find(name);if(l!=null)Quad(vh,new Rect(l.X,l.Y,l.Width,l.Height),l.UV,Color.white);}
        void Line(VertexHelper vh,Vector2 a,Vector2 b,float thickness,Color c)
        {
            Vector2 d=(b-a).normalized;Vector2 p=new Vector2(-d.y,d.x)*thickness/2;var uv=Skin.Find("White").UV;int n=vh.currentVertCount;
            foreach(var q in new[]{a+p,b+p,b-p,a-p}){var v=UIVertex.simpleVert;v.position=new Vector3(q.x-rectTransform.rect.width*rectTransform.pivot.x,rectTransform.rect.height*(1-rectTransform.pivot.y)-q.y);v.color=c;v.uv0=uv.center;vh.AddVert(v);}vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
        void Stars(VertexHelper vh,bool scope)
        {
            if(_stars.Count==0){uint seed=918;Func<float> random=()=>{seed=unchecked(seed*1664525+1013904223);return seed/4294967296f;};for(int i=0;i<110;i++)_stars.Add(new Vector4(random()*1600,random()*630,.5f+random()*1.2f,.15f+random()*.7f));}
            var s=Model.S;var cam=s.views[s.station];foreach(var st in _stars){float x=scope?560+(st.x-cam.x)*s.zoom:st.x*.7f,y=scope?340+(st.y-cam.y)*s.zoom:st.y*.37f,r=scope?st.z*s.zoom*.65f:st.z;if(RoofSkyOnly&&RoofWorld!=null){if(!RoofWorld.StarPoint(new Vector2(st.x,st.y),out var sky))continue;x=sky.x;y=sky.y;}var color=C(scope?"b4c5d3":"c8dae5");color.a=st.w*(scope?(s.index>=4?.3f:1):.65f);Image(vh,"Disc",new Rect(x-r,y-r,r*2,r*2),color);}
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(!Skin||Model==null)return;bool scope=ScopeOnly||Model.S.mode=="scope";Image(vh,Model.S.index>=4?"Sky-Dawn":"Sky-Night",new Rect(0,0,1120,680),Color.white);Stars(vh,scope);if(RoofSkyOnly){if(RoofWorld!=null&&RoofWorld.SkyPoint(Model.Moon,out var moon))Image(vh,"Moon-"+Model.S.index+"-"+Mathf.Min(Model.S.defer,3),new Rect(moon.x-21,moon.y-21,42,42),Color.white);foreach(var cloud in Model.Clouds())if(RoofWorld!=null&&RoofWorld.SkyPoint(new Vector2(cloud.x,cloud.y),out var p))Image(vh,"Cloud",new Rect(p.x-160,p.y-30,320,60),Color.white);if(Model.Weather=="overcast")Fill(vh,new Rect(0,0,1120,680),C("667785bb"));return;}if(scope)Scope(vh);else Roof(vh);
        }
        void Roof(VertexHelper vh)
        {
            var s=Model.S;Image(vh,"City");var m=Model.Moon;Image(vh,"Moon-"+s.index+"-"+Mathf.Min(s.defer,3),new Rect(110+m.x*.72f-18,26+m.y*.2f-18,36,36),Color.white);
            foreach(var cloud in Model.Clouds())Image(vh,"Cloud",new Rect(110+cloud.x*.72f-cloud.z*.72f,26+cloud.y*.2f-cloud.w*.25f,cloud.z*1.44f,cloud.w*.5f),Color.white);
            if(Model.Weather=="overcast")Fill(vh,new Rect(0,0,1120,260),C("5d7083c0"));Image(vh,"Roof");
            // Exactly the prototype's painter ordering: props, telescopes and player sorted by floor depth.
            var order=new List<KeyValuePair<float,int>>();for(int i=0;i<3;i++){var r=MoonModel.Props[i];order.Add(new KeyValuePair<float,int>(r.x+r.y+r.width/2+r.height/2,i));var st=MoonModel.Stations[i];order.Add(new KeyValuePair<float,int>(st.x+st.y,3+i));}order.Add(new KeyValuePair<float,int>(s.playerX+s.playerY,6));order.Sort((a,b)=>a.Key.CompareTo(b.Key));
            foreach(var item in order){if(item.Value<3)Image(vh,"Prop-"+item.Value);else if(item.Value<6)Image(vh,"Telescope-"+(item.Value-3));else{int frame=s.velocity>0?Mathf.FloorToInt(s.t*13/(Mathf.PI*2)*12)%12:0;var l=Skin.Find("Player-"+frame);var p=MoonModel.Project(s.playerX,s.playerY)-MoonModel.Project(0,0);Quad(vh,new Rect(l.X+p.x,l.Y+p.y,l.Width,l.Height),l.UV,Color.white);}}
            Image(vh,s.finished?"LampDoor-Done":"LampDoor");
        }
        void Scope(VertexHelper vh)
        {
            var s=Model.S;var cam=s.views[s.station];float z=s.zoom;Func<float,float,Vector2> cv=(x,y)=>new Vector2(560+(x-cam.x)*z,340+(y-cam.y)*z);
            var m=Model.Moon;var p=cv(m.x,m.y);Image(vh,"Moon-"+s.index+"-"+Mathf.Min(s.defer,3),new Rect(p.x-35*z,p.y-35*z,70*z,70*z),Color.white);
            foreach(var b in MoonV15Data.Obstacles[s.station]){p=cv(b.x,b.y);float w=b.width*z;Fill(vh,new Rect(p.x,p.y,w,900*z),C("344249"));Fill(vh,new Rect(p.x-4*z,p.y,w+8*z,9*z),C("45535a"));
            for(float y=p.y+30*z;y<680;y+=39*z)Line(vh,new Vector2(p.x,y),new Vector2(p.x+w,y),Mathf.Max(1,z*.8f),C("607075"));for(float x=p.x+25*z;x<p.x+w;x+=54*z)Fill(vh,new Rect(x,p.y+30*z,18*z,30*z),C("647176"));}
            if(s.station==2){var lp=cv(1380,240);Image(vh,"ScopeHalo",new Rect(lp.x-210*z,lp.y-210*z,420*z,420*z),Color.white);lp=cv(1400,440);Line(vh,lp,lp-new Vector2(0,180*z),7*z,C("5c666a"));Image(vh,"Disc",new Rect(lp.x-18*z,lp.y-186*z,36*z,12*z),C("ffe5aa"));}
            foreach(var cloud in Model.Clouds()){p=cv(cloud.x,cloud.y);Image(vh,"Cloud",new Rect(p.x-cloud.z*z,p.y-cloud.w*z,cloud.z*2*z,cloud.w*2*z),Color.white);}
            if(Model.Weather=="overcast"){Fill(vh,new Rect(0,0,1120,680),C("677783ec"));for(int i=0;i<9;i++){float x=(i*250+s.t*5)%(1120+350)-120;Image(vh,"Disc",new Rect(x-360,150+i%3*160-140,720,280),C(i%2==1?"78858b9a":"5369769a"));}}
            if(ScopeOnly)return;var shade=C("02091249");Fill(vh,new Rect(0,0,1120,158),shade);Fill(vh,new Rect(0,522,1120,158),shade);Fill(vh,new Rect(0,158,340,364),shade);Fill(vh,new Rect(780,158,340,364),shade);
            foreach(var q in new[]{new Vector4(340,158,1,1),new Vector4(780,158,-1,1),new Vector4(340,522,1,-1),new Vector4(780,522,-1,-1)}){Line(vh,new Vector2(q.x+q.z*26,q.y),new Vector2(q.x,q.y),1.4f,C("d8ca9d"));Line(vh,new Vector2(q.x,q.y),new Vector2(q.x,q.y+q.w*26),1.4f,C("d8ca9d"));}
        }
        public static Texture2D CapturePhoto(MoonSkin skin,MoonModel model)
        {
            var cameraObject=new GameObject("MoonPhotoCamera",typeof(Camera));cameraObject.hideFlags=HideFlags.HideAndDontSave;cameraObject.layer=31;var camera=cameraObject.GetComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.orthographicSize=340;camera.aspect=1120f/680;camera.nearClipPlane=.1f;camera.farClipPlane=100;camera.transform.position=new Vector3(0,0,-10);camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.allowHDR=false;camera.allowMSAA=false;
            var canvasObject=new GameObject("MoonPhotoCanvas",typeof(RectTransform),typeof(Canvas));canvasObject.hideFlags=HideFlags.HideAndDontSave;canvasObject.layer=31;var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;var rect=(RectTransform)canvasObject.transform;rect.sizeDelta=new Vector2(1120,680);
            var child=new GameObject("Scene",typeof(RectTransform),typeof(MoonGraphic));child.layer=31;child.transform.SetParent(rect,false);var gr=(RectTransform)child.transform;gr.sizeDelta=new Vector2(1120,680);var graphic=child.GetComponent<MoonGraphic>();graphic.Skin=skin;graphic.Model=model;graphic.ScopeOnly=true;
            var rt=RenderTexture.GetTemporary(1120,680,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var previous=RenderTexture.active;Texture2D crop=null;
            try{camera.targetTexture=rt;Canvas.ForceUpdateCanvases();graphic.SetAllDirty();Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;crop=new Texture2D(440,364,TextureFormat.RGB24,false);crop.ReadPixels(new Rect(340,158,440,364),0,0);crop.Apply();var resized=RenderTexture.GetTemporary(500,410,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);try{Graphics.Blit(crop,resized);RenderTexture.active=resized;var result=new Texture2D(500,410,TextureFormat.RGB24,false);result.ReadPixels(new Rect(0,0,500,410),0,0);result.Apply();return result;}finally{RenderTexture.ReleaseTemporary(resized);}}
            finally{RenderTexture.active=previous;camera.targetTexture=null;RenderTexture.ReleaseTemporary(rt);canvasObject.SetActive(false);cameraObject.SetActive(false);Release(crop);Release(canvasObject);Release(cameraObject);}
        }
        public static void Release(UnityEngine.Object target){if(!target)return;if(Application.isPlaying)Destroy(target);else DestroyImmediate(target);}
    }
}
