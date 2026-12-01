import test from 'node:test';
import assert from 'node:assert/strict';
import {createGame,player,tick,input,action,LEFT,RIGHT,BALL_RADIUS,RABBIT_RANGE,rabbitTarget} from '../shared/game.mjs';
const game=(animal='goat')=>createGame([player('a',animal,0,'A'),player('b','penguin',1,'B')]);
const advance=(g,seconds)=>{for(let i=0;i<seconds*60;i++)tick(g,1/60)};
test('rabbit clamps default, diagonal, forged and timeout targets on both sides',()=>{
 for(const side of [0,1]){
  const g=game('rabbit'),p=g.players[side];p.animal='rabbit';p.energy=100;g.ball.x=p.x;g.ball.y=p.y;
  action(g,p,'ult');advance(g,.75);
  const inRange=t=>assert.ok(Math.hypot(t.x-p.x,t.y-p.y)<=RABBIT_RANGE+1e-6);
  inRange(p.aim);input(g,p.id,{aim:{x:99999,y:-99999}});inRange(p.aim);
  assert.deepEqual(rabbitTarget(p,p.x+10,p.y+10),{x:p.x+10,y:p.y+10});
  p.aim={x:-99999,y:99999};action(g,p,'ult');inRange(g.ball.flight.to);
  const h=game('rabbit'),q=h.players[0];q.energy=100;h.ball.x=q.x;h.ball.y=q.y;action(h,q,'ult');advance(h,.75);
  q.aim={x:99999,y:99999};q.modeTime=.001;tick(h,1/60);
  assert.ok(Math.hypot(h.ball.flight.to.x-q.x,h.ball.flight.to.y-q.y)<=RABBIT_RANGE+1e-6);
 }
});
test('large ball bounces inward off all four walls with radius clearance',()=>{
 for(const [x,y,vx,vy] of [[90,100,-500,0],[1310,100,500,0],[700,60,0,-500],[700,700,0,500]]){
  const g=game();Object.assign(g.ball,{x,y,vx,vy});tick(g,1/60);
  assert.ok(g.ball.x>=80+BALL_RADIUS&&g.ball.x<=1320-BALL_RADIUS);assert.ok(g.ball.y>=55+BALL_RADIUS&&g.ball.y<=705-BALL_RADIUS);
  if(vx)assert.ok(g.ball.vx*vx<0);if(vy)assert.ok(g.ball.vy*vy<0);assert.deepEqual(g.score,[0,0]);
 }
});
test('player cannot push the larger ball through a solid wall',()=>{
 const g=game(),p=g.players[0];p.x=104;p.y=100;g.ball.x=122;g.ball.y=100;
 for(let i=0;i<10;i++){tick(g,1/60);assert.ok(g.ball.x>=80+BALL_RADIUS);assert.ok(g.ball.y>=55+BALL_RADIUS)}
});
test('being hit preserves charge, release during stun waits for recovery',()=>{
 const g=game('giraffe'),a=g.players[0],b=g.players[1];b.x=a.x+115;
 action(g,b,'bump_start');advance(g,.5);const before=b.bumpCharge;action(g,a,'skill');
 assert.ok(b.stun>0);assert.equal(b.mode,'charge');assert.equal(b.bumpCharge,before);
 action(g,b,'bump_release');tick(g,1/60);assert.equal(b.mode,'charge');assert.ok(b.bumpCharge>=before);
 advance(g,.95);assert.equal(b.mode,'headbutt');assert.equal(b.bumpReleaseQueued,false);
});
test('charged headbutt stays stationary and hits harder, capped at one second',()=>{
 const run=hold=>{const g=game(),p=g.players[0];g.players[1].y=600;action(g,p,'bump_start');advance(g,hold);assert.equal(p.mode,'charge');assert.ok(p.bumpCharge<=1);const x=p.x;action(g,p,'bump_release');advance(g,.4);return p.x-x};
 const short=run(0),full=run(1);assert.equal(short,0);assert.equal(full,0);assert.equal(run(4),full);
 const hit=hold=>{const g=game(),p=g.players[0],q=g.players[1];q.x=p.x+65;action(g,p,'bump_start');advance(g,hold);assert.equal(q.stun,0);action(g,p,'bump_release');tick(g,1/60);return q.vx};
 assert.ok(hit(1)>hit(0)*2);
});
test('charge cancellation and release during cutin do not leave stuck charges',()=>{
 const g=game(),p=g.players[0];action(g,p,'bump_start');advance(g,.3);action(g,p,'bump_cancel');assert.equal(p.mode,'');assert.equal(action(g,p,'bump_release'),false);
 action(g,p,'bump_start');advance(g,.4);const charge=p.bumpCharge;g.freeze=.2;action(g,p,'bump_release');advance(g,.1);assert.equal(p.bumpCharge,charge);advance(g,.15);assert.equal(p.mode,'headbutt');assert.equal(p.bumpReleaseQueued,false);
});
test('satan shoots offset balls forward faster than its charge in both directions',()=>{
 for(const direction of [-1,1]){
  const g=game(),p=g.players[0];p.x=700;p.fx=direction;p.mode='satan';p.modeTime=2;g.players[1].y=600;
  g.ball.x=p.x+direction*35;g.ball.y=p.y+18;tick(g,1/60);
  assert.ok(g.ball.vx*direction>1450);assert.equal(g.ball.vy,0);assert.equal(g.ball.y,p.y);
  advance(g,.15);assert.ok((g.ball.x-p.x)*direction>70);
 }
});
test('running accelerates to a cap, respects analog input and resets on release',()=>{
 const g=game(),p=g.players[0];input(g,'a',{x:.5,y:0});const start=p.x;tick(g,1/60);const first=p.x-start;
 advance(g,.7);assert.equal(p.runSpeed,340);const before=p.x;tick(g,1/60);assert.ok(p.x-before>first*1.4);assert.ok(first>=220*.5/60);
 input(g,'a',{x:0,y:0});tick(g,1/60);assert.equal(p.runSpeed,0);
});
test('ultimate hit rolls, prevents actions, releases held ball and cannot chain stun',()=>{
 const g=game('giraffe'),p=g.players[0],q=g.players[1];p.mode='spin';p.modeTime=2;q.x=p.x+55;q.mode='aim';g.ball.held=q.id;g.ball.z=60;
 tick(g,1/60);assert.ok(q.tumble>.5);assert.ok(q.stun>.9);assert.equal(q.mode,'');assert.equal(g.ball.held,undefined);assert.equal(action(g,q,'dash'),false);
 const hit=q.impactId,stun=q.stun;q.x=p.x+30;tick(g,1/60);assert.equal(q.impactId,hit);assert.ok(q.stun<stun);
 p.mode='';p.x=150;g.ball.x=700;g.ball.vx=0;advance(g,1.3);assert.equal(q.stun,0);assert.equal(q.tumble,0);assert.equal(action(g,q,'dash'),true);
});
test('stun prevents ice steering and freeze pauses recovery',()=>{
 const g=game(),q=g.players[1];q.stun=.8;q.tumble=.4;g.ice.push({x:q.x,y:q.y,r:100,life:4});input(g,q.id,{x:1,y:0});const x=q.x;tick(g,1/60);assert.equal(q.x,x);
 const stun=q.stun,roll=q.tumble;g.freeze=.5;advance(g,.2);assert.equal(q.stun,stun);assert.equal(q.tumble,roll);
});
test('ultimates produce heavy hits or capture; neck slice also rolls',()=>{
 for(const animal of ['goat','penguin','giraffe','rabbit']){
  const g=game(animal),p=g.players[0],q=g.players[1];q.x=650;q.y=380;p.energy=100;g.ball.x=p.x+30;
  assert.equal(action(g,p,'ult'),true);advance(g,.72);
  if(animal==='rabbit'){input(g,p.id,{x:0,y:0,aim:{x:q.x,y:q.y}});action(g,p,'ult')}
  for(let frame=0;frame<100&&!q.impactId;frame++)tick(g,1/60);
  assert.ok(q.impactId>0,animal);assert.ok(animal==='goat'?q.carriedBy===p.id:q.tumble>0,animal);
 }
 const g=game('giraffe');g.players[1].x=640;action(g,g.players[0],'skill');assert.ok(g.players[1].tumble>0);
});
test('input is normalized and players stay inside the field',()=>{const g=game();input(g,'a',{x:900,y:900});advance(g,20);assert.ok(g.players[0].x<=RIGHT-24);assert.ok(g.players[0].y<=681)});
test('only crossing the goal mouth scores; goals reset positions',()=>{const g=game();g.ball.x=RIGHT-10;g.ball.y=100;g.ball.vx=600;tick(g,1/60);assert.deepEqual(g.score,[0,0]);assert.ok(g.ball.vx<0);g.ball.x=RIGHT-10;g.ball.y=380;g.ball.vx=600;tick(g,1/60);assert.deepEqual(g.score,[1,0]);advance(g,2);assert.equal(g.ball.x,700)});
test('ultimate freezes all game timers and ball motion then starts goat rush',()=>{const g=game(),p=g.players[0];p.energy=100;p.cd.dash=2;g.ball.vx=100;assert.equal(action(g,p,'ult'),true);const remaining=g.remaining;advance(g,.3);assert.equal(g.remaining,remaining);assert.equal(p.cd.dash,2);assert.equal(g.ball.x,700);assert.equal(p.energy,0);advance(g,.5);assert.equal(p.mode,'satan');assert.ok(p.x>530)});
test('rabbit has exactly three chained dashes then a cooldown',()=>{const g=game('rabbit'),p=g.players[0];for(let i=0;i<3;i++){assert.equal(action(g,p,'dash'),true);advance(g,.3)}assert.equal(p.charges,0);assert.ok(p.cd.skill>8);assert.equal(action(g,p,'skill'),false)});
test('rabbit requires nearby ball and exposes target before flight',()=>{const g=game('rabbit'),p=g.players[0];p.energy=100;assert.equal(action(g,p,'ult'),false);g.ball.x=p.x+30;assert.equal(action(g,p,'ult'),true);advance(g,.8);assert.equal(p.mode,'aim');assert.equal(g.ball.held,'a');input(g,'a',{x:0,y:0,aim:{x:1200,y:350}});assert.ok(Math.hypot(p.aim.x-p.x,p.aim.y-p.y)<=RABBIT_RANGE+1e-6);assert.equal(action(g,p,'ult'),true);assert.ok(g.ball.flight);advance(g,.8);assert.equal(g.ball.z,0);assert.ok(g.ball.x<1200)});
test('penguin ultimate launches two projectiles with persistent ice',()=>{const g=game('penguin'),p=g.players[0];p.energy=100;action(g,p,'ult');advance(g,.9);assert.equal(g.projectiles.length,2);assert.ok(g.ice.length>0);assert.equal(p.stun,0)});
test('giraffe neck slice knocks a wide target back',()=>{const g=game('giraffe'),p=g.players[0],q=g.players[1];q.x=p.x+115;action(g,p,'skill');assert.ok(q.vx>0);assert.ok(q.stun>0)});
test('match ends consistently and cannot accept actions afterward',()=>{const g=game();g.remaining=.01;g.score=[2,1];tick(g,1/60);assert.equal(g.phase,'finished');assert.equal(g.winner,0);assert.equal(action(g,g.players[0],'dash'),false)});
