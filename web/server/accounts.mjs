import {Payments} from './payments.mjs';
import {FirebasePurchases} from './firebase-purchases.mjs';
import {ANIMALS} from '../shared/game.mjs';
import {DRAW_COST,uniformIndex} from '../shared/draw.mjs';
const enc=new TextEncoder();
const hex=b=>Array.from(new Uint8Array(b),v=>v.toString(16).padStart(2,'0')).join('');
const random=()=>crypto.randomUUID();
export const WELCOME_MAIL='welcome-draw-ticket-v1';
const mails=u=>{
 const entries=[{id:WELCOME_MAIL,title:'신규 보상',description:'동물 뽑기와 새로운 선수들을 만나보세요!',tickets:1},...(Array.isArray(u.mail)?u.mail:[])];
 const seen=new Set();return entries.filter(m=>m&&typeof m.id==='string'&&m.id&&!seen.has(m.id)&&(seen.add(m.id),true)&&Number.isSafeInteger(m.tickets)&&m.tickets>=0).map(m=>({id:m.id,title:String(m.title||'구단 선물'),description:String(m.description||''),tickets:m.tickets,claimed:(u.claimedMail||[]).includes(m.id)}));
};
async function digest(s){return hex(await crypto.subtle.digest('SHA-256',enc.encode(s)))}
async function passwordHash(password,salt){const key=await crypto.subtle.importKey('raw',enc.encode(password),'PBKDF2',false,['deriveBits']);return hex(await crypto.subtle.deriveBits({name:'PBKDF2',salt:enc.encode(salt),iterations:100000,hash:'SHA-256'},key,256))}
const safeEqual=(a,b)=>{let v=a.length^b.length;for(let i=0;i<a.length;i++)v|=a.charCodeAt(i)^(b.charCodeAt(i)||0);return v===0};
export function json(value,status=200,headers={}){return new Response(JSON.stringify(value),{status,headers:{'content-type':'application/json; charset=utf-8','cache-control':'no-store',...headers}})}
const profile=u=>({id:u.id,name:u.name,nicknameSet:u.nicknameSet===true,supporter:u.supporter===true,starterOwned:u.starterOwned===true,nicknameTickets:u.nicknameTickets||0,username:u.username,coins:u.coins,unlocked:u.unlocked,played:u.played,wins:u.wins,drawCost:DRAW_COST,pendingDraw:u.pendingDraw||null,tickets:u.tickets||0,unreadMail:mails(u).filter(m=>!m.claimed).length});
export class AccountService{
 constructor(store,env={},firebase=new FirebasePurchases(env)){this.store=store;this.queue=Promise.resolve();this.payments=new Payments(store,firebase)}
 run(fn){const p=this.queue.then(fn);this.queue=p.catch(()=>{});return p}
 async user(request){const token=(request.headers.get('cookie')||'').match(/(?:^|;\s*)af_session=([a-f0-9-]+)/)?.[1];if(!token)return null;const session=await this.store.get('session:'+await digest(token));if(!session||session.expires<Date.now())return null;return this.store.get('user:'+session.id)}
 async session(u,request){const token=random()+random();await this.store.put('session:'+await digest(token),{id:u.id,expires:Date.now()+604800000});return json({user:profile(u)},200,{'set-cookie':`af_session=${token}; HttpOnly; SameSite=Strict; Path=/; Max-Age=604800${new URL(request.url).protocol==='https:'?'; Secure':''}`})}
 async event(u,type,data={}){const key='events:'+u.id,events=await this.store.get(key)||[];events.push({type,at:Date.now(),...data});await this.store.put(key,events.slice(-300))}
 async reward(id,receipt,won,eligible=true){return this.run(async()=>{const key='reward:'+receipt+':'+id;if(await this.store.get(key))return 0;const u=await this.store.get('user:'+id);if(!u)return 0;const amount=eligible?(won?80:40):0;u.coins+=amount;u.played++;if(won)u.wins++;await this.store.put('user:'+id,u);await this.store.put(key,{amount,at:Date.now()});await this.event(u,'match_complete',{won,amount});return amount})}
 async handle(request){return this.run(async()=>{try{return await this.route(request)}catch(e){return json({error:e.message||'요청을 처리하지 못했어요.'},400)}})}
 async route(request){const path=new URL(request.url).pathname;
  if(request.method==='POST'&&Number(request.headers.get('content-length'))>8192)return json({error:'요청이 너무 커요.'},413);
  let body={};if(request.method==='POST'){const raw=await request.text();if(raw.length>8192)return json({error:'요청이 너무 커요.'},413);body=JSON.parse(raw||'{}')}
  if(['/api/auth/register','/api/auth/login'].includes(path)&&request.method==='POST'){
   const username=String(body.username||'').trim().toLowerCase(),password=String(body.password||'');
   if(!/^[a-z0-9_]{3,20}$/.test(username)||password.length<8||password.length>128)throw Error('아이디는 영문·숫자·밑줄 3~20자, 비밀번호는 8~128자로 입력해주세요.');
   const rateKey='rate:'+await digest((request.headers.get('cf-connecting-ip')||'local')+username);let rate=await this.store.get(rateKey)||{count:0,until:Date.now()+60000};if(rate.until<Date.now())rate={count:0,until:Date.now()+60000};if(rate.count>=8)return json({error:'잠시 후 다시 로그인해주세요.'},429);rate.count++;await this.store.put(rateKey,rate);
   const id=await this.store.get('name:'+username);
   if(path.endsWith('register')){if(id)throw Error('이미 사용 중인 아이디예요.');const salt=random(),u={id:random(),username,name:String(body.name||username).trim().slice(0,16)||username,salt,hash:await passwordHash(password,salt),coins:150,unlocked:[],played:0,wins:0};await this.store.put('user:'+u.id,u);await this.store.put('name:'+username,u.id);await this.event(u,'register');return this.session(u,request)}
   const u=id?await this.store.get('user:'+id):null;const h=await passwordHash(password,u?.salt||'missing-account');if(!u||!safeEqual(u.hash,h))return json({error:'아이디 또는 비밀번호를 확인해주세요.'},401);await this.event(u,'login');return this.session(u,request);
  }
  const u=await this.user(request);
  if(path==='/api/me')return json({user:u?profile(u):null});
  if(!u)return json({error:'로그인이 필요해요.'},401);
  if(path.startsWith('/api/payments/')){if((path.endsWith('/buy')&&request.method!=='POST')||(!path.endsWith('/buy')&&request.method!=='GET'))return json({error:'Method not allowed'},405);const result=await this.payments.route(u,path,body);return json({...result,user:profile(u)})}
  if(path==='/api/mail'&&request.method==='GET')return json({user:profile(u),mail:mails(u)});
  if(path==='/api/mail/claim'&&request.method==='POST'){
   const item=mails(u).find(m=>m.id===body.mailId);if(!item)throw Error('우편을 찾지 못했어요.');
   if(!item.claimed){u.tickets=(u.tickets||0)+item.tickets;u.claimedMail=[...(u.claimedMail||[]),item.id];await this.store.put('user:'+u.id,u);}
   return json({user:profile(u),mail:mails(u)});
  }
  if(path==='/api/profile/rename'&&request.method==='POST'){
   if(!/^[a-zA-Z0-9_-]{16,80}$/.test(body.requestId||''))throw Error('변경 요청을 다시 확인해주세요.');
   const previous=(u.renameHistory||[]).find(r=>r.id===body.requestId);if(previous)return json({user:profile(u)});
   const name=String(body.name||'').trim().normalize('NFC');
   if(!/^[\p{L}\p{N}_]{2,10}$/u.test(name))throw Error('닉네임은 한글·영문·숫자·밑줄 2~10자로 입력해주세요.');
   if(name===u.name)throw Error('현재와 다른 닉네임을 입력해주세요.');
   if(!u.nicknameSet)throw Error('첫 닉네임 설정을 먼저 완료해주세요.');
   if((u.nicknameTickets||0)<1)throw Error('닉네임 변경권이 필요해요.');
   u.name=name;u.nicknameTickets--;u.renameHistory=[...(u.renameHistory||[]),{id:body.requestId,name}];await this.store.put('user:'+u.id,u);return json({user:profile(u)});
  }
  if(path==='/api/profile/nickname'&&request.method==='POST'){
   const name=String(body.name||'').trim().normalize('NFC');
   if(!/^[\p{L}\p{N}_]{2,10}$/u.test(name))throw Error('닉네임은 한글·영문·숫자·밑줄 2~10자로 입력해주세요.');
   if(u.nicknameSet&&u.name!==name)return json({error:'이미 닉네임을 설정했어요.'},409);
   u.name=name;u.nicknameSet=true;await this.store.put('user:'+u.id,u);return json({user:profile(u)});
  }
  if(path==='/api/auth/logout'&&request.method==='POST'){const token=(request.headers.get('cookie')||'').match(/af_session=([a-f0-9-]+)/)?.[1];if(token)await this.store.delete('session:'+await digest(token));return json({ok:true},200,{'set-cookie':'af_session=; HttpOnly; SameSite=Strict; Path=/; Max-Age=0'})}
  if(path==='/api/unlock')return json({error:'캐릭터는 상점의 랜덤 뽑기로 영입해주세요.'},410);
  if(path==='/api/draw'&&request.method==='POST'){
   const requestId=String(body.requestId||'');
   if(!/^[a-zA-Z0-9_-]{16,80}$/.test(requestId))throw Error('뽑기 요청을 다시 확인해주세요.');
   const previous=(u.drawHistory||[]).find(d=>d.id===requestId);
   if(previous)return json({user:profile(u),draw:previous});
   if(u.pendingDraw)return json({user:profile(u),draw:u.pendingDraw});
   const pool=Object.keys(ANIMALS).filter(a=>!u.unlocked.includes(a));
   if(!pool.length)throw Error('모든 동물을 보유하고 있어요!');
   const ticketUsed=u.unlocked.length>0&&(u.tickets||0)>0;
   if(body.payment==='ticket'&&!ticketUsed)throw Error('뽑기권 수량이 변경됐어요. 상점에서 다시 확인해주세요.');
   if(body.payment==='free'&&u.unlocked.length>0)throw Error('첫 무료 뽑기는 이미 완료했어요.');
   const cost=u.unlocked.length===0||ticketUsed?0:DRAW_COST;
   if(u.coins<cost)throw Error('코인이 부족해요. 경기를 플레이하며 모아보세요.');
   const draw={id:requestId,animal:pool[uniformIndex(pool.length)],cost,poolSize:pool.length,ticketUsed};
   if(ticketUsed)u.tickets--;
   u.coins-=cost;u.unlocked.push(draw.animal);u.pendingDraw=draw;u.drawHistory=[...(u.drawHistory||[]),draw];
   // Ownership, debit, receipt and recovery state are one atomic user record.
   await this.store.put('user:'+u.id,u);
   return json({user:profile(u),draw});
  }
  if(path==='/api/draw/ack'&&request.method==='POST'){
   if(u.pendingDraw&&u.pendingDraw.id===body.requestId){u.pendingDraw=null;await this.store.put('user:'+u.id,u);}
   return json({user:profile(u)});
  }
  if(path==='/api/demo/start'&&request.method==='POST'){if(!['ad','payment'].includes(body.kind))throw Error('잘못된 체험이에요.');if(Date.now()-(u.lastDemo||0)<15000)throw Error('체험 보상은 15초 후 다시 받을 수 있어요.');const receipt=random();await this.store.put('demo:'+receipt,{uid:u.id,kind:body.kind,at:Date.now(),claimed:false});return json({receipt,seconds:body.kind==='ad'?5:0,amount:body.kind==='ad'?50:300})}
  if(path==='/api/demo/complete'&&request.method==='POST'){const key='demo:'+String(body.receipt),r=await this.store.get(key);if(!r||r.uid!==u.id||r.claimed||Date.now()-r.at>600000)throw Error('이미 받았거나 만료된 보상이에요.');if(r.kind==='ad'&&Date.now()-r.at<5000)throw Error('광고 체험이 아직 끝나지 않았어요.');if(Date.now()-(u.lastDemo||0)<15000)throw Error('체험 보상은 잠시 후 다시 받을 수 있어요.');const amount=r.kind==='ad'?50:300;r.claimed=true;u.coins+=amount;u.lastDemo=Date.now();await this.store.put(key,r);await this.store.put('user:'+u.id,u);await this.event(u,'demo_'+r.kind,{amount});return json({user:profile(u),amount})}
  if(path==='/api/events'&&request.method==='POST'){if(!['load','animal_select','match_start','ad_open','payment_open'].includes(body.type))throw Error('지원하지 않는 이벤트예요.');if(Date.now()-(u.lastEvent||0)<500)return json({ok:true});u.lastEvent=Date.now();await this.store.put('user:'+u.id,u);await this.event(u,body.type,{value:String(body.value??'').slice(0,80)});return json({ok:true})}
  if(path==='/api/events'&&request.method==='GET')return json({events:await this.store.get('events:'+u.id)||[]});
  return json({error:'찾을 수 없는 요청이에요.'},404);
 }
}

