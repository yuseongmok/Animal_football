export const BANANA_LIFE=7, BANANA_COUNT=12, BANANA_LIMIT=16;
const clamp=(v,a,b)=>Math.max(a,Math.min(b,v));
export function throwBanana(g,p,volley=false,index=0){
 g.bananas??=[];const own=g.bananas.filter(b=>b.owner===p.id);if(own.length>=BANANA_LIMIT)g.bananas.splice(g.bananas.indexOf(own[0]),1);
 const tx=volley?210+(index%4)*325+(Math.random()-.5)*140:clamp(p.x+p.fx*300,115,1285),ty=volley?160+Math.floor(index/4)*220+(Math.random()-.5)*90:clamp(p.y+p.fy*300,90,670);
 const dx=tx-p.x,dy=ty-p.y,d=Math.hypot(dx,dy)||1;
 g.bananas.push({id:++g.eventId,owner:p.id,side:p.side,x:p.x,y:p.y,fromX:p.x,fromY:p.y,tx,ty,fx:dx/d,fy:dy/d,t:0,duration:volley?.65:Math.max(.18,d/780),life:BANANA_LIFE,arm:.3,phase:'flight',volley});
}
function eligible(g,p,q,ball){return ball?!(q.z>0||q.held||q.flight):q.id!==p.id&&!q.forfeited&&!(g.mode==='teams'&&q.side%2===p.side%2)&&!q.ultGuard&&!q.knockGuard&&!q.grabbedBy&&!q.carriedBy&&!q.pulledBy;}
function hit(g,p,b,q,trap,effect){const ball=q===g.ball;let dx=trap?(q.vx+(ball?0:q.input.x*q.runSpeed)):b.fx,dy=trap?(q.vy+(ball?0:q.input.y*q.runSpeed)):b.fy;let d=Math.hypot(dx,dy);if(d<1){dx=b.fx;dy=b.fy;d=Math.hypot(dx,dy)||1;}const power=ball?1050:trap?850:700;q.vx=dx/d*power;q.vy=dy/d*power;
 if(ball)q.lastTouch=p.side;else{q.stun=trap?.5:.18;q.tumble=trap?.5:.18;q.knockGuard=trap?.6:.35;q.runSpeed=0;q.impactId=++g.eventId;if(q.mode!=='charge'){q.mode='';q.modeTime=0;}}
 effect(g,'banana_hit',q.x,q.y,{side:p.side,life:.35});
}
export function updateMonkeys(g,dt,effect){
 g.bananas??=[];
 for(const p of g.players){if(p.animal!=='monkey'||p.forfeited)continue;
  if(p.mode==='banana_throw'){if(p.stun>0){p.mode='';continue;}p.vx=p.vy=0;p.modeTime-=dt;if(!p.bananaFired&&p.modeTime<=.24){throwBanana(g,p);p.bananaFired=true;}if(p.modeTime<=0)p.mode='';}
  else if(p.mode==='banana_storm'){p.vx=p.vy=0;p.modeTime-=dt;const age=1.2-p.modeTime;while(p.bananaShots<12&&age>=.15+p.bananaShots*.065){throwBanana(g,p,true,p.bananaShots++);}if(p.modeTime<=0)p.mode='';}
 }
 for(const b of g.bananas){const p=g.players.find(p=>p.id===b.owner&&!p.forfeited);if(!p){b.life=0;continue;}
  if(b.phase==='flight'){const before=b.t;b.t=Math.min(b.duration,b.t+dt);const steps=Math.max(1,Math.ceil(Math.hypot(b.tx-b.fromX,b.ty-b.fromY)*(b.t-before)/b.duration/10));
   for(let i=1;i<=steps&&b.phase==='flight';i++){const k=(before+(b.t-before)*i/steps)/b.duration;b.x=b.fromX+(b.tx-b.fromX)*k;b.y=b.fromY+(b.ty-b.fromY)*k;
    if(!b.volley)for(const q of [...g.players,g.ball])if(eligible(g,p,q,q===g.ball)&&Math.hypot(q.x-b.x,q.y-b.y)<=18+(q===g.ball?28:24)){hit(g,p,b,q,false,effect);b.phase='trap';break;}
   }if(b.t>=b.duration)b.phase='trap';
  }else{b.life-=dt;b.arm=Math.max(0,b.arm-dt);if(b.life<=0||b.arm>0)continue;
   for(const q of [...g.players,g.ball])if(eligible(g,p,q,q===g.ball)&&Math.hypot(q.x-b.x,q.y-b.y)<=22+(q===g.ball?28:24)){hit(g,p,b,q,true,effect);b.life=0;break;}
  }
 }
 g.bananas=g.bananas.filter(b=>b.life>0);
}
