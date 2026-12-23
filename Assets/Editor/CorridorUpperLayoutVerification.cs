using System;
using UnityEditor;
using UnityEngine;
using University.Corridor;

namespace University.EditorTools
{
    internal static class CorridorUpperLayoutVerification
    {
        internal static void Solve(CorridorModel m)
        {
            float[] angles={135,45,73.15497f,CorridorUpperLayout.ApproachMirrorAngle,CorridorUpperLayout.ReferenceMirrorAngle};
            for(int i=0;i<m.Mirrors.Length;i++){m.Mirrors[i].Active=true;m.Mirrors[i].Angle=angles[i];}
            m.Mirrors[2].X=400;m.Rebuild();
        }
        [MenuItem("Tools/循光回廊/定位上层白盒（运行中）",true)]
        static bool CanPreview()=>EditorApplication.isPlaying&&UnityEngine.SceneManagement.SceneManager.GetActiveScene().path==CorridorTools.ScenePath;
        [MenuItem("Tools/循光回廊/定位上层白盒（运行中）",false,10)]
        static void Preview()
        {
            if(!CanPreview())return;
            var director=UnityEngine.Object.FindAnyObjectByType<CorridorDirector>();
            if(director==null||director.Model==null)return;
            var m=director.Model;m.Reset();m.Start();m.SkipIntro();Solve(m);
            m.Player=m.Safe=new Vector2(CorridorUpperLayout.WindowX,CorridorUpperLayout.FloorY);
            m.CameraY=m.CameraTarget;director.Open(CorridorPanel.None);director.UI.Refresh(m,0);
            Debug.Log("[循光] 已定位上层布局：仅重置当前运行中的本关并接通参考光路，无剧情触发，不保存场景或全局存档。");
        }
        [MenuItem("Tools/循光回廊/自检上层布置",false,23)]
        public static void Verify()
        {
            int checks=0;
            void Check(bool ok,string message){if(!ok)throw new InvalidOperationException("上层布置检查失败："+message);checks++;}
            var m=new CorridorModel();m.Start();m.SkipIntro();Solve(m);
            Check(m.Rays.Count==8&&m.Rays[6].Hit==6,"固定反光物接通");
            var w=CorridorUpperLayout.WindowRect;var plate=CorridorModel.Plates[1];
            Check(w.xMax<CorridorUpperLayout.PosterX-20&&w.xMax<plate.X,"窗左海报右、反光物位于舞台右侧");
            Check(CorridorUpperLayout.PosterX-CorridorUpperLayout.WindowX>64,"预留独立交互间距");
            float personHeight=36;
            float glassLeft=plate.X-plate.Length*.5f*Mathf.Abs(Mathf.Cos(plate.Angle*Mathf.Deg2Rad))-4;
            float glassBottom=plate.Y+plate.Length*.5f*Mathf.Abs(Mathf.Sin(plate.Angle*Mathf.Deg2Rad))+4;
            Check(w.height>=w.width&&w.width<100,"窗户收窄增高");
            Check(940-(w.yMax+5)>=personHeight*.5f&&940-(w.yMax+5)<=personHeight*.65f,"窗台在腰肘高度");
            Check(glassLeft-(w.xMax+16)>=personHeight,"侧置玻璃与打开窗扇保持净空");
            Check(glassLeft-CorridorUpperLayout.PosterRect.xMax>=personHeight,"侧置玻璃与海报保持净空");
            Check(glassLeft>820&&940-glassBottom>=personHeight*.5f,"玻璃在主平台外、底端高于地面");
            Check(940-CorridorUpperLayout.PosterRect.y>=personHeight&&940-CorridorUpperLayout.PosterRect.y<=personHeight*1.2f,"海报含支架约一个人高");
            Check(CorridorUpperLayout.MoonX<320&&CorridorUpperLayout.MoonLeft+CorridorUpperLayout.MoonWidth<w.xMin-100,"梯子左移并留窗前空间");
            Check(m.Allowed(new Vector2(CorridorUpperLayout.MoonX,500))&&!CorridorModel.Inside(new Vector2(462,200)),"新月光通道可用、旧通道已迁移");
            for(int x=100;x<=820;x+=5)
            {
                Check(m.Allowed(new Vector2(x,940)),"整段主平台脚底可通行 "+x);
                bool supported=false;foreach(var f in CorridorModel.Floors)if(f.y==940&&x>=f.x&&x<=f.x+f.z)supported=true;
                Check(supported,"主平台连续无洞 "+x);
            }
            foreach(float x in new[]{CorridorUpperLayout.PosterX,CorridorUpperLayout.WindowX})
            {
                m.Player=m.Safe=new Vector2(x,940);m.Grounded=true;m.Climbing=false;m.VelocityY=0;
                m.Interact();for(int i=0;i<60;i++)m.Tick(1f/120,default);
                Check(m.CanPlay&&m.Editing==-1&&m.Route==null&&m.RecoveryCount==0,"物件附近无自动演出或锁输入");
            }
            Check(m.LitAt(new Vector2(CorridorUpperLayout.WindowX-30,922))&&m.LitAt(new Vector2(CorridorUpperLayout.WindowX+60,922)),"窗前双人空间可用");
            var bounds=CorridorUpperLayout.PerformanceBounds;
            void CheckFullArea(string label,int spacing)
            {
                for(float y=bounds.yMin;y<=bounds.yMax;y+=spacing)
                    for(float x=bounds.xMin;x<=bounds.xMax;x+=spacing)
                        Check(m.BeamAt(new Vector2(x,y)),label+" 区域光照 "+x+","+y);
            }
            void CheckDarkBackground(string label)
            {
                for(int x=360;x<=760;x+=16)
                    for(int y=560;y<=720;y+=16)
                        Check(!m.LitAt(new Vector2(x,y)),label+" 上方背景保持黑暗 "+x+","+y);
                for(int x=360;x<=760;x+=16)
                    Check(!m.LitAt(new Vector2(x,1040)),label+" 平台下方不铺亮 "+x);
                Check(m.LitAt(new Vector2(CorridorUpperLayout.MoonX,600)),label+" 月光从上方黑暗中落下");
            }
            CheckFullArea("参考角度",8);CheckDarkBackground("参考角度");
            for(int offset=-4;offset<=4;offset++)
            {
                m.Mirrors[4].Angle=CorridorUpperLayout.ReferenceMirrorAngle+offset*.25f;m.Rebuild();
                Check(m.Rays.Exists(r=>r.Radius==CorridorUpperLayout.ReflectedLightRadius),"±1度内仍接通宽光束 "+offset);
                CheckFullArea("容差 "+offset,16);CheckDarkBackground("容差 "+offset);
            }
            m.Mirrors[4].Angle=CorridorUpperLayout.ReferenceMirrorAngle;m.Rebuild();
            for(int i=0;i<m.Rays.Count;i++)Check(m.Rays[i].Radius==(i==7?CorridorUpperLayout.ReflectedLightRadius:CorridorModel.LightRadius),"仅上层玻璃出射光变宽 "+i);
            m.Player=m.Safe=new Vector2(CorridorUpperLayout.UpperMirrorX,1040);m.Interact();
            Check(m.Editing==4,"梯口镜子可操作");
            int revision=m.LightRevision;
            m.Adjust(m.Mirrors[4].X,0);m.Commit();
            Check(!m.Rays.Exists(r=>r.Radius>CorridorModel.LightRadius),"调离玻璃后无宽光束");
            Check(!m.LitAt(new Vector2(CorridorUpperLayout.WindowX,800)),"断光后窗前背景恢复变暗");
            Check(m.LightRevision>revision,"断光使遮罩缓存失效");
            Check(m.MoonAlpha==1&&m.LitAt(new Vector2(CorridorUpperLayout.MoonX,500)),"断光不改变B通道月光");
            m.Undo();Check(m.Rays.Exists(r=>r.Radius>CorridorModel.LightRadius),"撤销恢复宽光束");
            CheckFullArea("撤销",16);m.Interact();
            var fresh=new CorridorModel();
            Check(!fresh.Rays.Exists(r=>r.Radius>CorridorModel.LightRadius)&&!fresh.LitAt(new Vector2(CorridorUpperLayout.WindowX,800)),"开场不提前亮区");
            Check(m.Allowed(new Vector2(910,1040)),"调镜落脚点可行动");
            foreach(string route in new[]{"A","B"})
            {
                var n=new CorridorModel();n.Start();n.SkipIntro();
                n.Player=route=="A"?new Vector2(129,940):new Vector2(CorridorUpperLayout.MoonX,300);n.Interact();
                Check(n.Route==route,"出口不要求剧情前置 "+route);
            }
            Debug.Log("[循光] 上层布置 "+checks+"项通过：连续平台、有限演出光带、上下背景黑暗、±1度容差、断光/撤销与无剧情门槛。");
        }
    }
}
