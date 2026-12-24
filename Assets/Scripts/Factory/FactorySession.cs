using System;
using UnityEngine;

namespace University.Factory
{
    public enum FactoryPanel { Order, None, Terminal, Manual, Pause, Restart, Complete, Trace }
    public sealed class FactorySession
    {
        public FactoryModel Model {get;private set;}=new FactoryModel();
        public Vector2 Player=FactoryLayout.Start,Camera=new Vector2(1000,700),Facing=Vector2.up;
        public bool Overview=true,Crt=true,Started,Paused;
        public int Remote=-1,Area,Machine,View,Speed=2,ManualPage,LogPage;
        public FactoryPanel Panel=FactoryPanel.Order;
        public FactoryModel.Config Draft;
        public string Selected,Message="",Error="";
        public float MessageTime,OrderCut=-1;
        public int UiRevision;
        FactoryPanel _manualReturn;bool _manualPaused;
        public struct Interaction { public int Kind,Index,Area,Target;public float Score;public string Name;public Vector2 Position; }
        public int PlayerRegion=>FactoryLayout.Region(Player);
        public int ViewRegion=>Remote<0?PlayerRegion:Remote;
        public bool CanMove=>Started&&!Paused&&Panel==FactoryPanel.None;
        public void Tell(string text){Message=text;MessageTime=5;UiRevision++;}
        public void Receive(){if(Started||OrderCut>=0)return;OrderCut=Crt?0:.4f;UiRevision++;}
        public void Reset(){Model=new FactoryModel();Player=FactoryLayout.Start;Camera=new Vector2(1000,700);Facing=Vector2.up;Overview=true;Remote=-1;Started=Paused=false;Panel=FactoryPanel.Order;Selected=null;OrderCut=-1;Error="";UiRevision++;}
        public void Tick(float dt,Vector2 movement)
        {
            if(OrderCut>=0){OrderCut+=dt;if(OrderCut>=.4f){Started=true;Panel=FactoryPanel.None;Paused=false;OrderCut=-1;Tell("WASD 移动至中央总电闸，按 F 接通电源");}}
            if(CanMove){Model.Tick(dt*Speed);MessageTime=Mathf.Max(0,MessageTime-dt);
                if(movement.sqrMagnitude>0){Remote=-1;Facing=movement.normalized;var delta=Facing*(235*dt);var p=Player+new Vector2(delta.x,0);if(FactoryLayout.CanStand(p))Player=p;p=Player+new Vector2(0,delta.y);if(FactoryLayout.CanStand(p))Player=p;}}
            int region=ViewRegion;var target=Overview?new Vector2(1000,700):new Vector2(region%2*1000+500,region/2*700+350);
            if(!Overview&&Remote<0)target+=new Vector2(Mathf.Clamp(Player.x-target.x,-160,160),Mathf.Clamp(Player.y-target.y,-160,160))*.55f;
            Camera=Vector2.Lerp(Camera,target,1-Mathf.Exp(-dt*8));
        }
        public Interaction? Nearby()
        {
            if(!CanMove||Remote>=0)return null;Interaction? best=null;
            void Offer(int kind,int index,int area,int target,float score,string name,Vector2 pos){if(best==null||score<best.Value.Score)best=new Interaction{Kind=kind,Index=index,Area=area,Target=target,Score=score,Name=name,Position=pos};}
            float d=Vector2.Distance(Player,FactoryLayout.Breaker);if(d<60)Offer(0,0,-1,-1,Mathf.Max(0,d-25),"总电闸",FactoryLayout.Breaker);
            for(int i=0;i<4;i++){d=Vector2.Distance(Player,FactoryLayout.Terminals[i]);if(d<88)Offer(1,i,i,-1,Mathf.Max(0,d-18),(i==2?"04":i==3?"03":(i+1).ToString("00"))+" "+FactoryLayout.Areas[i],FactoryLayout.Terminals[i]);}
            int[] ids={3,4,5,7};for(int i=0;i<4;i++){var r=FactoryLayout.Machines[ids[i]];d=Vector2.Distance(Player,new Vector2(Mathf.Clamp(Player.x,r.x,r.xMax),Mathf.Clamp(Player.y,r.y,r.yMax)));if(d<58)Offer(2,i,i==3?2:1,i==3?-1:i,d,i==0?"A 槽":i==1?"B 槽":i==2?"组合台":"不合格品回收箱",r.center);}
            for(int i=0;i<FactoryLayout.Belts.Count;i++){var b=FactoryLayout.Belts[i];var a=FactoryLayout.Visual(b.A);var z=FactoryLayout.Visual(b.B);d=FactoryLayout.SegmentDistance(Player,a,z);if(d<55)Offer(3,i,b.Area,-1,d+18,b.Name,(a+z)*.5f);}return best;
        }
        public int CleanupCount(Interaction t)
        {
            if(t.Kind==3){int n=0;foreach(var e in Model.Entities)if(FactoryLayout.BeltAt(e.Route,e.Distance)==t.Index)n++;return n;}
            if(t.Kind!=2)return 0;if(t.Index<2)return Model.Bins[t.Index].Count;if(t.Index==2)return (Model.CurrentWork?.Parts.Count??0)+(Model.Assembly!=null?1:0);return Model.Rejects.Count;
        }
        public void Interact()
        {
            var target=Nearby();if(target==null)return;var t=target.Value;
            if(t.Kind==0){Model.SetPower(!Model.Power);Tell(Model.Power?"总电源已接通 · 各机台独立启动":"总电源已断开 · 物料与程序保留");}
            else if(t.Kind==1)OpenTerminal(t.Index);
            else Tell(t.Name+" · 已清理 "+(t.Kind==3?Model.ClearBelt(t.Index):Model.ClearLocal(t.Area,t.Target))+" 件");
        }
        public void OpenTerminal(int area)
        {
            if(!CanMove||Remote>=0||Vector2.Distance(Player,FactoryLayout.Terminals[area])>90)return;
            Panel=FactoryPanel.Terminal;Area=area;Machine=FactoryLayout.AreaMachines[area][0];View=LogPage=0;Draft=Model.Settings.Copy();Error="";UiRevision++;
        }
        public bool Save()
        {
            if(Panel!=FactoryPanel.Terminal)return false;try{Model.Configure(Machine,Draft);Error="已保存 · 在途物料保留";UiRevision++;return true;}catch(ArgumentException e){Error=e.Message;UiRevision++;return false;}
        }
        public void SwitchMachine(int machine){if(!Save())return;Machine=machine;Draft=Model.Settings.Copy();Error="";UiRevision++;}
        public void ToggleMachine(){if(!Save())return;Model.ToggleMachine(Machine);UiRevision++;}
        public void Close(){if(Panel==FactoryPanel.Manual){Panel=_manualReturn;Paused=_manualPaused;}else if(Panel==FactoryPanel.Trace){Panel=FactoryPanel.None;}else if(Panel==FactoryPanel.Terminal){Panel=FactoryPanel.None;Draft=null;}else if(Panel==FactoryPanel.Pause){Paused=false;Panel=FactoryPanel.None;}UiRevision++;Error="";}
        public void Manual(int page=0){if(!Started)return;_manualReturn=Panel;_manualPaused=Paused;ManualPage=page;Panel=FactoryPanel.Manual;UiRevision++;}
        public void Pause(){if(!Started)return;if(Panel==FactoryPanel.None||Panel==FactoryPanel.Pause){Paused=!Paused;Panel=Paused?FactoryPanel.Pause:FactoryPanel.None;UiRevision++;}}
        public void Finish(){if(Panel!=FactoryPanel.Terminal||Area!=2||Remote>=0||Vector2.Distance(Player,FactoryLayout.Terminals[2])>90||Model.Accepted<30)return;Panel=FactoryPanel.Complete;Paused=true;UiRevision++;}
        public void Continue(){if(Panel==FactoryPanel.Complete){Panel=FactoryPanel.None;Paused=false;UiRevision++;}}
        public void SetView(bool overview,int remote=-1){Overview=overview;Remote=overview?-1:remote;UiRevision++;}
        public void MoveView(int dx,int dy){if(Overview)return;int r=ViewRegion,x=r%2+dx,y=r/2+dy;if(x<0||x>1||y<0||y>1)return;SetView(false,x+y*2==PlayerRegion?-1:x+y*2);}
    }
}
