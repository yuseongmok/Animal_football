import WebSocket from 'ws';
const base='https://animal-football-arena.ragon--ower.workers.dev',mode=process.argv[2]||'royale';let code=process.argv[3];
const cookies=[];
for(let i=0;i<3;i++){
 const response=await fetch(base+'/api/auth/register',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({username:'pqa_'+Date.now()+'_'+i,password:crypto.randomUUID(),name:'QA Player '+(i+1)})});if(!response.ok)throw Error('QA registration failed');cookies.push(response.headers.get('set-cookie').split(';')[0]);
}
if(!code){const r=await fetch(base+'/api/room',{method:'POST',headers:{cookie:cookies[0],'content-type':'application/json'},body:JSON.stringify({mode})});code=(await r.json()).code}
console.log('QA ROOM',code,mode);let timer;const sockets=[];let results=0;
for(let i=0;i<3;i++){
 const ws=new WebSocket(base.replace('https:','wss:')+'/ws/'+code+'?animal='+(i%2?'penguin':'goat'),{headers:{cookie:cookies[i],origin:base}});sockets.push(ws);
 ws.on('message',raw=>{const m=JSON.parse(raw);if(m.type==='prepare')ws.send('{"type":"ready"}');if(m.type==='start')console.log('QA seat',i,'started',m.state.mode,m.state.players.length);if(m.type==='result'){console.log('QA result',i,JSON.stringify(m.ranking||m.score));if(++results===3){clearTimeout(timer);for(const s of sockets)s.close()}}if(m.type==='error')console.log('QA error',m.message)});
}
timer=setTimeout(()=>{for(const s of sockets)s.close()},Number(process.env.AF_QA_TIMEOUT_MS||240000));
