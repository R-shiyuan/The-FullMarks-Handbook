using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using University.Corridor;

namespace University.EditorTools
{
    internal static class CorridorTools
    {
        public const string ScenePath="Assets/Scenes/SophomoreCorridor.unity";
        const string Menu="Tools/循光回廊/";
        [MenuItem(Menu+"打开关卡",true)]
        static bool CanOpen()=>!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling;
        [MenuItem(Menu+"打开关卡",false,0)]
        static void Open()
        {
            if(CanOpen()&&EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(ScenePath);
        }
        [MenuItem(Menu+"创建场景（仅首次）",false,50)]
        public static void CreateScene()
        {
            if(!CanOpen())throw new InvalidOperationException("请在编辑模式创建场景。");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))throw new InvalidOperationException("场景已存在，拒绝覆盖。");
            var font=AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Art/Fonts/SourceHanSansCN/SourceHanSansCN-Regular-SDF.asset");
            if(!font)throw new InvalidOperationException("缺少中文字体。");
            var previous=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));camera.tag="MainCamera";
                camera.transform.position=new Vector3(0,0,-10);var c=camera.GetComponent<Camera>();c.orthographic=true;c.orthographicSize=5;
                c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color32(3,7,12,255);
                camera.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                var root=new GameObject("Corridor",typeof(CorridorDirector));
                var so=new SerializedObject(root.GetComponent<CorridorDirector>());so.FindProperty("interfaceFont").objectReferenceValue=font;so.ApplyModifiedPropertiesWithoutUndo();
                if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new InvalidOperationException("保存回廊场景失败。");
                if(!EditorBuildSettings.scenes.Any(s=>s.path==ScenePath))
                    EditorBuildSettings.scenes=EditorBuildSettings.scenes.Concat(new[]{new EditorBuildSettingsScene(ScenePath,true)}).ToArray();
                Debug.Log("[循光] 已创建独立场景，不改考试场景、不接入GameFlow。");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene,true);
                if(previous.IsValid()&&previous.isLoaded)UnityEngine.SceneManagement.SceneManager.SetActiveScene(previous);
            }
        }
        [MenuItem(Menu+"自检全屏布局",false,22)]
        public static void VerifyLayout()
        {
            int checks=0;
            void Check(bool ok,string message){if(!ok)throw new InvalidOperationException("循光布局检查失败："+message);checks++;}
            var font=AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Art/Fonts/SourceHanSansCN/SourceHanSansCN-Regular-SDF.asset");
            foreach(var size in new[]{new Vector2(1280,720),new Vector2(1920,1080),new Vector2(1024,768)})
            {
                var owner=new GameObject("CorridorLayoutVerification");owner.hideFlags=HideFlags.HideAndDontSave;
                try
                {
                    var ui=new CorridorUI(owner.transform,font);
                    var canvas=ui.Root.GetComponentInParent<Canvas>();
                    canvas.GetComponent<UnityEngine.UI.CanvasScaler>().enabled=false;canvas.renderMode=RenderMode.WorldSpace;
                    float scale=Mathf.Min(size.x/1600,size.y/900);
                    ((RectTransform)canvas.transform).sizeDelta=size/scale;
                    var m=new CorridorModel();m.Start();m.SkipIntro();
                    m.Book.Add("把路分成几段，先接通眼前能验证的一段。");
                    m.Book.Add("同一条光路，从不同位置出发，会遇到不同的遮挡。");
                    m.Diary.AddRange(new[]{"发现了遮布下的镜子。","转动镜面，光照亮了上一层。","带轮镜座可以沿轨道推移。","上层有一束冷色的光，似乎从建筑外面照进来。","走到了分享会门前。"});
                    for(int state=0;state<9;state++)
                    {
                        m.Editing=state==2?0:state==3?2:-1;
                        var panel=state==0?CorridorPanel.Welcome:state<4?CorridorPanel.None:state==4?CorridorPanel.Pause:state==5?CorridorPanel.Help:state==6?CorridorPanel.Records:state==7?CorridorPanel.Restart:CorridorPanel.Exit;
                        ui.Show(panel,m);Canvas.ForceUpdateCanvases();ui.Refresh(m,0);Canvas.ForceUpdateCanvases();
                        Check((ui.Stage.rect.size-ui.Root.rect.size).sqrMagnitude<.01f,"地图铺满视口 "+size);
                        Check(Mathf.Abs(m.CameraHeight-1040*size.y/size.x)<.1f,"地图等比 "+size);
                        var bounds=ui.Root.rect;var corners=new Vector3[4];
                        foreach(var text in owner.GetComponentsInChildren<TMPro.TMP_Text>())
                        {
                            text.ForceMeshUpdate();
                            var info=text.textInfo;
                            for(int i=0;i<info.characterCount;i++)
                            {
                                var c=info.characterInfo[i];if(!c.isVisible)continue;
                                var a=ui.Root.InverseTransformPoint(text.transform.TransformPoint(c.bottomLeft));
                                var b=ui.Root.InverseTransformPoint(text.transform.TransformPoint(c.topRight));
                                Check(a.x>=bounds.xMin-1&&b.x<=bounds.xMax+1&&a.y>=bounds.yMin-1&&b.y<=bounds.yMax+1,"字形边界 "+size+" "+state+" "+text.name);
                            }
                        }
                        var buttons=ui.Buttons.Values.Where(x=>x.gameObject.activeInHierarchy).ToArray();
                        var rects=new Rect[buttons.Length];
                        for(int i=0;i<buttons.Length;i++)
                        {
                            buttons[i].GetWorldCorners(corners);var a=ui.Root.InverseTransformPoint(corners[0]);var b=ui.Root.InverseTransformPoint(corners[2]);
                            rects[i]=Rect.MinMaxRect(a.x,a.y,b.x,b.y);
                            Check(bounds.Contains(a)&&bounds.Contains(b),"按钮边界 "+buttons[i].name);
                            for(int j=0;j<i;j++)Check(!rects[i].Overlaps(rects[j]),"按钮重叠 "+buttons[i].name+" / "+buttons[j].name);
                        }
                    }
                }
                finally{UnityEngine.Object.DestroyImmediate(owner);}
            }
            Debug.Log("[循光] 全屏布局 "+checks+"项通过：3种分辨率×9状态，地图比例、字形边界和按钮无重叠。");
        }
        [MenuItem(Menu+"自检规则",false,20)]
        public static void Verify()
        {
            int checks=0;
            void Check(bool ok,string message){if(!ok)throw new InvalidOperationException("循光自检失败："+message);checks++;}
            var m=new CorridorModel();
            Check(CorridorModel.Rooms.Length==7&&CorridorModel.Walls.Length==4&&CorridorModel.Floors.Length==11,"上层连续平台地图");
            Check(m.Mirrors.Length==5&&CorridorModel.Plates.Length==2&&CorridorModel.Ladders.Length==4,"v11机关");
            Check(m.Allowed(m.Player),"起点可行动");Check(m.Rays.Count==1&&m.Rays[0].Hit==0,"未启用镜子截断光线");
            Check(!m.Allowed(new Vector2(700,2280)),"房间外禁止");
            Check(!m.Allowed(new Vector2(345,1640)),"实墙禁止");
            m.Start();for(int i=0;i<48;i++)m.Tick(1f/120,default);
            Check(!m.MoonStarted&&m.MoonAlpha==0,"开场展示入口时无月光");
            for(int i=0;i<240;i++){m.Tick(1f/120,default);if(m.MoonAlpha>0&&m.MoonAlpha<1)Check(m.CameraY>960,"月光渐亮在上层离开视野后");}
            Check(m.Intro==0&&m.MoonAlpha==1&&m.Player.y==2280,"仍在起点时月光已稳定");
            m.Player=new Vector2(470,2280);m.Interact();Check(m.Editing==0&&m.Mirrors[0].Active,"发现并启用镜子");
            m.Adjust(500,135);m.Commit();Check(m.Rays.Count>=2&&m.Rays[1].B.y<m.Rays[1].A.y,"135度镜反射向上");
            m.Undo();Check(Mathf.Abs(m.Mirrors[0].Angle-17)<.001f,"单次撤销");
            m.Adjust(500,135);m.Commit();m.Interact();m.Safe=new Vector2(470,2280);m.Player=new Vector2(800,2200);m.Recover();
            Check(m.Player==m.Safe&&m.Mirrors[0].Angle==135,"黑暗回退保留光路");
            m.Player=new Vector2(260,1820);m.Interact();Check(m.Editing==2,"操作带轮镜座");
            m.Adjust(999,390);m.Commit();Check(m.Mirrors[2].X==400&&Mathf.Abs(m.Mirrors[2].Angle-30)<.001f,"推移边界与角度归一化");
            m.Undo();Check(m.Mirrors[2].X==260&&m.Player.x==217,"镜座撤销同步角色");
            m.Interact();m.SetPaused(true);var p=m.Player;m.Tick(.05f,new CorridorModel.Input{Horizontal=1});Check(m.Player==p,"暂停冻结");m.SetPaused(false);
            m.Player=new Vector2(910,1040);m.Climbing=true;for(int i=0;i<180;i++)m.Tick(1f/120,default);
            Check(m.MoonStarted&&m.MoonAlpha==1,"到达上层前月光已存在，不因靠近渐亮");
            Check(m.Allowed(new Vector2(CorridorUpperLayout.MoonX,500)),"月光梯可行动");
            m.Player=new Vector2(129,940);Check(m.Endpoint()=="A"&&m.Route==null,"出口不自动选择");m.Interact();Check(m.Route=="A","A出口无剧情前置条件");
            p=m.Player;m.Tick(.05f,new CorridorModel.Input{Horizontal=1});Check(m.Player==p,"结束冻结");
            m.Reset();m.Start();m.SkipIntro();Check(m.MoonAlpha==1&&m.CameraY>960,"跳过镜头也在视野外完成月光变化");m.Player=new Vector2(CorridorUpperLayout.MoonX,300);m.Interact();Check(m.Route=="B","B出口无剧情前置条件");
            m.Reset();Check(m.Stars.Count==0&&m.Diary.Count==0&&!m.CanUndo&&!m.MoonStarted,"重置本轮状态");
            Debug.Log("[循光] "+checks+"项规则自检通过。地图/光路/操作/暂停/月光/出口；完整移动通关另作运行验证。");
        }
    }
}
