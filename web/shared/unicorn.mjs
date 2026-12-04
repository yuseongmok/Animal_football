const clamp=(v,a,b)=>Math.max(a,Math.min(b,v));
const hostile=(g,p,q)=>p.id!==q.id&&!q.forfeited&&!(g.mode==='teams'&&p.side%2===q.side%2);
export function rainbowLength(p){const tx=Math.abs(p.fx)>.001?((p.fx>0?1320:80)-p.x)/p.fx:Infinity,ty=Math.abs(p.fy)>.001?((p.fy>0?705:55)-p.y)/p.fy:Infinity;return Math.max(0,Math.min(tx,ty));}
export function onRainbow(g,p){return !p.forfeited&&(g.rainbows||[]).some(r=>r.life>0&&g.players.some(o=>o.id===r.owner&&!o.forfeited)&&(r.owner===p.id||g.mode==='teams'&&r.side%2===p.side%2)&&p.x>=80&&p.x<=1320&&p.y>=55&&p.y<=705&&Math.abs(p.y-r.y)<=225);}
export function castVortex(g,p){p.mode='star_cast';p.modeTime=.36;p.vx=p.vy=0;p.starFired=false;}
export function startRainbow(g,p){p.mode='rainbow_cast';p.modeTime=.6;p.vx=p.vy=0;p.starFired=false;}
export function updateUnicorns(g,dt,effect){
 g.vortices??=[];g.rainbows??=[];g.starMeteors??=[];
 for(const p of g.players){if(p.animal!=='unicorn'||p.forfeited)continue;
  if(p.mode==='star_cast'||p.mode==='rainbow_cast'){const rainbow=p.mode==='rainbow_cast';p.modeTime-=dt;p.vx=p.vy=0;
   if(p.stun>0&&!rainbow){p.mode='';continue;}
   if(!p.starFired&&p.modeTime<=(rainbow?.28:.18)){p.starFired=true;
    if(rainbow)g.rainbows.push({id:++g.eventId,owner:p.id,side:p.side,x:p.x,y:p.y,fx:1,fy:0,length:1320-p.x,backLength:p.x-80,meteorTimer:.2,life:6});
    else g.vortices.push({id:++g.eventId,owner:p.id,side:p.side,x:clamp(p.x+p.fx*55,155,1245),y:clamp(p.y+p.fy*55,130,630),fx:p.fx,fy:p.fy,life:1.2,holding:false});
    effect(g,rainbow?'rainbow_open':'star_launch',p.x,p.y,{side:p.side,life:.4});
   }if(p.modeTime<=0)p.mode='';
  }
 }
 for(const s of g.vortices){const owner=g.players.find(p=>p.id===s.owner&&!p.forfeited),key='vortex:'+s.id;s.life-=dt;
  if(owner&&!s.holding&&s.life>0){const steps=Math.max(1,Math.ceil(380*dt/15));for(let k=0;k<steps&&!s.holding;k++){
   s.x=clamp(s.x+s.fx*380*dt/steps,155,1245);s.y=clamp(s.y+s.fy*380*dt/steps,130,630);
   for(const q of g.players){if(!hostile(g,owner,q)||q.ultGuard||q.knockGuard||q.grabbedBy||q.carriedBy||q.pulledBy||Math.hypot(q.x-s.x,q.y-s.y)>98.4)continue;
    q.grabbedBy=key;q.vx=q.vy=q.runSpeed=q.tumble=q.thrownTime=0;if(q.mode!=='charge'){q.mode='';q.modeTime=0;}s.holding=true;
   }
   const b=g.ball;if(!b.held&&!b.flight&&!b.z&&Math.hypot(b.x-s.x,b.y-s.y)<=103.2){b.held=key;b.vx=b.vy=0;b.lastTouch=owner.side;s.holding=true;}
   if(s.holding){s.life=.7;effect(g,'star_catch',s.x,s.y,{side:s.side,life:.35});}
  }}
  let slot=0;for(const q of [...g.players,g.ball]){const ball=q===g.ball;if((ball?q.held:q.grabbedBy)!==key)continue;
   if(!owner||s.life<=0||q.forfeited){if(ball){q.held=null;q.z=0;}else{q.grabbedBy=null;q.lift=0;q.stun=owner?.4:0;}
    if(owner&&!q.forfeited){const a=Math.random()*Math.PI*2;q.vx=Math.cos(a)*(ball?950:700);q.vy=Math.sin(a)*(ball?950:700);if(!ball){q.tumble=.45;q.knockGuard=.65;q.impactId=++g.eventId;}effect(g,'star_release',q.x,q.y,{side:s.side,life:.35});}else q.vx=q.vy=0;
   }else{const a=g.clock*13+slot++*2.1;q.x=s.x+Math.cos(a)*32;q.y=s.y+Math.sin(a)*22;q.vx=q.vy=0;if(!ball){q.lift=20;q.stun=.1;}}
  }if(!owner)s.life=0;
 }
 g.vortices=g.vortices.filter(s=>s.life>0);for(const r of g.rainbows){r.life-=dt;r.meteorTimer=(r.meteorTimer??.2)-dt;if(r.life>.35&&r.meteorTimer<=0&&g.players.some(p=>p.id===r.owner&&!p.forfeited)){r.meteorTimer+=.3;const back=r.backLength??rainbowLength({...r,fx:-r.fx,fy:-r.fy});for(let attempt=0;attempt<16;attempt++){const x=108+Math.random()*1184,y=Math.max(83,r.y-200)+Math.random()*(Math.min(677,r.y+200)-Math.max(83,r.y-200));if(x<108||x>1292||y<83||y>677)continue;g.starMeteors.push({id:++g.eventId,road:r.id,owner:r.owner,side:r.side,x,y,life:.32});break;}}}
 for(const s of g.starMeteors){const p=g.players.find(p=>p.id===s.owner&&!p.forfeited);if(!p||!g.rainbows.some(r=>r.id===s.road&&r.life>0)){s.life=0;continue;}s.life-=dt;if(s.life>0)continue;let hit=false;
  for(const q of [...g.players,g.ball]){const ball=q===g.ball;if(ball?(q.held||q.flight||q.z>0):(!hostile(g,p,q)||q.ultGuard||q.knockGuard||q.grabbedBy||q.carriedBy||q.pulledBy))continue;const dx=q.x-s.x,dy=q.y-s.y,d=Math.hypot(dx,dy);if(d>65+(ball?28:24))continue;hit=true;const fx=d>.01?dx/d:p.fx,fy=d>.01?dy/d:p.fy;q.vx=fx*(ball?900:700);q.vy=fy*(ball?900:700);if(ball)q.lastTouch=p.side;else{q.runSpeed=0;q.stun=Math.max(q.stun,.8);q.knockGuard=.25;q.impactId=++g.eventId;if(q.mode!=='charge'){q.mode='';q.modeTime=0;}}}
  effect(g,'star_meteor',s.x,s.y,{side:s.side,life:.4,quality:hit?'hit':'ground'});
 }g.starMeteors=g.starMeteors.filter(s=>s.life>0);g.rainbows=g.rainbows.filter(r=>r.life>0&&g.players.some(p=>p.id===r.owner&&!p.forfeited));
}
