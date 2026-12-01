import assert from 'node:assert/strict';
import WebSocket from 'ws';
const base=process.env.AF_ORIGIN||'https://animal-football-loadtest.ragon--ower.workers.dev';
const users=[],sockets=[],timers=[];
async function api(path,body,cookie){const r=await fetch(base+'/api'+path,{method:body?'POST':'GET',headers:{'content-type':'application/json',...(cookie?{cookie}:{})},...(body?{body:JSON.stringify(body)}:{})});assert.equal(r.status,200,await r.clone().text());return {body:await r.json(),cookie:r.headers.get('set-cookie')?.split(';')[0]}}
for(let i=0;i<2;i++){
 const credentials={username:'id_'+Date.now()+'_'+i,password:crypto.randomUUID()};const r=await api('/auth/register',credentials);
 assert.equal(r.body.user.nicknameSet,false);const nickname=['달리는염소','빙판위펭귄'][i];
 const saved=await api('/profile/nickname',{name:nickname},r.cookie);assert.equal(saved.body.user.name,nickname);assert.equal(saved.body.user.nicknameSet,true);
 const login=await api('/auth/login',credentials);assert.equal(login.body.user.name,nickname);assert.equal(login.body.user.nicknameSet,true);users.push({...login,name:nickname});
}
const {body:{code}}=await api('/room',{mode:'duel'},users[0].cookie);
try{
 await Promise.all(users.map((u,i)=>new Promise((resolve,reject)=>{
  const ws=new WebSocket(base.replace('https:','wss:')+'/ws/'+code+'?animal='+['goat','penguin'][i],{headers:{cookie:u.cookie,origin:base}});sockets.push(ws);let preparedAt=0;
  const timeout=setTimeout(()=>reject(Error('Introduction timeout')),20000);timers.push(timeout);ws.on('error',reject);
  ws.on('message',raw=>{try{const m=JSON.parse(raw);if(m.type==='error')throw Error(m.message);
   if(m.type==='prepare'){for(let index=0;index<users.length;index++){const player=m.roster.find(p=>p.id===users[index].body.user.id);assert.equal(player.name,users[index].name);assert.equal(player.animal,['goat','penguin'][index]);}preparedAt=Date.now();timers.push(setTimeout(()=>ws.send('{"type":"ready"}'),m.introSeconds*1000));}
   if(m.type==='start'){assert.ok(Date.now()-preparedAt>=3500);assert.equal(m.state.remaining,120);clearTimeout(timeout);resolve();}
  }catch(e){reject(e)}});
 })));
 console.log('PASS: nickname persistence/re-login, real roster artwork IDs/names, 3.6s ready barrier, untouched match clock');
}finally{timers.forEach(clearTimeout);sockets.forEach(s=>s.close())}
