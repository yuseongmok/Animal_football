import test from 'node:test';
import assert from 'node:assert/strict';
import {createGame,player,action,tick,bumpQuality,snapshot} from '../shared/game.mjs';

test('headbutt reports actual alignment and charge on both facing directions',()=>{
 for(const fx of [-1,1]) for(const [charge,dx,dy,quality] of [[1,85,0,'clean'],[.2,85,0,'light'],[1,40,65,'glance']]){
  const p=player('a','goat',0,'A'),q=player('b','penguin',1,'B');p.fx=fx;
  const g=createGame([p,q]);g.ball.x=p.x+dx*fx;g.ball.y=p.y+dy;
  p.mode='charge';p.bumpCharge=charge;const x=p.x,y=p.y;
  assert.equal(bumpQuality(p,g.ball.x,g.ball.y),quality);
  action(g,p,'bump_release');tick(g,1/60);
  const hit=g.effects.find(e=>e.type==='bump_hit');assert.ok(hit);assert.equal(hit.quality,quality);assert.equal(hit.side,0);
  assert.equal(p.x,x);assert.equal(p.y,y);
  tick(g,1/60);assert.equal(g.effects.filter(e=>e.type==='bump_hit').length,1);
  assert.ok(JSON.stringify(snapshot(g)).includes('bump_hit'));
 }
});
test('visible radius includes overlapping ball edge but misses beyond it',()=>{
 for(const [distance,hit] of [[75,true],[77,false]]){
  const p=player('a','goat',0,'A'),g=createGame([p,player('b','penguin',1,'B')]);
  g.ball.x=p.x+24+distance;g.ball.y=p.y;p.mode='charge';p.bumpCharge=1;
  action(g,p,'bump_release');tick(g,1/60);
  assert.equal(g.effects.some(e=>e.type==='bump_hit'),hit);
 }
});
test('charging retains normal acceleration, analog speed and ice movement',()=>{
 for(const icy of [false,true]) for(const x of [1,.4]){
  const states=[false,true].map(charge=>{
   const p=player('a','goat',0,'A'),g=createGame([p,player('b','penguin',1,'B')]);
   p.input={x,y:0};p.runSpeed=300;g.ball.y=100;
   if(icy)g.ice.push({x:p.x,y:p.y,r:500,life:5});
   if(charge)action(g,p,'bump_start');
   for(let i=0;i<25;i++)tick(g,1/60);
   return p;
  });
  assert.equal(states[0].x,states[1].x);assert.equal(states[0].runSpeed,states[1].runSpeed);
 }
});
