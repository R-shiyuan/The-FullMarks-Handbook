using System;
using UnityEditor;
using UnityEngine;
using University.Corridor;

namespace University.EditorTools
{
    // Deterministic regression, no scene mutations, no teleporting along the successful route.
    internal static class CorridorTraversalVerification
    {
        [MenuItem("Tools/循光回廊/自检连续通关",false,21)]
        public static void Verify()
        {
            int checks=0;
            void Check(bool ok,string message){if(!ok)throw new InvalidOperationException("循光通关检查失败："+message);checks++;}
            foreach(string route in new[]{"A","B"})
            {
                var m=new CorridorModel();m.Start();m.SkipIntro();
                void Tick(float h=0,float v=0)=>m.Tick(1f/120,new CorridorModel.Input{Horizontal=h,Vertical=v});
                void Walk(float x)
                {
                    for(int i=0;i<1500&&Mathf.Abs(m.Player.x-x)>1.6f;i++)Tick(Mathf.Sign(x-m.Player.x));
                    Check(Mathf.Abs(m.Player.x-x)<=1.6f&&m.RecoveryCount==0,"步行至 "+x);
                }
                void Climb(float y)
                {
                    for(int i=0;i<2000&&Mathf.Abs(m.Player.y-y)>1.5f;i++)Tick(0,Mathf.Sign(y-m.Player.y));
                    Check(Mathf.Abs(m.Player.y-y)<=1.5f&&m.RecoveryCount==0,"攀爬至 "+y);
                }
                void Angle(int mirror,float a,float x=-1)
                {
                    m.Interact();Check(m.Editing==mirror,"靠近操作镜子 "+mirror);
                    m.Adjust(x<0?m.Mirrors[mirror].X:x,a);m.Commit();m.Interact();
                    Check(m.Editing==-1&&m.Mirrors[mirror].Active,"松开镜子 "+mirror);
                }
                void Jump(float x,float y)
                {
                    m.Jump();bool airborne=false;
                    for(int i=0;i<400;i++)
                    {
                        Tick(Mathf.Abs(m.Player.x-x)>1.6f?Mathf.Sign(x-m.Player.x):0);
                        if(!m.Grounded)airborne=true;if(airborne&&m.Grounded)break;
                    }
                    Check(airborne&&m.Grounded&&Mathf.Abs(m.Player.y-y)<.1f&&m.RecoveryCount==0,"跳跃至平台 "+y);
                }
                Walk(470);Angle(0,135);Walk(500);Climb(1820);Angle(1,45);
                Walk(260);Angle(2,73.15497f,400);Walk(490);
                Jump(583,1760);Jump(671,1660);Jump(745,1640);Jump(850,1620);
                Walk(885);Angle(3,CorridorUpperLayout.ApproachMirrorAngle);Walk(910);Climb(1040);
                Check(m.Rays.Exists(r=>r.Hit==4),"沿上楼光路已命中最后一面镜子");
                m.Interact();Check(m.Editing==4,"爬梯出口可就地操作最后镜子");
                for(int i=0;i<1000&&Mathf.Abs(m.Mirrors[4].Angle-CorridorUpperLayout.ReferenceMirrorAngle)>.08f;i++)
                    m.Tick(1f/120,new CorridorModel.Input{Rotation=Mathf.Sign(CorridorUpperLayout.ReferenceMirrorAngle-m.Mirrors[4].Angle),Slow=true});
                Check(Mathf.Abs(m.Mirrors[4].Angle-CorridorUpperLayout.ReferenceMirrorAngle)<=.08f,"实际慢调输入接通、无需写入精确答案");
                m.Commit();m.Interact();
                Check(m.Rays.Count==8&&m.Rays[6].Hit==6,"两处固定反光物接通");
                Walk(850);Jump(790,940);
                Walk(CorridorUpperLayout.PosterX);m.Interact();
                Check(m.CanPlay&&m.Route==null&&m.Editing==-1,"海报处无剧情或锁输入");
                Walk(CorridorUpperLayout.WindowX);m.Interact();
                Check(m.CanPlay&&m.Route==null&&m.Editing==-1,"窗前无剧情或出口门槛");
                Walk(510);
                for(int i=0;i<180;i++)Tick();
                Check(m.MoonAlpha==1,"返回上层时月光已稳定，不再渐亮");
                if(route=="A"){Walk(400);Walk(129);}
                else{Walk(CorridorUpperLayout.MoonX);Climb(300);}
                Check(m.Endpoint()==route&&m.Route==null,"出口必须互动确认 "+route);
                m.Interact();Check(m.Route==route&&m.RecoveryCount==0,"全程无回退抵达 "+route);
                Check(m.Stars.Count>=3&&m.Book.Count==2&&m.Diary.Count>=5,"沿路收集与记录 "+route);
                var p=m.Player;Tick(1,1);Check(m.Player==p,"出口反馈冻结移动 "+route);
            }
            Debug.Log("[循光] 连续通关 "+checks+"项通过：A/B均从起点用移动、跳跃、攀爬和转镜抵达，全程无瞬移、无回退。");
        }
    }
}
