const free=p=>!p.forfeited&&!p.carriedBy&&!p.pulledBy&&!p.grabbedBy&&!p.rideBy;
const unit=(x,y)=>{const d=Math.hypot(x,y)||1;return {x:x/d,y:y/d};};
export function resetMushroom(g){g.mushrooms=[];g.nextMushroom=g.clock+4;for(const p of g.players)p.springTime=p.springDuration=p.springVX=p.springVY=0;}
export function updateMushroom(g,dt){
 if(g.mapId!=='mushroom')return;
 for(const p of g.players){if(!free(p)){p.springTime=0;continue;}if(p.springTime>0){p.x+=p.springVX*dt;p.y+=p.springVY*dt;p.springVX*=Math.exp(-.9*dt);p.springVY*=Math.exp(-.9*dt);p.springTime=Math.max(0,p.springTime-dt);}}
 for(const m of g.mushrooms)m.age+=dt;
 g.mushrooms=g.mushrooms.filter(m=>m.age<11&&(m.usedAt<0||m.age-m.usedAt<.45));
 if(g.clock>=g.nextMushroom){g.nextMushroom=g.clock+6+Math.random()*3;
  for(let attempt=0,count=0;attempt<60&&count<2&&g.mushrooms.length<4;attempt++){
   const x=240+Math.random()*920,y=170+Math.random()*420;
   if(Math.hypot(x-700,y-380)<100||g.mushrooms.some(m=>Math.hypot(x-m.x,y-m.y)<180)||g.players.some(p=>Math.hypot(x-p.x,y-p.y)<85)||Math.hypot(x-g.ball.x,y-g.ball.y)<85)continue;
   g.mushrooms.push({id:++g.eventId,x,y,age:0,usedAt:-1,r:40});count++;
  }
 }
}
function spring(g,p,n,wall,effect){
 const strength=wall?780:1080;p.springVX=n.x*strength;p.springVY=n.y*strength;p.springTime=p.springDuration=wall?.42:.85;p.vx=p.vy=0;p.impactId=++g.eventId;
 // Environment launch is displacement, not a stun or an ability cancellation.
 if(wall){const dot=p.fx*n.x+p.fy*n.y;if(dot<0){p.fx-=2*dot*n.x;p.fy-=2*dot*n.y;}if(p.mode==='sleigh')p.sleighAngle=Math.atan2(p.fy,p.fx);}
 effect(g,wall?'mushroom_wall':'mushroom_launch',p.x,p.y,{side:p.side,targetId:p.id,life:.5});
}
function segmentDistance(m,a,b){const dx=b.x-a.x,dy=b.y-a.y,t=Math.max(0,Math.min(1,((m.x-a.x)*dx+(m.y-a.y)*dy)/(dx*dx+dy*dy||1)));return Math.hypot(m.x-a.x-dx*t,m.y-a.y-dy*t);}
export function mushroomContacts(g,before,effect){
 if(g.mapId!=='mushroom'||g.goalDelay>0)return;
 for(const p of g.players){if(!free(p))continue;const nx=p.x<=104.1?1:p.x>=1295.9?-1:0,ny=p.y<=79.1?1:p.y>=680.9?-1:0;
  if(nx||ny){const n=unit(nx,ny);p.x=Math.max(108,Math.min(1292,p.x));p.y=Math.max(83,Math.min(677,p.y));spring(g,p,n,true,effect);}
 }
 const b=g.ball,grounded=!b.held&&!b.flight&&b.z<=0;
 if(grounded){const mouthY=b.y>308&&b.y<452,mouthX=g.mode==='royale'&&b.x>628&&b.x<772;
  const nx=!mouthY?(b.x<=108.1?1:b.x>=1291.9?-1:0):0,ny=!mouthX?(b.y<=83.1?1:b.y>=676.9?-1:0):0;
  if(nx||ny){if(nx){b.vx=nx*Math.max(750,Math.abs(b.vx));b.x+=nx*2;}if(ny){b.vy=ny*Math.max(750,Math.abs(b.vy));b.y+=ny*2;}effect(g,'mushroom_wall',b.x,b.y,{side:-1,targetId:'ball',life:.5});}
 }
 for(const m of g.mushrooms){if(m.age<1.2||m.usedAt>=0)continue;
  for(const q of [...g.players,b]){const ball=q===b;if(ball?!grounded:(!free(q)||q.springTime>0||q.lift>0||['eleaim','eledive'].includes(q.mode)))continue;
   const start=before.get(q)||q;if(segmentDistance(m,start,q)>m.r+(ball?28:24))continue;
   let dx=q.x-start.x,dy=q.y-start.y;if(Math.hypot(dx,dy)<.1){dx=q.vx+(ball?0:q.input.x*q.runSpeed);dy=q.vy+(ball?0:q.input.y*q.runSpeed);}if(Math.hypot(dx,dy)<.1){dx=ball?q.x-m.x:q.fx;dy=ball?q.y-m.y:q.fy;}if(Math.hypot(dx,dy)<.1)dx=1;const n=unit(dx,dy);
   if(ball){b.vx=n.x*1150;b.vy=n.y*1150;effect(g,'mushroom_launch',b.x,b.y,{side:-1,targetId:'ball',life:.5});}else spring(g,q,n,false,effect);
   m.usedAt=m.age;break;
  }
 }
}
