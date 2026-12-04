export const ROAR_RADIUS=480;
const clamp=(v,a,b)=>Math.max(a,Math.min(b,v));
const hostile=(g,p,q)=>p.id!==q.id&&!q.forfeited&&!(g.mode==='teams'&&p.side%2===q.side%2);
const available=q=>!q.ultGuard&&!q.knockGuard&&!q.grabbedBy&&!q.carriedBy&&!q.pulledBy;
function aim(p){const d=Math.hypot(p.input.x,p.input.y);if(d>.05){p.fx=p.input.x/d;p.fy=p.input.y/d;}}
export function spitTrex(g,p,launch=true){
 aim(p);const q=g.players.find(q=>q.id===p.grabTarget&&q.grabbedBy===p.id);
 if(q){q.grabbedBy=null;q.lift=0;q.x=clamp(p.x+p.fx*65,104,1296);q.y=clamp(p.y+p.fy*65,79,681);q.vx=launch?p.fx*1140:0;q.vy=launch?p.fy*1140:0;q.stun=launch?.85:.15;q.tumble=launch?.7:0;q.knockGuard=launch?.9:.2;q.runSpeed=0;if(launch)q.impactId=++g.eventId;}
 p.grabTarget=null;p.grabHold=0;if(launch){p.mode='mawspit';p.modeTime=.24;}else if(p.mode==='mawhold')p.mode='';
}
function roar(g,p,effect){
 for(const q of [...g.players,g.ball]){const ball=q===g.ball;if(ball?(q.z>0||q.held||q.flight):(!hostile(g,p,q)||!available(q)))continue;
  const dx=q.x-p.x,dy=q.y-p.y,d=Math.hypot(dx,dy);if(d>ROAR_RADIUS)continue;const near=1-d/ROAR_RADIUS,nx=d>1?dx/d:p.fx,ny=d>1?dy/d:p.fy,power=350+(ball?1000:1450)*near;
  q.vx=nx*power;q.vy=ny*power;if(ball)q.lastTouch=p.side;else{q.stun=.25+near*1.55;q.tumble=.3+near*.5;q.knockGuard=1;q.runSpeed=0;q.impactId=++g.eventId;if(q.mode!=='charge'){q.mode='';q.modeTime=0;}}
 }effect(g,'trex_roar',p.x,p.y,{side:p.side,life:.7});
}
export function updateTrexes(g,dt,effect){
 for(const p of g.players){if(p.animal!=='trex')continue;
  if(p.forfeited||p.stun>0||p.grabbedBy||p.carriedBy||p.pulledBy){spitTrex(g,p,false);if(p.mode.startsWith('maw'))p.mode='';continue;}
  if(p.mode!=='mawhold'&&p.grabTarget)spitTrex(g,p,false);
  if(p.mode==='mawrun'){
   p.vx=p.vy=0;const steps=Math.max(1,Math.ceil(620*dt/10));
   for(let i=0;i<steps&&p.mode==='mawrun';i++){p.x=clamp(p.x+p.fx*620*dt/steps,104,1296);p.y=clamp(p.y+p.fy*620*dt/steps,79,681);
    const q=g.players.filter(q=>hostile(g,p,q)&&available(q)&&Math.hypot(q.x-p.x-p.fx*28,q.y-p.y-p.fy*28)<55).sort((a,b)=>Math.hypot(a.x-p.x,a.y-p.y)-Math.hypot(b.x-p.x,b.y-p.y))[0];
    if(q){p.grabTarget=q.id;p.grabHold=1;p.mode='mawhold';p.modeTime=1;q.grabbedBy=p.id;q.vx=q.vy=q.runSpeed=q.tumble=0;if(q.mode!=='charge')q.mode='';if(g.ball.held===q.id){g.ball.held=null;g.ball.z=0;}effect(g,'trex_bite',p.x,p.y,{side:p.side,life:.3});}
   }if(p.mode==='mawrun'){p.modeTime-=dt;if(p.modeTime<=0)p.mode='';}
  }
  if(p.mode==='mawhold'){p.vx=p.vy=0;aim(p);const q=g.players.find(q=>q.id===p.grabTarget&&q.grabbedBy===p.id);if(!q||q.forfeited){spitTrex(g,p,false);continue;}q.x=p.x;q.y=p.y;q.stun=.1;q.vx=q.vy=0;p.grabHold-=dt;p.modeTime=p.grabHold;if(p.grabHold<=0)spitTrex(g,p);}
  else if(p.mode==='mawspit'){p.modeTime-=dt;if(p.modeTime<=0)p.mode='';}
  else if(p.mode==='roar'){p.vx=p.vy=0;const before=p.modeTime;p.modeTime-=dt;if(before>.48&&p.modeTime<=.48)roar(g,p,effect);if(p.modeTime<=0)p.mode='';}
 }
}
