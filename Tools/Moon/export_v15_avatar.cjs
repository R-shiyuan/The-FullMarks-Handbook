// Local-only Chrome export of the user's approved procedural avatar; Node 24, no packages.
const fs=require('node:fs'),path=require('node:path'),{spawn}=require('node:child_process');
const root=path.resolve(__dirname,'../..'),out=path.join(root,'Assets/Art/Moon/PrototypeV15/Avatar');
const scratch=path.join(root,'Library/Locus/tmp/moon-v15-export');
fs.mkdirSync(out,{recursive:true});fs.mkdirSync(scratch,{recursive:true});
let html=fs.readFileSync(path.join(root,'Docs/Prototypes/JuniorMoon-v15.html'),'utf8');
html=html.replace('return {render,reset,update,projectMap','return {avatarImage,render,reset,update,projectMap');
fs.writeFileSync(path.join(scratch,'export.html'),html);
const profile=path.join(scratch,'chrome-profile');fs.mkdirSync(profile,{recursive:true});
const portFile=path.join(profile,'DevToolsActivePort');if(fs.existsSync(portFile))fs.unlinkSync(portFile);
const chrome=process.env.CHROME||'C:/Program Files/Google/Chrome/Application/chrome.exe';
const proc=spawn(chrome,['--headless=new','--disable-gpu','--no-first-run','--no-default-browser-check','--remote-allow-origins=*','--remote-debugging-port=0','--user-data-dir='+profile,'about:blank'],{stdio:'ignore'});
const sleep=ms=>new Promise(r=>setTimeout(r,ms));
(async()=>{let ws;try{
 for(let i=0;i<100&&!fs.existsSync(portFile);i++)await sleep(100);
 const port=fs.readFileSync(portFile,'utf8').split('\n')[0],tabs=await(await fetch(`http://localhost:${port}/json`)).json();
 ws=new WebSocket(tabs[0].webSocketDebuggerUrl);await new Promise((r,j)=>{ws.onopen=r;ws.onerror=j;});
 let seq=0;const pending=new Map();ws.onmessage=event=>{const v=JSON.parse(event.data);if(v.id&&pending.has(v.id)){const [r,j]=pending.get(v.id);pending.delete(v.id);v.error?j(Error(JSON.stringify(v.error))):r(v.result);}};
 function call(method,params={}){return new Promise((r,j)=>{const id=++seq;pending.set(id,[r,j]);ws.send(JSON.stringify({id,method,params}));});}
 async function ev(expression){const v=await call('Runtime.evaluate',{expression,returnByValue:true,awaitPromise:true});if(v.exceptionDetails)throw Error(JSON.stringify(v.exceptionDetails));return v.result.value;}
 await call('Page.enable');await call('Network.enable');await call('Network.setBlockedURLs',{urls:['https://*','http://*']});
 await call('Emulation.setDeviceMetricsOverride',{width:1120,height:680,deviceScaleFactor:1,mobile:false});
 await call('Page.navigate',{url:require('node:url').pathToFileURL(path.join(scratch,'export.html')).href});await sleep(600);
 await ev('step=()=>{};reset();S.paused=true;S.playerX=420;S.playerY=235;');
 for(let dir=0;dir<8;dir++)for(let frame=0;frame<12;frame++){
  const theta=dir*Math.PI/4;
  const png=await ev(`(()=>{RoofView.reset();S.velocity=105;RoofView.setHeading(${Math.sin(theta)},${Math.cos(theta)});RoofView.update(${frame/12*Math.PI*2/10},true);return RoofView.avatarImage().toDataURL('image/png')})()`);
  fs.writeFileSync(path.join(out,`Avatar-${dir}-${frame}.png`),Buffer.from(png.split(',')[1],'base64'));
 }
 console.log('Exported 8 directions x 12 frames from the approved v15 procedural avatar.');
 }finally{if(ws)ws.close();proc.kill();}})().catch(e=>{console.error(e);process.exitCode=1;});
