using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using University.MoonV15;

namespace University.EditorTools
{
    public static class MoonV15CameraChecks
    {
        [Serializable] public sealed class Projection {public float x,y,z;}
        [Serializable] public sealed class Frame
        {
            public string kind;public int index,defer;public float observationTime,dt,time,playerX,playerY,velocity,approach,focal,door;public bool opening;
            public float[] camera,target;public Projection moon,foot,head;
        }
        [Serializable] public sealed class Reference {public Frame[] Cases;}
        [MenuItem("Tools/把月亮留在纸上v15/自检原型镜头与出门")]
        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("请在Edit Mode检查隔离镜头。");
            var data=JsonUtility.FromJson<Reference>(File.ReadAllText("Docs/Prototypes/JuniorMoon-v15-camera-checkpoints.json"));
            var root=new GameObject("MoonV15CameraCheck"){hideFlags=HideFlags.HideAndDontSave};MoonRoofWorld world=null;
            var model=new MoonModel();var frames=new Texture2D[96];for(int d=0;d<8;d++)for(int f=0;f<12;f++)frames[d*12+f]=AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Moon/PrototypeV15/Avatar/Avatar-{d}-{f}.png");
            float maxWorld=0,maxPixels=0,maxFocal=0,maxDoor=0,maxVelocity=0;int count=0;
            void Near(float actual,float expected,float epsilon,string label){float error=Mathf.Abs(actual-expected);if(error>epsilon)throw new Exception($"v15 camera frame {count} {label}: {actual} expected {expected} delta {error}");}
            try
            {
                world=new MoonRoofWorld(root.transform,model,frames,Shader.Find("University/MoonV15/VertexUnlit"));
                foreach(var f in data.Cases)
                {
                    if(f.kind=="night"){model.S=new MoonState{index=f.index,defer=f.defer,t=f.observationTime,playerX=f.playerX,playerY=f.playerY};world.ResetView();world.Update(0);}
                    else if(count==0)world.BeginOpening();
                    else if(f.kind=="reset"){model.S=new MoonState();world.ResetView();world.Update(0);}
                    else if(f.kind=="intro")world.Update(f.dt);
                    else {model.S.playerX=f.playerX;model.S.playerY=f.playerY;world.Update(f.dt);}
                    Near(model.S.playerX,f.playerX,.002f,"player x");Near(model.S.playerY,f.playerY,.002f,"player y");
                    // JS sums 252*1/60 just below 4.2; Unity may complete on the last representable frame.
                    if(f.time<4.199f){Near(model.S.velocity,f.velocity,.08f,"walking speed");Near(world.DoorOpen,f.door,.0001f,"door opening");maxVelocity=Mathf.Max(maxVelocity,Mathf.Abs(model.S.velocity-f.velocity));}
                    var camera=world.Camera;var expected=new Vector3(f.camera[0],f.camera[1],f.camera[2]);float delta=Vector3.Distance(camera.transform.position,expected);Near(delta,0,.001f,"camera position");maxWorld=Mathf.Max(maxWorld,delta);
                    var target=new Vector3(f.target[0],f.target[1],f.target[2]);Near(Vector3.Distance(camera.transform.forward,(target-expected).normalized),0,.0001f,"camera direction");
                    float focal=340/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad/2);Near(focal,f.focal,.01f,"focal");maxFocal=Mathf.Max(maxFocal,Mathf.Abs(focal-f.focal));
                    world.SkyPoint(model.Moon,out var moon);var foot=world.Project(new Vector2(model.S.playerX,model.S.playerY));var head=world.Project(new Vector2(model.S.playerX,model.S.playerY),2.1f);
                    foreach(var pair in new[]{(moon,f.moon),(foot,f.foot),(head,f.head)}){Near(pair.Item1.x,pair.Item2.x,.04f,"screen x");Near(pair.Item1.y,pair.Item2.y,.04f,"screen y");maxPixels=Mathf.Max(maxPixels,Mathf.Abs(pair.Item1.x-pair.Item2.x),Mathf.Abs(pair.Item1.y-pair.Item2.y));}
                    maxDoor=Mathf.Max(maxDoor,Mathf.Abs(world.DoorOpen-f.door));count++;
                }
                string result=$"v15镜头/出门：{count}个原HTML帧通过；最大相机位置误差{maxWorld:G4}世界单位、屏幕投影{maxPixels:G4}px、焦距{maxFocal:G4}px、门扇开度{maxDoor:G4}、步速{maxVelocity:G4}。";Debug.Log(result);return result;
            }
            finally{world?.Dispose();UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
