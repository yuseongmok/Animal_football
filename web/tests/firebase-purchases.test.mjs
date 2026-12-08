import test from 'node:test';
import assert from 'node:assert/strict';
import {FirebasePurchases} from '../server/firebase-purchases.mjs';
test('unconfigured Firebase fails closed without making a request',async()=>{const f=new FirebasePurchases({},()=>{throw Error('must not fetch')});assert.equal(f.configured,false);await assert.rejects(f.record('user',{}),/not configured/)});
test('server service account signs OAuth assertion and writes idempotent per-account receipt with cached token',async()=>{
 const pair=await crypto.subtle.generateKey({name:'RSASSA-PKCS1-v1_5',modulusLength:2048,publicExponent:new Uint8Array([1,0,1]),hash:'SHA-256'},true,['sign','verify']);
 const pem='-----BEGIN PRIVATE KEY-----\n'+Buffer.from(await crypto.subtle.exportKey('pkcs8',pair.privateKey)).toString('base64')+'\n-----END PRIVATE KEY-----';
 const calls=[];const f=new FirebasePurchases({FIREBASE_DATABASE_URL:'https://example-default-rtdb.firebaseio.com',FIREBASE_SERVICE_ACCOUNT:JSON.stringify({client_email:'test@example.iam.gserviceaccount.com',private_key:pem})},async(url,options)=>{calls.push({url:String(url),options});if(String(url).includes('oauth2.googleapis.com')){
  const assertion=options.body.get('assertion'),[header,payload,signature]=assertion.split('.');assert.ok(await crypto.subtle.verify('RSASSA-PKCS1-v1_5',pair.publicKey,Buffer.from(signature,'base64url'),new TextEncoder().encode(header+'.'+payload)));return Response.json({access_token:'test-token',expires_in:3600});
 }assert.equal(options.headers.Authorization,'Bearer test-token');assert.ok(!String(url).includes('test-token'));return Response.json({ok:true})});
 const order={id:'transaction1',productId:'coin_300',state:'Pending',createdAt:123,coins:300};await f.record('user1',order);await f.record('user1',{...order,state:'Success'});
 assert.equal(calls.length,3);assert.equal(calls[1].url,calls[2].url);assert.equal(calls[2].url,'https://example-default-rtdb.firebaseio.com/purchases/user1/transaction1.json');assert.equal(JSON.parse(calls[2].options.body).state,'Success');
});
