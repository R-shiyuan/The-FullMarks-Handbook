using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using University.Factory;

namespace University.EditorTools
{
    public static class FactoryCrtChecks
    {
        [MenuItem("Tools/流水线见习/自检CRT扫描与材质",false,25)]
        public static void Verify()=>Debug.Log(Run());
        public static string Run()
        {
            int checks=0;
            void Check(bool ok,string label){checks++;if(!ok)throw new InvalidOperationException("Factory CRT: "+label);}
            var skin=AssetDatabase.LoadAssetAtPath<FactorySkin>("Assets/Art/Factory/PrototypeV9/FactorySkin.asset");
            Check(skin.CrtOverlay&&skin.TerminalGlow,"serialized screen and glow materials");
            Check(skin.CrtOverlay.shader.isSupported&&!ShaderUtil.ShaderHasError(skin.CrtOverlay.shader),"overlay shader compiled");
            Check(Mathf.Abs(skin.CrtOverlay.GetFloat("_ScanOpacity")-119f/255*.73f)<.0001f,"CSS dark-band opacity");
            Check(skin.CrtOverlay.GetFloat("_ScanPeriod")==4,"four screen pixel period");
            var cameraGo=new GameObject("FactoryCrtRasterCamera");var canvasGo=new GameObject("FactoryCrtRasterVerification"){layer=31};
            RenderTexture target=null;Texture2D pixels=null;Material testMaterial=null;
            try
            {
                var camera=cameraGo.AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.white;camera.cullingMask=1<<31;camera.transform.position=new Vector3(0,0,-10);
                var canvas=canvasGo.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
                var frame=FactoryUI.Make((RectTransform)canvasGo.transform,"Screen",512,256,0,0);frame.gameObject.layer=31;
                var overlay=frame.gameObject.AddComponent<FactoryCrtOverlay>();
                testMaterial=new Material(skin.CrtOverlay);testMaterial.SetFloat("_VignetteStrength",0);testMaterial.SetFloat("_CornerRadius",0);
                foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1491,838),new Vector2Int(1600,900),new Vector2Int(1920,1080),new Vector2Int(1024,768),new Vector2Int(2560,1080)})
                {
                    target=new RenderTexture(size.x,size.y,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;camera.orthographicSize=size.y*.5f;
                    canvas.scaleFactor=Mathf.Min(size.x/1600f,size.y/900f);frame.sizeDelta=new Vector2(size.x/canvas.scaleFactor,size.y/canvas.scaleFactor);
                    overlay.Configure(testMaterial);Canvas.ForceUpdateCanvases();camera.Render();overlay.RefreshDimensions();Canvas.ForceUpdateCanvases();camera.Render();
                    var previous=RenderTexture.active;
                    try{RenderTexture.active=target;pixels=new Texture2D(size.x,size.y,TextureFormat.RGBA32,false);pixels.ReadPixels(new Rect(0,0,size.x,size.y),0,0);pixels.Apply();}
                    finally{RenderTexture.active=previous;}
                    var rows=Enumerable.Range(size.y/2-24,48).Select(y=>pixels.GetPixel(size.x/2,y).r).ToArray();
                    Check(rows.Min()>.64f&&rows.Min()<.73f,"visible dark band matches display-space opacity "+size+" min="+rows.Min());
                    Check(rows.Max()>.98f,"unmasked rows stay clear "+size);
                    for(int i=0;i<rows.Length-4;i++)Check(Mathf.Abs(rows[i]-rows[i+4])<.025f,"four physical pixel repetition "+size+" row"+i);
                    Check(Mathf.Abs(rows.Average()-(1-119f/255*.73f/4))<.035f,"one dark row per four "+size);
                    UnityEngine.Object.DestroyImmediate(pixels);pixels=null;
                    camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);target=null;
                }
                // Compare white center and screen edge with only the vignette enabled.
                target=new RenderTexture(512,256,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;camera.orthographicSize=128;canvas.scaleFactor=1;frame.sizeDelta=new Vector2(512,256);
                testMaterial.SetFloat("_ScanOpacity",0);testMaterial.SetFloat("_VignetteStrength",1);overlay.Configure(testMaterial);Canvas.ForceUpdateCanvases();camera.Render();overlay.RefreshDimensions();camera.Render();
                var old=RenderTexture.active;
                try{RenderTexture.active=target;pixels=new Texture2D(512,256,TextureFormat.RGBA32,false);pixels.ReadPixels(new Rect(0,0,512,256),0,0);pixels.Apply();}
                finally{RenderTexture.active=old;}
                Check(pixels.GetPixel(256,128).r>.98f,"vignette preserves center");
                Check(pixels.GetPixel(16,16).r<pixels.GetPixel(256,128).r*.6f,"vignette darkens edge above contents");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvasGo);UnityEngine.Object.DestroyImmediate(cameraGo);
                if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(pixels)UnityEngine.Object.DestroyImmediate(pixels);if(testMaterial)UnityEngine.Object.DestroyImmediate(testMaterial);
            }
            int materialsBefore=Resources.FindObjectsOfTypeAll<Material>().Count(m=>m.name=="Factory terminal glow instance"||m.name=="Factory CRT screen instance");
            var owner=new GameObject("FactoryCrtInterfaceVerification"){hideFlags=HideFlags.HideAndDontSave};
            try
            {
                var ui=new FactoryUI(owner.transform,skin.Body,skin);var s=new FactorySession();
                void Refresh(){ui.Refresh(s,1);Canvas.ForceUpdateCanvases();}
                Refresh();s.Crt=false;s.Receive();s.Tick(.01f,Vector2.zero);Refresh();
                var plain=skin.Terminal.material;var plainShader=plain.shader;
                for(int area=0;area<4;area++)
                {
                    s.Player=FactoryLayout.Terminals[area];s.OpenTerminal(area);
                    for(int view=0;view<3;view++)foreach(bool crt in new[]{true,false,true})
                    {
                        s.View=view;s.Crt=crt;s.UiRevision++;Refresh();var overlay=ui.Sheet.GetComponentInChildren<FactoryCrtOverlay>(true);
                        Check(overlay&&overlay.gameObject.activeInHierarchy==crt,"CRT screen switch area"+area+" view"+view+" "+crt);
                        Check(!overlay.raycastTarget,"overlay never intercepts input");
                        Check(overlay.transform.GetSiblingIndex()==ui.Sheet.childCount-1,"screen sits above text and buttons");
                        var text=ui.Sheet.GetComponentsInChildren<TMP_Text>().Where(t=>t.font==skin.Terminal&&!string.IsNullOrEmpty(t.text)).ToArray();
                        Check(text.Length>0,"visible terminal text exists");
                        Check(text.All(t=>t.fontSharedMaterial.IsKeywordEnabled("GLOW_ON")==crt),"all visible dot text glow follows CRT area"+area+" view"+view+" "+crt);
                    }
                    s.Close();Refresh();
                }
                s.Manual();s.Crt=true;Refresh();Check(ui.Sheet.GetComponentsInChildren<TMP_Text>().Where(t=>t.font==skin.Terminal&&!string.IsNullOrEmpty(t.text)).All(t=>t.fontSharedMaterial.IsKeywordEnabled("GLOW_ON")),"dynamic manual text has halo");
                s.Panel=FactoryPanel.Complete;s.UiRevision++;Refresh();Check(!ui.Sheet.GetComponentInChildren<FactoryCrtOverlay>(true).gameObject.activeInHierarchy,"paper completion has no CRT");
                Check(skin.Terminal.material==plain&&plain.shader==plainShader&&!plain.IsKeywordEnabled("GLOW_ON"),"original font material unchanged");
            }
            finally{UnityEngine.Object.DestroyImmediate(owner);}
            int materialsAfter=Resources.FindObjectsOfTypeAll<Material>().Count(m=>m.name=="Factory terminal glow instance"||m.name=="Factory CRT screen instance");
            Check(materialsAfter==materialsBefore,"owned CRT materials released with hierarchy");
            return "流水线见习："+checks+" 项CRT检查通过（六尺寸扫描像素周期／反差、暗角、四终端三视图、开关与材质释放）。不代表逐像素完全一致。";
        }
    }
}
