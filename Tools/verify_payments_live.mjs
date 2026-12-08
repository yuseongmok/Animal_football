import fs from 'node:fs/promises';
import assert from 'node:assert/strict';
import {FirebasePurchases} from '../web/server/firebase-purchases.mjs';
const origin='https://animal-football-arena.ragon--ower.workers.dev';
let cookie='';
async function api(path,body){const r=await fetch(origin+'/api'+path,{method:body?'POST':'GET',headers:{cookie,'content-type':'application/json'},...(body?{body:JSON.stringify(body)}:{})});const data=await r.json();assert.ok(r.ok,data.error||String(r.status));const c=r.headers.get('set-cookie');if(c)cookie=c.split(';')[0];return data;}
const username='paycheck'+Date.now().toString(36),password=crypto.randomUUID();
const registered=await api('/auth/register',{username,password});await api('/profile/nickname',{name:'결제검증'});
const catalog=await api('/payments/catalog');assert.equal(catalog.paymentReady,true);assert.equal(catalog.products.length,7);
const orders=[];
async function buy(productId,testMode='Normal',id=crypto.randomUUID()){const r=await api('/payments/buy',{productId,requestId:id,testMode});orders.push(r.order);return r;}
const coins=await buy('coin_300');assert.equal(coins.order.state,'Success');assert.equal(coins.user.coins,450);
const again=await api('/payments/buy',{productId:'coin_300',requestId:coins.order.id,testMode:'Normal'});assert.equal(again.user.coins,450);
const pack=await buy('club_supporter');assert.equal(pack.order.state,'Success');assert.equal(pack.user.supporter,true);
assert.equal((await api('/payments/buy',{productId:'club_supporter',requestId:crypto.randomUUID(),testMode:'Normal'})).order.state,'AlreadyOwned');
for(const state of ['Cancelled','Failed']){const r=await buy('coin_300',state);assert.equal(r.order.state,state);assert.equal(r.user.coins,450)}
const pending=await buy('coin_300','Pending');assert.equal(pending.order.state,'Pending');assert.equal(pending.user.coins,450);
await new Promise(r=>setTimeout(r,5500));const status=await api('/payments/status');assert.equal(status.user.coins,750);assert.equal(status.orders.find(o=>o.id===pending.order.id).state,'Success');
const first=await api('/draw',{requestId:crypto.randomUUID()});await api('/draw/ack',{requestId:first.draw.id});const paid=await api('/draw',{requestId:crypto.randomUUID()});assert.equal(paid.draw.cost,300);assert.equal(paid.user.coins,450);await api('/draw/ack',{requestId:paid.draw.id});
await api('/auth/logout',{});const restored=await api('/auth/login',{username,password});assert.equal(restored.user.supporter,true);assert.equal(restored.user.coins,450);
const firebase=new FirebasePurchases({FIREBASE_DATABASE_URL:'https://wild-kick-default-rtdb.firebaseio.com',FIREBASE_SERVICE_ACCOUNT:await fs.readFile(process.argv[2],'utf8')});
const response=await fetch(firebase.env.FIREBASE_DATABASE_URL+'/purchases/'+registered.user.id+'.json',{headers:{Authorization:'Bearer '+await firebase.accessToken()}});assert.ok(response.ok);const receipts=await response.json();assert.equal(Object.keys(receipts).length,5);assert.equal(receipts[coins.order.id].state,'Success');assert.equal(receipts[pack.order.id].state,'Success');assert.equal(receipts[pending.order.id].state,'Success');
const report={verifiedAt:new Date().toISOString(),origin,accountId:registered.user.id,username,checks:['coin300','duplicate replay','supporter once','cancelled','failed','pending completion','draw spending','login restore','Firebase authenticated readback'],receipts};
await fs.writeFile(new URL('../Validation/Payment-live.json',import.meta.url),JSON.stringify(report,null,2));console.log(JSON.stringify({passed:report.checks,accountId:report.accountId,receiptCount:5}));
