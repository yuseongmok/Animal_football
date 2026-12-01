import test from 'node:test';
import assert from 'node:assert/strict';
import {AccountService} from '../server/accounts.mjs';
import {Room} from '../server/room.mjs';
test('nickname requires authentication, validates, persists and cannot overwrite another profile',async()=>{
 const data=new Map(),s=new AccountService({get:async k=>structuredClone(data.get(k)),put:async(k,v)=>data.set(k,structuredClone(v)),delete:async k=>data.delete(k)});
 const call=async(path,body,cookie)=>{const r=await s.handle(new Request('https://test/api'+path,{method:body?'POST':'GET',headers:{cookie:cookie||''},...(body?{body:JSON.stringify(body)}:{})}));return {status:r.status,body:await r.json(),cookie:r.headers.get('set-cookie')?.split(';')[0]}};
 const a=await call('/auth/register',{username:'nickname_a',password:'Password2026!'}),b=await call('/auth/register',{username:'nickname_b',password:'Password2026!'});
 assert.equal(a.body.user.nicknameSet,false);
 assert.equal((await call('/profile/nickname',{name:'염소왕'})).status,401);
 for(const name of ['a','열한글닉네임가나다라마','<b>나</b>','가\n나','a😀'])assert.equal((await call('/profile/nickname',{name},a.cookie)).status,400);
 const saved=await call('/profile/nickname',{name:'  달리는염소  ',id:b.body.user.id},a.cookie);
 assert.equal(saved.body.user.name,'달리는염소');assert.equal(saved.body.user.nicknameSet,true);
 assert.equal((await call('/me',null,b.cookie)).body.user.nicknameSet,false);
 assert.equal((await call('/profile/nickname',{name:'달리는염소'},a.cookie)).status,200);
 assert.equal((await call('/profile/nickname',{name:'다른이름'},a.cookie)).status,409);
 const logged=await call('/auth/login',{username:'nickname_a',password:'Password2026!'});
 assert.equal(logged.body.user.name,'달리는염소');assert.equal(logged.body.user.nicknameSet,true);
 // Existing profiles without the new flag must get onboarding once.
 const old=data.get('user:'+b.body.user.id);delete old.nicknameSet;data.set('user:'+old.id,old);
 assert.equal((await call('/me',null,b.cookie)).body.user.nicknameSet,false);
});
test('match introduction uses authenticated roster and keeps simulation paused until everyone is ready',()=>{
 for(const mode of ['duel','teams','royale']){
  const room=new Room('INTRO1',async()=>0,()=>{},mode),sockets=[];
  try{
   for(let i=0;i<room.capacity;i++){const socket={readyState:1,messages:[],send(raw){this.messages.push(JSON.parse(raw))},close(){this.readyState=3}};sockets.push(socket);room.join(socket,{id:'p'+i,name:'선수'+i},['goat','penguin','rabbit','giraffe'][i]);}
   const intro=sockets[0].messages.at(-1);assert.equal(intro.type,'prepare');assert.equal(intro.mode,mode);assert.equal(intro.introSeconds,3.6);
   assert.deepEqual(intro.roster.map(p=>[p.name,p.animal,p.side]),Array.from({length:room.capacity},(_,i)=>['선수'+i,['goat','penguin','rabbit','giraffe'][i],i]));
   const remaining=room.game.remaining;for(let i=0;i<room.capacity-1;i++)room.message('p'+i,'{"type":"ready"}');room.step();assert.equal(room.game.phase,'loading');assert.equal(room.game.remaining,remaining);
   room.message('p'+(room.capacity-1),'{"type":"ready"}');assert.equal(room.game.phase,'playing');assert.equal(sockets[0].messages.at(-1).type,'start');
  }finally{room.close()}
 }
});
