import test from 'node:test';
import assert from 'node:assert/strict';
import {createGame,player,tick,action,goal,rankPlayers,finishGame} from '../shared/game.mjs';
import {Room} from '../server/room.mjs';
const game=mode=>createGame(['goat','penguin','rabbit','giraffe'].map((a,i)=>player('p'+i,a,i,'P'+i)),120,mode);
const socket=()=>({readyState:1,messages:[],send(s){this.messages.push(JSON.parse(s))},close(){this.readyState=3}});

test('goal presentation retains actual toucher for teammate, own and untouched goals',()=>{
 for(const mode of ['teams','royale'])for(const touch of [2,1,-1]){
  const g=game(mode);g.ball.lastTouch=touch;goal(g,1);
  assert.equal(g.goalToucher,touch);assert.equal(g.lastGoal,1);assert.equal(g.goalId,1);
  assert.equal(g.goalDelay,1.6);
  if(mode==='teams')assert.deepEqual(g.score,[1,0]);
 }
});
test('royale has four separate spawns and all four goal mouths score for last toucher',()=>{
 for(const [side,x,y,vx,vy] of [[0,109,380,-700,0],[1,1291,380,700,0],[2,700,84,0,-700],[3,700,676,0,700]]){
  const g=game('royale');assert.equal(new Set(g.players.map(p=>p.x+','+p.y)).size,4);
  const attacker=(side+1)%4;Object.assign(g.ball,{x,y,vx,vy,lastTouch:attacker});tick(g,1/30);
  assert.equal(g.score[attacker],1);assert.equal(g.conceded[side],1);assert.equal(g.lastScorer,attacker);assert.equal(g.lastGoal,side);
  for(let i=0;i<100;i++)tick(g,1/30);
  assert.equal(g.ball.lastTouch,-1);assert.equal(new Set(g.players.map(p=>p.x+','+p.y)).size,4);
 }
});
test('royale own goals and untouched goals only count conceded; closed walls bounce',()=>{
 for(const touch of [-1,2]){const g=game('royale');g.ball.lastTouch=touch;goal(g,2);assert.deepEqual(g.score,[0,0,0,0]);assert.equal(g.conceded[2],1)}
 for(const mode of ['duel','teams','royale']){const g=mode==='duel'?createGame([player('a','goat',0,'A'),player('b','penguin',1,'B')]):game(mode);Object.assign(g.ball,{x:550,y:84,vy:-700});tick(g,1/30);assert.ok(g.ball.vy>0);assert.equal(g.goalDelay,0)}
});
test('rankings use goals, conceded, fixed lottery, then forfeit status',()=>{
 const g=game('royale');g.score=[2,4,4,1];g.conceded=[1,3,2,0];g.tieOrder=[3,2,1,0];
 assert.deepEqual(rankPlayers(g).map(r=>r.side),[2,1,0,3]);g.conceded[1]=2;assert.deepEqual(rankPlayers(g).map(r=>r.side),[2,1,0,3]);
 g.players[2].forfeited=true;g.remaining=.001;tick(g,1/30);assert.deepEqual(g.ranking.map(r=>r.side),[1,0,3,2]);assert.deepEqual(g.ranking.map(r=>r.rank),[1,2,3,4]);assert.equal(g.winner,1);
});
test('team goals count for the team, attacks skip ally but hit enemy and ball',()=>{
 const g=game('teams'),p=g.players[0],ally=g.players[2],enemy=g.players[1];
 Object.assign(ally,{x:p.x+75,y:p.y});Object.assign(enemy,{x:p.x+75,y:p.y+15});Object.assign(g.ball,{x:p.x+90,y:p.y-20});
 action(g,p,'bump');tick(g,1/60);assert.equal(ally.stun,0);assert.ok(enemy.stun>0);assert.ok([0,2].includes(g.ball.lastTouch));
 g.ball.lastTouch=2;goal(g,1);assert.deepEqual(g.score,[1,0]);assert.equal(g.lastScorer,2);finishGame(g);assert.equal(g.winner,0);
});
test('four-seat rooms wait for everyone, preserve vacant seats, reconnect and send results to all',async()=>{
 for(const mode of ['teams','royale']){
  const rewards=[],r=new Room('ABC123',async(...a)=>{rewards.push(a);return 0},()=>{},mode);const sockets=Array.from({length:4},socket);
  try{
   for(let i=0;i<3;i++)r.join(sockets[i],{id:'p'+i,name:'P'+i},'goat');assert.equal(r.game,null);
   r.leave('p1',sockets[1]);sockets[1].close();sockets[1]=socket();r.join(sockets[1],{id:'p1',name:'P1'},'goat');assert.equal(r.clients.get('p1').side,1);
   r.join(sockets[3],{id:'p3',name:'P3'},'goat');assert.equal(r.game.phase,'loading');
   for(let i=0;i<3;i++)r.message('p'+i,'{"type":"ready"}');assert.equal(r.game.phase,'loading');r.message('p3','{"type":"ready"}');assert.equal(r.game.phase,'playing');
   assert.deepEqual(r.game.players.map(p=>p.side),[0,1,2,3]);assert.equal(r.join(socket(),{id:'extra',name:'extra'},'goat'),false);
   sockets[3].close();r.leave('p3',sockets[3]);sockets[3]=socket();assert.ok(r.join(sockets[3],{id:'p3',name:'P3'},'goat'));assert.equal(sockets[3].messages.at(-1).type,'start');
   r.game.score=mode==='teams'?[2,1]:[1,3,0,2];r.game.kickoff=0;r.game.remaining=.001;r.started=Date.now()-20000;r.step();await new Promise(resolve=>setTimeout(resolve,20));
   assert.equal(rewards.length,4);assert.equal(rewards.filter(x=>x[2]).length,mode==='teams'?2:1);for(const s of sockets)assert.equal(s.messages.at(-1).type,'result');
  }finally{r.close()}
 }
});
test('one teammate leaving continues; whole team leaving forfeits; royale leaver ranks last',()=>{
 for(const mode of ['teams','royale']){
  const r=new Room('ABC123',async()=>0,()=>{},mode),s=Array.from({length:4},socket);
  try{
   s.forEach((v,i)=>r.join(v,{id:'p'+i,name:'P'+i},'goat'));s.forEach((v,i)=>r.message('p'+i,'{"type":"ready"}'));
   const leave=i=>{s[i].close();r.leave('p'+i,s[i]);r.clients.get('p'+i).disconnected=Date.now()-13000;r.step()};leave(0);assert.equal(r.game.phase,'playing');assert.equal(r.game.players[0].forfeited,true);
   if(mode==='teams'){leave(2);assert.equal(r.game.winner,1)}else{r.game.score[0]=100;finishGame(r.game);assert.equal(r.game.ranking.at(-1).side,0)}
  }finally{r.close()}
 }
});
