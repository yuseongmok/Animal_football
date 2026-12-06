import test from 'node:test';
import assert from 'node:assert/strict';
import {createGame,player,tick,goal,snapshot} from '../shared/game.mjs';
import {chooseMap,updateJungle,webMultiplier,jungleContacts,resetJungle} from '../shared/maps.mjs';
import {Room} from '../server/room.mjs';
const game=(mapId='jungle',mode='duel')=>createGame(Array.from({length:mode==='duel'?2:4},(_,i)=>player('p'+i,'goat',i,'P'+i)),120,mode,mapId);
const web=(x=400,y=250)=>({id:1,x,y,r:84,age:3});
const peel=(x=400,y=250)=>({id:2,x,y,age:2});
test('only completed maps enter the random pool, invalid IDs fall back to stadium',()=>{
 assert.equal(chooseMap(()=>0),'stadium');assert.equal(chooseMap(()=>.199),'stadium');assert.equal(chooseMap(()=>.39),'jungle');assert.equal(chooseMap(()=>.999),'beach');assert.equal(game('unknown').mapId,'stadium');
});
test('stadium never spawns hazards and jungle spawns spaced random webs away from goal mouths',()=>{
 const s=game('stadium');for(let i=0;i<1000;i++){s.clock+=.05;updateJungle(s,.05);}assert.equal(s.jungleWebs.length+s.junglePeels.length,0);
 const g=game('jungle','royale');for(let i=0;i<6000;i++){
  g.clock+=.05;updateJungle(g,.05);assert.ok(g.jungleWebs.length<=3&&g.junglePeels.length<=6);
  for(const w of g.jungleWebs){assert.ok(w.x>=260&&w.x<=1140&&w.y>=180&&w.y<=580);assert.ok(Math.hypot(w.x-700,w.y-380)>=125);for(const q of g.jungleWebs)if(q!==w)assert.ok(Math.hypot(w.x-q.x,w.y-q.y)>=210);}
  for(const b of g.junglePeels)assert.ok(b.x>=290&&b.x<=1110&&b.y>=180&&b.y<=580);
 }
});
test('web warning is harmless, active web halves walking speed and slows ball without stealing attribution',()=>{
 const g=game(),s=game('stadium');for(const m of [g,s]){Object.assign(m.players[0],{x:400,y:250,input:{x:1,y:0}});Object.assign(m.ball,{x:1000,y:500,vx:600,vy:0,lastTouch:1});}
 g.jungleWebs=[web(),web(1000,500)];tick(g,.05);tick(s,.05);
 assert.ok(Math.abs((g.players[0].x-400)/(s.players[0].x-400)-.5)<.001);assert.ok(g.ball.vx<s.ball.vx*.9);assert.equal(g.ball.lastTouch,1);
 g.jungleWebs=[{...web(),age:1.9}];assert.equal(webMultiplier(g,400,250),1);g.jungleWebs[0].age=2;assert.equal(webMultiplier(g,400,250),.5);
});
test('neutral banana affects all seats, preserves charge and respects ultimate immunity',()=>{
 for(let i=0;i<4;i++){const g=game('jungle','teams'),p=g.players[i];Object.assign(p,{x:400,y:250,mode:'charge',bumpCharge:.7,runSpeed:300,input:{x:1,y:0}});g.junglePeels=[peel()];tick(g,1/30);assert.ok(p.stun>0&&p.tumble>0&&p.vx>0);assert.equal(p.mode,'charge');assert.ok(p.bumpCharge>=.7);assert.equal(g.junglePeels.length,0);}
 const g=game();Object.assign(g.players[0],{x:400,y:250,ultGuard:1,mode:'spin',modeTime:1});g.junglePeels=[peel()];tick(g,1/30);assert.equal(g.players[0].stun,0);assert.equal(g.players[0].mode,'spin');assert.equal(g.junglePeels.length,1);
});
test('banana falling warning and lifespan; grounded ball slides but flying ball ignores traps',()=>{
 for(const airborne of [false,true]){const g=game();Object.assign(g.ball,{x:400,y:250,vx:20,vy:0,lastTouch:1,z:airborne?20:0});g.junglePeels=[peel()];tick(g,1/30);assert.equal(g.ball.lastTouch,1);assert.equal(g.junglePeels.length,airborne?1:0);if(!airborne)assert.ok(g.ball.vx>600);}
 const g=game();g.junglePeels=[{...peel(),age:1}];Object.assign(g.players[0],{x:400,y:250});tick(g,1/30);assert.equal(g.players[0].stun,0);g.junglePeels[0].age=9.39;tick(g,.05);assert.equal(g.junglePeels.length,0);
});
test('swept banana contact catches fast crossings and is consumed exactly once',()=>{
 const g=game(),p=g.players[0];p.x=500;p.y=250;p.runSpeed=300;p.input.x=1;g.junglePeels=[peel()];const before=new Map([[p,{x:300,y:250}]]);let count=0;
 jungleContacts(g,before,()=>count++);jungleContacts(g,before,()=>count++);assert.equal(count,1);assert.ok(p.tumble>0);
});
test('map timers freeze for ultimate cutin/countdown/goal and reset after a score',()=>{
 for(const field of ['freeze','kickoff','goalDelay']){const g=game();g[field]=1;g.jungleWebs=[web()];g.junglePeels=[peel()];const before=JSON.stringify([g.clock,g.jungleWebs,g.junglePeels]);tick(g,.05);assert.equal(JSON.stringify([g.clock,g.jungleWebs,g.junglePeels]),before);}
 const g=game();g.clock=20;g.jungleWebs=[web()];g.junglePeels=[peel()];goal(g,0);for(let i=0;i<34;i++)tick(g,.05);assert.equal(g.mapId,'jungle');assert.equal(g.jungleWebs.length+g.junglePeels.length,0);assert.ok(g.kickoff>0);assert.ok(g.nextJungleWeb>g.clock);
});
test('every participant and reconnect receives same map and authoritative hazard state',()=>{
 for(const mode of ['teams','royale']){const room=new Room('MAP123',async()=>0,()=>{},mode);const socket=()=>({readyState:1,messages:[],send(raw){this.messages.push(JSON.parse(raw));},close(){this.readyState=3;}});const clients=Array.from({length:4},socket);
  try{clients.forEach((s,i)=>room.join(s,{id:'p'+i,name:'P'+i},'goat'));const ids=clients.map(s=>s.messages.find(m=>m.type==='prepare').mapId);assert.ok(ids.every(id=>id===room.game.mapId));room.game.mapId='jungle';resetJungle(room.game);room.game.jungleWebs=[web()];room.game.phase='playing';room.game.kickoff=0;
   clients.forEach((s,i)=>room.message('p'+i,JSON.stringify({type:'input',x:0,y:0,mapId:'stadium'})));room.step();const states=clients.map(s=>s.messages.filter(m=>m.type==='state').at(-1).state);assert.deepEqual(states[0],states[3]);assert.equal(states[0].mapId,'jungle');
   room.leave('p1',clients[1]);clients[1].readyState=3;const back=socket();room.join(back,{id:'p1',name:'P1'},'goat');assert.equal(back.messages.find(m=>m.type==='start').state.mapId,'jungle');assert.deepEqual(back.messages.find(m=>m.type==='start').state.jungleWebs,snapshot(room.game).jungleWebs);
  }finally{room.close();}
 }
});
