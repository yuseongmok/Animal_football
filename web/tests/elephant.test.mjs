import test from 'node:test';
import assert from 'node:assert/strict';
import {ANIMALS,player,createGame,action,input,tick,snapshot,goal} from '../shared/game.mjs';
const step=(g,n)=>{for(let i=0;i<n;i++)tick(g,.02)};
function setup(mode='duel'){
 const g=createGame([player('a','elephant',0,'코끼리'),player('b','goat',1,'상대'),...(mode==='duel'?[]:[player('c','penguin',2,'친구'),player('d','elephant',3,'적')])],120,mode);
 g.players.forEach(p=>Object.assign(p,{x:1100,y:600}));Object.assign(g.players[0],{x:500,y:380,fx:1,fy:0});Object.assign(g.players[1],{x:610,y:380});g.ball.x=800;g.ball.y=100;return g;
}
test('elephant close grab lifts then throws forwards, locks actions and keeps charge',()=>{
 const g=setup(),[a,b]=g.players;assert.equal(ANIMALS.elephant.cost,750);action(g,b,'bump_start');
 assert.ok(action(g,a,'skill'));step(g,20);assert.equal(b.grabbedBy,a.id);assert.ok(b.lift>0);assert.equal(action(g,b,'dash'),false);assert.equal(action(g,b,'ult'),false);
 step(g,20);assert.equal(b.grabbedBy,a.id);input(g,a.id,{x:0,y:-1});step(g,22);assert.equal(b.grabbedBy,null);assert.ok(b.thrownTime>0&&b.vy< -500&&Math.abs(b.vx)<1&&b.stun>0);assert.equal(b.mode,'charge');assert.equal(action(g,a,'skill'),false);
});
test('trunk ignores ball, distant, behind and ultimate-protected opponents',()=>{
 for(const patch of [{x:681},{x:540,y:510},{x:400},{ultGuard:2}]){
  const g=setup(),[a,b]=g.players;Object.assign(b,patch);g.ball.x=570;g.ball.y=380;
  action(g,a,'skill');step(g,40);assert.equal(b.grabbedBy,null);assert.equal(b.stun,0);assert.ok(!g.ball.held);assert.ok(a.cd.skill>8);
 }
});

test('unobstructed throw displacement is half of previous launch speed',()=>{
 const g=setup(),[a,b]=g.players;Object.assign(a,{x:180,y:380});Object.assign(b,{x:290,y:380});
 action(g,a,'skill');for(let i=0;i<80&&!b.thrownTime;i++)step(g,1);
 assert.ok(b.thrownTime>0);const old=structuredClone(g),start=b.x;
 old.players[1].vx*=2;old.players[1].vy*=2;
 step(g,40);step(old,40);
 assert.ok(Math.abs((b.x-start)/(old.players[1].x-start)-.5)<.01);
});
test('trunk chooses one nearest enemy, excludes teammate and releases on interruption',()=>{
 const g=setup('teams'),[a,b,c,d]=g.players;Object.assign(c,{x:550,y:380});Object.assign(d,{x:640,y:380});
 action(g,a,'skill');step(g,20);assert.equal(b.grabbedBy,'a');assert.equal(c.grabbedBy,null);assert.equal(d.grabbedBy,null);
 a.stun=.6;step(g,1);assert.equal(b.grabbedBy,null);assert.equal(b.lift,0);assert.equal(a.mode,'');
});
test('disconnect and goal reset clear lift and grabbed state',()=>{
 for(const reset of ['disconnect','goal']){
  const g=setup(),[a,b]=g.players;action(g,a,'skill');step(g,20);
  if(reset==='disconnect')a.forfeited=true;else goal(g,0);
  step(g,reset==='goal'?90:1);assert.equal(b.grabbedBy,null);assert.equal(b.lift,0);
 }
});
test('two elephants cannot grab same opponent',()=>{
 const g=setup('teams'),[a,b,c,d]=g.players;Object.assign(d,{side:2,x:700,y:380,fx:-1,fy:0});action(g,a,'skill');action(g,d,'skill');step(g,20);
 assert.equal(g.players.filter(p=>p.grabTarget===b.id).length,1);
});
test('slam freezes peers, clamps aim, locks target during dive and hits with stun',()=>{
 const g=setup(),[a,b]=g.players;a.energy=100;assert.ok(action(g,a,'ult'));const remaining=g.remaining;step(g,20);assert.equal(g.remaining,remaining);assert.equal(snapshot(g).cutin.animal,'elephant');
 step(g,35);assert.equal(a.mode,'eleaim');assert.ok(a.lift>90&&a.ultGuard>0);assert.equal(action(g,a,'dash'),false);
 input(g,a.id,{x:1,y:0,aim:{x:99999,y:-99999}});assert.equal(a.aim.x,a.x);step(g,17);
 input(g,a.id,{x:0,y:0});Object.assign(b,{x:750,y:380});assert.ok(action(g,a,'ult'));input(g,a.id,{aim:{x:1200,y:600}});assert.ok(Math.abs(a.aim.x-721)<.01);
 step(g,23);assert.equal(a.mode,'elerecover');assert.equal(a.lift,0);assert.ok(b.stun>.9&&b.vx>500&&b.tumble>0);assert.ok(g.effects.some(e=>e.type==='elephant_slam'));assert.equal(snapshot(g).players[0].aim.x,721);
});
test('slam is not interruptible and auto lands without confirmation',()=>{
 const g=setup(),[a,b]=g.players;b.animal='giraffe';a.energy=100;action(g,a,'ult');step(g,36);
 assert.ok(action(g,b,'skill'));assert.equal(a.stun,0);assert.equal(a.mode,'eleaim');step(g,225);assert.equal(a.lift,0);assert.ok(['elerecover',''].includes(a.mode));
});
test('slam excludes allies and guarded foes, pushes ball, airborne elephant cannot dribble',()=>{
 const g=setup('teams'),[a,b,c,d]=g.players;a.energy=100;action(g,a,'ult');step(g,55);
 Object.assign(g.ball,{x:a.x,y:a.y,vx:0,vy:0});step(g,1);assert.equal(g.ball.x,a.x);assert.equal(g.ball.y,a.y);
 input(g,a.id,{x:1,y:0});step(g,17);input(g,a.id,{x:0,y:0});Object.assign(b,{x:770,y:380,ultGuard:3});Object.assign(c,{x:690,y:380});Object.assign(d,{x:720,y:420});Object.assign(g.ball,{x:740,y:350});action(g,a,'ult');step(g,23);
 assert.equal(b.stun,0);assert.equal(c.stun,0);assert.ok(d.stun>0);assert.equal(g.ball.lastTouch,0);assert.ok(Math.hypot(g.ball.vx,g.ball.vy)>800);
});
test('throw near pitch boundary remains finite and inside arena',()=>{
 const g=setup(),[a,b]=g.players;Object.assign(a,{x:1200,y:600});Object.assign(b,{x:1290,y:600});action(g,a,'skill');step(g,80);
 assert.ok(Number.isFinite(b.x)&&b.x<=1296&&b.y<=681);assert.equal(b.grabbedBy,null);
});

