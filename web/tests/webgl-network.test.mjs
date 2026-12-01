import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import vm from 'node:vm';
test('WebGL measures pong before Unity consumption, tracks state gaps, isolates replaced sockets',()=>{
 let now=1000,nextId=0;const timers=new Map(),events=[],sockets=[],library={};
 class Socket {static OPEN=1;constructor(){this.readyState=1;this.bufferedAmount=0;this.sent=[];sockets.push(this)}send(s){this.sent.push(JSON.parse(s))}close(){this.readyState=3;this.onclose?.()}}
 const context={LibraryManager:{library},mergeInto:Object.assign,Module:{},UTF8ToString:s=>s,WebSocket:Socket,performance:{now:()=>now},window:{},
  setInterval:f=>{const id=++nextId;timers.set(id,f);return id},clearInterval:id=>timers.delete(id),SendMessage:(name,method,raw)=>events.push(JSON.parse(raw))};
 vm.runInNewContext(fs.readFileSync(new URL('../../Assets/AnimalFootball/Plugins/WebGL/AnimalFootball.jslib',import.meta.url),'utf8'),context);
 library.AF_Connect('wss://test','Arena');timers.values().next().value();
 now+=90;sockets[0].onmessage({data:JSON.stringify({type:'pong',at:1000})});
 now+=400;assert.equal(library.AF_NetworkMetric(0),90);assert.equal(events.length,0);
 sockets[0].onmessage({data:'{"type":"state","tickGapMs":33}'});now+=34;
 sockets[0].onmessage({data:'{"type":"state","tickGapMs":34}'});
 assert.equal(library.AF_NetworkMetric(2),34);now+=100;assert.equal(library.AF_NetworkMetric(1),.1);
 const old=sockets[0];library.AF_Close();library.AF_Connect('wss://test2','Arena');
 const count=events.length;old.onmessage({data:'{"type":"state"}'});old.onerror();old.onclose();assert.equal(events.length,count);
 assert.equal(timers.size,1);library.AF_Close();assert.equal(timers.size,0);
});
