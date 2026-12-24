using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using University.Factory;

namespace University.EditorTools
{
    public static class FactoryTools
    {
        public const string ScenePath="Assets/Scenes/JuniorFactory.unity";
        const string Menu="Tools/流水线见习/";
        [MenuItem(Menu+"打开关卡",true)] static bool CanOpen()=>!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling;
        [MenuItem(Menu+"打开关卡",false,0)] static void Open(){if(CanOpen()&&EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(ScenePath);}
        [MenuItem(Menu+"自检原型与规则",false,20)] public static void Verify(){Debug.Log(FactoryChecks.Run());}
        [MenuItem(Menu+"创建场景（仅首次）",false,50)]
        public static void CreateScene()
        {
            if(!CanOpen())throw new InvalidOperationException("请在编辑模式创建场景。");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))throw new InvalidOperationException("场景已存在，拒绝覆盖。");
            var font=AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Art/Fonts/SourceHanSansCN/SourceHanSansCN-Regular-SDF.asset");if(!font)throw new InvalidOperationException("缺少中文字体。");
            var previous=UnityEngine.SceneManagement.SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));camera.tag="MainCamera";camera.transform.position=new Vector3(0,0,-10);
                var c=camera.GetComponent<Camera>();c.orthographic=true;c.orthographicSize=5;c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color32(18,19,26,255);
                camera.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                var root=new GameObject("Factory",typeof(FactoryDirector));var so=new SerializedObject(root.GetComponent<FactoryDirector>());so.FindProperty("interfaceFont").objectReferenceValue=font;so.ApplyModifiedPropertiesWithoutUndo();
                if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new InvalidOperationException("工厂场景保存失败。");
                if(!EditorBuildSettings.scenes.Any(s=>s.path==ScenePath))EditorBuildSettings.scenes=EditorBuildSettings.scenes.Concat(new[]{new EditorBuildSettingsScene(ScenePath,true)}).ToArray();
                Debug.Log("已创建流水线见习独立场景，未接入GameFlow或存档。");
            }
            finally {EditorSceneManager.CloseScene(scene,true);if(previous.IsValid()&&previous.isLoaded)UnityEngine.SceneManagement.SceneManager.SetActiveScene(previous);}
        }
        [MenuItem(Menu+"自检界面布局",false,21)]
        public static void VerifyLayout()
        {
            int checks=0;void Check(bool ok,string label){checks++;if(!ok)throw new InvalidOperationException("Factory layout: "+label);}
            var font=AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Art/Fonts/SourceHanSansCN/SourceHanSansCN-Regular-SDF.asset");
            foreach(var size in new[]{new Vector2(1280,720),new Vector2(1920,1080),new Vector2(1024,768),new Vector2(2560,1080)})
            {
                var owner=new GameObject("FactoryLayoutVerification");owner.hideFlags=HideFlags.HideAndDontSave;
                try
                {
                    var ui=new FactoryUI(owner.transform,font);var canvas=ui.Root.GetComponentInParent<Canvas>();canvas.GetComponent<UnityEngine.UI.CanvasScaler>().enabled=false;canvas.renderMode=RenderMode.WorldSpace;
                    float scale=Mathf.Min(size.x/1600,size.y/900);((RectTransform)canvas.transform).sizeDelta=size/scale;
                    var s=new FactorySession();s.Model.SetPower(true);for(int i=0;i<7;i++)s.Model.ToggleMachine(i);
                    var config=s.Model.Settings.Copy();config.ScanField=0;s.Model.Configure(2,config);config.Count1=2;s.Model.Configure(4,config);config.TransportSpeed=160;s.Model.Configure(5,config);
                    for(int i=0;i<3200;i++)s.Model.Tick(.0625f);
                    s.Selected=s.Model.Audits[0].Id;s.Model.Waits[4]="第2行：等待B槽 4件，现有0件；已取4件";
                    for(int state=0;state<28;state++)
                    {
                        if(state==0)s.Panel=FactoryPanel.Order;
                        else if(state<=7){s.Panel=FactoryPanel.Terminal;s.Machine=state-1;s.Area=FactoryLayout.MachineArea[s.Machine];s.Draft=s.Model.Settings.Copy();s.View=0;}
                        else if(state<=13){s.Panel=FactoryPanel.Manual;s.ManualPage=state-8;}
                        else if(state<=17){s.Panel=new[]{FactoryPanel.Pause,FactoryPanel.Restart,FactoryPanel.Complete,FactoryPanel.None}[state-14];s.Started=true;}
                        else if(state>=25){s.Panel=FactoryPanel.Trace;s.LogPage=state-25;}
                        else {s.Panel=FactoryPanel.Terminal;s.Area=(state-18)%4;s.Machine=FactoryLayout.AreaMachines[s.Area][0];s.Draft=s.Model.Settings.Copy();s.View=state<22?1:2;}
                        s.UiRevision++;ui.Refresh(s,1);Canvas.ForceUpdateCanvases();
                        foreach(var text in owner.GetComponentsInChildren<TMPro.TMP_Text>())
                        {
                            text.ForceMeshUpdate();if(text.name=="WorldLabel"||text.name=="CameraTag"||text.name=="Interaction")continue;
                            Check(!text.isTextTruncated,size+" state "+state+" / "+text.name+" / "+text.text);
                        }
                        foreach(var b in ui.Buttons)if(b.Value.gameObject.activeInHierarchy)
                        {
                            var corners=new Vector3[4];b.Value.GetWorldCorners(corners);var bounds=ui.Root.rect;
                            foreach(var p in corners){var local=ui.Root.InverseTransformPoint(p);Check(bounds.Contains((Vector2)local)||Mathf.Abs(local.x-bounds.xMax)<.01f||Mathf.Abs(local.y-bounds.yMax)<.01f,"button boundary "+b.Key);}
                        }
                    }
                }
                finally {UnityEngine.Object.DestroyImmediate(owner);}
            }
            Debug.Log("流水线见习："+checks+" 项布局检查通过（4种宽高比、28种界面状态，包含生产后的日志和追踪）。");
        }
    }
}
