import assert from 'node:assert/strict';
import WebSocket from 'ws';
const base='https://animal-football-arena.ragon--ower.workers.dev',users=[];
for(let i=0;i<4;i++){
 const credentials={username:'mqa_'+Date.now()+'_'+i,password:crypto.randomUUID(),name:'Mode QA '+i};
 const response=await fetch(base+'/api/auth/register',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify(credentials)});assert.equal(response.status,200);
 users.push(response.headers.get('set-cookie').split(';')[0]);
}
const invalid=await fetch(base+'/api/room',{method:'POST',headers:{cookie:users[0],'content-type':'application/json'},body:JSON.stringify({mode:'invalid'})});assert.equal(invalid.status,400);
for(const mode of ['teams','royale']){
 const response=await fetch(base+'/api/room',{method:'POST',headers:{cookie:users[0],'content-type':'application/json'},body:JSON.stringify({mode})});assert.equal(response.status,200);const {code}=await response.json();
 const sockets=[],states=new Map();
 try{
  await Promise.all(users.map((cookie,i)=>new Promise((resolve,reject)=>{
   const ws=new WebSocket(base.replace('https:','wss:')+'/ws/'+code+'?animal='+['goat','penguin','goat','penguin'][i],{headers:{cookie,origin:base}});sockets.push(ws);
   const timer=setTimeout(()=>reject(Error('Four player timeout: '+mode)),25000);let started=false,count=0;
   ws.on('error',reject);ws.on('message',raw=>{try{const m=JSON.parse(raw);
    if(m.type==='error')throw Error(m.message);
    if(m.type==='prepare')ws.send('{"type":"ready"}');
    if(m.type==='start'){assert.equal(m.state.players.length,4);assert.equal(m.state.mode,mode);started=true;}
    if(m.type==='state'&&started&&++count>=4){assert.equal(m.state.score.length,mode==='royale'?4:2);states.set(i,m.state.players.map(p=>p.id));clearTimeout(timer);resolve()}
   }catch(e){clearTimeout(timer);reject(e)}});
  })));
  for(const ids of states.values())assert.deepEqual(ids,states.get(0));console.log(mode+': four authenticated WSS clients, shared seats, start and snapshots PASS');
 }finally{for(const ws of sockets)ws.close()}
}
