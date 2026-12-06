// Shape and layout are authoritative match data, preserved through goals/reconnects.
export function iceRadius(theta,phase){return 1+.09*Math.sin(theta*3+phase)+.045*Math.sin(theta*5-phase);}
export function makeGlacierIce(random=Math.random){
 const patches=[];
 const add=p=>{const r=Math.max(p.rx,p.ry)*1.135;if(Math.hypot(p.x-700,p.y-380)<r+105||patches.some(q=>Math.hypot(p.x-q.x,p.y-q.y)<r+Math.max(q.rx,q.ry)*1.135+20))return;patches.push(p);};
 for(let attempt=0;attempt<8;attempt++){
  patches.length=0;
  for(let n=0;n<240&&patches.length<4;n++)add({x:280+random()*840,y:200+random()*360,rx:105+random()*35,ry:65+random()*25,angle:(random()-.5)*1.1,seed:random()*6.283185});
  if(patches.length===4)return patches;
 }
 // A bounded randomized fallback keeps four non-overlapping patches even with constant RNG.
 patches.length=0;
 for(const x of [330,1070])for(const y of [210,550])patches.push({x:x+(random()-.5)*80,y:y+(random()-.5)*14,rx:105+random()*25,ry:65+random()*20,angle:(random()-.5)*1.1,seed:random()*6.283185});
 return patches;
}
export function onGlacier(g,x,y,pad=0){return g?.mapId==='glacier'&&(g.glacierIce||[]).some(p=>{
 const dx=x-p.x,dy=y-p.y,c=Math.cos(p.angle),s=Math.sin(p.angle),nx=(dx*c+dy*s)/(p.rx+pad),ny=(-dx*s+dy*c)/(p.ry+pad);
 return Math.hypot(nx,ny)<iceRadius(Math.atan2(ny,nx),p.seed);
});}
export function resetGlacier(g){if(g.mapId==='glacier'&&!g.glacierIce?.length)g.glacierIce=makeGlacierIce();else if(g.mapId!=='glacier')g.glacierIce=[];g.icicles=[];g.nextIcicle=g.clock+7;for(const p of g.players)p.glacierSliding=false;}
// Preserve entry momentum, then steer toward the desired velocity gradually.
export function glacierMove(g,p,mx,my,speed,dt){
 const active=onGlacier(g,p.x,p.y)&&(!p.mode||p.mode==='charge');
 if(active){
  if(!p.glacierSliding&&!p.stun){p.vx+=mx*speed;p.vy+=my*speed;}
  if(!p.stun&&(mx||my)){const dx=mx*speed-p.vx,dy=my*speed-p.vy,d=Math.hypot(dx,dy),step=Math.min(d,360*dt);if(d>0){p.vx+=dx/d*step;p.vy+=dy/d*step;}}
  // Let go of the joystick to coast rather than brake abruptly.
  p.glacierSliding=true;return 0;
 }p.glacierSliding=false;return speed;
}
export function updateGlacier(g,dt,effect){
 if(g.mapId!=='glacier')return;
 for(const i of g.icicles){const age=i.age;i.age+=dt;
  if(age<1.4&&i.age>=1.4){
   effect(g,'icicle_hit',i.x,i.y,{life:.6});
   for(const p of g.players){
    if(p.forfeited||p.ultGuard>0||p.grabbedBy||p.carriedBy||p.pulledBy||p.rideBy||Math.hypot(p.x-i.x,p.y-i.y)>64)continue;
    p.stun=Math.max(p.stun,.85);p.vx=p.vy=p.runSpeed=0;p.impactId=++g.eventId;
    if(p.mode!=='charge'){p.mode='';p.modeTime=0;}
    effect(g,'icicle_stun',p.x,p.y,{side:p.side,targetId:p.id,life:.4});
   }
  }
 }
 g.icicles=g.icicles.filter(i=>i.age<2.1);
 if(g.clock>=g.nextIcicle){g.nextIcicle=g.clock+7+Math.random()*3;
  for(let attempt=0,count=0;attempt<32&&count<3;attempt++){
   const x=260+Math.random()*880,y=180+Math.random()*400;
   if(g.icicles.some(i=>Math.hypot(i.x-x,i.y-y)<170))continue;
   g.icicles.push({id:++g.eventId,x,y,age:0});count++;
  }
 }
}
