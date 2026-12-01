import WebSocket from 'ws';
const base=process.env.AF_ORIGIN||'https://animal-football-arena.ragon--ower.workers.dev';
const seconds=Number(process.env.AF_PROBE_SECONDS||30), sockets=[], intervals=[];
const samples=[0,1].map(()=>({ping:[],gap:[],bytes:0,last:0,ticks:[]}));
const cookies=[];
for(let i=0;i<2;i++){
 const credentials={username:'nq_'+Date.now()+'_'+i,password:crypto.randomUUID(),name:'Network QA'};
 const r=await fetch(base+'/api/auth/register',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify(credentials)});
 if(!r.ok)throw Error(await r.text());
 const login=await fetch(base+'/api/auth/login',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify(credentials)});
 if(!login.ok)throw Error(await login.text());cookies.push(login.headers.get('set-cookie').split(';')[0]);
}
const response=await fetch(base+'/api/room',{method:'POST',headers:{cookie:cookies[0],'content-type':'application/json'},body:JSON.stringify({mode:'duel'})});
if(!response.ok)throw Error(await response.text());const {code}=await response.json();
try{
 await Promise.all(cookies.map((cookie,i)=>new Promise((resolve,reject)=>{
  const ws=new WebSocket(base.replace('https:','wss:')+'/ws/'+code+'?animal='+['goat','penguin'][i],{headers:{cookie,origin:base}});sockets.push(ws);
  const timeout=setTimeout(()=>reject(Error('start timeout')),20000);ws.on('error',reject);
  ws.on('message',raw=>{const now=performance.now(),m=JSON.parse(raw),s=samples[i];
   if(m.type==='prepare')ws.send(JSON.stringify({type:'ready'}));
   if(m.type==='start'){clearTimeout(timeout);resolve();}
   if(m.type==='pong')s.ping.push(now-m.at);
   if(m.type==='state'){if(s.last)s.gap.push(now-s.last);s.last=now;s.bytes+=raw.length;if(m.tickGapMs)s.ticks.push(m.tickGapMs);}
  });
  ws.on('open',()=>{intervals.push(setInterval(()=>{if(ws.readyState===1)ws.send(JSON.stringify({type:'ping',at:performance.now()}));},500));intervals.push(setInterval(()=>{if(ws.readyState===1)ws.send(JSON.stringify({type:'input',x:Math.sin(performance.now()/1000),y:0}));},34));});
 })));
 await new Promise(r=>setTimeout(r,seconds*1000));
 const stats=a=>{a.sort((x,y)=>x-y);return {n:a.length,median:Math.round(a[Math.floor(a.length*.5)]||0),p95:Math.round(a[Math.floor(a.length*.95)]||0),max:Math.round(a.at(-1)||0)}};
 console.log(JSON.stringify({seconds,clients:samples.map((s,i)=>({seat:i,rttMs:stats(s.ping),stateGapMs:stats(s.gap),serverTickGapMs:stats(s.ticks),kibPerSecond:Math.round(s.bytes/seconds/1024*10)/10}))},null,2));
}finally{intervals.forEach(clearInterval);sockets.forEach(s=>s.close());}
