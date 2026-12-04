// Shared authoritative elephant rules; positions stay on the pitch, lift is visual.
export const ELEPHANT_RANGE=Math.hypot(1192,602), ELEPHANT_RADIUS=145, GRAB_RANGE=180, GRAB_DURATION=1.45, AIM_DURATION=4;
const clamp=(v,a,b)=>Math.max(a,Math.min(b,v));
export const elephantAir=p=>p.mode==='eleaim'||p.mode==='eledive';
export function elephantTarget(p,x,y){
 return{x:clamp(x,104,1296),y:clamp(y,79,681)};
}
export function elephantDive(p){
 p.aim=elephantTarget(p,p.aim.x,p.aim.y);p.leapX=p.x;p.leapY=p.y;
 p.mode='eledive';p.modeTime=.42;p.ultGuard=.85;
}
const hostile=(g,p,q)=>p.id!==q.id&&!q.forfeited&&!(g.mode==='teams'&&p.side%2===q.side%2);
const available=q=>!q.ultGuard&&!q.knockGuard&&!q.carriedBy&&!q.pulledBy&&!q.grabbedBy;
function release(g,p,launch=false){
 const q=g.players.find(q=>q.id===p.grabTarget&&q.grabbedBy===p.id);
 if(q){q.grabbedBy=null;q.lift=0;q.stun=Math.max(q.stun,launch?1.3:.15);q.vx=launch?p.fx*625:0;q.vy=launch?p.fy*625:0;
  if(launch){q.tumble=.55;q.knockGuard=1.3;q.thrownTime=1;q.throwOwner=p.id;q.throwX=q.x;q.throwY=q.y;q.throwHits={};q.impactId=++g.eventId;q.runSpeed=0;if(q.mode!=='charge')q.mode='';}}
 p.grabTarget=null;
}
function slam(g,p,effect){
 for(const q of [...g.players,g.ball]){
  const ball=q===g.ball;if(ball?(q.z>0||q.held||q.flight):(!hostile(g,p,q)||!available(q)))continue;
  const dx=q.x-p.x,dy=q.y-p.y,d=Math.hypot(dx,dy);if(d>ELEPHANT_RADIUS+(ball?28:25))continue;
  const nx=d>1?dx/d:p.fx,ny=d>1?dy/d:p.fy;
  q.vx=nx*(ball?1050:1150);q.vy=ny*(ball?1050:1150);
  if(ball)q.lastTouch=p.side;else{q.stun=1.1;q.tumble=.55;q.knockGuard=1.2;q.impactId=++g.eventId;q.runSpeed=0;if(q.mode!=='charge'){q.mode='';q.modeTime=0;}}
 }
 effect(g,'elephant_slam',p.x,p.y,{side:p.side,color:'#ffd27a',life:.65});
}
export function updateElephants(g,dt,effect){
 for(const p of g.players){
  if(p.animal!=='elephant')continue;
  if(p.forfeited){release(g,p);p.lift=0;p.thrownTime=0;continue;}
  if(p.mode==='trunk'){
   if(p.stun>0||p.grabbedBy||p.pulledBy||p.carriedBy){release(g,p);p.mode='';p.modeTime=0;continue;}
   const age=GRAB_DURATION-p.modeTime;
   if(p.grabTarget&&Math.hypot(p.input.x,p.input.y)>.05){const d=Math.hypot(p.input.x,p.input.y);p.fx=p.input.x/d;p.fy=p.input.y/d;}
   if(!p.grabChecked&&age>=.18){
    p.grabChecked=true;let nearest=null,best=GRAB_RANGE+1;
    for(const q of g.players){if(!hostile(g,p,q)||!available(q))continue;const dx=q.x-p.x,dy=q.y-p.y,d=Math.hypot(dx,dy);
     if(d<=GRAB_RANGE&&dx*p.fx+dy*p.fy>=d*.5&&d<best){nearest=q;best=d;}}
    if(nearest){p.grabTarget=nearest.id;p.grabHold=1;p.grabX=nearest.x;p.grabY=nearest.y;nearest.grabbedBy=p.id;nearest.stun=.1;nearest.vx=nearest.vy=nearest.runSpeed=0;
     if(g.ball.held===nearest.id){g.ball.held=null;g.ball.z=0;}}
   }
   if(p.grabTarget){
    const q=g.players.find(q=>q.id===p.grabTarget&&q.grabbedBy===p.id);
    if(!q||q.forfeited||q.ultGuard>0)release(g,p);
    else{const k=clamp((age-.18)/.28,0,1),ease=k*k*(3-2*k);q.x=clamp(p.grabX+(p.x+p.fx*62-p.grabX)*ease,104,1296);q.y=clamp(p.grabY+(p.y+p.fy*62-p.grabY)*ease,79,681);q.lift=65*Math.sin(clamp(k,0,1)*Math.PI*.5);q.stun=.1;q.vx=q.vy=0;
     p.grabHold=Math.max(0,p.grabHold-dt);if(p.grabHold<=0){release(g,p,true);effect(g,'elephant_throw',q.x,q.y,{angle:Math.atan2(p.fy,p.fx),side:p.side,life:.4});}}
   }
   p.modeTime-=dt;if(p.modeTime<=0){release(g,p);p.mode='';}
  }else{
   release(g,p);
   if(p.mode==='eleaim'){p.modeTime-=dt;p.aim=elephantTarget(p,p.aim.x+p.input.x*650*dt,p.aim.y+p.input.y*650*dt);p.lift=100*Math.min(1,(AIM_DURATION-p.modeTime)/.3);if(p.modeTime<=0)elephantDive(p);}
   else if(p.mode==='eledive'){
    p.modeTime-=dt;const k=clamp(1-p.modeTime/.42,0,1),ease=k*k;p.x=p.leapX+(p.aim.x-p.leapX)*ease;p.y=p.leapY+(p.aim.y-p.leapY)*ease;p.lift=100*(1-ease);
    if(p.modeTime<=0){p.lift=0;p.mode='elerecover';p.modeTime=.32;slam(g,p,effect);}
   }else if(p.mode==='elerecover'){p.modeTime-=dt;if(p.modeTime<=0)p.mode='';}
   else if(!p.grabbedBy&&!p.thrownTime)p.lift=0;
  }
 }
 for(const q of g.players)if(q.grabbedBy&&!q.grabbedBy.startsWith('vortex:')&&!g.players.some(p=>p.id===q.grabbedBy&&!p.forfeited&&(p.mode==='trunk'||p.mode==='mawhold')&&p.grabTarget===q.id)){q.grabbedBy=null;q.lift=0;}
}

