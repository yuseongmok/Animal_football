import assert from 'node:assert/strict';
import WebSocket from 'ws';
const base='https://animal-football-arena.ragon--ower.workers.dev';
const r=await fetch(base+'/unity/'); assert.equal(r.status,200); const html=await r.text();assert.match(html,/createUnityInstance/);const wasm=html.match(/[a-f0-9]{32}\.wasm\.br/)[0];
const js=html.match(/[a-f0-9]{32}\.framework\.js\.br/)[0];const script=await fetch(base+'/unity/Build/'+js);assert.match(await script.text(),/function/);
const h=await fetch(base+'/unity/Build/'+wasm,{method:'HEAD'});assert.equal(h.status,200);assert.equal(h.headers.get('content-encoding'),'br');console.log('Unity HTML + Brotli WASM headers PASS');
const users=[];
for(let i=0;i<2;i++){const credentials={username:'qa_'+Date.now()+'_'+i,password:crypto.randomUUID(),name:'Deployment QA'};const reg=await fetch(base+'/api/auth/register',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify(credentials)});assert.equal(reg.status,200,await reg.clone().text());const login=await fetch(base+'/api/auth/login',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify(credentials)});assert.equal(login.status,200);users.push(login.headers.get('set-cookie').split(';')[0]);}
console.log('Two separate account registrations + logins PASS');
const rr=await fetch(base+'/api/room',{method:'POST',headers:{cookie:users[0]}});assert.equal(rr.status,200,await rr.clone().text());const {code}=await rr.json();
const sockets=[];
try{await Promise.all(users.map((cookie,i)=>new Promise((resolve,reject)=>{let started=false,count=0,kickoffSeen=false;const ws=new WebSocket(base.replace('https:','wss:')+'/ws/'+code+'?animal='+['goat','penguin'][i],{headers:{cookie,origin:base}});sockets.push(ws);const timer=setTimeout(()=>reject(Error('Multiplayer timeout')),20000);ws.on('error',reject);ws.on('message',raw=>{const m=JSON.parse(raw);if(m.type==='error')reject(Error(m.message));if(m.type==='prepare')ws.send(JSON.stringify({type:'ready'}));if(m.type==='start'){started=true;ws.send(JSON.stringify({type:'input',x:1,y:0}));}if(m.type==='state'&&m.state.kickoff>0)kickoffSeen=true;if(m.type==='state'&&started&&kickoffSeen&&m.state.kickoff===0&&++count>=3){clearTimeout(timer);resolve();}});})));console.log('Two WSS clients ready/start/kickoff/resume synchronization PASS');}finally{for(const ws of sockets)ws.close();}
