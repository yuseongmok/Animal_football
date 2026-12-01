import test from 'node:test';
import assert from 'node:assert/strict';
import {MatchQueue} from '../server/matchmaker.mjs';
import {Room} from '../server/room.mjs';
const socket=()=>({readyState:1,messages:[],send(raw){this.messages.push(JSON.parse(raw))},close(){this.readyState=3}});
const settle=()=>new Promise(r=>setTimeout(r,0));
test('only four people match, random mode never duel, duplicate entry rejected, assignment persists',async()=>{
 for(const random of [0,.99]){
  const made=[],q=new MatchQueue(async(mode,members)=>{made.push({mode,members});return 'ABC123'},async()=>{},()=>random),s=Array.from({length:8},socket);
  for(let i=0;i<3;i++)q.join(s[i],{id:''+i},'goat');assert.equal(made.length,0);
  const duplicate=socket();assert.equal(q.join(duplicate,{id:'0'},'goat'),false);
  q.join(s[3],{id:'3'},'goat');await settle();assert.equal(made[0].mode,random===0?'teams':'royale');
  for(let i=0;i<4;i++)assert.equal(s[i].messages.at(-1).type,'matched');assert.equal(q.assigned.size,4);
  assert.equal(q.join(socket(),{id:'0'},'goat'),false);await q.release('ABC123');assert.equal(q.assigned.size,0);
  for(let i=0;i<8;i++)q.join(socket(),{id:'new'+i},'penguin');await settle();assert.equal(made.length,3);
 }
});
test('cancelled user removed; disconnect during allocation returns remaining users to queue',async()=>{
 let finish;const q=new MatchQueue(()=>new Promise(r=>finish=r)),s=Array.from({length:4},socket);
 q.join(s[0],{id:'0'},'goat');q.leave('0',s[0]);assert.equal(q.waiting.size,0);
 for(let i=0;i<4;i++)q.join(s[i],{id:''+i},'goat');s[2].close();q.leave('2',s[2]);finish('ABC123');await settle();
 assert.equal(q.waiting.size,3);assert.equal(q.assigned.size,0);assert.ok(s[0].messages.every(m=>m.type!=='matched'));
});
test('failed room creation releases assignments and notifies all four',async()=>{
 const q=new MatchQueue(async()=>{throw Error('offline')}),s=Array.from({length:4},socket);
 s.forEach((v,i)=>q.join(v,{id:''+i},'goat'));await settle();assert.equal(q.assigned.size,0);assert.equal(q.busy,false);assert.ok(s.every(v=>v.messages.at(-1).type==='error'));
});
test('reserved seats are independent of connection order; outsider refused; absent player times out',()=>{
 const r=new Room('ABC123',async()=>0);clearInterval(r.timer);r.mode='teams';r.capacity=4;r.reserved=[0,1,2,3].map(i=>({id:''+i,animal:'goat'}));
 const s=Array.from({length:4},socket);let released=false;r.dispose=()=>released=true;
 try{assert.equal(r.join(socket(),{id:'outside'},'goat'),false);for(const i of [3,1,0])r.join(s[i],{id:''+i},'goat');assert.equal(r.clients.get('3').side,3);r.created=Date.now()-31000;r.step();assert.ok(released);assert.equal(s[3].messages.at(-1).type,'error')}finally{r.close()}
});
