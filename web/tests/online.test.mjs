import test from 'node:test';
import assert from 'node:assert/strict';
import {Room} from '../server/room.mjs';
const socket=()=>({readyState:1,messages:[],send(s){this.messages.push(JSON.parse(s))},close(){this.readyState=3}});
test('charge press and release are not dropped behind a movement packet; disconnect cancels charge',()=>{
 const room=new Room('CHARGE',async()=>0),a=socket(),b=socket();
 try{
  room.join(a,{id:'a',name:'A'},'goat');room.join(b,{id:'b',name:'B'},'penguin');room.message('a','{"type":"ready"}');room.message('b','{"type":"ready"}');
  room.game.kickoff=0; // Test input ordering after kickoff.
  const send=action=>room.message('a',JSON.stringify({type:'input',x:0,y:0,action}));
  send();send('bump_start');assert.equal(room.game.players[0].mode,'charge');send('bump_release');assert.equal(room.game.players[0].mode,'headbutt');
  const p=room.game.players[0];p.mode='';p.cd.bump=0;send('bump_start');room.leave('a',a);assert.equal(p.mode,'');
 }finally{room.close()}
});
test('two players share state, reconnect seats, and receive one result and reward',async()=>{const rewards=[],room=new Room('ABC123',async(...r)=>{rewards.push(r);return 80}),a=socket(),b=socket();try{assert.equal(room.join(a,{id:'a',name:'A'},'goat'),true);assert.equal(a.messages.at(-1).type,'waiting');assert.equal(room.join(b,{id:'b',name:'B'},'penguin'),true);room.message('a',JSON.stringify({type:'ready'}));room.message('b',JSON.stringify({type:'ready'}));assert.deepEqual(a.messages.at(-1),b.messages.at(-1));room.game.kickoff=0;const extra=socket();assert.equal(room.join(extra,{id:'c',name:'C'},'rabbit'),false);room.message('a',JSON.stringify({type:'input',x:1,y:0}));room.step();room.step();const as=a.messages.findLast(m=>m.type==='state'),bs=b.messages.findLast(m=>m.type==='state');assert.deepEqual(as,bs);assert.ok(as.state.players[0].x>530);a.close();room.leave('a',a);const reconnected=socket();assert.equal(room.join(reconnected,{id:'a',name:'A'},'goat'),true);assert.equal(room.clients.get('a').side,0);room.game.remaining=.001;room.game.score=[2,1];room.started=Date.now()-20000;room.step();await new Promise(r=>setTimeout(r,20));assert.equal(rewards.length,2);assert.equal(reconnected.messages.at(-1).type,'result');assert.equal(reconnected.messages.at(-1).winner,0);assert.deepEqual(reconnected.messages.at(-1),b.messages.at(-1));await room.finish();assert.equal(rewards.length,2)}finally{room.close()}});
test('disconnect grace expires as a forfeit without granting short-match coins',async()=>{const rewards=[],room=new Room('AA1234',async(...r)=>{rewards.push(r);return 0}),a=socket(),b=socket();try{room.join(a,{id:'a',name:'A'},'goat');room.join(b,{id:'b',name:'B'},'penguin');room.message('a',JSON.stringify({type:'ready'}));room.message('b',JSON.stringify({type:'ready'}));room.leave('a',a);room.clients.get('a').disconnected=Date.now()-13000;room.step();await new Promise(r=>setTimeout(r,20));assert.equal(room.game.winner,1);assert.equal(room.game.reason,'disconnect');assert.equal(rewards[0][3],false)}finally{room.close()}});
