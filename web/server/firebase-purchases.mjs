// Server-only credentials. The Unity client never receives Firebase credentials.
const encode=s=>btoa(typeof s==='string'?s:String.fromCharCode(...new Uint8Array(s))).replace(/=/g,'').replace(/\+/g,'-').replace(/\//g,'_');
export class FirebasePurchases {
 constructor(env={},transport=fetch){this.env=env;this.fetch=(...args)=>transport(...args);this.cached=null;this.stage='configuration'}
 get configured(){return !!(this.env.FIREBASE_DATABASE_URL&&this.env.FIREBASE_SERVICE_ACCOUNT)}
 async accessToken(){
  if(this.cached?.until>Date.now()+60000)return this.cached.token;
  this.stage='configuration';const account=JSON.parse(this.env.FIREBASE_SERVICE_ACCOUNT),now=Math.floor(Date.now()/1000);
  const header=encode(JSON.stringify({alg:'RS256',typ:'JWT'}));
  const payload=encode(JSON.stringify({iss:account.client_email,scope:'https://www.googleapis.com/auth/firebase.database https://www.googleapis.com/auth/userinfo.email',aud:'https://oauth2.googleapis.com/token',iat:now,exp:now+3600}));
  const pem=account.private_key.replace(/-----[^-]+-----|\s/g,'');
  this.stage='signature';const key=await crypto.subtle.importKey('pkcs8',Uint8Array.from(atob(pem),c=>c.charCodeAt(0)),{name:'RSASSA-PKCS1-v1_5',hash:'SHA-256'},false,['sign']);
  const input=header+'.'+payload,signature=await crypto.subtle.sign('RSASSA-PKCS1-v1_5',key,new TextEncoder().encode(input));
  this.stage='oauth';const r=await this.fetch('https://oauth2.googleapis.com/token',{method:'POST',body:new URLSearchParams({grant_type:'urn:ietf:params:oauth:grant-type:jwt-bearer',assertion:input+'.'+encode(signature)}),signal:AbortSignal.timeout(3000)});
  if(!r.ok)throw Error('Firebase authentication failed');const data=await r.json();
  if(!data.access_token)throw Error('Firebase token missing');this.cached={token:data.access_token,until:Date.now()+data.expires_in*1000};return this.cached.token;
 }
 async record(uid,order){
  if(!this.configured)throw Error('Firebase is not configured');
  const url=new URL(this.env.FIREBASE_DATABASE_URL);
  if(url.protocol!=='https:'||!/(\.firebaseio\.com|\.firebasedatabase\.app)$/.test(url.hostname))throw Error('Invalid Firebase database URL');
  url.pathname='/purchases/'+encodeURIComponent(uid)+'/'+encodeURIComponent(order.id)+'.json';
  const token=await this.accessToken();
  this.stage='database';const r=await this.fetch(url,{method:'PUT',headers:{Authorization:'Bearer '+token,'content-type':'application/json'},body:JSON.stringify({product:order.productId,transactionId:order.id,time:order.createdAt,mode:'simulation',state:order.state,coins:order.coins,tickets:order.tickets||0,nicknameTickets:order.nicknameTickets||0,entitlement:['club_supporter','starter_pack'].includes(order.productId)?order.productId:null}),signal:AbortSignal.timeout(3000)});
  if(!r.ok){if(r.status===401)this.cached=null;throw Error('Firebase purchase write failed')}
 }
}
