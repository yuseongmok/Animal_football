import WebSocket from 'ws';
const base=process.env.AF_ORIGIN||'https://animal-football-loadtest.ragon--ower.workers.dev',sockets=[],timers=[];
let ended=false;
function close(){if(ended)return;ended=true;timers.forEach(clearInterval);for(const s of sockets)s.close();setTimeout(()=>sockets.forEach(s=>s.terminate()),1000).unref()}
process.on('SIGINT',close);
for(let i=0;i<3;i++){
 const animal=i%2?'penguin':'goat';
 const r=await fetch(base+'/api/auth/register',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({username:'mp_'+Date.now()+'_'+i,password:crypto.randomUUID(),name:'Auto QA '+i})});if(!r.ok)throw Error(await r.text());const cookie=r.headers.get('set-cookie').split(';')[0];
 const named=await fetch(base+'/api/profile/nickname',{method:'POST',headers:{'content-type':'application/json',cookie},body:JSON.stringify({name:['달리는염소','빙판위펭귄','축구왕염소'][i]})});if(!named.ok)throw Error(await named.text());
 const open=path=>{const s=new WebSocket(base.replace('https:','wss:')+path,{headers:{cookie,origin:base}});sockets.push(s);s.on('error',e=>console.log('QA error',e.message));return s};
 const q=open('/ws/match?animal='+animal);
 const heartbeat=setInterval(()=>{if(q.readyState===1)q.send(JSON.stringify({type:'ping',at:performance.now()}))},1000);timers.push(heartbeat);
 q.on('message',raw=>{const m=JSON.parse(raw);if(m.type==='matched'){
  clearInterval(heartbeat);q.close();console.log('MATCHED',i,m.mode,m.code);const game=open('/ws/'+m.code+'?animal='+animal);
  game.on('message',raw=>{const m=JSON.parse(raw);if(m.type==='prepare')game.send('{"type":"ready"}');if(m.type==='start')console.log('START',i,m.state.mode);if(m.type==='error')console.log('QA error',m.message)});
 }if(m.type==='error')console.log('QA error',m.message)});
}
console.log('Three authenticated bots queued; waiting for browser player');
timers.push(setTimeout(close,Number(process.env.AF_QA_TIMEOUT_MS||180000)));
