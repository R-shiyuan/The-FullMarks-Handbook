// Rebuild reference checkpoints from the approved simulator, not a second JS port.
// Run: node Docs/Prototypes/Verify-JuniorFactory-v9.cjs
const fs = require('node:fs');
const vm = require('node:vm');
const path = require('node:path');
const source = fs.readFileSync(path.join(__dirname, 'JuniorFactory-v9.html'), 'utf8');
const start = source.indexOf('const FactoryCore=(()=>{');
const end = source.indexOf("if(typeof module!=='undefined')module.exports=FactoryV5;");
if (start < 0 || end < start) throw Error('Approved simulator markers not found');
const context = { module: { exports: {} } };
vm.runInNewContext(source.slice(start, end) + '\nmodule.exports=FactoryV5;', context);
const F = context.module.exports;
const machineNames = Object.keys(F.MACHINE_NAMES);
const areas = ['input', 'sort', 'delivery', 'transport'];
const routeNames = Object.keys(F.routes);
const stageNames = ['input', 'toBin', 'toGate', 'transport', 'assembly'];
const defaultConfig = { Glass:2, Metal:1, ScanField:2, SortField:0, Operator:0, Value:'glass', Yes:0, No:1, Take1:0, Count1:1, Take2:1, Count2:1, TransportSpeed:300 };
function configure(sim, machine, c) {
  const fields = ['type','fragile','weight'], ops=['eq','ne','gt','lt'], slots=['glass','metal'];
  const changes = [ {glass:c.Glass}, {metal:c.Metal}, {scanField:fields[c.ScanField]}, {sortField:fields[c.SortField],sortOp:ops[c.Operator],sortValue:c.Value,yes:slots[c.Yes],no:slots[c.No]}, {take1:slots[c.Take1],count1:c.Count1,take2:slots[c.Take2],count2:c.Count2}, {transportSpeed:c.TransportSpeed} ];
  sim.configure(changes[machine]);
}
function snapshot(sim, step) {
  return { Step:step, Accepted:sim.accepted, Rejected:sim.rejected, History:sim.history.size,
    Bins: [sim.bins.glass.map(e=>e.id),sim.bins.metal.map(e=>e.id)].map(ids=>({Ids:ids})),
    Assembly:sim.assembly?.entity.id||'', Work:sim.wip?.parts.map(p=>p.id).join(',')||'',
    Entities:sim.entities.map(e=>({Id:e.id,Stage:stageNames.indexOf(e.stage),Route:routeNames.findIndex(k=>F.routes[k]===e.path),Distance:e.distance,Speed:e.speed,Scanned:!!e.scanned,Bucket:e.bucket==='metal'?1:0,Glass:e.glass||0,Metal:e.metal||0})),
    Audits:sim.audits.map(a=>({Id:a.id,Glass:a.glass,Metal:a.metal,Damaged:a.damaged,Ok:a.ok,Speed:a.speed})) };
}
const toggleAll=Array.from({length:7},(_,Machine)=>({Step:0,Kind:'machine',Machine}));
const config=(Step,Machine,changes)=>({Step,Kind:'configure',Machine,Config:{...defaultConfig,...changes}});
const base=()=>[{Step:0,Kind:'power',On:true},...toggleAll];
const cases=[
 {Name:'default-missing-field',Steps:640,Commands:base(),Samples:[80,160,320,640]},
 {Name:'correct-from-start',Steps:3200,Commands:[...base(),config(0,2,{ScanField:0}),config(0,4,{Count1:2}),config(0,5,{TransportSpeed:160})],Samples:[160,640,1600,3200]},
 {Name:'repair-with-material-retention',Steps:3600,Commands:[...base(),config(640,3,{SortField:2,Value:'2'}),config(1100,4,{Count1:2}),config(1500,5,{TransportSpeed:160}),{Step:1800,Kind:'power',On:false},{Step:1840,Kind:'power',On:true},{Step:1900,Kind:'machine',Machine:5},{Step:1940,Kind:'machine',Machine:5}],Samples:[640,1000,1300,1700,1840,2000,3600]},
 {Name:'local-cleanup-and-reversed-slots',Steps:3200,Commands:[...base(),config(0,2,{ScanField:1}),config(0,3,{SortField:1,Value:'true',Yes:1,No:0}),config(0,4,{Take1:1,Count1:2,Take2:0,Count2:1}),config(0,5,{TransportSpeed:180}),{Step:200,Kind:'clearLocal',Area:1,Target:1},{Step:201,Kind:'clearLocal',Area:1,Target:2},{Step:260,Kind:'clearBelt',Target:2},{Step:500,Kind:'clearLocal',Area:2,Target:-1}],Samples:[199,202,261,800,3200]}
];
for(const c of cases){const sim=new F.Sim();c.Checkpoints=[];for(let step=0;step<=c.Steps;step++){
 for(const a of c.Commands.filter(a=>a.Step===step)){
  if(a.Kind==='power')sim.setPower(a.On);else if(a.Kind==='machine')sim.toggleMachine(machineNames[a.Machine]);
  else if(a.Kind==='configure')configure(sim,a.Machine,a.Config);else if(a.Kind==='clearLocal')sim.clearLocal(areas[a.Area],a.Target<0?'all':['glass','metal','assembly'][a.Target]);else if(a.Kind==='clearBelt')sim.clearBelt(F.belts[a.Target].id);
 }
 if(c.Samples.includes(step))c.Checkpoints.push(snapshot(sim,step));if(step<c.Steps)sim.tick(.0625);
 } delete c.Samples;
 console.log(`${c.Name}: accepted=${sim.accepted}, rejected=${sim.rejected}, active=${sim.entities.length}`);
}
fs.writeFileSync(path.join(__dirname,'JuniorFactory-v9-checkpoints.json'),JSON.stringify({Delta:.0625,Cases:cases},null,2)+'\n');