// Swept collision prevents a fast thrown player tunnelling through a ball or opponent.
export function updateThrownPlayers(g,dt,effect){
 for(const body of g.players){
  if(!(body.thrownTime>0))continue;
  const owner=g.players.find(p=>p.id===body.throwOwner&&!p.forfeited);
  if(!owner||body.forfeited||body.grabbedBy||body.carriedBy||body.pulledBy){body.thrownTime=0;body.lift=0;continue;}
  const ax=body.throwX,ay=body.throwY,dx=body.x-ax,dy=body.y-ay,dd=dx*dx+dy*dy,speed=Math.hypot(body.vx,body.vy),nx=speed?body.vx/speed:owner.fx,ny=speed?body.vy/speed:owner.fy;
  for(const q of [...g.players,g.ball]){
   const ball=q===g.ball,key=ball?'ball':q.id;
   if(q===body||body.throwHits[key]|| (ball?(q.held||q.z>0||q.flight):(!hostile(g,owner,q)||!available(q))))continue;
   const t=dd?clamp(((q.x-ax)*dx+(q.y-ay)*dy)/dd,0,1):0;
   if(Math.hypot(q.x-ax-dx*t,q.y-ay-dy*t)>(ball?56:52))continue;
   body.throwHits[key]=true;q.vx=nx*(ball?1450:1100);q.vy=ny*(ball?1450:1100);
   if(ball)q.lastTouch=owner.side;
   else{q.stun=Math.max(q.stun,.75);q.tumble=.55;q.knockGuard=.9;q.impactId=++g.eventId;q.runSpeed=0;if(q.mode!=='charge'){q.mode='';q.modeTime=0;}}
   effect(g,'elephant_collision',q.x,q.y,{side:owner.side,color:'#ffd27a',life:.4});
  }
  body.throwX=body.x;body.throwY=body.y;body.thrownTime=Math.max(0,body.thrownTime-dt);
  if((body.x<=104&&body.vx<0)||(body.x>=1296&&body.vx>0)||(body.y<=79&&body.vy<0)||(body.y>=681&&body.vy>0))body.thrownTime=0;
  body.lift=body.thrownTime>0?Math.sin((1-body.thrownTime)*Math.PI)*32:0;
 }
}
