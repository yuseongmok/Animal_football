import assert from 'node:assert/strict';
import WebSocket from 'ws';
const base=process.env.AF_ORIGIN||'https://animal-football-loadtest.ragon--ower.workers.dev';
const count=Number(process.env.AF_MATCH_CLIENTS||8),cookies=[],sockets=[],assignments=[],timers=[];
for(let i=0;i<count;i++){
 const r=await fetch(base+'/api/auth/register',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({username:'mm_'+Date.now()+'_'+i,password:crypto.randomUUID(),name:'Match QA '+i})});assert.equal(r.status,200,await r.clone().text());cookies.push(r.headers.get('set-cookie').split(';')[0]);
}
function connect(path,cookie){const ws=new WebSocket(base.replace('https:','wss:')+path,{headers:{cookie,origin:base}});sockets.push(ws);return ws}
try{
 // Cancelling a waiting socket must free the same account for a fresh attempt.
 await new Promise((resolve,reject)=>{const ws=connect('/ws/match?animal=goat',cookies[0]);ws.on('error',reject);ws.on('message',raw=>{if(JSON.parse(raw).type==='match_waiting')ws.close()});ws.on('close',resolve)});
 await Promise.all(cookies.map((cookie,i)=>new Promise((resolve,reject)=>{
  let game,countStates=0,done=false;const queue=connect('/ws/match?animal=goat',cookie);
  const deadline=setTimeout(()=>reject(Error('match timeout '+i)),45000);timers.push(deadline);
  const heartbeat=setInterval(()=>{if(queue.readyState===1)queue.send(JSON.stringify({type:'ping',at:performance.now()}))},1000);timers.push(heartbeat);
  queue.on('error',reject);queue.on('message',raw=>{try{const m=JSON.parse(raw);if(m.type==='error')throw Error(m.message);
   if(m.type==='matched'){
    assert.ok(['teams','royale'].includes(m.mode));assignments[i]=m;clearInterval(heartbeat);queue.close();
    game=connect('/ws/'+m.code+'?animal=goat',cookie);game.on('error',reject);
    game.on('message',raw=>{try{const state=JSON.parse(raw);if(state.type==='error')throw Error(state.message);if(state.type==='prepare')game.send('{"type":"ready"}');
     if(state.type==='state'&&++countStates===3){assert.equal(state.state.players.length,4);assert.equal(state.state.mode,m.mode);done=true;clearTimeout(deadline);resolve();}
    }catch(e){reject(e)}});
   }
  }catch(e){reject(e)}});
 })));
 const groups=new Map();for(const a of assignments)groups.set(a.code,(groups.get(a.code)||0)+1);assert.equal(groups.size,count/4);for(const n of groups.values())assert.equal(n,4);
 const first=assignments[0],outsider=assignments.findIndex(a=>a.code!==first.code);
 if(outsider>=0)await new Promise((resolve,reject)=>{const ws=connect('/ws/'+first.code+'?animal=goat',cookies[outsider]);ws.on('open',()=>reject(Error('outsider entered')));ws.on('unexpected-response',(_,r)=>{assert.equal(r.statusCode,403);r.resume();ws.terminate();resolve()});ws.on('error',()=>{})});
 console.log(JSON.stringify({pass:true,clients:count,groups:[...groups],modes:assignments.map(a=>a.mode),checks:['cancel/rejoin','four authenticated users per room','automatic ready/start/state','outsider rejected']},null,2));
}finally{timers.forEach(clearInterval);sockets.forEach(ws=>ws.close());setTimeout(()=>sockets.forEach(ws=>ws.terminate()),1000).unref()}
