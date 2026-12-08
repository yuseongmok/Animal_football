import {DurableObject} from 'cloudflare:workers';
import {AccountService,json} from './accounts.mjs';
import {Room,MODES} from './room.mjs';
import {MatchQueue} from './matchmaker.mjs';
import {ANIMALS} from '../shared/game.mjs';
const accountsFor=env=>env.ACCOUNTS.get(env.ACCOUNTS.idFromName('accounts'));
const matcherFor=env=>env.MATCHMAKER.get(env.MATCHMAKER.idFromName('casual-v1'),{locationHint:'apac-ne'});
export class Accounts extends DurableObject{
 constructor(ctx,env){super(ctx,env);this.ctx=ctx;this.service=new AccountService(ctx.storage,env)}
 async fetch(request){if(new URL(request.url).pathname.startsWith('/api/payments/'))await this.ctx.storage.setAlarm(Date.now()+30000);return this.service.handle(request)}
 async alarm(){await this.ctx.storage.setAlarm(Date.now()+60000);const count=await this.service.run(()=>this.service.payments.retry());if(!count)await this.ctx.storage.deleteAlarm()}
 user(request){return this.service.user(request)}
 reward(id,receipt,won,eligible){return this.service.reward(id,receipt,won,eligible)}
}
export class Matchmaker extends DurableObject{
 constructor(ctx,env){
  super(ctx,env);this.env=env;
  this.queue=new MatchQueue(async(mode,members)=>{
   const code=crypto.randomUUID().slice(0,6).toUpperCase();
   const room=env.ROOMS.get(env.ROOMS.idFromName(code),{locationHint:'apac-ne'});
   const response=await room.fetch(new Request('https://room/init?mode='+mode,{method:'POST',body:JSON.stringify({members})}));
   if(!response.ok)throw Error('Room creation failed');return code;
  },assigned=>ctx.storage.put('assigned',Object.fromEntries(assigned)));
  ctx.blockConcurrencyWhile(async()=>{this.queue.assigned=new Map(Object.entries(await ctx.storage.get('assigned')||{}))});
  this.timer=null;
 }
 arm(){if(!this.timer&&this.queue.waiting.size)this.timer=setTimeout(()=>{this.timer=null;this.queue.sweep();this.arm()},5000)}
 release(code){return this.queue.release(code)}
 async fetch(request){
  if(request.headers.get('upgrade')?.toLowerCase()!=='websocket')return new Response('WebSocket required',{status:426});
  const u=await accountsFor(this.env).user(request),animal=new URL(request.url).searchParams.get('animal');
  if(!u||!ANIMALS[animal]||!u.unlocked.includes(animal))return new Response('Unauthorized',{status:403});
  const [client,server]=Object.values(new WebSocketPair());server.accept();
  if(this.queue.join(server,u,animal)){this.arm();
   server.addEventListener('message',e=>this.queue.message(u.id,server,e.data));
   server.addEventListener('close',()=>this.queue.leave(u.id,server));server.addEventListener('error',()=>this.queue.leave(u.id,server));
  }
  return new Response(null,{status:101,webSocket:client});
 }
}
export class GameRoom extends DurableObject{
 constructor(ctx,env){super(ctx,env);this.ctx=ctx;this.env=env;this.room=null}
 async fetch(request){
  const url=new URL(request.url);
  if(url.pathname==='/init'){
   const body=request.method==='POST'?await request.json():{};
   await this.ctx.storage.put({created:Date.now(),mode:url.searchParams.get('mode')||'duel',members:body.members||null});return json({ok:true});
  }
  if(request.headers.get('upgrade')?.toLowerCase()!=='websocket')return new Response('WebSocket required',{status:426});
  if(!await this.ctx.storage.get('created'))return new Response('Room not found',{status:404});
  if(await this.ctx.storage.get('ended'))return new Response('Room finished',{status:410});
  const accounts=accountsFor(this.env),u=await accounts.user(request),animal=url.searchParams.get('animal');
  if(!u||!ANIMALS[animal]||!u.unlocked.includes(animal))return new Response('Unauthorized',{status:403});
  const members=await this.ctx.storage.get('members'),mode=await this.ctx.storage.get('mode')||'duel';
  if(members&&!members.some(m=>m.id===u.id&&m.animal===animal))return new Response('Reserved match',{status:403});
  // No await between checking and assigning this.room: concurrent upgrades share one room.
  if(!this.room){
   const code=url.pathname.split('/')[2];
   const release=()=>{if(members)void matcherFor(this.env).release(code).catch(()=>{})};
   this.room=new Room(code,(...args)=>accounts.reward(...args),()=>{this.room=null;void this.ctx.storage.put('ended',true);release()},mode);
   this.room.reserved=members;this.room.onFinished=release;
  }
  const [client,server]=Object.values(new WebSocketPair());server.accept();
  if(this.room.join(server,u,animal)){const room=this.room;server.addEventListener('message',e=>room.message(u.id,e.data));server.addEventListener('close',()=>room.leave(u.id,server));server.addEventListener('error',()=>room.leave(u.id,server))}
  return new Response(null,{status:101,webSocket:client});
 }
}
export default{async fetch(request,env){
 const url=new URL(request.url);
 if(url.pathname.startsWith('/unity/Build/')&&url.pathname.endsWith('.br')){
  const asset=await env.ASSETS.fetch(request);if(!asset.ok)return asset;const headers=new Headers(asset.headers);
  headers.set('content-encoding','br');headers.set('content-type',url.pathname.endsWith('.wasm.br')?'application/wasm':url.pathname.endsWith('.js.br')?'application/javascript':'application/octet-stream');headers.delete('content-length');
  return new Response(asset.body,{status:asset.status,headers,encodeBody:'manual'});
 }
 const origin=request.headers.get('origin');if(origin&&origin!==url.origin)return new Response('Forbidden',{status:403});
 if(url.pathname==='/ws/match')return matcherFor(env).fetch(request);
 if(url.pathname.startsWith('/api/')){
  const accounts=accountsFor(env);
  if(url.pathname==='/api/room'&&request.method==='POST'){
   if(!await accounts.user(request.clone()))return json({error:'로그인이 필요해요.'},401);
   const body=await request.json().catch(()=>({})),mode=body.mode||'duel';if(!MODES.includes(mode))return json({error:'지원하지 않는 모드예요.'},400);
   const code=crypto.randomUUID().slice(0,6).toUpperCase(),room=env.ROOMS.get(env.ROOMS.idFromName(code),['KR','JP','TW'].includes(request.cf?.country)?{locationHint:'apac-ne'}:{});
   await room.fetch(new Request('https://room/init?mode='+mode));return json({code,mode});
  }
  return accounts.fetch(request);
 }
 if(/^\/ws\/[A-F0-9]{6}$/.test(url.pathname))return env.ROOMS.get(env.ROOMS.idFromName(url.pathname.split('/')[2])).fetch(request);
 return env.ASSETS.fetch(request);
}};