test('narrow grab catches a forward diagonal target and holds for a full second',()=>{
 const g=setup(),[a,b]=g.players;Object.assign(b,{x:620,y:460});action(g,a,'skill');step(g,12);assert.equal(b.grabbedBy,'a');step(g,40);assert.equal(b.grabbedBy,'a');assert.ok(b.lift>60);step(g,10);assert.equal(b.grabbedBy,null);
});
test('thrown opponent travels beyond grab range and sweeps into a ball and another enemy',()=>{
 const g=setup('royale'),[a,b,c,d]=g.players;Object.assign(c,{x:780,y:380});Object.assign(d,{x:1100,y:650});Object.assign(g.ball,{x:700,y:380});action(g,a,'skill');const collisions=new Set();for(let i=0;i<85;i++){step(g,1);for(const e of g.effects)if(e.type==='elephant_collision')collisions.add(e.id);}
 assert.ok(b.x>790&&b.x<900);assert.ok(c.stun>0&&c.vx>0);assert.ok(g.ball.vx>500);assert.equal(g.ball.lastTouch,a.side);
 assert.equal(collisions.size,2);assert.ok(b.throwHits.ball&&b.throwHits[c.id]);assert.equal(snapshot(g).players[1].throwHits,undefined);
});
test('projectile sweep cannot skip a near-tangent ball at low tick rate',()=>{
 const g=setup(),[a,b]=g.players;action(g,a,'skill');step(g,62);const x=b.x;Object.assign(g.ball,{x:x+20,y:b.y+54,vx:0,vy:0});tick(g,.05);
 assert.ok(b.throwHits.ball);assert.equal(g.ball.lastTouch,0);assert.ok(g.ball.vx>1000);
});
test('throw collateral respects team, ultimate immunity and owned ball',()=>{
 const g=setup('teams'),[a,b,c,d]=g.players;Object.assign(c,{x:800,y:380});Object.assign(d,{x:900,y:380,ultGuard:4});Object.assign(g.ball,{x:750,y:380,held:'d',z:60});
 action(g,a,'skill');step(g,85);assert.equal(c.stun,0);assert.equal(d.stun,0);assert.equal(g.ball.held,'d');assert.equal(g.effects.filter(e=>e.type==='elephant_collision').length,0);
});
test('keyboard aim reaches every map edge without moving the elephant or reading mouse aim',()=>{
 const g=setup(),[a]=g.players;a.energy=100;action(g,a,'ult');step(g,51);
 input(g,a.id,{x:1,y:0});step(g,65);assert.equal(a.aim.x,1296);assert.equal(a.x,500);
 input(g,a.id,{x:0,y:-1,aim:{x:104,y:681}});step(g,25);assert.equal(a.aim.y,79);assert.equal(a.aim.x,1296);
 assert.ok(action(g,a,'ult'));input(g,a.id,{x:-1,y:1});step(g,23);assert.equal(a.x,1296);assert.equal(a.y,79);
});
test('held elephant retains lift and flight clears when thrower leaves',()=>{
 const g=setup(),[a,b]=g.players;b.animal='elephant';action(g,a,'skill');step(g,40);assert.ok(b.lift>60);step(g,22);assert.ok(b.thrownTime>0);a.forfeited=true;step(g,1);assert.equal(b.thrownTime,0);assert.equal(b.lift,0);
});
