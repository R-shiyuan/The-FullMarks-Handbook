using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace University.Factory
{
    // Native port of FactoryV5, the simulator actually instantiated by approved v9.
    public sealed class FactoryModel
    {
        public const int Target=30,BinCapacity=10,InputCapacity=16;
        public const float PartGap=34,BoxGap=64;
        [Serializable]
        public sealed class Config
        {
            public int Glass=2,Metal=1,ScanField=2,SortField=0,Operator,Yes,No=1,Take1,Count1=1,Take2=1,Count2=1,TransportSpeed=300;
            public string Value="glass";
            public Config Copy()=>(Config)MemberwiseClone();
        }
        public sealed class Entry { public float Time; public string Kind,Text,Id; public int Area; }
        public sealed class Cargo
        {
            public string Id;public bool Box,Fragile,Scanned,Active=true,Shaking;
            public int Type,Route,Stage,Bucket,Glass,Metal,Damaged;
            public float Distance,Speed,Weight;public string Wait;
            public readonly Dictionary<int,object> Data=new Dictionary<int,object>();
            public readonly List<Entry> Trace=new List<Entry>();
            public readonly List<string> Parts=new List<string>();
        }
        public sealed class Work
        {
            public readonly List<Cargo> Parts=new List<Cargo>();public int Step,Take1,Count1,Take2,Count2;
        }
        public sealed class Audit
        {
            public string Id;public float Time,Speed;public int Glass,Metal,Damaged;public bool Ok;
            public readonly List<string> Parts=new List<string>();public readonly List<Entry> Trace=new List<Entry>();
        }
        public Config Settings {get;private set;}=new Config();
        public bool Power {get;private set;}
        public readonly bool[] Machines=new bool[7];
        public float Time {get;private set;}
        public int Accepted {get;private set;} public int Rejected {get;private set;}
        public int Revision {get;private set;}
        int _sequence;readonly float[] _feedClock=new float[2];
        public readonly List<Cargo> Entities=new List<Cargo>();
        public readonly List<Cargo>[] Bins={new List<Cargo>(),new List<Cargo>()};
        public readonly List<Entry> Events=new List<Entry>();
        public readonly List<Entry>[] Logs={new List<Entry>(),new List<Entry>(),new List<Entry>(),new List<Entry>()};
        public readonly List<Audit> Audits=new List<Audit>();
        public readonly List<string> Rejects=new List<string>();
        public readonly Dictionary<string,Cargo> History=new Dictionary<string,Cargo>();
        readonly Queue<string> _historyOrder=new Queue<string>();
        public readonly string[] Waits=new string[7];
        public Work CurrentWork {get;private set;}
        public Cargo Assembly {get;private set;}
        public float AssemblyRemaining {get;private set;}
        public int LastGate;
        public string Status=>!Power?"总电闸断开 · 物料与程序保留":Accepted>=Target?"订单已满30份 · 请到04终端确认":"整线通电 · "+Array.FindAll(Machines,x=>x).Length+"/7台机器开启";
        public FactoryModel(){AddEvent("任务","订单：实验套件×30，每箱玻璃件×2、金属件×1，完整送达。");}
        public static string FieldName(int f)=>f==0?"类型":f==1?"易碎":"重量";
        public static string Material(int type)=>type==0?"玻璃件":"金属件";
        public static string ValueName(object value)=>value==null?"未读取":value is bool b?(b?"是":"否"):value is string s?(s=="glass"?"玻璃件":s=="metal"?"金属件":s):Convert.ToString(value,CultureInfo.InvariantCulture);
        public static bool Compare(object value,int op,string input)
        {
            if(value==null)return false;
            object rhs=input.Trim();if((string)rhs=="true")rhs=true;else if((string)rhs=="false")rhs=false;
            else if(input.Trim().Length>0&&double.TryParse(input,NumberStyles.Float,CultureInfo.InvariantCulture,out double n))rhs=n;
            bool equal=value is double v&&rhs is double r?v==r:value.Equals(rhs);
            if(op==0)return equal;if(op==1)return !equal;
            return value is double a&&rhs is double c&&(op==2?a>c:a<c);
        }
        public void AddEvent(string kind,string text,string id=null,int area=-1)
        {
            var e=new Entry{Time=Time,Kind=kind,Text=text,Id=id,Area=area};Events.Insert(0,e);if(Events.Count>60)Events.RemoveAt(60);
            if(area>=0){Logs[area].Insert(0,e);if(Logs[area].Count>100)Logs[area].RemoveAt(100);}Revision++;
        }
        void Trace(Cargo e,string text){e.Trace.Add(new Entry{Time=Time,Text=text});}
        void Remember(Cargo e){History.Add(e.Id,e);_historyOrder.Enqueue(e.Id);}
        public static void Validate(Config c)
        {
            foreach(int n in new[]{c.Glass,c.Metal,c.Count1,c.Count2})if(n<1||n>4)throw new ArgumentException("供料数量与每步取件数须为1～4的整数");
            if(c.ScanField<0||c.ScanField>2||c.SortField<0||c.SortField>2)throw new ArgumentException("请选择有效字段");
            foreach(int s in new[]{c.Yes,c.No,c.Take1,c.Take2})if(s<0||s>1)throw new ArgumentException("请选择A槽或B槽");
            if(c.Operator<0||c.Operator>(c.SortField==2?3:1))throw new ArgumentException("这个字段不支持该比较方式");
            if(c.SortField==2&&!double.TryParse(c.Value,NumberStyles.Float,CultureInfo.InvariantCulture,out double d))throw new ArgumentException("重量比较值需要填写数字（kg）");
            if(c.SortField==2&&(double.IsNaN(double.Parse(c.Value,CultureInfo.InvariantCulture))||double.IsInfinity(double.Parse(c.Value,CultureInfo.InvariantCulture))))throw new ArgumentException("重量须为有限数字");
            if(c.SortField==0&&c.Value!="glass"&&c.Value!="metal")throw new ArgumentException("类型请选择玻璃件或金属件");
            if(c.SortField==1&&c.Value!="true"&&c.Value!="false")throw new ArgumentException("易碎请选择是或否");
            if(c.TransportSpeed<80||c.TransportSpeed>360)throw new ArgumentException("运输速度须为80～360的整数");
        }
        // Only the edited machine is applied. Existing work takes a snapshot of its two statements.
        public void Configure(int machine,Config draft)
        {
            var next=Settings.Copy();
            switch(machine){case 0:next.Glass=draft.Glass;break;case 1:next.Metal=draft.Metal;break;case 2:next.ScanField=draft.ScanField;break;
                case 3:next.SortField=draft.SortField;next.Operator=draft.Operator;next.Value=draft.Value;next.Yes=draft.Yes;next.No=draft.No;break;
                case 4:next.Take1=draft.Take1;next.Count1=draft.Count1;next.Take2=draft.Take2;next.Count2=draft.Count2;break;
                case 5:next.TransportSpeed=draft.TransportSpeed;break;}
            Validate(next);Settings=next;
            if(machine==4&&CurrentWork!=null&&CurrentWork.Parts.Count==0)CurrentWork=null;
            AddEvent("配置","仅更新本机程序；在途物料与已开始的装箱批次保留。",null,FactoryLayout.MachineArea[machine]);
        }
        public void SetPower(bool on){Power=on;AddEvent("电闸",Status);}
        public void ToggleMachine(int key){Machines[key]=!Machines[key];Waits[key]=null;AddEvent("开关",FactoryLayout.MachineNames[key]+(Machines[key]?"已开启":"已关闭")+(Power?"":"；等待总电闸通电"),null,FactoryLayout.MachineArea[key]);}
        void Wait(int key,string reason,Cargo e=null){if(Waits[key]==reason)return;Waits[key]=reason;AddEvent("等待",FactoryLayout.MachineNames[key]+"："+reason,e?.Id,FactoryLayout.MachineArea[key]);}
        public string MachineState(int key)=>!Power?"未通电":!Machines[key]?"已关闭":Accepted>=Target&&(key==0||key==1||key==6)?"订单已满":Waits[key]??"工作中";
        public Cargo Spawn(int type)
        {
            var e=new Cargo{Id="P"+(++_sequence).ToString("000"),Type=type,Fragile=type==0,Weight=type==0?2:1,Route=type,Speed=190};
            Trace(e,"进入产线："+Material(type)+"，单件重量"+e.Weight+" kg，易碎"+(e.Fragile?"是":"否"));Entities.Add(e);Remember(e);AddEvent("进料",e.Id+" "+Material(type)+"进入进料带",e.Id,0);return e;
        }
        public void Scan(Cargo e){e.Scanned=true;int f=Settings.ScanField;e.Data[f]=f==0?(object)(e.Type==0?"glass":"metal"):f==1?(object)e.Fragile:(double)e.Weight;Trace(e,"扫描输出："+FieldName(f)+"="+ValueName(e.Data[f])+(f==2?" kg":""));AddEvent("扫描",e.Id+" · "+e.Trace[e.Trace.Count-1].Text,e.Id,0);}
        static void MoveStage(Cargo e,int stage,int route,float speed){e.Stage=stage;e.Route=route;e.Distance=0;e.Speed=speed;e.Wait=null;}
        bool Classify(Cargo e)
        {
            if(!Machines[3]){e.Wait="分拣机关闭";return false;}
            var c=Settings;e.Data.TryGetValue(c.SortField,out object read);
            if(read==null){e.Wait="缺少"+FieldName(c.SortField)+"数据";Wait(3,e.Id+" 未获得"+FieldName(c.SortField)+"，等待修改程序或现场清理",e);return false;}
            bool test=Compare(read,c.Operator,c.Value);int bucket=test?c.Yes:c.No;
            int inbound=0;foreach(var p in Entities)if(p.Stage==1&&p.Bucket==bucket)inbound++;
            if(Bins[bucket].Count+inbound>=BinCapacity){e.Wait=(bucket==0?"A":"B")+"槽缓冲已满";Wait(3,e.Wait,e);return false;}
            e.Bucket=bucket;Trace(e,"读取"+FieldName(c.SortField)+"="+ValueName(read)+"；判断"+(test?"成立":"不成立")+" → "+(bucket==0?"A":"B")+"槽");AddEvent("分流",e.Id+" · "+e.Trace[e.Trace.Count-1].Text,e.Id,1);Waits[3]=null;LastGate=bucket;MoveStage(e,1,2+bucket,165);return true;
        }
        bool AtEnd(Cargo e)
        {
            if(e.Stage==0)return Classify(e);
            if(e.Stage==1){if(Bins[e.Bucket].Count>=BinCapacity){e.Wait="料槽已满";return false;}e.Active=false;Bins[e.Bucket].Add(e);Trace(e,"进入"+(e.Bucket==0?"A":"B")+"槽");return true;}
            if(e.Stage==2){if(!Machines[5]){e.Wait="运输机关闭";return false;}foreach(var p in Entities)if(p.Stage==3&&p.Distance<BoxGap){e.Wait="运输入口等待前箱";return false;}MoveStage(e,3,5,Settings.TransportSpeed);Trace(e,"进入运输带，速度"+e.Speed+"单位/秒；本箱保持该速度至终点");AddEvent("运输",e.Id+" · "+e.Trace[e.Trace.Count-1].Text,e.Id,3);return true;}
            if(e.Stage==3){if(!Machines[6]||Accepted>=Target){e.Wait=Accepted>=Target?"订单已完成":"验收机关闭";return false;}e.Active=false;Deliver(e);return true;}return false;
        }
        public void Assemble(float dt)
        {
            if(!Machines[4])return;
            if(Assembly!=null){AssemblyRemaining=Mathf.Max(0,AssemblyRemaining-dt);if(AssemblyRemaining>0)return;
                foreach(var e in Entities)if(e.Stage==2&&e.Distance<BoxGap){Wait(4,"出箱口已满，保留装好的套件");return;}
                Assembly.Active=true;MoveStage(Assembly,2,4,170);Entities.Add(Assembly);Assembly=null;Waits[4]=null;return;}
            var c=Settings;if(CurrentWork==null)CurrentWork=new Work{Take1=c.Take1,Count1=c.Count1,Take2=c.Take2,Count2=c.Count2};var w=CurrentWork;
            while(w.Step<2){int slot=w.Step==0?w.Take1:w.Take2,count=w.Step==0?w.Count1:w.Count2;var bin=Bins[slot];if(bin.Count<count){Wait(4,"第"+(w.Step+1)+"行：等待"+(slot==0?"A":"B")+"槽 "+count+"件，现有"+bin.Count+"件；已取"+w.Parts.Count+"件");return;}
                var ids=new List<string>();for(int i=0;i<count;i++){w.Parts.Add(bin[0]);ids.Add(bin[0].Id);bin.RemoveAt(0);}w.Step++;AddEvent("取料","第"+w.Step+"行从"+(slot==0?"A":"B")+"槽取"+count+"件："+string.Join("、",ids),null,1);}
            var box=new Cargo{Id="B"+(++_sequence).ToString("000"),Box=true,Stage=4,Active=false};bool weightKnown=true;double weight=0;
            foreach(var p in w.Parts){if(p.Type==0)box.Glass++;else box.Metal++;box.Parts.Add(p.Id);box.Weight+=p.Weight;if(p.Data.TryGetValue(2,out object n))weight+=Convert.ToDouble(n);else weightKnown=false;Trace(p,"装入套件"+box.Id);}
            box.Fragile=box.Glass>0;box.Data[2]=weightKnown?(object)weight:null;box.Data[3]=(double)w.Parts.Count;
            Trace(box,"按程序取料："+(w.Take1==0?"A":"B")+"槽"+w.Count1+"件 → "+(w.Take2==0?"A":"B")+"槽"+w.Count2+"件");Trace(box,"实际装箱：玻璃×"+box.Glass+"、金属×"+box.Metal+"；实物总重"+box.Weight+" kg；扫描总重"+(weightKnown?weight+" kg":"未读取"));
            Remember(box);Assembly=box;AssemblyRemaining=1.2f;CurrentWork=null;Waits[4]=null;AddEvent("组合",box.Id+" · 玻璃×"+box.Glass+"、金属×"+box.Metal,box.Id,1);
        }
        public void Deliver(Cargo e)
        {
            if(e.Speed>180&&e.Glass>0){e.Damaged=1;Trace(e,"高速转弯造成震动，玻璃件破损×1");}
            bool correct=e.Glass==2&&e.Metal==1,ok=correct&&e.Damaged==0;Trace(e,"验收：配比"+(correct?"符合":"不符")+"；完整性"+(e.Damaged>0?"不符":"符合"));
            var a=new Audit{Id=e.Id,Time=Time,Glass=e.Glass,Metal=e.Metal,Damaged=e.Damaged,Speed=e.Speed,Ok=ok};a.Parts.AddRange(e.Parts);a.Trace.AddRange(e.Trace);Audits.Insert(0,a);if(Audits.Count>30)Audits.RemoveAt(30);
            if(ok){Accepted++;AddEvent("验收",e.Id+" 合格，已交付"+Accepted+"/30",e.Id,2);if(Accepted>=Target)AddEvent("完成","30份已验收，供料自动停止；前往04终端确认。",null,2);}
            else{Rejected++;Rejects.Add(e.Id);if(Rejects.Count>100)Rejects.RemoveAt(0);AddEvent("异常",e.Id+" "+(!correct?"配比不符 ":"")+(e.Damaged>0?"高速运输造成破损":""),e.Id,2);}
        }
        float Limit(Cargo e,float target)
        {
            foreach(var other in Entities){if(other==e||!other.Active)continue;float d=FactoryLayout.Along(e.Route,FactoryLayout.Point(other.Route,other.Distance));if(d>=0&&d>e.Distance+.01f)target=Mathf.Min(target,Mathf.Max(e.Distance,d-(e.Box||other.Box?BoxGap:PartGap)));}return Mathf.Max(e.Distance,target);
        }
        public void Tick(float dt)
        {
            if(!Power)return;dt=Mathf.Clamp(dt,0,.1f);Time+=dt;
            for(int type=0;type<2;type++){if(!Machines[type]||Accepted>=Target)continue;_feedClock[type]-=dt;int count=0;bool occupied=false;foreach(var e in Entities)if(e.Stage==0){count++;if(e.Type==type&&e.Distance<PartGap)occupied=true;}
                if(count>=InputCapacity||occupied){Wait(type,"进料带已满，等待下游腾出空间");continue;}Waits[type]=null;if(_feedClock[type]<=0){Spawn(type);_feedClock[type]=2.1f/(type==0?Settings.Glass:Settings.Metal);}}
            // v9 iterates a stable list; no entity is appended until assembly below.
            for(int i=0;i<Entities.Count;i++){var e=Entities[i];if(!e.Active)continue;float target=Mathf.Min(FactoryLayout.Lengths[e.Route],e.Distance+e.Speed*dt);
                if(e.Stage==0&&!e.Scanned){float scanAt=FactoryLayout.Lengths[e.Route]-230;if(!Machines[2])target=Mathf.Min(target,scanAt-10);target=Limit(e,target);if(target>=scanAt&&Machines[2])Scan(e);}
                if(e.Stage==3&&!Machines[5])target=e.Distance;e.Distance=Limit(e,target);
                if(e.Stage==3&&e.Glass>0&&e.Speed>180&&e.Distance>400&&!e.Shaking){e.Shaking=true;AddEvent("运输",e.Id+" 转弯出现震动 · 带速"+e.Speed,e.Id,3);}
                if(e.Distance>=FactoryLayout.Lengths[e.Route]-.001f)AtEnd(e);}
            Entities.RemoveAll(e=>!e.Active);Assemble(dt);
            while(History.Count>2000)History.Remove(_historyOrder.Dequeue());Revision++;
        }
        public int ClearBelt(int id)
        {
            if(id<0||id>=FactoryLayout.Belts.Count)throw new ArgumentException("带段不存在");int n=0;
            for(int i=Entities.Count-1;i>=0;i--){var e=Entities[i];if(FactoryLayout.BeltAt(e.Route,e.Distance)!=id)continue;Trace(e,"现场清理："+FactoryLayout.Belts[id].Name);e.Active=false;Entities.RemoveAt(i);n++;}
            Array.Clear(Waits,0,7);AddEvent("清理",FactoryLayout.Belts[id].Name+" 清理"+n+"件，其他物料保留。",null,FactoryLayout.Belts[id].Area);return n;
        }
        public int ClearLocal(int area,int target=-1)
        {
            int n=0;if(area==1){for(int k=0;k<2;k++)if(target==-1||target==k){n+=Bins[k].Count;Bins[k].Clear();}if(target==-1||target==2){n+=CurrentWork?.Parts.Count??0;n+=Assembly!=null?1:0;CurrentWork=null;Assembly=null;}}
            else if(area==2){n=Rejects.Count;Rejects.Clear();}Array.Clear(Waits,0,7);AddEvent("清理","现场清理"+n+"件；订单累计与其他机器保留。",null,area);return n;
        }
    }
}
