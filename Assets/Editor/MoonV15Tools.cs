using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;

namespace University.EditorTools
{
    public static class MoonV15Tools
    {
        public const string ScenePath="Assets/Scenes/JuniorMoonV15.unity";
        [MenuItem("Tools/把月亮留在纸上v15/打开关卡")]
        public static void Open(){if(EditorApplication.isPlaying)return;if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;EditorSceneManager.OpenScene(ScenePath);}
        [MenuItem("Tools/把月亮留在纸上v15/自检原型观测")]
        public static void Check()
        {
            var data=JsonUtility.FromJson<MoonChecks.Reference>(File.ReadAllText("Docs/Prototypes/JuniorMoon-v15-checkpoints.json"));int count=0;
            foreach(var p in data.Checkpoints)
            {
                var m=new University.MoonV15.MoonModel();var s=m.S;s.index=p.index;s.defer=p.defer;s.station=p.station;s.t=p.t;s.zoom=p.zoom;s.views[p.station]=new University.MoonV15.MoonView(p.x,p.y);var q=m.Assess();
                bool near(float a,float b)=>Mathf.Abs(a-b)<.001f;
                if(!near(m.Moon.x,p.moonX)||!near(m.Moon.y,p.moonY)||!near(m.ActualPhase,p.phase)||m.Day!=p.day||m.Clock!=p.clock||m.Weather!=p.weather||q.ok!=p.ok||q.reason!=p.reason||q.contained!=p.contained||!near(q.blocked,p.blocked)||!near(q.clouded,p.clouded)||!near(q.glare,p.glare)||!near(q.r,p.r)||!near(q.px,p.px)||!near(q.py,p.py))throw new Exception("Moon v15 observation mismatch: "+JsonUtility.ToJson(p));count++;
            }
            foreach(var station in Enumerable.Range(0,3))
            {
                var m=new University.MoonV15.MoonModel();m.Begin();var approach=University.MoonV15.MoonRoofWorld.Approach(station);if(!m.RouteTo(approach))throw new Exception("No station path "+station);for(int f=0;f<5000&&m.Path!=null&&m.Path.Count>0;f++)m.Tick(1f/60,Vector2.zero,false);if(Vector2.Distance(new Vector2(m.S.playerX,m.S.playerY),approach)>3)throw new Exception("Station path stuck "+station);count++;
            }
            Debug.Log("Moon v15 passed "+count+" cases (2880 actual prototype observations + 3 actual outward approach walks).");
        }
        public static void CreateScene()
        {
            if(File.Exists(ScenePath))throw new InvalidOperationException("v15 scene already exists; do not recreate its GUID.");
            foreach(var path in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Art/Moon/PrototypeV15/Avatar"}).Select(AssetDatabase.GUIDToAssetPath))
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.wrapMode=TextureWrapMode.Clamp;importer.alphaIsTransparency=true;importer.SaveAndReimport();
            }
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            var main=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));SceneManager.MoveGameObjectToScene(main,scene);main.tag="MainCamera";var camera=main.GetComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.cullingMask=0;
            var root=new GameObject("MoonV15",typeof(University.MoonV15.MoonDirector));SceneManager.MoveGameObjectToScene(root,scene);var director=root.GetComponent<University.MoonV15.MoonDirector>();var serialized=new SerializedObject(director);
            serialized.FindProperty("interfaceFont").objectReferenceValue=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/Fonts/SourceHanSansCN/SourceHanSansCN-Regular-SDF.asset");serialized.FindProperty("prototypeSkin").objectReferenceValue=AssetDatabase.LoadAssetAtPath<University.Moon.MoonSkin>("Assets/Art/Moon/PrototypeV5/MoonSkin.asset");serialized.FindProperty("worldShader").objectReferenceValue=Shader.Find("University/MoonV15/VertexUnlit");
            var frames=serialized.FindProperty("avatarFrames");frames.arraySize=96;for(int dir=0;dir<8;dir++)for(int frame=0;frame<12;frame++)frames.GetArrayElementAtIndex(dir*12+frame).objectReferenceValue=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Moon/PrototypeV15/Avatar/Avatar-"+dir+"-"+frame+".png");serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene,ScenePath);EditorSceneManager.CloseScene(scene,true);Debug.Log("Created isolated v15 scene; no existing scene overwritten.");
        }
    }
}
