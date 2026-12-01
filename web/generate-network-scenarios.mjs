// Reproducible TCP-style ordered delay/burst fixtures from the REAL authoritative Room.
import fs from 'node:fs';
import path from 'node:path';
import {Room} from './server/room.mjs';
import {createGame,player,input,tick} from './shared/game.mjs';
const originalNow=Date.now,cases=[];
try{
 for(const [name,delay,spike] of [['zero',0,0],['rtt100',50,0],['rtt200',100,0],['rtt400',200,0],['burst400',50,400]]){
  let now=10000,lastDown=0,lastUp=0,sequence=0;Date.now=()=>now;
  const down=[],up=[],frames=[];
  const room=new Room('QA',async()=>0);clearInterval(room.timer);
  const send=raw=>{const m=JSON.parse(raw);if(m.type!=='state')return;lastDown=Math.max(lastDown,now+delay+(room.frame===40?spike:0));down.push({at:lastDown,state:m.state})};
  room.join({readyState:1,send,close(){}},{id:'0',name:'QA'},'goat');
  room.join({readyState:1,send(){},close(){}},{id:'1',name:'QA'},'penguin');
  room.message('0','{"type":"ready"}');room.message('1','{"type":"ready"}');
  const ideal=createGame([player('0','goat',0,'QA'),player('1','penguin',1,'QA')]);
  for(const game of [room.game,ideal]){game.players[0].x=300;game.players[0].y=150;game.players[1].x=1150;game.players[1].y=600;}
  const initial=JSON.parse(JSON.stringify(room.game));
  for(let frame=1;frame<=420;frame++){
   now=10000+frame*1000/60;
   const t=frame/60,move=t<.8?[1,0]:t<1.6?[0,1]:t<2.4?[-1,0]:t<3.2?[0,-1]:[0,0];
   let seq=0;
   if(frame%2===0){seq=++sequence;lastUp=Math.max(lastUp,now+delay+(sequence===40?spike:0));up.push({at:lastUp,raw:JSON.stringify({type:'input',seq,x:move[0],y:move[1]})});}
   while(up.length&&up[0].at<=now)room.message('0',up.shift().raw);
   if(frame%2===0){room.step();input(ideal,'0',{x:move[0],y:move[1]});tick(ideal,1/30);}
   const states=[];while(down.length&&down[0].at<=now)states.push(down.shift().state);
   frames.push({time:t,seq,x:move[0],y:move[1],states,expectedX:ideal.players[0].x,expectedY:ideal.players[0].y});
  }
  cases.push({name,initial,frames});room.close();
 }
}finally{Date.now=originalNow}
const destination=path.resolve(process.argv[2]||'../.tmp/network-scenarios.json');fs.mkdirSync(path.dirname(destination),{recursive:true});fs.writeFileSync(destination,JSON.stringify({cases}));console.log(`Generated ${cases.length} real-server scenarios: ${destination}`);
