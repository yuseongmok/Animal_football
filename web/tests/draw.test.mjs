import test from 'node:test';
import assert from 'node:assert/strict';
import {AccountService} from '../server/accounts.mjs';
import {ANIMALS} from '../shared/game.mjs';
import {uniformIndex,DRAW_COST} from '../shared/draw.mjs';
function setup(){const data=new Map();const s=new AccountService({get:async k=>structuredClone(data.get(k)),put:async(k,v)=>data.set(k,structuredClone(v)),delete:async k=>data.delete(k)});return {data,s};}
async function call(s,path,body,cookie){const r=await s.handle(new Request('https://test/api'+path,{method:body?'POST':'GET',headers:{cookie:cookie||''},...(body?{body:JSON.stringify(body)}:{})}));return {status:r.status,body:await r.json(),cookie:r.headers.get('set-cookie')?.split(';')[0]};}
const register=s=>call(s,'/auth/register',{username:'drawuser',password:'password123'});
const draw=(s,c,id=crypto.randomUUID())=>call(s,'/draw',{requestId:id},c);
const ack=(s,c,d)=>call(s,'/draw/ack',{requestId:d.id},c);
test('new player starts empty; free draw grants exactly one server-chosen animal and survives login',async()=>{
 const {s}=setup(),a=await register(s);assert.deepEqual(a.body.user.unlocked,[]);
 assert.equal((await draw(s)).status,401);assert.equal((await call(s,'/draw',{},a.cookie)).status,400);
 const d=await draw(s,a.cookie);assert.equal(d.status,200);assert.equal(d.body.draw.cost,0);assert.equal(d.body.draw.poolSize,13);assert.equal(d.body.user.coins,150);assert.deepEqual(d.body.user.unlocked,[d.body.draw.animal]);
 const login=await call(s,'/auth/login',{username:'drawuser',password:'password123'});assert.deepEqual(login.body.user.pendingDraw,d.body.draw);
 await ack(s,a.cookie,d.body.draw);assert.equal((await call(s,'/me',null,a.cookie)).body.user.pendingDraw,null);
 assert.equal((await draw(s,a.cookie)).status,400);assert.equal((await call(s,'/unlock',{animal:'goat'},a.cookie)).status,410);
});
test('concurrent requests, retries after acknowledgement and crash recovery never debit twice',async()=>{
 const {s,data}=setup(),a=await register(s),id=crypto.randomUUID();const pair=await Promise.all([draw(s,a.cookie,id),draw(s,a.cookie)]);assert.deepEqual(pair[0].body.draw,pair[1].body.draw);await ack(s,a.cookie,pair[0].body.draw);
 let u=data.get('user:'+a.body.user.id);u.coins=1000;data.set('user:'+u.id,u);
 const paid=await draw(s,a.cookie);assert.equal(paid.body.user.coins,700);assert.equal(paid.body.draw.cost,DRAW_COST);
 const retry=await draw(s,a.cookie);assert.deepEqual(retry.body.draw,paid.body.draw);await ack(s,a.cookie,paid.body.draw);
 const replay=await draw(s,a.cookie,paid.body.draw.id);assert.equal(replay.body.user.coins,700);assert.equal(replay.body.user.unlocked.length,2);
});
test('all animals can be drawn exactly once; full collection refuses without spending',async()=>{
 const {s,data}=setup(),a=await register(s);let u=data.get('user:'+a.body.user.id);u.coins=10000;data.set('user:'+u.id,u);const results=[];
 for(let i=0;i<13;i++){const r=await draw(s,a.cookie);assert.equal(r.status,200);assert.equal(r.body.draw.poolSize,13-i);results.push(r.body.draw.animal);await ack(s,a.cookie,r.body.draw);}
 assert.deepEqual([...results].sort(),Object.keys(ANIMALS).sort());assert.equal((await draw(s,a.cookie)).status,400);assert.equal((await call(s,'/me',null,a.cookie)).body.user.coins,6400);
});
test('existing ownership is preserved; last remaining animal is guaranteed; client cannot choose or set price',async()=>{
 const {s,data}=setup(),a=await register(s);let u=data.get('user:'+a.body.user.id);u.unlocked=Object.keys(ANIMALS).filter(x=>x!=='rudolph');u.coins=500;data.set('user:'+u.id,u);
 const d=await call(s,'/draw',{requestId:crypto.randomUUID(),animal:'goat',cost:0},a.cookie);assert.equal(d.body.draw.animal,'rudolph');assert.equal(d.body.draw.poolSize,1);assert.equal(d.body.user.coins,200);assert.equal(d.body.user.unlocked.length,13);
});
test('rejection sampling gives each pool slot equal weight and rejects biased tail',()=>{
 for(let count=1;count<=13;count++){const weights=Array(count).fill(0);for(let i=0;i<count*100;i++)weights[uniformIndex(count,()=>i)]++;assert.deepEqual(weights,Array(count).fill(100));}
 let calls=0;assert.equal(uniformIndex(13,()=>calls++===0?4294967295:12),12);assert.equal(calls,2);
});
test('authentication still hides credentials, rejects wrong passwords and revokes session on logout',async()=>{const {s}=setup(),a=await register(s);assert.ok(!('hash' in a.body.user));assert.ok(!('salt' in a.body.user));assert.equal((await call(s,'/auth/login',{username:'drawuser',password:'wrongpass'})).status,401);await call(s,'/auth/logout',{},a.cookie);assert.equal((await call(s,'/me',null,a.cookie)).body.user,null);assert.equal((await draw(s,a.cookie)).status,401);});
