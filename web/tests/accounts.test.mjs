import test from 'node:test';
import assert from 'node:assert/strict';
import {AccountService} from '../server/accounts.mjs';
const make=()=>{const data=new Map();return new AccountService({get:async k=>structuredClone(data.get(k)),put:async(k,v)=>data.set(k,structuredClone(v)),delete:async k=>data.delete(k)})};
async function call(s,path,body,cookie){const r=await s.handle(new Request('http://localhost/api'+path,{method:body?'POST':'GET',headers:{...(cookie?{cookie}:{}),...(body?{'content-type':'application/json'}:{})},...(body?{body:JSON.stringify(body)}:{})}));return{status:r.status,body:await r.json(),cookie:r.headers.get('set-cookie')?.split(';')[0]}}
test('match rewards are idempotent and duplicate payment receipt cannot mint coins',async()=>{const s=make(),r=await call(s,'/auth/register',{username:'tester2',password:'password123'});await Promise.all([s.reward(r.body.user.id,'same-match',true),s.reward(r.body.user.id,'same-match',true)]);assert.equal((await call(s,'/me',undefined,r.cookie)).body.user.coins,230);const d=await call(s,'/demo/start',{kind:'payment'},r.cookie);const results=await Promise.all([call(s,'/demo/complete',{receipt:d.body.receipt},r.cookie),call(s,'/demo/complete',{receipt:d.body.receipt},r.cookie)]);assert.deepEqual(results.map(r=>r.status),[200,400]);assert.equal((await call(s,'/me',undefined,r.cookie)).body.user.coins,530)});
test('ad cannot be claimed before timer or by another account',async()=>{const s=make(),a=await call(s,'/auth/register',{username:'aduser1',password:'password123'}),b=await call(s,'/auth/register',{username:'aduser2',password:'password123'}),d=await call(s,'/demo/start',{kind:'ad'},a.cookie);assert.equal((await call(s,'/demo/complete',{receipt:d.body.receipt},a.cookie)).status,400);assert.equal((await call(s,'/demo/complete',{receipt:d.body.receipt},b.cookie)).status,400)});







