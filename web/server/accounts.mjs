import {ANIMALS} from '../shared/game.mjs';
const enc=new TextEncoder();
const hex=b=>Array.from(new Uint8Array(b),v=>v.toString(16).padStart(2,'0')).join('');
const random=()=>crypto.randomUUID();
async function digest(s){return hex(await crypto.subtle.digest('SHA-256',enc.encode(s)))}
async function passwordHash(password,salt){const key=await crypto.subtle.importKey('raw',enc.encode(password),'PBKDF2',false,['deriveBits']);return hex(await crypto.subtle.deriveBits({name:'PBKDF2',salt:enc.encode(salt),iterations:100000,hash:'SHA-256'},key,256))}
const safeEqual=(a,b)=>{let v=a.length^b.length;for(let i=0;i<a.length;i++)v|=a.charCodeAt(i)^(b.charCodeAt(i)||0);return v===0};
export function json(value,status=200,headers={}){return new Response(JSON.stringify(value),{status,headers:{'content-type':'application/json; charset=utf-8','cache-control':'no-store',...headers}})}
const profile=u=>({id:u.id,name:u.name,nicknameSet:u.nicknameSet===true,username:u.username,coins:u.coins,unlocked:u.unlocked,played:u.played,wins:u.wins});
export class AccountService{
 constructor(store){this.store=store;this.queue=Promise.resolve()}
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
   if(path.endsWith('register')){if(id)throw Error('이미 사용 중인 아이디예요.');const salt=random(),u={id:random(),username,name:String(body.name||username).trim().slice(0,16)||username,salt,hash:await passwordHash(password,salt),coins:150,unlocked:['goat','penguin'],played:0,wins:0};await this.store.put('user:'+u.id,u);await this.store.put('name:'+username,u.id);await this.event(u,'register');return this.session(u,request)}
   const u=id?await this.store.get('user:'+id):null;const h=await passwordHash(password,u?.salt||'missing-account');if(!u||!safeEqual(u.hash,h))return json({error:'아이디 또는 비밀번호를 확인해주세요.'},401);await this.event(u,'login');return this.session(u,request);
  }
  const u=await this.user(request);
  if(path==='/api/me')return json({user:u?profile(u):null});
  if(!u)return json({error:'로그인이 필요해요.'},401);
  if(path==='/api/profile/nickname'&&request.method==='POST'){
   const name=String(body.name||'').trim().normalize('NFC');
   if(!/^[\p{L}\p{N}_]{2,10}$/u.test(name))throw Error('닉네임은 한글·영문·숫자·밑줄 2~10자로 입력해주세요.');
   if(u.nicknameSet&&u.name!==name)return json({error:'이미 닉네임을 설정했어요.'},409);
   u.name=name;u.nicknameSet=true;await this.store.put('user:'+u.id,u);return json({user:profile(u)});
  }
  if(path==='/api/auth/logout'&&request.method==='POST'){const token=(request.headers.get('cookie')||'').match(/af_session=([a-f0-9-]+)/)?.[1];if(token)await this.store.delete('session:'+await digest(token));return json({ok:true},200,{'set-cookie':'af_session=; HttpOnly; SameSite=Strict; Path=/; Max-Age=0'})}
  if(path==='/api/unlock'&&request.method==='POST'){const animal=ANIMALS[body.animal];if(!animal)throw Error('동물을 찾지 못했어요.');if(u.unlocked.includes(body.animal))return json({user:profile(u)});if(u.coins<animal.cost)throw Error('코인이 부족해요. 경기에 참여하거나 체험 상점을 이용해주세요.');u.coins-=animal.cost;u.unlocked.push(body.animal);await this.store.put('user:'+u.id,u);await this.event(u,'animal_unlock',{animal:body.animal});return json({user:profile(u)})}
  if(path==='/api/demo/start'&&request.method==='POST'){if(!['ad','payment'].includes(body.kind))throw Error('잘못된 체험이에요.');if(Date.now()-(u.lastDemo||0)<15000)throw Error('체험 보상은 15초 후 다시 받을 수 있어요.');const receipt=random();await this.store.put('demo:'+receipt,{uid:u.id,kind:body.kind,at:Date.now(),claimed:false});return json({receipt,seconds:body.kind==='ad'?5:0,amount:body.kind==='ad'?50:300})}
  if(path==='/api/demo/complete'&&request.method==='POST'){const key='demo:'+String(body.receipt),r=await this.store.get(key);if(!r||r.uid!==u.id||r.claimed||Date.now()-r.at>600000)throw Error('이미 받았거나 만료된 보상이에요.');if(r.kind==='ad'&&Date.now()-r.at<5000)throw Error('광고 체험이 아직 끝나지 않았어요.');if(Date.now()-(u.lastDemo||0)<15000)throw Error('체험 보상은 잠시 후 다시 받을 수 있어요.');const amount=r.kind==='ad'?50:300;r.claimed=true;u.coins+=amount;u.lastDemo=Date.now();await this.store.put(key,r);await this.store.put('user:'+u.id,u);await this.event(u,'demo_'+r.kind,{amount});return json({user:profile(u),amount})}
  if(path==='/api/events'&&request.method==='POST'){if(!['load','animal_select','match_start','ad_open','payment_open'].includes(body.type))throw Error('지원하지 않는 이벤트예요.');if(Date.now()-(u.lastEvent||0)<500)return json({ok:true});u.lastEvent=Date.now();await this.store.put('user:'+u.id,u);await this.event(u,body.type,{value:String(body.value??'').slice(0,80)});return json({ok:true})}
  if(path==='/api/events'&&request.method==='GET')return json({events:await this.store.get('events:'+u.id)||[]});
  return json({error:'찾을 수 없는 요청이에요.'},404);
 }
}
