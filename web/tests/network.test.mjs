import test from 'node:test';
import assert from 'node:assert/strict';
import {Room} from '../server/room.mjs';
test('30Hz states share one serialization and transient missing input preserves charge',()=>{
 const room=new Room('QA',async()=>0);clearInterval(room.timer);
 const outputs=[[],[]],sockets=outputs.map(a=>({readyState:1,send:raw=>a.push(raw),close(){}}));
 try{
  sockets.forEach((s,i)=>room.join(s,{id:String(i),name:'QA'},'goat'));
  room.message('0','{"type":"ready"}');room.message('1','{"type":"ready"}');room.game.kickoff=0; // Movement-only test begins after kickoff.
  room.message('0','{"type":"input","x":1,"y":0,"action":"bump_start"}');
  const p=room.game.players[0];assert.equal(p.mode,'charge');
  room.clients.get('0').lastInput=Date.now()-500;outputs.forEach(a=>a.length=0);
  room.step();room.step();
  assert.equal(p.mode,'charge');assert.equal(p.input.x,0);
  const states=outputs[0].map(JSON.parse).filter(m=>m.type==='state');
  assert.equal(states.length,2);assert.equal(states[1].frame,states[0].frame+1);
  assert.equal(outputs[0][0],outputs[1][0]);assert.ok(Number.isFinite(states[1].tickGapMs));
  room.clients.get('0').lastInput=Date.now()-2100;room.step();assert.equal(p.mode,'');
 }finally{room.close()}
});

test('numbered inputs acknowledge only simulated latest input; stale/duplicate inputs cannot undo a stop',()=>{
 const room=new Room('QA',async()=>0);clearInterval(room.timer);
 const sockets=[0,1].map(()=>({readyState:1,send(){},close(){}}));
 try{
  sockets.forEach((s,i)=>room.join(s,{id:String(i),name:'QA'},'goat'));
  room.message('0','{"type":"ready"}');room.message('1','{"type":"ready"}');room.game.kickoff=0; // Movement-only test begins after kickoff.
  const p=room.game.players[0],x=p.x;
  room.message('0','{"type":"input","seq":1,"x":1,"y":0}');
  assert.equal(p.inputAck,undefined);room.step();assert.equal(p.inputAck,1);assert.ok(p.x>x);
  const stopped=p.x;
  for(let seq=2;seq<=14;seq++)room.message('0',JSON.stringify({type:'input',seq,x:1,y:0}));
  room.message('0','{"type":"input","seq":15,"x":0,"y":0}');
  room.message('0','{"type":"input","seq":14,"x":1,"y":0}');
  room.message('0','{"type":"input","seq":15,"x":1,"y":0}');
  room.step();assert.equal(p.inputAck,15);assert.equal(p.x,stopped);
  room.step();assert.equal(p.x,stopped); // No backlog moving the actor after the stop.
  room.message('0','{"type":"input","seq":16.5,"x":1,"y":0}');room.step();assert.equal(p.inputAck,15);
  room.message('0','{"type":"input","seq":16,"x":1,"y":0}');room.leave('0',sockets[0]);room.step();assert.equal(p.x,stopped);
 }finally{room.close()}
});

for(const delay of [0,50,100,200])test(`delayed input stream (${delay*2}ms nominal RTT) recovers from ordered 400ms burst without backlog`,t=>{
 let now=10000;t.mock.method(Date,'now',()=>now);
 const room=new Room('QA',async()=>0);clearInterval(room.timer);
 try{
  for(let i=0;i<2;i++)room.join({readyState:1,send(){},close(){}},{id:String(i),name:'QA'},'goat');
  room.message('0','{"type":"ready"}');room.message('1','{"type":"ready"}');room.game.kickoff=0; // Movement-only test begins after kickoff.
  const events=[];let lastDelivery=0;
  for(let frame=1;frame<=180;frame++){
   const sent=10000+frame*1000/30;
   const delivery=Math.max(lastDelivery,sent+delay+(frame===40?400:0));lastDelivery=delivery;
   events.push({delivery,data:JSON.stringify({type:'input',seq:frame,x:frame<70?.5:0,y:0})});
  }
  for(let frame=1;frame<=210;frame++){
   now=10000+frame*1000/30;
   while(events.length&&events[0].delivery<=now)room.message('0',events.shift().data);
   room.step();
   if(frame===100){assert.ok(room.game.players[0].inputAck>=90);assert.equal(room.game.players[0].input.x,0);}
  }
  assert.equal(room.game.players[0].inputAck,180);assert.equal(room.clients.get('0').pendingInput,null);
 }finally{room.close()}
});
