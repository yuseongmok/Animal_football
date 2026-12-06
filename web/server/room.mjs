import {player,createGame,input,tick,snapshot,finishGame} from '../shared/game.mjs';
import {chooseMap} from '../shared/maps.mjs';
export const MODES=['duel','teams','royale'];
export class Room {
 constructor(code,reward,dispose=()=>{},mode='duel'){
  this.code=code;this.reward=reward;this.dispose=dispose;this.mode=MODES.includes(mode)?mode:'duel';this.capacity=this.mode==='duel'?2:4;
  this.clients=new Map();this.game=null;this.id=crypto.randomUUID();this.created=Date.now();this.timer=setInterval(()=>this.step(),1000/30);this.finished=false;this.frame=0;
 }
 send(socket,data){try{if(socket.readyState===1)socket.send(JSON.stringify(data))}catch{}}
 broadcast(data){const raw=JSON.stringify(data);for(const c of this.clients.values())try{if(c.socket.readyState===1)c.socket.send(raw)}catch{}}
 waiting(){this.broadcast({type:'waiting',code:this.code,mode:this.mode,count:this.clients.size,capacity:this.capacity,roster:[...this.clients.values()].map(c=>({side:c.side,name:c.u.name,animal:c.animal}))})}
 preparation(){return {type:'prepare',mode:this.mode,mapId:this.game.mapId,introSeconds:3.6,animals:this.game.players.map(p=>p.animal),roster:this.game.players.map(p=>({id:p.id,side:p.side,name:p.name,animal:p.animal}))}}
 join(socket,u,animal){
  let c=this.clients.get(u.id);
  if(this.finished||c?.forfeited){this.send(socket,{type:'error',message:'종료되었거나 복귀 시간이 지난 방이에요.'});socket.close(1000);return false}
  if(c){if(c.socket?.readyState===1){this.send(socket,{type:'error',message:'이 계정은 이미 이 방에 접속 중이에요.'});socket.close(1000);return false}c.socket=socket;c.disconnected=0;c.lastInput=Date.now();c.ready=false;c.pendingInput=null;c.lastSequence=0;if(this.game){const p=this.game.players.find(p=>p.id===u.id);p.inputAck=0;}}
  else{
   if(this.clients.size>=this.capacity||this.game){this.send(socket,{type:'error',message:'방이 가득 찼거나 이미 시작했어요.'});socket.close(1000);return false}
   const occupied=new Set([...this.clients.values()].map(c=>c.side));let side=this.reserved?this.reserved.findIndex(m=>m.id===u.id):0;
   if(this.reserved&&side<0){this.send(socket,{type:'error',message:'배정된 경기만 참가할 수 있어요.'});socket.close(1000);return false}
   if(!this.reserved)while(occupied.has(side))side++;
   c={socket,u,animal,side,lastInput:Date.now(),disconnected:0};this.clients.set(u.id,c);
  }
  this.send(socket,{type:'welcome',id:u.id,side:c.side,code:this.code,mode:this.mode,capacity:this.capacity});
  if(this.clients.size===this.capacity&&!this.game){
   const seats=[...this.clients.values()].sort((a,b)=>a.side-b.side);this.game=createGame(seats.map(c=>player(c.u.id,c.animal,c.side,c.u.name)),120,this.mode,chooseMap());this.game.phase='loading';this.loadingAt=Date.now();
   this.broadcast(this.preparation());
  }else if(this.game){if(this.game.phase==='loading')this.send(socket,this.preparation());else this.send(socket,{type:'start',state:snapshot(this.game)})}
  else this.waiting();return true;
 }
 message(uid,raw){
  if(String(raw).length>1024)return;const c=this.clients.get(uid);if(!c||c.forfeited)return;
  try{const d=JSON.parse(String(raw));
   if(d.type==='ready'&&this.game?.phase==='loading'){c.ready=true;if([...this.clients.values()].every(c=>c.ready&&!c.disconnected)){this.game.phase='playing';this.game.kickoff=3;this.started=Date.now();this.broadcast({type:'start',state:snapshot(this.game)})}return}
   if(d.type==='ping'){this.send(c.socket,{type:'pong',at:d.at});return}
   if(d.type==='input'&&this.game){
    const now=Date.now();
    if(d.seq!==undefined&&d.seq!==0){
     if(!Number.isSafeInteger(d.seq)||d.seq<1||d.seq>2147483647||d.seq<=(c.lastSequence||0)||d.action)return;
     c.lastSequence=d.seq;c.lastInput=now;c.pendingInput=d;
    }else{
     // Actions retain their ordering. Movement consumes only the newest sample each tick.
     c.lastInput=now;if(d.action)input(this.game,uid,d);else c.pendingInput=d;
    }
   }
  }catch{}
 }
 leave(uid,socket){const c=this.clients.get(uid);if(c&&c.socket===socket){c.disconnected=Date.now();c.pendingInput=null;c.appliedSequence=0;if(this.game){input(this.game,uid,{x:0,y:0,action:'bump_cancel'});this.broadcast({type:'notice',message:c.u.name+' 연결 끊김 · 12초 동안 재접속을 기다립니다.'})}else{this.clients.delete(uid);if(!this.clients.size)this.close();else this.waiting()}}}
 async finish(){
  if(this.finished)return;this.finished=true;this.finishedAt=Date.now();this.onFinished?.();const eligible=!!this.started&&(Date.now()-this.started)>15000;
  for(const [uid,c] of this.clients){let coins=0;const won=this.game.winner===(this.mode==='teams'?c.side%2:c.side);try{coins=await this.reward(uid,this.id,won,eligible&&!c.forfeited)}catch{}
   this.send(c.socket,{type:'result',score:this.game.score,winner:this.game.winner,ranking:this.game.ranking,mode:this.mode,coins,reason:this.game.reason||'time'});
  }
 }
 step(){
  if(this.finished){if(Date.now()-this.finishedAt>20000)this.close();return}
  if(this.reserved&&!this.game&&Date.now()-this.created>30000){this.broadcast({type:'error',message:'참가자 연결을 완료하지 못했어요. 다시 매칭해주세요.'});this.close();return}
  if(Date.now()-this.created>600000){this.broadcast({type:'error',message:'대기 시간이 만료되었어요.'});this.close();return}if(!this.game)return;
  if(this.game.phase==='loading'){
   if(Date.now()-this.loadingAt>30000){this.broadcast({type:'error',message:'모든 플레이어의 준비를 확인하지 못했어요. 새 방을 만들어주세요.'});this.close()}return;
  }
  for(const [uid,c] of this.clients){
   if(c.pendingInput){input(this.game,uid,c.pendingInput);c.appliedSequence=c.pendingInput.seq||0;c.pendingInput=null;}
   // Stop stale movement promptly, but a short jitter spike must not destroy a held charge.
   const inputAge=Date.now()-c.lastInput;
   if(inputAge>350)input(this.game,uid,{x:0,y:0,...(inputAge>2000?{action:'bump_cancel'}:{})});
   if(!c.forfeited&&c.disconnected&&Date.now()-c.disconnected>12000){
    c.forfeited=true;const p=this.game.players.find(p=>p.id===uid);p.forfeited=true;p.input={x:0,y:0};p.mode='';p.vx=p.vy=0;
    if(this.game.ball.held===uid){delete this.game.ball.held;this.game.ball.z=0}
    this.game.projectiles=this.game.projectiles.filter(s=>s.owner!==uid);
    if(this.mode==='duel'){this.game.phase='finished';this.game.winner=1-c.side;this.game.reason='disconnect'}
   }
  }
  if(this.mode==='teams'){
   const alive=[0,1].map(team=>[...this.clients.values()].some(c=>c.side%2===team&&!c.forfeited));
   if(!alive[0]||!alive[1]){this.game.phase='finished';this.game.winner=alive[0]?0:alive[1]?1:-1;this.game.reason='disconnect'}
  }else if(this.mode==='royale'&&this.game.players.filter(p=>!p.forfeited).length<=1){finishGame(this.game);this.game.reason='disconnect'}
  const now=Date.now(),tickGapMs=this.lastStepAt?now-this.lastStepAt:0;this.lastStepAt=now;
  tick(this.game,1/30);
  for(const [uid,c] of this.clients){if(c.appliedSequence){this.game.players.find(p=>p.id===uid).inputAck=c.appliedSequence;c.appliedSequence=0;}}
  this.frame++;this.broadcast({type:'state',frame:this.frame,tickGapMs,state:snapshot(this.game)});if(this.game.phase==='finished')void this.finish();
 }
 close(){clearInterval(this.timer);for(const c of this.clients.values())try{c.socket.close(1000,'Room closed')}catch{}this.clients.clear();this.dispose()}
}
