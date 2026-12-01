import test from 'node:test';import assert from 'node:assert/strict';
import {Room} from '../server/room.mjs';import {goal,tick,action} from '../shared/game.mjs';
for(const mode of ['duel','teams','royale'])test(mode+' initial and post-goal kickoff freezes all peers for three seconds',()=>{
 const r=new Room('KICK',async()=>0,()=>{},mode);clearInterval(r.timer);const count=r.capacity,received=Array.from({length:count},()=>[]);
 try{
  received.forEach((out,i)=>r.join({readyState:1,send:raw=>out.push(JSON.parse(raw)),close(){}},{id:'p'+i,name:'P'+i},'goat'));
  received.forEach((_,i)=>r.message('p'+i,'{"type":"ready"}'));
  const g=r.game;assert.equal(g.kickoff,3);assert.ok(received.every(out=>out.find(m=>m.type==='start').state.kickoff===3));
  const positions=g.players.map(p=>[p.x,p.y]),remaining=g.remaining;g.players[0].energy=100;
  for(let n=0;n<89;n++){received.forEach((_,i)=>r.message('p'+i,'{"type":"input","x":1,"y":0,"action":"ult"}'));r.step();assert.deepEqual(g.players.map(p=>[p.x,p.y]),positions);assert.equal(g.remaining,remaining);assert.equal(g.freeze,0);const states=received.map(out=>out.at(-1).state);states.forEach(s=>assert.equal(s.kickoff,states[0].kickoff));}
  for(let n=0;n<3;n++){r.message('p0','{"type":"input","x":1,"y":0}');r.step();}assert.equal(g.kickoff,0);assert.ok(g.players[0].x>positions[0][0]);
  for(const side of mode==='royale'?[0,1,2,3]:[0,1]){
   g.ball.lastTouch=side===0?1:0;goal(g,side);const id=g.goalId;assert.ok(g.goalDelay>0);assert.equal(action(g,g.players[0],'dash'),false);
   while(g.goalDelay>0)tick(g,1/30);assert.equal(g.kickoff,3);assert.equal(g.ball.x,700);assert.equal(g.ball.y,380);const at=g.players.map(p=>[p.x,p.y]),clock=g.remaining;
   for(let n=0;n<89;n++)tick(g,1/30);assert.deepEqual(g.players.map(p=>[p.x,p.y]),at);assert.equal(g.remaining,clock);assert.equal(g.goalId,id);assert.equal(action(g,g.players[0],'skill'),false);
   while(g.kickoff>0)tick(g,1/30);assert.equal(action(g,g.players[0],'skill'),true);g.players[0].mode='';g.players[0].cd.skill=0;
  }
 }finally{r.close()}
});
