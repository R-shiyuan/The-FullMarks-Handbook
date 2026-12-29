// Run with Node.js. Executes the approved v5 source with an inert DOM, not a second rules port.
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm');
const html=fs.readFileSync(path.join(__dirname,'JuniorMoon-v5.html'),'utf8');
const source=html.slice(html.indexOf("<script>'use strict';")+8,html.indexOf('</script>'));
const context2D=new Proxy({createImageData:(w,h)=>({data:new Uint8ClampedArray(w*h*4)}),createLinearGradient:()=>({addColorStop(){}}),createRadialGradient:()=>({addColorStop(){}})}, {get:(o,k)=>k in o?o[k]:(()=>{})});
function element(){return new Proxy({width:1120,height:680,hidden:false,textContent:'',value:'',classList:{add(){},remove(){},toggle(){}},style:{},getContext:()=>context2D,getBoundingClientRect:()=>({left:0,top:0,width:1120,height:680}),toDataURL:()=>'',querySelectorAll:()=>[],focus(){},addEventListener(){},setAttribute(){}},{get:(o,k)=>k in o?o[k]:undefined});}
const elements=new Map();const get=s=>{if(!elements.has(s))elements.set(s,element());return elements.get(s);};
const sandbox={document:{querySelector:get,querySelectorAll:()=>[],createElement:()=>element(),addEventListener(){},activeElement:null},window:{addEventListener(){},dispatchEvent(){}},localStorage:{getItem:()=>null,setItem(){}},performance:{now:()=>0},requestAnimationFrame(){},setTimeout(){},Image:class {},CustomEvent:class {},console};
vm.createContext(sandbox);vm.runInContext(source,sandbox,{timeout:10000});
const run=s=>vm.runInContext(s,sandbox,{timeout:10000});
const checkpoints=[];
for(let index=0;index<6;index++)for(let defer=0;defer<4;defer++)for(let station=0;station<3;station++)for(const t of [0,17,41])for(const zoom of [.8,1.05,57/35,2.5,4.6])for(const offset of [0,170]){
 run(`S=fresh();S.index=${index};S.defer=${defer};S.station=${station};S.t=${t};S.zoom=${zoom};S.views[${station}]={x:moon().x+${offset},y:moon().y};viewClamp(S.views[${station}]);`);
 checkpoints.push(run(`({index:S.index,defer:S.defer,station:S.station,t:S.t,zoom:S.zoom,x:S.views[S.station].x,y:S.views[S.station].y,phase:actualPhase(),day:currentDay(),weather:weather(),clock:clock(),moonX:moon().x,moonY:moon().y,...assess()})`));
}
const routes=[];
for(const goal of [{x:180,y:165},{x:620,y:155},{x:390,y:535},{x:40,y:202},{x:350,y:350},{x:60,y:60}]){
 run('S=fresh()');routes.push({x:goal.x,y:goal.y,path:run(`routeTo(${goal.x},${goal.y})`)});
}
const out={Source:'JuniorMoon-v5.html / actual script',Checkpoints:checkpoints,Routes:routes};
fs.writeFileSync(path.join(__dirname,'JuniorMoon-v5-checkpoints.json'),JSON.stringify(out,null,2)+'\n');
console.log(`Generated ${checkpoints.length} observation cases and ${routes.length} click-path cases from approved v5.`);
