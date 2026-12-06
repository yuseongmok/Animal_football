import test from 'node:test';import assert from 'node:assert/strict';
import {createGame,player,tick,snapshot} from '../shared/game.mjs';import {chooseMap} from '../shared/maps.mjs';import {updateBeach,beachContacts,resetBeach} from '../shared/beach.mjs';import {Room} from '../server/room.mjs';
const game=(mode='duel',map='beach')=>createGame(Array.from({length:mode==='duel'?2:4},(_,i)=>player('p'+i,'goat',i)),120,mode,map);
const crab=(x=400,y=250)=>({id:2,x,y,prevX:x,prevY:y,vx:0,vy:0,tx:x,ty:y,turn:2,age:2,hits:{}});
test('five maps enter equal random intervals',()=>{assert.deepEqual([.1,.3,.5,.7,.9].map(n=>chooseMap(()=>n)),['stadium','jungle','glacier','mushroom','beach']);assert.equal(game().mapId,'beach');});
test('stream warns first then carries players downward against input, preserving charge and guard',()=>{
 const g=game(),p=g.players[0];Object.assign(p,{x:400,y:250,mode:'charge',bumpCharge:.7,ultGuard:1,input:{x:0,y:-1}});g.surfWaves=[{id:1,x:400,y:-110,width:290,age:.5}];tick(g,.05);assert.equal(p.surfTime,0);
 p.y=250;g.surfWaves[0].age=2.1;tick(g,.05);assert.ok(p.y>260&&p.surfTime>0);assert.equal(p.mode,'charge');assert.ok(p.bumpCharge>=.7);assert.equal(p.stun,0);
 const other=g.players[1];other.x=900;other.y=250;other.input={x:0,y:0};tick(g,.05);assert.equal(other.y,250);
});
test('surf pushes grounded ball, preserves last touch, and ignores held/flying entities',()=>{
 for(const flying of [false,true]){const g=game();g.surfWaves=[{id:1,x:400,width:290,y:250,age:2.1}];Object.assign(g.ball,{x:400,y:250,vx:50,vy:0,z:flying?30:0,lastTouch:1});updateBeach(g,.05);assert.equal(g.ball.lastTouch,1);assert.equal(g.ball.vy>0,!flying);}
 const g=game(),p=g.players[0];Object.assign(p,{x:400,y:250,carriedBy:'p1'});g.surfWaves=[{id:1,x:400,width:290,y:250,age:2.1}];updateBeach(g,.05);assert.equal(p.y,250);assert.equal(p.surfTime,0);
});
test('wandering crabs hit all seats with tumble/stun; charge survives and ultimates are protected',()=>{
 for(let side=0;side<4;side++){const g=game('royale'),p=g.players[side];Object.assign(p,{x:420,y:250,mode:'charge',bumpCharge:.5});g.ball.x=1100;g.ball.y=600;g.crabs=[crab()];tick(g,.02);assert.ok(p.stun>0&&p.tumble>0&&p.vx>700);assert.equal(p.mode,'charge');assert.ok(p.bumpCharge>=.5);const id=p.impactId;p.x=420;p.y=250;tick(g,.02);assert.equal(p.impactId,id);}
 const g=game(),p=g.players[0];Object.assign(p,{x:420,y:250,mode:'spin',modeTime:1,ultGuard:1});g.crabs=[crab()];tick(g,.02);assert.equal(p.stun,0);assert.equal(p.mode,'spin');
});
test('crab emergence is safe, relative swept contacts catch crossings and ball attribution stays intact',()=>{
 const g=game(),p=g.players[0];p.x=420;p.y=250;g.crabs=[{...crab(),age:.5}];tick(g,.02);assert.equal(p.stun,0);
 const c=crab();g.crabs=[c];p.x=600;p.y=250;beachContacts(g,new Map([[p,{x:200,y:250}]]),()=>{});assert.ok(p.stun>0);
 const h=game();h.crabs=[crab()];Object.assign(h.ball,{x:420,y:250,lastTouch:1});beachContacts(h,new Map(),()=>{});assert.ok(h.ball.vx>800);assert.equal(h.ball.lastTouch,1);
});
test('random crabs move within bounds; stream and crab population/lifetimes stay bounded',()=>{
 const g=game();let moved=false;for(let n=0;n<4000;n++){g.clock+=.05;updateBeach(g,.05);assert.ok(g.crabs.length<=3&&g.surfWaves.length<=1);for(const c of g.crabs){assert.ok(c.x>=180&&c.x<=1220&&c.y>=145&&c.y<=615&&c.age<20);if(Math.hypot(c.vx,c.vy)>20)moved=true;}for(const w of g.surfWaves)assert.ok(w.x>=300&&w.x<=1100&&w.age<4);}assert.ok(moved);
 const s=game('duel','stadium');s.clock=10;updateBeach(s,.05);assert.equal(s.crabs.length+s.surfWaves.length,0);
});
test('cutins/countdown stop hazards and surfing; goals reset the beach',()=>{
 const g=game();g.crabs=[crab()];g.surfWaves=[{id:1,x:400,y:250,width:290,age:2.1}];g.players[0].surfTime=.3;g.freeze=.5;tick(g,.05);assert.equal(g.crabs[0].age,2);assert.equal(g.players[0].surfTime,.3);g.freeze=0;g.kickoff=1;tick(g,.05);assert.equal(g.surfWaves[0].age,2.1);g.kickoff=0;g.goalDelay=.01;tick(g,.02);assert.equal(g.crabs.length+g.surfWaves.length,0);assert.equal(g.players[0].surfTime,0);assert.equal(g.kickoff,3);
});
test('four peers/reconnect share current wave and wandering crab positions',()=>{
 for(const mode of ['teams','royale']){const room=new Room('SEA123',async()=>0,()=>{},mode);const socket=()=>({readyState:1,messages:[],send(raw){this.messages.push(JSON.parse(raw));},close(){this.readyState=3;}});const clients=Array.from({length:4},socket);
 try{clients.forEach((s,i)=>room.join(s,{id:'p'+i,name:'P'+i},'goat'));room.game.mapId='beach';resetBeach(room.game);room.game.crabs=[crab()];room.game.surfWaves=[{id:1,x:400,y:250,width:290,age:2.1}];room.game.phase='playing';room.game.kickoff=0;room.step();const states=clients.map(s=>s.messages.filter(m=>m.type==='state').at(-1).state);assert.deepEqual(states[0],states[3]);assert.equal(states[0].mapId,'beach');room.leave('p1',clients[1]);clients[1].readyState=3;const back=socket();room.join(back,{id:'p1',name:'P1'},'goat');const state=back.messages.find(m=>m.type==='start').state;assert.deepEqual(state.crabs,snapshot(room.game).crabs);assert.deepEqual(state.surfWaves,snapshot(room.game).surfWaves);
 }finally{room.close();}}
});
