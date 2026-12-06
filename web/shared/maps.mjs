export const MAPS=['stadium','jungle','glacier','mushroom','beach'];
export const WEB_RADIUS=84,WEB_ACTIVE=2,WEB_LIFE=10,PEEL_ACTIVE=1.4,PEEL_LIFE=9.4;
export function chooseMap(random=Math.random){return MAPS[Math.min(MAPS.length-1,Math.max(0,Math.floor(random()*MAPS.length)))];}
export function resetJungle(g){g.jungleWebs=[];g.junglePeels=[];g.nextJungleWeb=g.clock+6;g.nextJungleBanana=g.clock+3;}
export function webMultiplier(g,x,y){return g.mapId==='jungle'&&g.jungleWebs?.some(w=>w.age>=WEB_ACTIVE&&w.age<WEB_LIFE&&Math.hypot(x-w.x,y-w.y)<w.r)?.5:1;}
export function updateJungle(g,dt){
 if(g.mapId!=='jungle')return;
 for(const w of g.jungleWebs)w.age+=dt;for(const b of g.junglePeels)b.age+=dt;
 g.jungleWebs=g.jungleWebs.filter(w=>w.age<WEB_LIFE);g.junglePeels=g.junglePeels.filter(b=>b.age<PEEL_LIFE);
 if(g.clock>=g.nextJungleWeb){
  g.nextJungleWeb=g.clock+14;g.jungleWebs=[];
  // Independently sampled positions, with open goal mouths and readable spacing.
  for(let attempt=0;attempt<64&&g.jungleWebs.length<3;attempt++){
   const x=260+Math.random()*880,y=180+Math.random()*400;
   if(Math.hypot(x-700,y-380)<125||g.jungleWebs.some(w=>Math.hypot(x-w.x,y-w.y)<210))continue;
   g.jungleWebs.push({id:++g.eventId,x,y,r:WEB_RADIUS,age:0});
  }
 }
 if(g.clock>=g.nextJungleBanana){
  g.nextJungleBanana=g.clock+5+Math.random()*2;const x=290+Math.random()*240,y=180+Math.random()*400;
  for(const [px,py] of [[x,y],[1400-x,760-y]])g.junglePeels.push({id:++g.eventId,x:px,y:py,age:0});
  g.junglePeels=g.junglePeels.slice(-6);
 }
}
function distanceToSegment(x,y,a,b){const dx=b.x-a.x,dy=b.y-a.y,t=Math.max(0,Math.min(1,((x-a.x)*dx+(y-a.y)*dy)/(dx*dx+dy*dy||1)));return Math.hypot(x-a.x-dx*t,y-a.y-dy*t);}
export function jungleContacts(g,before,effect){
 if(g.mapId!=='jungle')return;
 for(const b of g.junglePeels){
  if(b.age<PEEL_ACTIVE||b.age>=PEEL_LIFE)continue;
  for(const q of [...g.players,g.ball]){
   const ball=q===g.ball;
   if(ball?(q.z>0||q.held||q.flight):(q.forfeited||q.ultGuard>0||q.knockGuard>0||q.grabbedBy||q.carriedBy||q.pulledBy||q.rideBy))continue;
   if(distanceToSegment(b.x,b.y,before.get(q)||q,q)>20+(ball?28:24))continue;
   let dx=q.vx+(ball?0:q.input.x*q.runSpeed),dy=q.vy+(ball?0:q.input.y*q.runSpeed),d=Math.hypot(dx,dy);
   if(d<1){dx=ball?1:q.fx;dy=ball?0:q.fy;d=Math.hypot(dx,dy)||1;}
   q.vx=dx/d*(ball?650:520);q.vy=dy/d*(ball?650:520);
   if(!ball){q.stun=Math.max(q.stun,.4);q.tumble=Math.max(q.tumble,.4);q.knockGuard=.65;q.runSpeed=0;q.impactId=++g.eventId;if(q.mode!=='charge'){q.mode='';q.modeTime=0;}}
   // A neutral map hazard must never change who last touched the ball.
   effect(g,'jungle_slip',q.x,q.y,{side:ball?-1:q.side,targetId:ball?'ball':q.id,life:.4});b.age=PEEL_LIFE;break;
  }
 }
 g.junglePeels=g.junglePeels.filter(b=>b.age<PEEL_LIFE);
}
