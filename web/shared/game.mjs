export const BALL_RADIUS=28;
export const RABBIT_RANGE=260;
export function rabbitTarget(p,x,y){const dx=clamp(x,LEFT+20,RIGHT-20)-p.x,dy=clamp(y,TOP+20,BOTTOM-20)-p.y;const scale=Math.min(1,RABBIT_RANGE/(Math.hypot(dx,dy)||1));return{x:p.x+dx*scale,y:p.y+dy*scale}}
export const W=1400,H=760,LEFT=80,RIGHT=1320,TOP=55,BOTTOM=705,GOAL_TOP=280,GOAL_BOTTOM=480;
export const ANIMALS={
 goat:{name:'염소',skill:'들이받기',ult:'사탄화',color:'#f8d06a',cost:0,cd:6,description:'짧고 강한 돌진으로 경기의 흐름을 뒤집어요.',role:'돌파형'},
 penguin:{name:'펭귄',skill:'썰매',ult:'황제펭귄슛',color:'#67dce8',cost:0,cd:7,description:'얼음 위를 미끄러지며 자신만의 길을 만들어요.',role:'컨트롤형'},
 rabbit:{name:'토끼',skill:'대시',ult:'쩜프킥',color:'#f4a4c7',cost:300,cd:9,description:'세 번의 대쉬, 그리고 예측할 수 없는 한 방.',role:'스피드형'},
 giraffe:{name:'기린',skill:'넥슬라이스',ult:'회전회오리',color:'#ffc765',cost:450,cd:7,description:'긴 목으로 넓게! 가까이 오면 모두 쳐내요.',role:'범위형'}
};
export const clamp=(v,a,b)=>Math.max(a,Math.min(b,v));
const len=(x,y)=>Math.hypot(x,y),norm=(x,y)=>{const d=len(x,y)||1;return{x:x/d,y:y/d}};
export function player(id,animal,side,name){return{id,animal,side,name,x:side?870:530,y:380,vx:0,vy:0,fx:side?-1:1,fy:0,cd:{dash:0,bump:0,skill:0},energy:25,mode:'',modeTime:0,stun:0,runSpeed:0,bumpCharge:0,bumpReleaseQueued:false,tumble:0,knockGuard:0,impactId:0,charges:animal==='rabbit'?3:0,chain:0,ultGuard:0,slideTrail:0,carriedBy:null,hits:{},input:{x:0,y:0}}}
export function createGame(players,duration=120,mode="duel"){const tieOrder=players.map(p=>p.side);for(let i=tieOrder.length-1;i>0;i--){const j=Math.floor(Math.random()*(i+1));[tieOrder[i],tieOrder[j]]=[tieOrder[j],tieOrder[i]]}const g={mode,players,ball:{x:700,y:380,vx:0,vy:0,z:0},score:mode==='royale'?[0,0,0,0]:[0,0],conceded:[0,0,0,0],ranking:[],tieOrder,goalId:0,lastScorer:-1,lastGoal:-1,remaining:duration,phase:'playing',freeze:0,kickoff:0,cutin:null,projectiles:[],ice:[],effects:[],clock:0,eventId:0,goalDelay:0,winner:null};if(mode!=='duel')resetPositions(g);else g.ball.lastTouch=-1;return g}
function effect(g,type,x,y,extra={}){g.effects.push({id:++g.eventId,type,x,y,life:.55,...extra});if(g.effects.length>40)g.effects.shift()}
export function bumpQuality(p,x,y){const d=norm(x-p.x-p.fx*24,y-p.y-p.fy*24);return d.x*p.fx+d.y*p.fy<.85?'glance':p.bumpCharge>=.7?'clean':'light'}
function push(g,p,x,y,r,power,heavy=false){
 for(const q of [...g.players,g.ball]){if(q.id===p.id||q.forfeited||(q.id&&g.mode==='teams'&&q.side%2===p.side%2)||q.z>0||q.held||q.knockGuard>0||q.ultGuard>0||q.carriedBy)continue;const d=len(q.x-x,q.y-y);if(d>r+(q===g.ball?BALL_RADIUS:25))continue;
 const key=q.id||'ball';if(p.hits[key]>g.clock)continue;p.hits[key]=g.clock+(p.mode==='headbutt'?.6:.22);
 let dir=norm(q.x-x,q.y-y);if(d<5)dir={x:p.fx,y:p.fy};const forward=q===g.ball&&p.mode==="satan";if(forward){dir=norm(p.fx,p.fy);q.x=p.x+dir.x*70;q.y=p.y+dir.y*70}q.vx=dir.x*(forward?1900:power);q.vy=dir.y*(forward?1900:power);if(q!==g.ball){if(p.mode==='satan')q.carriedBy=p.id;q.stun=Math.max(q.stun,heavy?.95:.24);q.runSpeed=0;if(q.mode!=="charge"){q.mode="";q.modeTime=0;}if(g.ball.held===q.id){delete g.ball.held;g.ball.z=0;g.ball.x=q.x;g.ball.y=q.y}if(heavy){q.tumble=.55;q.knockGuard=1.2;q.impactId=++g.eventId}}else {p.energy=Math.min(100,p.energy+5);g.ball.lastTouch=p.side;}effect(g,p.mode==='headbutt'?'bump_hit':'hit',q.x,q.y,{color:ANIMALS[p.animal].color,side:p.side,quality:p.mode==='headbutt'?bumpQuality(p,q.x,q.y):null,angle:Math.atan2(p.fy,p.fx)});
 }
}
export function input(g,id,data){const p=g.players.find(p=>p.id===id);if(!p||p.forfeited||g.phase!=='playing')return;let x=Number.isFinite(data.x)?data.x:0,y=Number.isFinite(data.y)?data.y:0;const d=Math.max(1,len(x,y));p.input={x:clamp(x/d,-1,1),y:clamp(y/d,-1,1)};if(data.aim&&Number.isFinite(data.aim.x)&&Number.isFinite(data.aim.y)){p.aim=p.animal==='rabbit'?rabbitTarget(p,data.aim.x,data.aim.y):{x:clamp(data.aim.x,LEFT+20,RIGHT-20),y:clamp(data.aim.y,TOP+20,BOTTOM-20)}}if(data.action)action(g,p,data.action)}
export function action(g,p,a){if(p.forfeited)return false;if(a==="bump_cancel"){if(p.mode==="charge"){p.mode="";p.bumpCharge=0;p.bumpReleaseQueued=false;}return true}if(a==="bump_release"&&p.mode==="charge"&&(g.freeze>0||p.stun>0)){p.bumpReleaseQueued=true;return true}if(g.phase!=='playing'||g.freeze>0||g.goalDelay>0||g.kickoff>0||p.stun>0)return false;
 if(p.mode==='aim'){if(a==='ult'){launchRabbit(g,p);return true}return false}
 if(a==='ult'){
  if(p.energy<100||p.mode)return false;
  if(p.animal==='rabbit'&&(len(p.x-g.ball.x,p.y-g.ball.y)>100||g.ball.z||g.ball.held))return false;
  p.ultGuard=.1;p.vx=p.vy=0;p.stun=p.tumble=0;if(p.animal==='goat'){p.fx=p.fx<0?-1:p.fx>0?1:p.side%2?-1:1;p.fy=0}p.energy=0;g.freeze=.7;g.cutin={id:++g.eventId,animal:p.animal,name:p.name,side:p.side,playerId:p.id};g.pending=p.id;return true;
 }
 if(a==='bump_start'){if(p.cd.bump>0||p.mode)return false;p.mode='charge';p.modeTime=3;p.bumpCharge=0;p.bumpReleaseQueued=false;return true}
 if(a==='bump_release'){if(p.mode!=='charge')return false;releaseBump(g,p);return true}
 if(!['dash','bump','skill'].includes(a)||p.cd[a]>0)return false;
 if(a==='bump'){if(p.mode)return false;p.bumpCharge=0;releaseBump(g,p);return true}
 if(p.mode&&p.mode!=='slide')return false;
 if(a==='dash'){if(p.animal==='rabbit'){if(p.charges<=0)return false;p.charges--;p.cd.dash=p.charges>0?.24:9;if(!p.charges)p.cd.skill=9}else p.cd.dash=3;p.mode='dash';p.modeTime=.19;return true}
 if(p.animal==='goat'){p.mode='ram';p.modeTime=.28}
 if(p.animal==='penguin'){p.mode='slide';p.modeTime=1.6;p.slideTrail=0}
 if(p.animal==='rabbit')return false;
 if(p.animal==='giraffe'){push(g,p,p.x+p.fx*30,p.y+p.fy*30,130,800,true);effect(g,'sweep',p.x,p.y,{angle:Math.atan2(p.fy,p.fx),color:'#ffcf64'})}
 p.cd.skill=ANIMALS[p.animal].cd;return true;
}
function releaseBump(g,p){p.bumpReleaseQueued=false;p.mode='headbutt';p.modeTime=.16;p.cd.bump=.65;p.runSpeed=0;p.hits={};effect(g,'arc',p.x,p.y,{angle:Math.atan2(p.fy,p.fx),color:'#fff'})}
function startUltimate(g,p){p.hits={};p.stun=p.tumble=0;p.vx=p.vy=0;p.ultGuard={goat:2,penguin:2.2,rabbit:2.55,giraffe:2.3}[p.animal];
 if(p.animal==='goat'){p.mode='satan';p.modeTime=2;p.fy=0;p.fx=p.fx<0?-1:1}
 if(p.animal==='penguin'){const angle=Math.atan2(p.fy,p.fx);for(const offset of [-.16,.16])g.projectiles.push({x:p.x,y:p.y,vx:Math.cos(angle+offset)*620,vy:Math.sin(angle+offset)*620,life:2.2,trail:0,owner:p.id,side:p.side,hits:{}});effect(g,'burst',p.x,p.y,{color:'#b9f6ff'})}
 if(p.animal==='rabbit'){p.mode='aim';p.modeTime=1.8;p.aim=rabbitTarget(p,p.x+p.fx*RABBIT_RANGE,p.y+p.fy*RABBIT_RANGE);g.ball.lastTouch=p.side;g.ball.held=p.id;g.ball.vx=0;g.ball.vy=0;g.ball.z=50}
 if(p.animal==='giraffe'){p.mode='spin';p.modeTime=2.3}
}
function launchRabbit(g,p){p.ultGuard=.75;p.aim=rabbitTarget(p,p.aim.x,p.aim.y);p.mode='';p.modeTime=0;delete g.ball.held;g.ball.flight={from:{x:g.ball.x,y:g.ball.y},to:{...p.aim},t:0,owner:p.id};g.ball.z=60}
export function spawnPosition(g,p){
 if(g.mode==='royale')return [{x:260,y:380,fx:1,fy:0},{x:1140,y:380,fx:-1,fy:0},{x:700,y:210,fx:0,fy:1},{x:700,y:550,fx:0,fy:-1}][p.side];
 return {x:p.side%2?870:530,y:g.mode==='teams'?(p.side<2?270:490):380,fx:p.side%2?-1:1,fy:0};
}
function resetPositions(g){for(const p of g.players){Object.assign(p,spawnPosition(g,p));p.vx=p.vy=0;p.mode='';p.modeTime=0;p.input={x:0,y:0};p.stun=p.tumble=p.knockGuard=p.runSpeed=p.bumpCharge=0;p.bumpReleaseQueued=false;p.ultGuard=0;p.carriedBy=null;p.slideTrail=0;p.hits={}}g.ball={x:700,y:380,vx:0,vy:0,z:0,lastTouch:-1};g.projectiles=[];g.ice=[]}
export function rankPlayers(g){return [...g.players].sort((a,b)=>Number(!!a.forfeited)-Number(!!b.forfeited)||g.score[b.side]-g.score[a.side]||g.conceded[a.side]-g.conceded[b.side]||g.tieOrder.indexOf(a.side)-g.tieOrder.indexOf(b.side)).map((p,i)=>({side:p.side,rank:i+1,name:p.name,goals:g.score[p.side],conceded:g.conceded[p.side],forfeited:!!p.forfeited}))}
export function finishGame(g){g.phase='finished';if(g.mode==='royale'){g.ranking=rankPlayers(g);g.winner=g.ranking[0].side}else g.winner=g.score[0]===g.score[1]?-1:g.score[0]>g.score[1]?0:1}
export function goal(g,defender){
 const touch=g.players.find(p=>p.side===g.ball.lastTouch);
 const scorer=g.mode==='royale'?(touch&&touch.side!==defender&&!touch.forfeited?touch.side:-1):1-defender;
 if(scorer>=0)g.score[scorer]++;g.conceded[defender]++;
 g.goalToucher=touch?touch.side:-1;g.lastScorer=g.mode==='royale'?scorer:touch&&touch.side%2===scorer?touch.side:scorer;g.lastGoal=defender;g.goalId++;g.goalDelay=1.6;
 effect(g,'goal',g.ball.x,g.ball.y,{side:scorer,life:1.6});
}
function goalMouthY(b){return b.y>GOAL_TOP+BALL_RADIUS&&b.y<GOAL_BOTTOM-BALL_RADIUS}
function goalMouthX(g,b){return g.mode==='royale'&&b.x>600+BALL_RADIUS&&b.x<800-BALL_RADIUS}
function syncCarried(g){
 for(const p of g.players){if(!p.carriedBy)continue;const owner=g.players.find(q=>q.id===p.carriedBy&&!q.forfeited);
 if(owner){p.x=clamp(owner.x+owner.fx*52,LEFT+24,RIGHT-24);p.y=owner.y;p.vx=p.vy=0;p.runSpeed=0}
 if(!owner||owner.mode!=='satan'){p.carriedBy=null;p.stun=.6;p.tumble=.55;p.knockGuard=1.2;p.impactId=++g.eventId}else {p.stun=.1;p.tumble=0}
 }
}
export function tick(g,dt){if(g.phase!=='playing')return;dt=clamp(dt,0,.05);
 if(g.freeze>0){g.freeze=Math.max(0,g.freeze-dt);if(!g.freeze){const p=g.players.find(p=>p.id===g.pending);if(p&&!p.forfeited)startUltimate(g,p);g.pending=null}return}
 if(g.goalDelay>0){g.goalDelay-=dt;if(g.goalDelay<=0){resetPositions(g);g.kickoff=3}return}
 if(g.kickoff>0){g.kickoff=Math.max(0,g.kickoff-dt);return}
 g.clock+=dt;g.remaining=Math.max(0,g.remaining-dt);
 if(g.remaining===0){finishGame(g);return}
 for(const p of g.players){if(p.forfeited)continue;for(const k in p.cd)p.cd[k]=Math.max(0,p.cd[k]-dt);p.stun=Math.max(0,p.stun-dt);p.tumble=Math.max(0,p.tumble-dt);p.knockGuard=Math.max(0,p.knockGuard-dt);p.energy=Math.min(100,p.energy+dt*3.4);p.ultGuard=Math.max(0,(p.ultGuard||0)-dt);if(p.animal==='rabbit'&&!p.charges&&p.cd.skill<=0){p.charges=3;p.cd.dash=0}if(p.carriedBy)continue;
  if(p.input.x||p.input.y){if(!['satan','ram','headbutt'].includes(p.mode)){const n=norm(p.input.x,p.input.y);p.fx=n.x;p.fy=n.y}}
  const icy=g.ice.some(i=>len(i.x-p.x,i.y-p.y)<i.r),ownIce=p.animal==='penguin'&&g.ice.some(i=>i.owner===p.id&&len(i.x-p.x,i.y-p.y)<i.r),friction=p.tumble>0?3.2:icy&&!ownIce?1.3:9;
  p.vx*=Math.exp(-friction*dt);p.vy*=Math.exp(-friction*dt);
  const running=!p.stun&&(!p.mode||p.mode==='charge')&&(p.input.x||p.input.y);p.runSpeed=running?Math.min(340,Math.max(220,p.runSpeed)+240*dt):0;
  let speed=p.stun?0:p.runSpeed,mx=p.input.x,my=p.input.y;
  if(p.mode==='charge'&&p.bumpReleaseQueued&&!p.stun)releaseBump(g,p);
  if(p.mode==='charge'){p.bumpCharge=Math.min(1,p.bumpCharge+dt)}
  if(p.mode==='headbutt'){speed=0;mx=my=0}
  if(['dash','ram','satan','slide','spin'].includes(p.mode)){speed={dash:730,ram:850,satan:1450,slide:460,spin:330}[p.mode];mx=p.fx;my=p.fy;if(p.mode==='slide'&&p.input.x===0&&p.input.y===0)speed=350}
  if(p.mode==='aim'){speed=0;g.ball.x=p.x;g.ball.y=p.y-25;g.ball.z=60}
  if(icy&&!ownIce&&(!p.mode||p.mode==='charge')&&!p.stun){p.vx+=mx*240*dt;p.vy+=my*240*dt;speed=30}
  if(ownIce&&(!p.mode||p.mode==='charge'||p.mode==='slide'))speed*=1.35;
  if(p.stun){speed=0;mx=my=0}
  p.x+=(mx*speed+p.vx)*dt;p.y+=(my*speed+p.vy)*dt;
  const wall=p.x<LEFT+24||p.x>RIGHT-24||p.y<TOP+24||p.y>BOTTOM-24;p.x=clamp(p.x,LEFT+24,RIGHT-24);p.y=clamp(p.y,TOP+24,BOTTOM-24);
  if(p.mode==='headbutt')push(g,p,p.x+p.fx*24,p.y+p.fy*24,48,400+650*p.bumpCharge);
  if(['ram','satan','spin'].includes(p.mode))push(g,p,p.x,p.y,p.mode==='spin'?100:40,p.mode==='satan'?1250:800,['ram','satan','spin'].includes(p.mode));
  if(p.mode==='slide'){p.slideTrail-=dt;if(p.slideTrail<=0){g.ice.push({x:p.x,y:p.y,r:43,life:7,owner:p.id});p.slideTrail=.1}}
  if(p.mode&&p.mode!=='charge'){p.modeTime-=dt;if(p.modeTime<=0||(wall&&p.mode==='satan')){if(p.mode==='aim')launchRabbit(g,p);else p.mode=''}}
 }
 syncCarried(g);
 for(let i=0;i<g.players.length;i++)for(let j=i+1;j<g.players.length;j++){const a=g.players[i],b=g.players[j];if(a.forfeited||b.forfeited||a.carriedBy||b.carriedBy||a.ultGuard>0||b.ultGuard>0)continue;const d=len(a.x-b.x,a.y-b.y);if(d<48){const n=d?norm(b.x-a.x,b.y-a.y):{x:1,y:0};const push=(48-d)/2;a.x-=n.x*push;a.y-=n.y*push;b.x+=n.x*push;b.y+=n.y*push}}
 for(const s of g.projectiles){s.x+=s.vx*dt;s.y+=s.vy*dt;s.life-=dt;s.trail-=dt;if(s.trail<=0){g.ice.push({x:s.x,y:s.y,r:43,life:7,owner:s.owner});s.trail=.12}const owner=g.players.find(p=>p.id===s.owner);if(owner)push(g,{...owner,hits:s.hits},s.x,s.y,35,900,true);if(s.x<LEFT||s.x>RIGHT||s.y<TOP||s.y>BOTTOM)s.life=0}
 g.projectiles=g.projectiles.filter(s=>s.life>0);for(const i of g.ice)i.life-=dt;g.ice=g.ice.filter(i=>i.life>0).slice(-90);
 const b=g.ball;
 if(b.flight){b.flight.t+=dt;const f=b.flight,t=clamp(f.t/.75,0,1);b.x=f.from.x+(f.to.x-f.from.x)*t;b.y=f.from.y+(f.to.y-f.from.y)*t;b.z=Math.sin(t*Math.PI)*170+20*(1-t);if(t>=1){const p=g.players.find(p=>p.id===f.owner);delete b.flight;b.z=0;const shot=g.mode==='royale'?norm(f.to.x-f.from.x,f.to.y-f.from.y):{x:p?.side%2?-1:1,y:0};b.vx=shot.x*950;b.vy=shot.y*950;if(p){b.lastTouch=p.side;push(g,p,b.x,b.y,95,750,true);}effect(g,'burst',b.x,b.y,{color:'#ffb9e0'})}}
 else if(!b.held){b.x+=b.vx*dt;b.y+=b.vy*dt;b.vx*=Math.exp(-.65*dt);b.vy*=Math.exp(-.65*dt);
  if(b.y<TOP+BALL_RADIUS||b.y>BOTTOM-BALL_RADIUS){if(goalMouthX(g,b)){goal(g,b.y<380?2:3);return}b.y=clamp(b.y,TOP+BALL_RADIUS,BOTTOM-BALL_RADIUS);b.vy=b.y<=TOP+BALL_RADIUS?Math.abs(b.vy)*.9:-Math.abs(b.vy)*.9}
  if(b.x<LEFT+BALL_RADIUS||b.x>RIGHT-BALL_RADIUS){if(b.y>GOAL_TOP+BALL_RADIUS&&b.y<GOAL_BOTTOM-BALL_RADIUS){goal(g,b.x<700?0:1);return}else{b.x=clamp(b.x,LEFT+BALL_RADIUS,RIGHT-BALL_RADIUS);b.vx=b.x<=LEFT+BALL_RADIUS?Math.abs(b.vx)*.9:-Math.abs(b.vx)*.9}}
  for(const p of g.players){if(p.forfeited||p.carriedBy)continue;const d=len(b.x-p.x,b.y-p.y);if(d<24+BALL_RADIUS){b.lastTouch=p.side;const n=d?norm(b.x-p.x,b.y-p.y):{x:p.fx,y:p.fy};b.x=p.x+n.x*(24+BALL_RADIUS);b.y=p.y+n.y*(24+BALL_RADIUS);const speed=Math.max(180,len(b.vx,b.vy)*.75);b.vx=n.x*speed+p.input.x*140;b.vy=n.y*speed+p.input.y*140;const bx=b.x,by=b.y;if(!goalMouthX(g,b))b.y=clamp(b.y,TOP+BALL_RADIUS,BOTTOM-BALL_RADIUS);if(!(b.y>GOAL_TOP+BALL_RADIUS&&b.y<GOAL_BOTTOM-BALL_RADIUS))b.x=clamp(b.x,LEFT+BALL_RADIUS,RIGHT-BALL_RADIUS);if(bx!==b.x)b.vx=b.x<=LEFT+BALL_RADIUS?Math.abs(b.vx)*.9:-Math.abs(b.vx)*.9;if(by!==b.y)b.vy=b.y<=TOP+BALL_RADIUS?Math.abs(b.vy)*.9:-Math.abs(b.vy)*.9;if((bx!==b.x||by!==b.y)&&!p.ultGuard){p.x=clamp(b.x-n.x*(24+BALL_RADIUS),LEFT+24,RIGHT-24);p.y=clamp(b.y-n.y*(24+BALL_RADIUS),TOP+24,BOTTOM-24)}}}
 }
 for(const e of g.effects)e.life-=dt;g.effects=g.effects.filter(e=>e.life>0);
}
export function botInput(g,p){const b=g.ball,goal=p.side?LEFT:RIGHT;const target={x:clamp(b.x+(p.side?48:-48),LEFT+30,RIGHT-30),y:b.y};const n=norm(target.x-p.x,target.y-p.y);let actionName;const d=len(b.x-p.x,b.y-p.y);if(d<80){const f=norm(goal-p.x,380-p.y);p.fx=f.x;p.fy=f.y;actionName='bump'}else if(d>330)actionName='dash';if(p.energy>=100&&d<150)actionName='ult';if(p.mode==='aim')p.aim=rabbitTarget(p,goal+(p.side?45:-45),380);input(g,p.id,{x:n.x,y:n.y,action:actionName})}
export function snapshot(g){return JSON.parse(JSON.stringify(g,(k,v)=>['input','hits','pending'].includes(k)?undefined:typeof v==='number'?Math.round(v*100)/100:v))}

