import test from 'node:test';
import assert from 'node:assert/strict';
import {createGame,player,tick,snapshot} from '../shared/game.mjs';
import {chooseMap} from '../shared/maps.mjs';
import {onGlacier,updateGlacier,resetGlacier,makeGlacierIce,iceRadius} from '../shared/glacier.mjs';
import {Room} from '../server/room.mjs';
const game=(map='glacier',mode='duel')=>{const g=createGame(Array.from({length:mode==='duel'?2:4},(_,i)=>player('p'+i,'goat',i,'P'+i)),120,mode,map);if(map==='glacier')g.glacierIce=[{x:430,y:240,rx:150,ry:95,angle:0,seed:1}];return g;};
test('random ice layouts vary, remain separated and preserve clear kickoff and goal routes',()=>{
 let seed=517;const random=()=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296;};
 const signatures=new Set();
 for(let n=0;n<1000;n++){
  const patches=makeGlacierIce(random);assert.equal(patches.length,4);signatures.add(JSON.stringify(patches));
  const g={mapId:'glacier',glacierIce:patches};assert.ok(!onGlacier(g,700,380));
  for(const p of patches){for(const q of patches)if(q!==p)assert.ok(Math.hypot(p.x-q.x,p.y-q.y)>Math.max(p.rx,p.ry)*1.135+Math.max(q.rx,q.ry)*1.135+19);
   for(let k=0;k<64;k++){const t=k*Math.PI/32,r=iceRadius(t,p.seed),dx=Math.cos(t)*p.rx*r,dy=Math.sin(t)*p.ry*r,wx=dx*Math.cos(p.angle)-dy*Math.sin(p.angle),wy=dx*Math.sin(p.angle)+dy*Math.cos(p.angle);
    assert.ok(p.x+wx>104&&p.x+wx<1296&&p.y+wy>55&&p.y+wy<705,'ice stays inside pitch');
    assert.ok(onGlacier(g,p.x+wx*.99,p.y+wy*.99));assert.ok(!onGlacier(g,p.x+wx*1.01,p.y+wy*1.01));
   }
  }
 }
 assert.equal(signatures.size,1000);
 assert.equal(makeGlacierIce(()=>.5).length,4,'bounded fallback under constant RNG');
});
test('real game initialization randomizes geometry once; resets preserve it and stadium has no ice',()=>{
 const a=createGame([player('a','goat',0),player('b','penguin',1)],120,'duel','glacier');
 const b=createGame([player('a','goat',0),player('b','penguin',1)],120,'duel','glacier');
 assert.equal(a.glacierIce.length,4);assert.notDeepEqual(a.glacierIce,b.glacierIce);const layout=structuredClone(a.glacierIce);resetGlacier(a);assert.deepEqual(a.glacierIce,layout);assert.deepEqual(game('stadium').glacierIce,[]);
});
test('released maps and partial glacier footprint',()=>{
 assert.deepEqual([.1,.3,.5].map(n=>chooseMap(()=>n)),['stadium','jungle','glacier']);
 const g=game();assert.equal(g.mapId,'glacier');assert.ok(onGlacier(g,430,240));assert.ok(!onGlacier(g,700,380));assert.ok(!onGlacier(game('stadium'),430,240));
});
test('ice retains entry momentum, coasts, turns gradually and preserves charging',()=>{
 const g=game(),p=g.players[0];Object.assign(p,{x:430,y:240,input:{x:1,y:0},mode:'charge',bumpCharge:.5});
 tick(g,.05);assert.ok(p.vx>200&&p.glacierSliding);const forward=p.vx;p.input={x:-1,y:0};tick(g,.05);assert.ok(p.vx>0&&p.vx<forward);assert.equal(p.mode,'charge');assert.ok(p.bumpCharge>.5);
 p.input={x:0,y:0};const x=p.x,v=p.vx;tick(g,.05);assert.ok(p.x>x&&p.vx>v*.9);
 p.x=700;p.y=380;tick(g,.05);assert.equal(p.glacierSliding,false);
});
test('ball loses less speed on ice and keeps scoring attribution',()=>{
 const g=game(),normal=game('stadium');for(const m of [g,normal])Object.assign(m.ball,{x:430,y:240,vx:500,vy:0,lastTouch:1});
 tick(g,.05);tick(normal,.05);assert.ok(g.ball.vx>normal.ball.vx);assert.equal(g.ball.lastTouch,1);
});
test('icicles telegraph, stun once, preserve charge, protect ultimates and all four seats',()=>{
 for(let side=0;side<4;side++){
  const g=game('glacier','royale'),p=g.players[side];Object.assign(p,{x:700,y:380,mode:'charge',bumpCharge:.7});g.ball.x=1100;g.ball.y=100;
  g.icicles=[{id:1,x:700,y:380,age:1.2}];tick(g,.05);assert.equal(p.stun,0);
  g.icicles[0].age=1.39;tick(g,.02);assert.ok(p.stun>.7);assert.equal(p.mode,'charge');assert.ok(p.bumpCharge>=.7);
  const stun=p.stun;tick(g,.05);assert.ok(p.stun<stun);assert.equal(g.effects.filter(e=>e.type==='icicle_stun').length,1);
 }
 const g=game(),p=g.players[0];Object.assign(p,{x:700,y:380,mode:'satan',modeTime:1,ultGuard:1});g.icicles=[{id:1,x:700,y:380,age:1.39}];tick(g,.02);assert.equal(p.stun,0);assert.equal(p.mode,'satan');
});
test('icicles pause during cutin/countdown; goal clears hazards and resets schedule',()=>{
 const g=game(),layout=structuredClone(g.glacierIce);g.icicles=[{id:1,x:600,y:300,age:.5}];g.freeze=.2;tick(g,.05);assert.equal(g.icicles[0].age,.5);g.freeze=0;g.kickoff=1;tick(g,.05);assert.equal(g.icicles[0].age,.5);
 g.kickoff=0;g.goalDelay=.01;tick(g,.02);assert.equal(g.icicles.length,0);assert.equal(g.kickoff,3);assert.equal(g.nextIcicle,g.clock+7);assert.deepEqual(g.glacierIce,layout);
});
test('bounded random hazards expire and stay out of goal mouths',()=>{
 const g=game();for(let n=0;n<6000;n++){g.clock+=.05;updateGlacier(g,.05,()=>{});assert.ok(g.icicles.length<=3);for(const i of g.icicles)assert.ok(i.x>=260&&i.x<=1140&&i.y>=180&&i.y<=580&&i.age<2.1);}
 const s=game('stadium');s.clock=30;updateGlacier(s,.05,()=>{});assert.equal(s.icicles.length,0);
});
test('four peers and reconnect share authoritative glacier hazard ages and map',()=>{
 for(const mode of ['teams','royale']){const room=new Room('ICE123',async()=>0,()=>{},mode);const socket=()=>({readyState:1,messages:[],send(raw){this.messages.push(JSON.parse(raw));},close(){this.readyState=3;}});const clients=Array.from({length:4},socket);
  try{clients.forEach((s,i)=>room.join(s,{id:'p'+i,name:'P'+i},'goat'));room.game.mapId='glacier';resetGlacier(room.game);room.game.icicles=[{id:1,x:700,y:300,age:1}];room.game.phase='playing';room.game.kickoff=0;room.step();
   const states=clients.map(s=>s.messages.filter(m=>m.type==='state').at(-1).state);assert.deepEqual(states[0],states[3]);assert.equal(states[0].mapId,'glacier');assert.deepEqual(states[0].glacierIce,snapshot(room.game).glacierIce);
   room.leave('p1',clients[1]);clients[1].readyState=3;const back=socket();room.join(back,{id:'p1',name:'P1'},'goat');assert.deepEqual(back.messages.find(m=>m.type==='start').state.icicles,snapshot(room.game).icicles);assert.deepEqual(back.messages.find(m=>m.type==='start').state.glacierIce,snapshot(room.game).glacierIce);
  }finally{room.close();}
 }
});

