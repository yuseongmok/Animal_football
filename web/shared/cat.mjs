export const HUNT_RANGE=260;
const clamp=(v,a,b)=>Math.max(a,Math.min(b,v));
const hostile=(g,p,q)=>q.id!==p.id&&!q.forfeited&&!(g.mode==='teams'&&p.side%2===q.side%2);
const free=q=>!q.grabbedBy&&!q.carriedBy&&!q.pulledBy;
const vulnerable=q=>free(q)&&!q.ultGuard&&!q.knockGuard;
export function startCatHunt(g,p){let target=null,best=HUNT_RANGE+.001;for(const q of g.players){if(!hostile(g,p,q)||!free(q))continue;const d=Math.hypot(q.x-p.x,q.y-p.y);if(d<best){target=q;best=d;}}
 if(!target)return false;p.huntTarget=target.id;p.mode='cat_hunt';p.modeTime=.36;p.vx=p.vy=0;const d=Math.hypot(target.x-p.x,target.y-p.y)||1;p.fx=(target.x-p.x)/d;p.fy=(target.y-p.y)/d;return true;
}
export function emitCatPaw(g,p,big=false){const lane=big?0:[0,-48,24,48,-24][(p.catShots||0)%5];g.catPaws??=[];g.catPaws.push({id:++g.eventId,owner:p.id,side:p.side,x:p.x+p.fx*30-p.fy*lane,y:p.y+p.fy*30+p.fx*lane,fx:p.fx,fy:p.fy,life:big?.45:.42,big,hits:{}});}
function stun(q,duration){q.vx=q.vy=q.runSpeed=q.tumble=0;q.stun=Math.max(q.stun,duration);if(q.mode!=='charge'){q.mode='';q.modeTime=0;}}
export function updateCats(g,dt,effect){
 g.catPaws??=[];
 for(const p of g.players){if(p.animal!=='cat'||p.forfeited)continue;
  if(p.mode==='cat_hunt'){
   const q=g.players.find(q=>q.id===p.huntTarget);if(p.stun>0||!q||!hostile(g,p,q)||!free(q)){p.mode='';p.huntTarget=null;continue;}
   p.vx=p.vy=0;p.modeTime-=dt;
   if(p.modeTime<=.28){const dx=q.x-p.x,dy=q.y-p.y,d=Math.hypot(dx,dy)||1;p.fx=dx/d;p.fy=dy/d;const move=Math.min(Math.max(0,d-48),1100*dt);p.x=clamp(p.x+p.fx*move,104,1296);p.y=clamp(p.y+p.fy*move,79,681);
    if(Math.hypot(q.x-p.x,q.y-p.y)<=53){if(vulnerable(q)){stun(q,.6);q.impactId=++g.eventId;effect(g,'cat_hunt',q.x,q.y,{side:p.side,life:.35});}p.mode='cat_recover';p.modeTime=.12;p.huntTarget=null;}
   }
   if(p.modeTime<=0){p.mode='';p.huntTarget=null;}
  }else if(p.mode==='cat_punch'){
   p.vx=p.vy=0;p.modeTime-=dt;const age=1.85-p.modeTime;
   while(p.catShots<30&&age>=.1+p.catShots*.05){emitCatPaw(g,p);p.catShots++;}
   if(!p.catFinal&&age>=1.65){emitCatPaw(g,p,true);p.catFinal=true;}
   if(p.modeTime<=0)p.mode='';
  }else if(p.mode==='cat_recover'){p.vx=p.vy=0;p.modeTime-=dt;if(p.modeTime<=0)p.mode='';}
 }
 for(const s of g.catPaws){const p=g.players.find(p=>p.id===s.owner&&!p.forfeited);if(!p){s.life=0;continue;}const moveTime=Math.min(dt,s.life);s.life-=dt;const speed=s.big?1200:1050,steps=Math.max(1,Math.ceil(speed*moveTime/12));
  for(let i=0;i<steps;i++){s.x+=s.fx*speed*moveTime/steps;s.y+=s.fy*speed*moveTime/steps;
   for(const q of [...g.players,g.ball]){const ball=q===g.ball,key=ball?'ball':q.id;if(s.hits[key]||(ball?(q.held||q.flight||q.z>0):!hostile(g,p,q)||!vulnerable(q)))continue;
    if(Math.hypot(q.x-s.x,q.y-s.y)>(s.big?58:28)+(ball?28:24))continue;s.hits[key]=true;
    if(ball){q.vx=s.fx*(s.big?1300:650);q.vy=s.fy*(s.big?1300:650);q.lastTouch=p.side;}
    else if(s.big){stun(q,.85);q.vx=s.fx*1250;q.vy=s.fy*1250;q.tumble=.85;q.knockGuard=.95;q.impactId=++g.eventId;}
    else stun(q,.18);
    effect(g,s.big?'cat_finish':'cat_tap',q.x,q.y,{side:p.side,targetId:ball?null:q.id,angle:Math.atan2(s.fy,s.fx),life:s.big?.45:.16});
   }
   if(s.x<80||s.x>1320||s.y<55||s.y>705){s.life=0;break;}
  }
 }g.catPaws=g.catPaws.filter(s=>s.life>0);
}
