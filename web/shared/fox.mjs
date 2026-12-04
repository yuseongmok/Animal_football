const clamp=(v,a,b)=>Math.max(a,Math.min(b,v));
const hostile=(g,p,q)=>q.id!==p.id&&!q.forfeited&&!(g.mode==='teams'&&p.side%2===q.side%2);
const vulnerable=q=>!q.ultGuard&&!q.knockGuard&&!q.grabbedBy&&!q.carriedBy&&!q.pulledBy;
export function castAfterimage(g,p){p.stealth=1.2;g.foxClones??=[];g.foxClones.push({id:++g.eventId,owner:p.id,side:p.side,x:p.x,y:p.y,fx:p.fx,fy:p.fy,life:.6,hits:{}});}
export function clearFoxTrick(g){if(g.ball.held==='foxmix')g.ball.held=null;g.foxTrick=null;}
export function startFoxTrick(g,p){
 clearFoxTrick(g);const b=g.ball;p.mode='fox_magic';p.modeTime=.8;
 const angle=Math.random()*Math.PI*2,slot=Math.floor(Math.random()*3);
 g.foxTrick={id:++g.eventId,owner:p.id,side:p.side,life:6,mix:.75,angle,slot,cx:clamp(b.x,220,1180),cy:clamp(b.y,195,565),fakes:[0,1].map(i=>({id:i,x:b.x,y:b.y,vx:0,vy:0,active:true}))};
 b.held='foxmix';b.vx=b.vy=b.z=0;b.flight=null;
}
function hit(g,p,q,dx,dy,power,effect){const d=Math.hypot(dx,dy)||1;q.vx=dx/d*power;q.vy=dy/d*power;
 if(q===g.ball)q.lastTouch=p.side;else{q.stun=.65;q.tumble=.65;q.knockGuard=.75;q.runSpeed=0;q.impactId=++g.eventId;if(q.mode!=='charge'){q.mode='';q.modeTime=0;}}
 effect(g,'fox_pop',q.x,q.y,{side:p.side,life:.4});
}
export function updateFoxes(g,dt,effect){
 g.foxClones??=[];for(const p of g.players)p.stealth=p.forfeited?0:Math.max(0,(p.stealth||0)-dt);
 for(const c of g.foxClones){const p=g.players.find(p=>p.id===c.owner&&!p.forfeited);if(!p){c.life=0;continue;}c.life-=dt;const steps=Math.max(1,Math.ceil(850*dt/12));
  for(let i=0;i<steps;i++){c.x+=c.fx*850*dt/steps;c.y+=c.fy*850*dt/steps;
   for(const q of [...g.players,g.ball]){const ball=q===g.ball,key=ball?'ball':q.id;if(c.hits[key]||(ball?(q.z>0||q.held||q.flight):!hostile(g,p,q)||!vulnerable(q)))continue;
    if(Math.hypot(q.x-c.x,q.y-c.y)<(ball?58:54)){c.hits[key]=true;hit(g,p,q,c.fx,c.fy,ball?1000:780,effect);}}
   if(c.x<104||c.x>1296||c.y<79||c.y>681){c.life=0;break;}
  }
 }g.foxClones=g.foxClones.filter(c=>c.life>0);
 const s=g.foxTrick;if(!s)return;const p=g.players.find(p=>p.id===s.owner&&!p.forfeited);s.life-=dt;if(!p||s.life<=0){clearFoxTrick(g);return;}
 if(s.mix>0){s.mix=Math.max(0,s.mix-dt);const age=.75-s.mix,r=85*Math.min(1,age/.18);let j=0;
  for(let i=0;i<3;i++){const a=s.angle+i*Math.PI*2/3+age*16,q=i===s.slot?g.ball:s.fakes[j++];q.x=s.cx+Math.cos(a)*r;q.y=s.cy+Math.sin(a)*r;q.vx=Math.cos(a)*300;q.vy=Math.sin(a)*300;}
  if(s.mix===0)g.ball.held=null;return;
 }
 for(const f of s.fakes){if(!f.active)continue;f.x+=f.vx*dt;f.y+=f.vy*dt;f.vx*=Math.exp(-.65*dt);f.vy*=Math.exp(-.65*dt);
  if(f.x<108||f.x>1292){f.x=clamp(f.x,108,1292);f.vx=f.x<=108?Math.abs(f.vx)*.9:-Math.abs(f.vx)*.9;}
  if(f.y<83||f.y>677){f.y=clamp(f.y,83,677);f.vy=f.y<=83?Math.abs(f.vy)*.9:-Math.abs(f.vy)*.9;}
  if(g.players.some(q=>hostile(g,p,q)&&Math.hypot(q.x-f.x,q.y-f.y)<52)){
   f.active=false;effect(g,'fox_burst',f.x,f.y,{side:p.side,life:.45});
   for(const q of g.players)if(hostile(g,p,q)&&vulnerable(q)&&Math.hypot(q.x-f.x,q.y-f.y)<90){let dx=q.x-f.x,dy=q.y-f.y;if(Math.hypot(dx,dy)<1){dx=p.fx;dy=p.fy;}hit(g,p,q,dx,dy,850,effect);}
  }
 }
 if(s.fakes.every(f=>!f.active))clearFoxTrick(g);
}
