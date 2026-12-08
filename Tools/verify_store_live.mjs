import fs from 'node:fs/promises';
import assert from 'node:assert/strict';
import {FirebasePurchases} from '../web/server/firebase-purchases.mjs';
const origin='https://animal-football-arena.ragon--ower.workers.dev';let cookie='';
async function api(path,body,expected=200){const r=await fetch(origin+'/api'+path,{method:body?'POST':'GET',headers:{cookie,'content-type':'application/json'},...(body?{body:JSON.stringify(body)}:{})});const data=await r.json();assert.equal(r.status,expected,data.error);const c=r.headers.get('set-cookie');if(c)cookie=c.split(';')[0];return data;}
const username='store'+Date.now().toString(36),password=crypto.randomUUID();const registered=await api('/auth/register',{username,password});await api('/profile/nickname',{name:'매점테스트'});
assert.equal((await api('/payments/catalog')).products.length,7);const orders=[];
async function buy(productId){const r=await api('/payments/buy',{productId,requestId:crypto.randomUUID(),testMode:'Normal'});assert.equal(r.order.state,'Success');orders.push(r.order);return r;}
let total=150;for(const n of [120,300,600,1000]){total+=n;assert.equal((await buy('coin_'+n)).user.coins,total);}
const starter=await buy('starter_pack');total+=300;assert.equal(starter.user.coins,total);assert.equal(starter.user.tickets,1);assert.equal(starter.user.starterOwned,true);
const replay=await api('/payments/buy',{productId:'starter_pack',requestId:starter.order.id,testMode:'Normal'});assert.equal(replay.user.coins,total);assert.equal(replay.user.tickets,1);
assert.equal((await api('/payments/buy',{productId:'starter_pack',requestId:crypto.randomUUID(),testMode:'Normal'})).order.state,'AlreadyOwned');
assert.equal((await buy('club_supporter')).user.supporter,true);assert.equal((await buy('nickname_ticket')).user.nicknameTickets,1);
const requestId=crypto.randomUUID();await api('/profile/rename',{name:'!',requestId},400);assert.equal((await api('/me')).user.nicknameTickets,1);
const renamed=await api('/profile/rename',{name:'새구단원',requestId});assert.equal(renamed.user.nicknameTickets,0);assert.equal(renamed.user.name,'새구단원');assert.equal((await api('/profile/rename',{name:'새구단원',requestId})).user.nicknameTickets,0);
await api('/auth/logout',{});const restored=await api('/auth/login',{username,password});assert.equal(restored.user.coins,total);assert.equal(restored.user.tickets,1);assert.equal(restored.user.name,'새구단원');assert.equal(restored.user.starterOwned,true);
const firebase=new FirebasePurchases({FIREBASE_DATABASE_URL:'https://wild-kick-default-rtdb.firebaseio.com',FIREBASE_SERVICE_ACCOUNT:await fs.readFile(process.argv[2],'utf8')});const response=await fetch(firebase.env.FIREBASE_DATABASE_URL+'/purchases/'+registered.user.id+'.json',{headers:{Authorization:'Bearer '+await firebase.accessToken()}});assert.ok(response.ok);const receipts=await response.json();assert.equal(Object.keys(receipts).length,7);assert.equal(receipts[starter.order.id].tickets,1);assert.equal(receipts[orders.at(-1).id].nicknameTickets,1);for(const r of Object.values(receipts))assert.equal(r.state,'Success');
const checks=['seven products','four coin amounts','starter two rewards','starter replay and once-only','supporter independent','rename validation and once-only consumption','login restore','Firebase seven receipts'];await fs.writeFile(new URL('../Validation/Store-live.json',import.meta.url),JSON.stringify({verifiedAt:new Date().toISOString(),origin,accountId:registered.user.id,checks,receipts},null,2));console.log(JSON.stringify({checks,receiptCount:7}));
