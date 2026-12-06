import test from 'node:test';
import assert from 'node:assert/strict';
import {createGame,player,tick,snapshot} from '../shared/game.mjs';
import {chooseMap} from '../shared/maps.mjs';
import {resetMushroom,updateMushroom,mushroomContacts} from '../shared/mushroom.mjs';
import {Room} from '../server/room.mjs';
const game=(map='mushroom',mode='duel')=>createGame(Array.from({length:mode==='duel'?2:4},(_,i)=>player('p'+i,'goat',i)),120,mode,map);
const cap=(x=400,y=250,age=2)=>({id:1,x,y,age,r:40,usedAt:-1});
test('released maps include mushroom',()=>{assert.deepEqual([.1,.3,.5,.7].map(n=>chooseMap(()=>n)),['stadium','jungle','glacier','mushroom']);assert.equal(game().mapId,'mushroom');});
test('all four walls and corners launch inward even during ultimate protection; no stun or charge cancellation',()=>{
 for(const [x,y,nx,ny] of [[104,250,1,0],[1296,250,-1,0],[400,79,0,1],[400,681,0,-1],[104,79,1,1]]){
  const g=game(),p=g.players[0];Object.assign(p,{x,y,mode:'charge',bumpCharge:.6,ultGuard:1});g.ball.x=1000;g.ball.y=600;tick(g,.02);
  assert.ok(p.springTime>0);if(nx)assert.ok(p.springVX*nx>0);if(ny)assert.ok(p.springVY*ny>0);assert.equal(p.stun,0);assert.equal(p.mode,'charge');assert.ok(p.bumpCharge>=.6);const at={x:p.x,y:p.y};tick(g,.05);if(nx)assert.ok((p.x-at.x)*nx>0);if(ny)assert.ok((p.y-at.y)*ny>0);
 }
 const g=game(),p=g.players[0];Object.assign(p,{x:104,y:250,mode:'spin',modeTime:1,ultGuard:1,fx:-1});tick(g,.02);assert.equal(p.mode,'spin');assert.ok(p.springVX>0);assert.equal(p.stun,0);
});
test('wall-hugging input cannot cancel the rebound or repeatedly trigger it in place',()=>{
 const g=game(),p=g.players[0];Object.assign(p,{x:104,y:250,input:{x:-1,y:0}});g.ball.x=1000;g.ball.y=500;
 for(let n=0;n<8;n++)tick(g,.05);assert.ok(p.x>300);assert.equal(g.effects.filter(e=>e.type==='mushroom_wall').length,1);
});
test('mushrooms grow harmlessly then launch every seat far along approach and consume once',()=>{
 for(let i=0;i<4;i++){const g=game('mushroom','royale'),p=g.players[i];Object.assign(p,{x:400,y:250,input:{x:1,y:0},mode:'charge',bumpCharge:.7});g.ball.x=1100;g.ball.y=600;g.mushrooms=[cap(400,250,.5)];tick(g,.02);assert.equal(p.springTime,0);
  g.mushrooms[0].age=1.3;tick(g,.02);assert.ok(p.springVX>1000&&p.springTime>.8);assert.ok(g.mushrooms[0].usedAt>=0);assert.equal(p.mode,'charge');assert.equal(p.stun,0);const start=p.x;
  for(let n=0;n<15;n++)tick(g,.05);assert.ok(p.x-start>500);assert.equal(g.mushrooms.length,0);
 }
});
test('swept mushroom hit catches fast crossing; flying/carried entities do not step on it',()=>{
 const g=game(),p=g.players[0];p.x=550;p.y=250;p.input={x:1,y:0};g.mushrooms=[cap()];mushroomContacts(g,new Map([[p,{x:250,y:250}]]),()=>{});assert.ok(p.springTime>0);
 for(const held of ['carriedBy','grabbedBy','rideBy']){const h=game(),q=h.players[0];Object.assign(q,{x:400,y:250,[held]:'p1'});h.mushrooms=[cap()];mushroomContacts(h,new Map(),()=>{});assert.equal(q.springTime,0);assert.equal(h.mushrooms[0].usedAt,-1);}
 const h=game();h.ball.x=400;h.ball.y=250;h.ball.z=40;h.mushrooms=[cap()];mushroomContacts(h,new Map(),()=>{});assert.equal(h.mushrooms[0].usedAt,-1);
});
test('ball rebounds from solid walls and mushrooms without stealing last touch, all goal mouths still score',()=>{
 const g=game();Object.assign(g.ball,{x:400,y:250,vx:50,vy:0,lastTouch:1});g.mushrooms=[cap()];tick(g,.02);assert.ok(g.ball.vx>1100);assert.equal(g.ball.lastTouch,1);
 const wall=game();Object.assign(wall.ball,{x:109,y:150,vx:-300,vy:0,lastTouch:1});tick(wall,.02);assert.ok(wall.ball.vx>=750);assert.equal(wall.ball.lastTouch,1);
 for(const [x,y,vx,vy] of [[109,380,-300,0],[1291,380,300,0],[700,84,0,-300],[700,676,0,300]]){const h=game('mushroom','royale');Object.assign(h.ball,{x,y,vx,vy,lastTouch:1});tick(h,.02);assert.ok(h.goalDelay>0);assert.equal(h.goalId,1);}
});
test('mushroom clocks and flight freeze for cutins/countdown; goals reset spring state',()=>{
 const g=game(),p=g.players[0];g.mushrooms=[cap()];p.springTime=.8;p.springDuration=.85;p.springVX=1080;g.freeze=.5;const x=p.x;tick(g,.05);assert.equal(p.x,x);assert.equal(p.springTime,.8);assert.equal(g.mushrooms[0].age,2);
 g.freeze=0;g.kickoff=1;tick(g,.05);assert.equal(g.mushrooms[0].age,2);g.kickoff=0;g.goalDelay=.01;tick(g,.02);assert.equal(p.springTime,0);assert.equal(g.mushrooms.length,0);assert.equal(g.kickoff,3);
});
test('random growth is bounded, separated, expires, and other maps stay unaffected',()=>{
 const g=game();for(let n=0;n<4000;n++){g.clock+=.05;updateMushroom(g,.05);assert.ok(g.mushrooms.length<=4);for(const m of g.mushrooms){assert.ok(m.x>=240&&m.x<=1160&&m.y>=170&&m.y<=590&&m.age<11);for(const q of g.mushrooms)if(q!==m)assert.ok(Math.hypot(q.x-m.x,q.y-m.y)>=180);}}
 const s=game('stadium');s.clock=10;updateMushroom(s,.05);assert.equal(s.mushrooms.length,0);s.players[0].x=104;tick(s,.02);assert.equal(s.players[0].springTime,0);
});
test('four players and reconnect receive identical mushroom and spring state',()=>{
 for(const mode of ['teams','royale']){const room=new Room('CAP123',async()=>0,()=>{},mode);const socket=()=>({readyState:1,messages:[],send(raw){this.messages.push(JSON.parse(raw));},close(){this.readyState=3;}});const clients=Array.from({length:4},socket);
  try{clients.forEach((s,i)=>room.join(s,{id:'p'+i,name:'P'+i},'goat'));room.game.mapId='mushroom';resetMushroom(room.game);room.game.mushrooms=[cap()];room.game.phase='playing';room.game.kickoff=0;room.game.players[0].x=400;room.game.players[0].y=250;room.step();const states=clients.map(s=>s.messages.filter(m=>m.type==='state').at(-1).state);assert.deepEqual(states[0],states[3]);assert.ok(states[0].players[0].springTime>0);
   room.leave('p1',clients[1]);clients[1].readyState=3;const back=socket();room.join(back,{id:'p1',name:'P1'},'goat');assert.deepEqual(back.messages.find(m=>m.type==='start').state.mushrooms,snapshot(room.game).mushrooms);
  }finally{room.close();}
 }
});
