using System;
using System.IO;
using UnityEngine;
using University.Factory;

namespace University.EditorTools
{
    // Menu-driven regression follows this repository's no-asmdef editor check convention.
    public static class FactoryChecks
    {
        [Serializable] public sealed class Fixture { public float Delta; public Case[] Cases; }
        [Serializable] public sealed class Case { public string Name; public int Steps; public Command[] Commands; public Snapshot[] Checkpoints; }
        [Serializable] public sealed class Command { public int Step,Machine,Area,Target; public string Kind; public bool On; public FactoryModel.Config Config; }
        [Serializable] public sealed class Ids { public string[] Values; public string[] IdsList; }
        [Serializable] public sealed class Bin { public string[] Ids; }
        [Serializable] public sealed class Entity { public string Id; public int Stage,Route,Bucket,Glass,Metal; public float Distance,Speed; public bool Scanned; }
        [Serializable] public sealed class Audit { public string Id; public int Glass,Metal,Damaged; public bool Ok; public float Speed; }
        [Serializable] public sealed class Snapshot { public int Step,Accepted,Rejected,History; public string Assembly,Work; public Bin[] Bins; public Entity[] Entities; public Audit[] Audits; }
        static int _checks;
        static void Check(bool value,string label){_checks++;if(!value)throw new InvalidOperationException("Factory check failed: "+label);}
        public static string Run()
        {
            _checks=0;var fixture=JsonUtility.FromJson<Fixture>(File.ReadAllText("Docs/Prototypes/JuniorFactory-v9-checkpoints.json"));
            foreach(var item in fixture.Cases)
            {
                var m=new FactoryModel();
                for(int step=0;step<=item.Steps;step++)
                {
                    foreach(var a in item.Commands)if(a.Step==step)Apply(m,a);
                    foreach(var expected in item.Checkpoints)if(expected.Step==step)Compare(m,expected,item.Name+"@"+step);
                    if(step<item.Steps)m.Tick(fixture.Delta);
                }
            }
            Rules();return "流水线见习："+_checks+" 项检查通过；4组原型同输入场景、20个状态检查点及现场规则。";
        }
        static void Apply(FactoryModel m,Command a)
        {
            switch(a.Kind){case "power":m.SetPower(a.On);break;case "machine":m.ToggleMachine(a.Machine);break;case "configure":m.Configure(a.Machine,a.Config);break;case "clearLocal":m.ClearLocal(a.Area,a.Target);break;case "clearBelt":m.ClearBelt(a.Target);break;default:throw new InvalidOperationException(a.Kind);}
        }
        static string WorkIds(FactoryModel m)=>m.CurrentWork==null?"":string.Join(",",m.CurrentWork.Parts.ConvertAll(p=>p.Id));
        static void Compare(FactoryModel m,Snapshot x,string label)
        {
            Check(m.Accepted==x.Accepted&&m.Rejected==x.Rejected,label+" order");Check(m.History.Count==x.History,label+" history");
            Check((m.Assembly?.Id??"")==x.Assembly,label+" assembly");Check(WorkIds(m)==x.Work,label+" partial work");
            for(int b=0;b<2;b++)Check(string.Join(",",m.Bins[b].ConvertAll(p=>p.Id))==string.Join(",",x.Bins[b].Ids),label+" bin "+b);
            Check(m.Entities.Count==x.Entities.Length,label+" entity count");
            for(int i=0;i<x.Entities.Length;i++)
            {
                var a=m.Entities[i];var e=x.Entities[i];Check(a.Id==e.Id&&a.Stage==e.Stage&&a.Route==e.Route&&a.Bucket==e.Bucket&&a.Glass==e.Glass&&a.Metal==e.Metal&&a.Scanned==e.Scanned,label+" entity "+i+" identity/stage/data");
                Check(Mathf.Abs(a.Distance-e.Distance)<.02f&&a.Speed==e.Speed,label+" entity "+i+" motion");
            }
            Check(m.Audits.Count==x.Audits.Length,label+" audit count");
            for(int i=0;i<x.Audits.Length;i++){var a=m.Audits[i];var e=x.Audits[i];Check(a.Id==e.Id&&a.Glass==e.Glass&&a.Metal==e.Metal&&a.Damaged==e.Damaged&&a.Ok==e.Ok&&a.Speed==e.Speed,label+" audit "+i);}
        }
        static FactoryModel Ready(){var m=new FactoryModel();m.SetPower(true);for(int i=0;i<7;i++)m.ToggleMachine(i);return m;}
        static FactoryModel.Cargo BinPart(FactoryModel m,int type,int bin){var p=m.Spawn(type);m.Entities.Remove(p);p.Active=false;m.Bins[bin].Add(p);return p;}
        static void Rules()
        {
            Check(FactoryModel.Compare(2d,0,"2")&&!FactoryModel.Compare("glass",0,"2"),"typed numeric comparison");
            Check(FactoryModel.Compare(true,0,"true")&&!FactoryModel.Compare(null,1,"true"),"boolean/missing comparison");
            Check(FactoryLayout.BeltIds[0][2]==FactoryLayout.BeltIds[1][2],"shared belt identity");
            var m=Ready();var p=m.Spawn(0);m.Scan(p);var c=m.Settings.Copy();c.ScanField=0;m.Configure(2,c);Check(p.Data.Count==1&&p.Data.ContainsKey(2),"scan snapshot");
            int before=m.Entities.Count;float t=m.Time;m.SetPower(false);m.Tick(.1f);Check(m.Time==t&&m.Entities.Count==before,"power retains state");
            m=Ready();BinPart(m,0,0);m.Assemble(0);Check(m.CurrentWork.Parts.Count==1&&m.CurrentWork.Step==1,"partial work retained");
            c=m.Settings.Copy();c.Count1=2;m.Configure(4,c);Check(m.CurrentWork.Count1==1,"started batch program snapshot");BinPart(m,1,1);m.Assemble(0);Check(m.Assembly.Glass==1&&m.Assembly.Metal==1,"old batch finishes unchanged");
            m.Assemble(1.2f);BinPart(m,0,0);m.Assemble(0);Check(m.CurrentWork.Parts.Count==0&&m.CurrentWork.Count1==2,"next batch gets new recipe");
            c=m.Settings.Copy();c.Count1=1;m.Configure(4,c);Check(m.CurrentWork==null,"unstarted batch refreshes");
            m=Ready();var box=new FactoryModel.Cargo{Id="test",Box=true,Stage=2,Route=4,Distance=FactoryLayout.Lengths[4],Speed=170,Glass=2,Metal=1};m.Entities.Add(box);m.Tick(.0625f);
            Check(box.Stage==3&&box.Speed==300,"transport entry snapshot");c=m.Settings.Copy();c.TransportSpeed=160;m.Configure(5,c);Check(box.Speed==300,"in-flight speed not rewritten");
            m.ToggleMachine(5);float distance=box.Distance;m.Tick(.0625f);Check(box.Distance==distance,"transport local stop");m.ToggleMachine(5);m.Deliver(box);Check(m.Rejected==1&&m.Audits[0].Damaged==1,"old fast box still damaged");
            var safe=new FactoryModel.Cargo{Id="safe",Glass=2,Metal=1,Speed=180};m.Deliver(safe);Check(m.Accepted==1,"safe boundary 180");
            m=Ready();BinPart(m,0,0);BinPart(m,1,1);m.ClearLocal(1,0);Check(m.Bins[0].Count==0&&m.Bins[1].Count==1,"local bin clear isolation");
            m.Spawn(0);m.Spawn(1);m.ClearBelt(FactoryLayout.BeltIds[0][0]);Check(m.Entities.Count==1&&m.Entities[0].Type==1&&m.Bins[1].Count==1,"belt cleanup isolation");
            var s=new FactorySession();s.Crt=false;s.Receive();s.Tick(.01f,Vector2.zero);Check(s.CanMove,"receive order");s.OpenTerminal(0);Check(s.Panel==FactoryPanel.None,"no remote terminal");
            s.Player=FactoryLayout.Terminals[0];s.OpenTerminal(0);Check(s.Panel==FactoryPanel.Terminal,"onsite terminal");s.Draft.Glass=4;s.Close();Check(s.Model.Settings.Glass==2,"close discards unsaved draft");
            s.SetView(false,1);s.Interact();Check(s.Panel==FactoryPanel.None,"remote observation cannot operate");s.Tick(.01f,Vector2.right);Check(s.Remote==-1,"movement returns camera");
            s.Player=FactoryLayout.Terminals[2];s.OpenTerminal(2);s.Finish();Check(s.Panel==FactoryPanel.Terminal,"early delivery blocked");
            for(int i=0;i<30;i++)s.Model.Deliver(new FactoryModel.Cargo{Id="ok"+i,Glass=2,Metal=1,Speed=160});Check(s.Panel==FactoryPanel.Terminal,"target does not auto finish");s.Finish();Check(s.Panel==FactoryPanel.Complete,"onsite confirmed delivery");
            for(int i=0;i<4;i++){var terminal=FactoryLayout.Terminals[i];Check(FactoryLayout.CanStand(terminal),"terminal reachable "+i);}
        }
    }
}
