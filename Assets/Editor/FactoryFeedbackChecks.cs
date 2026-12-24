using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using University.Factory;

namespace University.EditorTools
{
    public static class FactoryFeedbackChecks
    {
        [MenuItem("Tools/流水线见习/自检边框高亮与终端启动",false,24)]
        public static void Verify()=>Debug.Log(Run());
        public static string Run()
        {
            int checks=0;
            void Check(bool ok,string message){checks++;if(!ok)throw new InvalidOperationException("Factory feedback: "+message);}
            // Rasterize actual uGUI geometry through a camera, then inspect all four pixel runs.
            var canvasGo=new GameObject("FactoryBorderRasterVerification"){layer=31};
            var cameraGo=new GameObject("FactoryBorderRasterCamera");
            RenderTexture target=null;Texture2D pixels=null;
            try
            {
                var camera=cameraGo.AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.cullingMask=1<<31;
                camera.transform.position=new Vector3(0,0,-10);
                var canvas=canvasGo.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
                var clip=FactoryUI.Make((RectTransform)canvasGo.transform,"Clip",150,47,51.37f,61.29f);clip.gameObject.layer=31;clip.gameObject.AddComponent<RectMask2D>();
                var frame=FactoryUI.Make(clip,"Border",150,47,0,0);frame.gameObject.layer=31;
                var border=frame.gameObject.AddComponent<FactoryBorder>();border.color=Color.red;border.Thickness=1;
                foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1491,838),new Vector2Int(1600,900),new Vector2Int(1920,1080),new Vector2Int(1024,768),new Vector2Int(2560,1080)})
                {
                    target=new RenderTexture(size.x,size.y,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;
                    canvas.scaleFactor=Mathf.Min(size.x/1600f,size.y/900f);camera.orthographicSize=size.y*.5f;
                    Canvas.ForceUpdateCanvases();camera.Render();
                    foreach(float warp in new[]{1f,.973f})
                    {
                        clip.localScale=new Vector3(warp,warp,1);border.SetVerticesDirty();Canvas.ForceUpdateCanvases();camera.Render();
                        var previous=RenderTexture.active;
                        try{RenderTexture.active=target;pixels=new Texture2D(size.x,size.y,TextureFormat.RGBA32,false);pixels.ReadPixels(new Rect(0,0,size.x,size.y),0,0);pixels.Apply();}
                        finally{RenderTexture.active=previous;}
                        var data=pixels.GetPixels32();var corners=new Vector3[4];frame.GetWorldCorners(corners);
                        var lo=RectTransformUtility.WorldToScreenPoint(camera,corners[0]);var hi=RectTransformUtility.WorldToScreenPoint(camera,corners[2]);
                        int x0=Mathf.CeilToInt(lo.x-.001f),x1=Mathf.FloorToInt(hi.x+.001f)-1;
                        int y0=Mathf.CeilToInt(lo.y-.001f),y1=Mathf.FloorToInt(hi.y+.001f)-1;
                        bool Red(int x,int y){var c=data[y*size.x+x];return c.r>180&&c.g<40&&c.b<40;}
                        Check(x1>x0&&y1>y0,"nonempty raster "+size+" warp "+warp);
                        Check(Enumerable.Range(x0,x1-x0+1).All(x=>Red(x,y0)),"bottom closed "+size+" warp "+warp+" bounds="+x0+","+y0+".."+x1+","+y1+" first="+data[y0*size.x+x0]+" middle="+data[y0*size.x+(x0+x1)/2]);
                        Check(Enumerable.Range(x0,x1-x0+1).All(x=>Red(x,y1)),"top closed "+size+" warp "+warp);
                        Check(Enumerable.Range(y0,y1-y0+1).All(y=>Red(x0,y)),"left closed "+size+" warp "+warp);
                        Check(Enumerable.Range(y0,y1-y0+1).All(y=>Red(x1,y)),"right closed "+size+" warp "+warp);
                        UnityEngine.Object.DestroyImmediate(pixels);pixels=null;
                    }
                    camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);target=null;
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvasGo);UnityEngine.Object.DestroyImmediate(cameraGo);
                if(pixels)UnityEngine.Object.DestroyImmediate(pixels);if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}
            }
            var owner=new GameObject("FactoryFeedbackVerification"){hideFlags=HideFlags.HideAndDontSave};
            try
            {
                var skin=AssetDatabase.LoadAssetAtPath<FactorySkin>("Assets/Art/Factory/PrototypeV9/FactorySkin.asset");
                var ui=new FactoryUI(owner.transform,skin.Body,skin);var s=new FactorySession();
                void Refresh(float dt=0){ui.Refresh(s,dt);Canvas.ForceUpdateCanvases();}
                int RedVertices()
                {
                    ui.Graphic.SetVerticesDirty();ui.Graphic.Rebuild(CanvasUpdate.PreRender);var mesh=ui.Graphic.canvasRenderer.GetMesh();
                    return mesh.colors32.Count(c=>c.r==190&&c.g==0&&c.b==24);
                }
                int HighlightVertices(byte alpha)
                {
                    ui.Graphic.SetVerticesDirty();ui.Graphic.Rebuild(CanvasUpdate.PreRender);var mesh=ui.Graphic.canvasRenderer.GetMesh();
                    return mesh.colors32.Count(c=>c.r==185&&c.g==0&&c.b==23&&c.a==alpha);
                }
                Refresh(1);s.Crt=false;s.Receive();s.Tick(.01f,Vector2.zero);Refresh(1);
                s.Model.SetPower(true);
                for(int area=0;area<4;area++)
                {
                    s.Remote=-1;s.Player=FactoryLayout.Terminals[area]+new Vector2(141,0);s.UiRevision++;Refresh();
                    int farRing=HighlightVertices(255),farFill=HighlightVertices(12);
                    s.Player=FactoryLayout.Terminals[area]+new Vector2(139,0);s.UiRevision++;Refresh();
                    Check(HighlightVertices(255)==farRing+128,"outer ring strengthens below 140 distance "+area);
                    Check(HighlightVertices(12)==farFill+22,"nearby terminal gets shallow red fill "+area);
                    s.Player=FactoryLayout.Terminals[area];s.Camera=s.Player;s.Remote=-1;s.UiRevision++;Refresh();
                    Check(s.Nearby()?.Kind==1&&s.Nearby()?.Index==area,"physical terminal target "+area);
                    int selected=RedVertices();s.Remote=(area+1)%4;s.UiRevision++;Refresh();int remote=RedVertices();
                    Check(selected==remote+32,"eight inner corner strokes only for current target "+area);
                    s.Remote=-1;s.OpenTerminal(area);Refresh();
                    var boot=ui.Sheet.parent as RectTransform;var fade=boot.GetComponent<CanvasGroup>();
                    Check(Mathf.Abs(boot.localScale.y-.04f)<.001f&&fade.alpha==0,"terminal opens as transparent thin strip "+area);
                    float simulation=s.Model.Time;s.Tick(.1f,Vector2.zero);Refresh(.08f);
                    Check(boot.localScale.y>.04f&&boot.localScale.y<1&&fade.alpha>0,"terminal expands and fades in "+area);
                    Check(s.Model.Time==simulation,"model pauses immediately while opening "+area);
                    float opening=boot.localScale.y;s.View=1;s.UiRevision++;Refresh();
                    Check(Mathf.Abs(boot.localScale.y-opening)<.0001f,"view switch does not restart opening "+area);
                    Refresh(.24f);Check(boot.localScale==Vector3.one&&fade.alpha==1,"terminal settles at 0.32s "+area);
                    s.View=0;s.UiRevision++;Refresh();Check(boot.localScale==Vector3.one,"program change after opening does not replay "+area);
                    s.Manual();Refresh();s.Close();Refresh();
                    Check(boot.localScale==Vector3.one&&fade.alpha==1,"return from terminal manual does not replay boot "+area);
                    s.Close();Refresh();s.OpenTerminal(area);Refresh();Check(Mathf.Abs(boot.localScale.y-.04f)<.001f,"close and reopen replays "+area);
                    Refresh(.32f);s.Close();Refresh();
                }
                s.Player=FactoryLayout.Breaker;s.Camera=s.Player;s.Remote=-1;s.UiRevision++;Refresh();
                Check(s.Nearby()?.Kind==0,"physical breaker target");int breaker=RedVertices();
                s.Remote=0;s.UiRevision++;Refresh();Check(breaker==RedVertices()+32,"breaker has one inner corner group");
                s.Remote=-1;s.Model.SetPower(false);Refresh();int builds=ui.Graphic.MeshBuildCount;Refresh(.016f);
                Check(ui.Graphic.MeshBuildCount>builds,"unpowered pulse redraws even when model time is stopped");
            }
            finally{UnityEngine.Object.DestroyImmediate(owner);}
            return "流水线见习："+checks+" 项边框像素、高亮条件与终端启动检查通过（六尺寸、两种缩放、四终端、总开关、0.32秒展开与重开）。";
        }
    }
}
