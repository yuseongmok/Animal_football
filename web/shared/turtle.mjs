export const HIDE_TIME=2,SHELL_TIME=4,SHELL_RADIUS=72,SHELL_SPEED=1800;
const clamp=(x,a,b)=>Math.max(a,Math.min(b,x));
export const hideRadius=p=>25+41*Math.min(1,(HIDE_TIME-p.modeTime)/.2,p.modeTime/.15);
export function launchShell(g,p){
 let fx=p.fx,fy=p.fy;if(Math.abs(fx)<.32)fx=(fx<0?-1:1)*.32;if(Math.abs(fy)<.32)fy=(fy<0?-1:1)*.32;const d=Math.hypot(fx,fy);
 g.shells.push({id:++g.eventId,owner:p.id,side:p.side,x:clamp(p.x+p.fx*60,152,1248),y:clamp(p.y+p.fy*60,127,633),vx:fx/d*SHELL_SPEED,vy:fy/d*SHELL_SPEED,life:SHELL_TIME,hits:{}});
 p.shellAway=4.35;p.shellFired=true;
}
export function updateTurtles(g,dt,effect){
 g.shells??=[];
 function hit(owner,x,y,r,hits,projectile){
  for(const q of [...g.players,g.ball]){
   const ball=q===g.ball,key=ball?'ball':q.id;
   if(ball?(q.z>0||q.held||q.flight):(q.id===owner.id||q.forfeited||(g.mode==='teams'&&q.side%2===owner.side%2)||q.ultGuard>0||q.knockGuard>0||q.grabbedBy||q.pulledBy||q.carriedBy))continue;
   const dx=q.x-x,dy=q.y-y,d=Math.hypot(dx,dy);
   if(d>r+(ball?28:24)||(hits[key]??-1)>g.clock)continue;
   hits[key]=g.clock+.45;const nx=d>1?dx/d:owner.fx,ny=d>1?dy/d:owner.fy;
   q.vx=nx*(ball?1050:projectile?850:720);q.vy=ny*(ball?1050:projectile?850:720);
   if(ball)q.lastTouch=owner.side;
   else {q.stun=projectile?.95:.2;q.tumble=projectile?.85:0;q.knockGuard=.45;q.runSpeed=0;q.impactId=++g.eventId;if(q.mode!=='charge'){q.mode='';q.modeTime=0;}}
   effect(g,ball?'turtle_ball':'turtle_hit',q.x,q.y,{side:owner.side,life:.3});
  }
 }
 for(const p of g.players){
  if(p.animal!=='turtle')continue;
  p.shellAway=Math.max(0,(p.shellAway||0)-dt);
  if(p.forfeited){p.shellAway=0;continue;}
  if(p.mode==='hide'){p.runSpeed=0;p.modeTime-=dt;if(p.modeTime<=0)p.mode='';else hit(p,p.x,p.y,hideRadius(p),p.hits,false);}
  if(p.mode==='shellthrow'){p.vx=p.vy=0;p.modeTime-=dt;if(!p.shellFired&&p.modeTime<=.15)launchShell(g,p);if(p.modeTime<=0)p.mode='';}
 }
 for(const s of g.shells){
  const owner=g.players.find(p=>p.id===s.owner&&!p.forfeited);
  if(!owner){s.life=0;continue;}
  const travel=Math.min(dt,s.life),steps=Math.max(1,Math.ceil(Math.hypot(s.vx,s.vy)*travel/12));
  for(let i=0;i<steps;i++){
   s.x+=s.vx*travel/steps;s.y+=s.vy*travel/steps;let bounce=false;
   if(s.x<152||s.x>1248){s.x=s.x<152?304-s.x:2496-s.x;s.vx=-s.vx;bounce=true;}
   if(s.y<127||s.y>633){s.y=s.y<127?254-s.y:1266-s.y;s.vy=-s.vy;bounce=true;}
   if(bounce)effect(g,'turtle_bounce',s.x<164?80:s.x>1236?1320:s.x,s.y<139?55:s.y>621?705:s.y,{side:s.side,life:.25});
   hit(owner,s.x,s.y,SHELL_RADIUS,s.hits,true);
  }
  s.life-=dt;if(s.life<=0)owner.shellAway=.35;
 }
 g.shells=g.shells.filter(s=>s.life>0);
}
