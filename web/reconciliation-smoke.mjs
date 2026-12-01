import assert from 'node:assert/strict';
import WebSocket from 'ws';
const base=process.env.AF_ORIGIN||'https://animal-football-arena.ragon--ower.workers.dev',cookies=[],sockets=[];
for(let i=0;i<2;i++){
 const data={username:'rq_'+Date.now()+'_'+i,password:crypto.randomUUID(),name:'Replay QA'};
 for(const action of ['register','login']){
  const r=await fetch(base+'/api/auth/'+action,{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify(data)});
  assert.equal(r.status,200,await r.clone().text());if(action==='login')cookies.push(r.headers.get('set-cookie').split(';')[0]);
 }
}
const r=await fetch(base+'/api/room',{method:'POST',headers:{cookie:cookies[0]}});assert.equal(r.status,200);const {code}=await r.json();
let last,stopPosition,verified=0;
try{
 await Promise.all(cookies.map((cookie,i)=>new Promise((resolve,reject)=>{
  const ws=new WebSocket(base.replace('https:','wss:')+'/ws/'+code+'?animal=goat',{headers:{cookie,origin:base}});sockets.push(ws);
  const timeout=setTimeout(()=>reject(Error('acknowledgement timeout')),15000);ws.on('error',reject);
  ws.on('message',raw=>{try{
   const m=JSON.parse(raw);if(m.type==='error')throw Error(m.message);
   if(m.type==='prepare')ws.send('{"type":"ready"}');
   if(m.type==='start'&&i===0){for(let seq=1;seq<=20;seq++)ws.send(JSON.stringify({type:'input',seq,x:seq===20?0:1,y:0}));ws.send('{"type":"input","seq":19,"x":1,"y":0}');}
   if(m.type==='state'&&i===0){const p=m.state.players[0];last=p.inputAck;
    if(last===20){stopPosition??=p.x;assert.equal(p.x,stopPosition);if(++verified>=5){clearTimeout(timeout);resolve();}}
   }
   if(m.type==='state'&&i===1&&m.state.players[0].inputAck===20){clearTimeout(timeout);resolve();}
  }catch(e){clearTimeout(timeout);reject(e)}});
 })));
 console.log('Public numbered input ACK=20; stale sequence ignored; latest stop stable across 5 states PASS');
}finally{sockets.forEach(s=>s.close())}
