// Authenticated bots against an isolated staging deployment. Never point at production.
import WebSocket from 'ws';
import fs from 'node:fs';
import {monitorEventLoopDelay} from 'node:perf_hooks';
const base=process.env.AF_LOAD_ORIGIN||'https://animal-football-loadtest.ragon--ower.workers.dev';
if(!/^https:\/\/animal-football-loadtest\.[a-z0-9-]+\.workers\.dev$/.test(base)&&!/^http:\/\/(localhost|127\.0\.0\.1):\d+$/.test(base))throw Error('Only isolated load-test origin is allowed');
const total=Number(process.argv[2]||8),seconds=Number(process.argv[3]||45),full=process.argv.includes('--full');
if(total<4||total>200||total%4||seconds<10||seconds>240)throw Error('Bounds: 4..200 players in groups of four, 10..240 seconds');
const report={origin:base,players:total,rooms:total/4,seconds,fullMatch:full,startedAt:new Date().toISOString(),errors:[],metrics:{},coverage:{animals:[],ultimates:[],modes:[],effects:[]}};
report.spikes=[];report.spikeCount=0;
report.loginConcurrency=Math.max(1,Math.min(total,Number(process.env.AF_LOGIN_CONCURRENCY||total)));
const samples={},users=[],rooms=[],clients=[],timers=[];let closing=false,bytes=0,started=0,results=0,unexpectedCloses=0,stateMismatches=0,maxActive=0;
const observe=(key,value)=>(samples[key]??=[]).push(value);
const stats=a=>{a=[...(a||[])].sort((x,y)=>x-y);const p=q=>Math.round((a[Math.min(a.length-1,Math.floor(a.length*q))]||0)*10)/10;return {n:a.length,p50:p(.5),p95:p(.95),p99:p(.99),max:p(1)}};
const coverage=Object.fromEntries(Object.keys(report.coverage).map(k=>[k,new Set()]));
async function pool(count,concurrency,fn){let cursor=0;await Promise.all(Array.from({length:Math.min(count,concurrency)},async()=>{while(cursor<count){const i=cursor++;await fn(i)}}))}
async function api(route,body,cookie,metric){const start=performance.now();const r=await fetch(base+'/api'+route,{method:body===undefined?'GET':'POST',headers:{'content-type':'application/json',...(cookie?{cookie}:{})},...(body===undefined?{}:{body:JSON.stringify(body)}),signal:AbortSignal.timeout(20000)});observe(metric,performance.now()-start);if(!r.ok)throw Error(`${route} HTTP ${r.status}: ${(await r.text()).slice(0,100)}`);return {data:await r.json(),cookie:r.headers.get('set-cookie')?.split(';')[0]}}
const loop=monitorEventLoopDelay({resolution:10});loop.enable();
const startedAllAt=performance.now();
try{
 const prefix='l'+Date.now().toString(36);
 await pool(total,8,async i=>{
  const credentials={username:prefix+'_'+i,password:crypto.randomUUID(),name:'Load '+i};
  const account=await api('/auth/register',credentials,null,'registerMs');
  const animal=['goat','penguin','rabbit','giraffe'][i%4];
  let initialCoins=account.data.user.coins;
  if(i%4>=2){const demo=await api('/demo/start',{kind:'payment'},account.cookie,'setupMs');await api('/demo/complete',{receipt:demo.data.receipt},account.cookie,'setupMs');initialCoins=(await api('/unlock',{animal},account.cookie,'setupMs')).data.user.coins}
  users[i]={credentials,animal,cookie:account.cookie,initialCoins};
 });
 console.log(JSON.stringify({phase:'accounts-prepared',players:total,registerMs:stats(samples.registerMs)}));
 // A genuine simultaneous login burst, separate from throttled fixture provisioning.
 await pool(total,report.loginConcurrency,async i=>{users[i].cookie=(await api('/auth/login',users[i].credentials,null,'loginBurstMs')).cookie});
 console.log(JSON.stringify({phase:'login-burst',players:total,latency:stats(samples.loginBurstMs)}));
 await pool(total/4,8,async i=>{const mode=i%2?'royale':'teams';const r=await api('/room',{mode},users[i*4].cookie,'createRoomMs');rooms[i]={code:r.data.code,mode,frames:new Map()}});
 await Promise.all(users.map((u,i)=>new Promise((resolve,reject)=>{
  const room=rooms[Math.floor(i/4)],begin=performance.now();
  const c={i,room,seq:0,sent:new Map(),last:0,state:null,side:-1,ready:false,result:false,cycle:-1,ping:0};clients.push(c);
  const ws=c.ws=new WebSocket(base.replace('https:','wss:')+'/ws/'+room.code+'?animal='+u.animal,{headers:{cookie:u.cookie,origin:base}});
  const timeout=setTimeout(()=>reject(Error('WS/start timeout '+i)),30000);timers.push(timeout);
  ws.on('error',e=>{if(!closing){report.errors.push('WS '+i+': '+e.message);reject(e)}});
  ws.on('close',()=>{if(!closing&&!c.result)unexpectedCloses++});
  ws.on('message',raw=>{try{
   const now=performance.now(),m=JSON.parse(raw);bytes+=raw.length;
   if(m.type==='welcome')c.side=m.side;
   if(m.type==='error')throw Error(m.message);
   if(m.type==='prepare')ws.send('{"type":"ready"}');
   if(m.type==='start'){c.ready=true;c.state=m.state;started++;observe('joinStartMs',now-begin);clearTimeout(timeout);resolve();}
   if(m.type==='pong'){c.lastPing=now-m.at;observe('pingMs',c.lastPing);}
   if(m.type==='result'){c.result=true;c.coins=m.coins;results++;observe('resultDeliveryMs',now-(c.finishedAt||now));if(room.mode==='royale'&&(m.ranking?.length!==4||new Set(m.ranking.map(r=>r.rank)).size!==4))throw Error('Invalid royale ranks');}
   if(m.type==='state'){
    if(c.last){const gap=now-c.last;observe('stateGapMs',gap);if(gap>150){report.spikeCount++;if(report.spikes.length<50)report.spikes.push({client:i,room:Math.floor(i/4),frame:m.frame,gapMs:Math.round(gap),serverTickMs:m.tickGapMs,lastPingMs:Math.round(c.lastPing||0),at:new Date().toISOString()});}}
    c.last=now;c.state=m.state;observe('serverTickMs',m.tickGapMs||0);if(m.state.phase==='finished')c.finishedAt??=now;
    const encoded=raw.toString(),previous=room.frames.get(m.frame);if(previous&&previous!==encoded)stateMismatches++;else room.frames.set(m.frame,encoded);
    for(const frame of room.frames.keys())if(frame<m.frame-10)room.frames.delete(frame);
    for(const p of m.state.players){if(!Number.isFinite(p.x)||!Number.isFinite(p.y))throw Error('Non-finite player position');coverage.animals.add(p.animal);if(p.mode)coverage.modes.add(p.mode)}
    if(m.state.players.length!==4)throw Error('Wrong player count');
    if(m.state.cutin)coverage.ultimates.add(m.state.cutin.animal);
    for(const e of m.state.effects)coverage.effects.add(e.type);
    const ack=m.state.players[c.side]?.inputAck;
    if(c.sent.has(ack))observe('inputAckMs',now-c.sent.get(ack));
    for(const seq of c.sent.keys())if(seq<=ack)c.sent.delete(seq);
   }
  }catch(e){report.errors.push('message '+i+': '+e.message);clearTimeout(timeout);reject(e)}});
 })));
 console.log(JSON.stringify({phase:'all-playing',players:started,rooms:rooms.length}));
 const playingAt=performance.now();let lastPing=0,lastProgress=0;
 const interval=setInterval(()=>{
  const now=performance.now(),elapsed=(now-playingAt)/1000;
  for(const c of clients){if(!c.ready||c.result||c.ws.readyState!==1)continue;
   const s=c.state,p=s.players[c.side],b=s.ball;
   let dx=b.x-p.x,dy=b.y-p.y,length=Math.hypot(dx,dy);const x=length>42?dx/Math.max(1,length):0,y=length>42?dy/Math.max(1,length):0;
   const seq=++c.seq;c.sent.set(seq,now);if(c.sent.size>90)c.sent.delete(c.sent.keys().next().value);
   c.ws.send(JSON.stringify({type:'input',seq,x,y,aim:{x:700+(c.side%2?-150:150),y:380}}));
   const cycle=Math.floor(elapsed*2)+(c.i%4);let action=null;
   if(p.mode==='aim')action='ult';
   else if(!p.mode&&p.energy>=100)action='ult';
   else if(c.cycle!==cycle){c.cycle=cycle;action=['bump_start','bump_release','skill','dash'][cycle%4];}
   if(action)c.ws.send(JSON.stringify({type:'input',x,y,action,aim:{x:700,y:380}}));
   if(now-lastPing>=1000)c.ws.send(JSON.stringify({type:'ping',at:now}));
  }
  if(now-lastPing>=1000)lastPing=now;
  maxActive=Math.max(maxActive,clients.filter(c=>c.ready&&!c.result&&c.ws.readyState===1).length);
  if(elapsed-lastProgress>=15){lastProgress=elapsed;console.log(JSON.stringify({phase:'playing',elapsed:Math.round(elapsed),active:clients.filter(c=>!c.result&&c.ws.readyState===1).length,results,errors:report.errors.length}));}
 },1000/30);timers.push(interval);
 while((performance.now()-playingAt)/1000<seconds&&results<total){
  await new Promise(r=>setTimeout(r,1000));
  if(report.errors.length||unexpectedCloses)throw Error('Stopped after connection/message failure');
  if(loop.percentile(95)/1e6>100)throw Error('Load generator event-loop p95 >100ms: generator bottleneck');
 }
 report.activeSeconds=Math.round((performance.now()-playingAt)/1000);
 if(full&&results!==total)report.errors.push(`Full match incomplete: ${results}/${total}`);
 if(full&&results===total)await pool(total,8,async i=>{const u=(await api('/me',undefined,users[i].cookie,'rewardReadMs')).data.user,c=clients.find(c=>c.i===i);if(u.played!==1||u.coins!==users[i].initialCoins+c.coins)throw Error('Reward persistence mismatch '+i)});
 report.pass=report.errors.length===0&&stateMismatches===0&&maxActive===total&&(!full||results===total);
}catch(e){report.errors.push(e.message);report.pass=false}
finally{
 closing=true;timers.forEach(clearInterval);for(const c of clients)c.ws.close();
 for(const [key,values]of Object.entries(samples))report.metrics[key]=stats(values);
 report.functionalPass=!!report.pass;
 report.latencyTargets={loginP95Ms:2000,inputAckP95Ms:200,stateGapP95Ms:60,stateGapMaxMs:250};
 report.latencyPass=(report.metrics.loginBurstMs?.p95??Infinity)<=2000&&(report.metrics.inputAckMs?.p95??Infinity)<=200&&(report.metrics.stateGapMs?.p95??Infinity)<=60&&(report.metrics.stateGapMs?.max??Infinity)<=250;
 report.pass=report.functionalPass&&report.latencyPass;
 report.generatorLoopMs={p95:Math.round(loop.percentile(95)/1e6*10)/10,max:Math.round(loop.max/1e6*10)/10};loop.disable();
 report.coverage=Object.fromEntries(Object.entries(coverage).map(([k,v])=>[k,[...v]]));
 Object.assign(report,{started,maxActive,results,unexpectedCloses,stateMismatches,remaining:rooms.map(room=>clients.find(c=>c.room===room)?.state?.remaining),receivedMiB:Math.round(bytes/1048576*10)/10,wallSeconds:Math.round((performance.now()-startedAllAt)/1000)});
 fs.mkdirSync('../Validation/load-test',{recursive:true});const file='../Validation/load-test/cloud-'+total+'-'+Date.now()+'.json';fs.writeFileSync(file,JSON.stringify(report,null,2));console.log(JSON.stringify({report:file,...report},null,2));
 setTimeout(()=>{for(const c of clients)c.ws.terminate()},1500).unref();
 if(!report.pass)process.exitCode=1;
}
