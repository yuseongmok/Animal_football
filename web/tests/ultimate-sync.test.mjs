import test from 'node:test';
import assert from 'node:assert/strict';
import {Room} from '../server/room.mjs';
for(const animal of ['goat','penguin','giraffe','octopus','elephant','turtle','trex','monkey','fox','cat','unicorn','rudolph'])for(const mode of ['duel','teams','royale'])for(const caster of [0,1])test(`${animal} ${mode}: caster ${caster} ultimate freezes every peer and shares the same cutin`,()=>{
 const room=new Room('ULT',async()=>0,()=>{},mode);clearInterval(room.timer);
 const count=mode==='duel'?2:4, outputs=Array.from({length:count},()=>[]);
 try{
  outputs.forEach((out,i)=>room.join({readyState:1,send:raw=>out.push(JSON.parse(raw)),close(){}},{id:String(i),name:'Peer '+i},animal));
  outputs.forEach((_,i)=>room.message(String(i),JSON.stringify({type:'ready'})));
  const g=room.game;g.kickoff=0;g.players[caster].energy=100;
  g.ball.vx=100;g.ball.vy=50;
  outputs.forEach((_,i)=>room.message(String(i),JSON.stringify({type:'input',x:1,y:0})));
  const before=g.players.map(p=>[p.x,p.y]), ball=[g.ball.x,g.ball.y], remaining=g.remaining;
  room.message(String(caster),JSON.stringify({type:'input',action:'ult',x:1,y:0}));
  assert.equal(g.freeze,.7);
  for(let n=0;n<20;n++){
   room.step();const states=outputs.map(out=>out.filter(x=>x.type==='state').at(-1).state);
   for(const s of states){assert.ok(s.freeze>0);assert.equal(s.cutin.side,caster);assert.equal(s.cutin.animal,animal);assert.deepEqual(s.players.map(p=>[p.x,p.y]),before);assert.deepEqual([s.ball.x,s.ball.y],ball);assert.equal(s.remaining,remaining);}
   states.slice(1).forEach(s=>assert.deepEqual(s,states[0]));
  }
  for(let n=0;n<5;n++)room.step();assert.equal(g.freeze,0);if(animal==='goat')assert.ok(g.players[caster].mode==='satan');else if(animal==='giraffe')assert.equal(g.players[caster].mode,'spin');else if(animal==='elephant')assert.equal(g.players[caster].mode,'eleaim');else if(animal==='rudolph')assert.equal(g.players[caster].mode,'sleigh');else if(animal==='unicorn')assert.equal(g.players[caster].mode,'rainbow_cast');else if(animal==='cat')assert.equal(g.players[caster].mode,'cat_punch');else if(animal==='fox')assert.equal(g.players[caster].mode,'fox_magic');else if(animal==='monkey')assert.equal(g.players[caster].mode,'banana_storm');else if(animal==='trex')assert.equal(g.players[caster].mode,'roar');else if(animal==='turtle')assert.equal(g.players[caster].mode,'shellthrow');else if(animal==='octopus')assert.equal(g.players[caster].mode,'ink');else assert.equal(g.projectiles.length,2);
 }finally{room.close();}
});

test('real WebSocket peers receive opponent ultimate, frozen state, and resume',async()=>{
 const {WebSocketServer,default:WebSocket}=await import('ws');
 const server=new WebSocketServer({port:0,host:'127.0.0.1'});await new Promise(r=>server.once('listening',r));
 const room=new Room('WIRE',async()=>0);const received=[[],[]];let seat=0;const clients=[];
 server.on('connection',socket=>{const id=String(seat++);socket.on('message',raw=>room.message(id,raw));room.join(socket,{id,name:'Wire '+id},'goat');});
 try{
  await Promise.all([0,1].map(i=>new Promise((resolve,reject)=>{const ws=new WebSocket(`ws://127.0.0.1:${server.address().port}`);clients.push(ws);ws.on('error',reject);ws.on('message',raw=>{const m=JSON.parse(raw);received[i].push(m);if(m.type==='prepare')ws.send(JSON.stringify({type:'ready'}));if(m.type==='start')resolve();});})));
  room.game.kickoff=0;room.game.players[1].energy=100;clients[1].send(JSON.stringify({type:'input',action:'ult',x:1,y:0}));
  await new Promise((resolve,reject)=>{const deadline=Date.now()+3000;const timer=setInterval(()=>{if(received.every(list=>list.some(m=>m.type==='state'&&m.state.cutin?.side===1&&m.state.freeze===0))){clearInterval(timer);resolve();}else if(Date.now()>deadline){clearInterval(timer);reject(Error('Ultimate timeout'));}},20);});
  for(const list of received){const frames=list.filter(m=>m.type==='state'&&m.state.freeze>0);assert.ok(frames.length>=10);assert.ok(frames.every(m=>m.state.cutin.side===1&&m.state.cutin.animal==='goat'));const first=frames[0].state;for(const {state} of frames){assert.deepEqual(state.players.map(p=>[p.x,p.y]),first.players.map(p=>[p.x,p.y]));assert.deepEqual(state.ball,first.ball);}}
  assert.deepEqual(received[0].filter(m=>m.type==='state').map(m=>[m.frame,m.state.freeze]),received[1].filter(m=>m.type==='state').map(m=>[m.frame,m.state.freeze]));
 }finally{clients.forEach(ws=>ws.terminate());room.close();await new Promise(r=>server.close(r));}
});

