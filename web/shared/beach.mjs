const free=p=>!p.forfeited&&!p.carriedBy&&!p.pulledBy&&!p.grabbedBy&&!p.rideBy&&p.lift<=0&&!['eleaim','eledive'].includes(p.mode);
export function resetBeach(g){g.surfWaves=[];g.crabs=[];g.nextSurf=g.clock+7;g.nextCrab=g.clock+4;for(const p of g.players)p.surfTime=0;}
export function inSurf(g,x,y,pad=0){return g.mapId==='beach'&&g.surfWaves.some(w=>w.age>=1.1&&Math.abs(x-w.x)<w.width/2+pad&&y>w.y-185-pad&&y<w.y+25+pad);}
export function updateBeach(g,dt){
 if(g.mapId!=='beach')return;
 for(const w of g.surfWaves){w.age+=dt;w.y=-110+360*Math.max(0,w.age-1.1);}g.surfWaves=g.surfWaves.filter(w=>w.age<4);
 if(g.clock>=g.nextSurf){g.nextSurf=g.clock+10+Math.random()*4;g.surfWaves.push({id:++g.eventId,x:300+Math.random()*800,width:290,y:-110,age:0});}
 for(const p of g.players){if(!free(p)){p.surfTime=0;continue;}p.surfTime=Math.max(0,p.surfTime-dt);if(inSurf(g,p.x,p.y,24))p.surfTime=.3;if(p.surfTime>0)p.y+=430*dt;}
 const b=g.ball;if(!b.held&&!b.flight&&b.z<=0&&inSurf(g,b.x,b.y,28)){b.vy=Math.min(700,Math.max(260,b.vy)+1300*dt);b.vx*=Math.exp(-1.8*dt);}
 for(const c of g.crabs){c.prevX=c.x;c.prevY=c.y;c.age+=dt;if(c.age<1.2)continue;c.turn-=dt;
  if(c.turn<=0){c.tx=180+Math.random()*1040;c.ty=145+Math.random()*470;c.turn=1.7+Math.random()*2;}
  const dx=c.tx-c.x,dy=c.ty-c.y,d=Math.hypot(dx,dy)||1,a=Math.min(1,dt*5);c.vx+=(dx/d*135-c.vx)*a;c.vy+=(dy/d*135-c.vy)*a;c.x=Math.max(180,Math.min(1220,c.x+c.vx*dt));c.y=Math.max(145,Math.min(615,c.y+c.vy*dt));
 }g.crabs=g.crabs.filter(c=>c.age<20);
 if(g.clock>=g.nextCrab){g.nextCrab=g.clock+6+Math.random()*3;
  if(g.crabs.length<3)for(let k=0;k<40;k++){const x=220+Math.random()*960,y=170+Math.random()*420;
   if(g.players.some(p=>Math.hypot(x-p.x,y-p.y)<110)||Math.hypot(x-b.x,y-b.y)<110||g.crabs.some(c=>Math.hypot(x-c.x,y-c.y)<160))continue;
   g.crabs.push({id:++g.eventId,x,y,prevX:x,prevY:y,vx:0,vy:0,tx:x,ty:y,turn:0,age:0,hits:{}});break;
  }
 }
}
function swept(c,a,b){const ax=a.x-c.prevX,ay=a.y-c.prevY,dx=(b.x-c.x)-ax,dy=(b.y-c.y)-ay,t=Math.max(0,Math.min(1,-(ax*dx+ay*dy)/(dx*dx+dy*dy||1)));return Math.hypot(ax+dx*t,ay+dy*t);}
export function beachContacts(g,before,effect){if(g.mapId!=='beach'||g.goalDelay>0)return;
 for(const c of g.crabs){if(c.age<1.2||c.age>=19.5)continue;for(const q of [...g.players,g.ball]){const ball=q===g.ball,key=ball?'ball':q.id;
  if((c.hits[key]||0)>g.clock||(ball?(q.held||q.flight||q.z>0):(!free(q)||q.ultGuard>0||q.knockGuard>0)))continue;
  if(swept(c,before.get(q)||q,q)>29+(ball?28:24))continue;
  let dx=q.x-c.x,dy=q.y-c.y,d=Math.hypot(dx,dy);if(d<.1){dx=c.vx||1;dy=c.vy;d=Math.hypot(dx,dy);}q.vx=dx/d*(ball?850:780);q.vy=dy/d*(ball?850:780);c.hits[key]=g.clock+1.1;
  if(!ball){q.stun=Math.max(q.stun,.65);q.tumble=Math.max(q.tumble,.55);q.knockGuard=.8;q.runSpeed=0;q.impactId=++g.eventId;if(q.mode!=='charge'){q.mode='';q.modeTime=0;}}
  effect(g,'crab_hit',q.x,q.y,{side:ball?-1:q.side,targetId:key,life:.45});
 }}
}
