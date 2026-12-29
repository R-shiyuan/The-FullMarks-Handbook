// Camera/arrival reference taken by executing the approved HTML, no reimplemented camera formulas.
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm');
let harness=fs.readFileSync(path.join(__dirname,'Verify-JuniorMoon-v15.cjs'),'utf8').split('const checkpoints=[];')[0];
harness=harness.replace("html.indexOf('</script>'));","html.indexOf('</script>')).replace('return {render,reset,update,projectMap','return {project,render,reset,update,projectMap');");
const tail=`
const cases=[];
function snapshot(kind,dt){cases.push(run(\`(()=>{const c=RoofView.camera,m=moon();return {index:S.index,defer:S.defer,observationTime:S.t,kind:'\${kind}',dt:\${dt},time:RoofView.intro?.t||0,playerX:S.playerX,playerY:S.playerY,velocity:S.velocity,door:RoofView.intro?((v=>v*v*(3-2*v))(Math.max(0,Math.min(1,(RoofView.intro.t-.65)/.42))))*(1-((v=>v*v*(3-2*v))(Math.max(0,Math.min(1,(RoofView.intro.t-3.3)/.8))))):0,opening:!!RoofView.intro,approach:RoofView.approach,camera:c.p,target:c.target,focal:c.f,moon:RoofView.project([c.p[0]+(m.x-800)*.045,c.p[1]+14+(500-m.y)*.035,c.p[2]+65]),foot:RoofView.projectMap(S.playerX,S.playerY),head:RoofView.projectMap(S.playerX,S.playerY,73.5)}})()\`));}
run('S=fresh();RoofView.startIntro()');snapshot('intro',0);
for(let f=0;f<252;f++){run('RoofView.tickIntro(1/60)');snapshot('intro',1/60);}
run('S=fresh();RoofView.reset()');snapshot('reset',0);
for(let station=0;station<3;station++)for(const distance of [90,76,67,59,58,57,50,45,40,31.5,40,58,66,70,75,76,77,90]){
 run(\`S.playerX=STATIONS[\${station}].x+\${distance};S.playerY=STATIONS[\${station}].y\`);
 for(let f=0;f<12;f++){run('RoofView.update(1/60)');snapshot('approach',1/60);}
}
for(let index=0;index<6;index++)for(const t of [0,17,41,100])for(let station=0;station<3;station++)for(const close of [false,true]){
 run(\`S=fresh();S.index=\${index};S.t=\${t};S.playerX=\${close?'STATIONS['+station+'].x+21':'420'};S.playerY=\${close?'STATIONS['+station+'].y-31.5':'235'};RoofView.reset();RoofView.update(0,true)\`);snapshot('night',0);
}
fs.writeFileSync(path.join(__dirname,'JuniorMoon-v15-camera-checkpoints.json'),JSON.stringify({Source:'JuniorMoon-v15.html / executed RoofView',Cases:cases},null,2)+'\\n');
console.log('Exported '+cases.length+' original camera/arrival frames');
`;
vm.runInThisContext('(function(require,__dirname){'+harness+tail+'})')(require,__dirname);
