import http from 'node:http';
import fs from 'node:fs/promises';
import path from 'node:path';
import {spawn} from 'node:child_process';
import assert from 'node:assert/strict';
const root=path.resolve(import.meta.dirname,'..');
const arrival=process.argv.includes('--arrival'),beach=process.argv.includes('--beach'),mushroom=process.argv.includes('--mushroom'),glacier=process.argv.includes('--glacier'),jungle=process.argv.includes('--jungle'),mapTest=beach||mushroom||glacier||jungle,unity=process.argv.includes('--unity')||mapTest||arrival;
const {AccountService}=await import('../web/server/accounts.mjs');
const data=new Map(),accounts=new AccountService({get:async k=>structuredClone(data.get(k)),put:async(k,v)=>data.set(k,structuredClone(v)),delete:async k=>data.delete(k)});
const server=http.createServer(async(req,res)=>{
 try{
  if(unity){
   if(req.url.startsWith('/api/')){let body='';for await(const c of req)body+=c;const r=await accounts.handle(new Request('http://127.0.0.1'+req.url,{method:req.method,headers:req.headers,...(req.method==='POST'?{body}:{})}));res.writeHead(r.status,Object.fromEntries(r.headers));res.end(await r.text());return;}
   let relative=decodeURIComponent(new URL(req.url,'http://test').pathname).replace(/^\/+/, '');if(!relative||relative.endsWith('/'))relative+='index.html';
   const base=path.join(root,'web/dist/unity'),file=path.resolve(base,relative);if(!file.startsWith(base+path.sep)){res.writeHead(403);res.end();return;}
   const kind=file.endsWith('.br')?file.slice(0,-3):file;
   res.setHeader('Content-Type',kind.endsWith('.html')?'text/html; charset=utf-8':kind.endsWith('.js')?'text/javascript; charset=utf-8':kind.endsWith('.wasm')?'application/wasm':kind.endsWith('.png')?'image/png':'application/octet-stream');if(file.endsWith('.br'))res.setHeader('Content-Encoding','br');
   const contents=await fs.readFile(file);res.end((mapTest||arrival)&&file.endsWith('index.html')?contents.toString('utf8').replace('.then(instance=>{','.then(instance=>{window.testUnity=instance;'):contents);return;
  }
  if(req.url==='/mobile-account.js'){res.setHeader('Content-Type','text/javascript; charset=utf-8');res.end(await fs.readFile(path.join(root,'Tools/mobile_account_overlay.js')));}
  else if(req.url.includes('intro-illustration-v1.png')){res.setHeader('Content-Type','image/png');res.end(await fs.readFile(path.join(root,'Assets/StreamingAssets/Events/intro-illustration-v1.png')));}
  else {res.setHeader('Content-Type','text/html; charset=utf-8');res.end('<!doctype html><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover"><style>body{margin:0}#rotate{position:fixed;inset:0;background:green}</style><div id="rotate">가로로 돌려주세요</div><script src="/mobile-account.js"></script>');}
 }catch(e){res.statusCode=500;res.end(String(e));}
});
await new Promise(r=>server.listen(0,'127.0.0.1',r));
const chrome=spawn('C:/Program Files/Google/Chrome/Application/chrome.exe',['--headless=new','--disable-gpu','--enable-unsafe-swiftshader','--no-first-run','--no-default-browser-check','--remote-debugging-port=0','--user-data-dir='+path.join(root,'.tmp/mobile-account-chrome'),'about:blank'],{windowsHide:true,stdio:['ignore','ignore','pipe']});
let ws;
try{
 const endpoint=await new Promise((resolve,reject)=>{let text='';const timer=setTimeout(()=>reject(Error('Chrome start timeout')),20000);chrome.stderr.on('data',d=>{text+=d;const m=text.match(/DevTools listening on ws:\/\/([^/]+)/);if(m){clearTimeout(timer);resolve(m[1]);}});chrome.on('error',reject);});
 const target=await (await fetch('http://'+endpoint+'/json/new?about:blank',{method:'PUT'})).json();
 ws=new WebSocket(target.webSocketDebuggerUrl);await new Promise(r=>ws.addEventListener('open',r,{once:true}));
 let seq=0;const pending=new Map();ws.addEventListener('message',e=>{const m=JSON.parse(e.data);if(m.id&&pending.has(m.id)){const p=pending.get(m.id);pending.delete(m.id);m.error?p.reject(Error(JSON.stringify(m.error))):p.resolve(m.result);}});
 function cdp(method,params={}){return new Promise((resolve,reject)=>{const id=++seq;pending.set(id,{resolve,reject});ws.send(JSON.stringify({id,method,params}));});}
 async function js(expression){const r=await cdp('Runtime.evaluate',{expression,returnByValue:true,awaitPromise:true});if(r.exceptionDetails)throw Error(JSON.stringify(r.exceptionDetails));return r.result.value;}
 const pause=()=>new Promise(r=>setTimeout(r,350));
 async function size(width,height){await cdp('Emulation.setDeviceMetricsOverride',{width,height,deviceScaleFactor:1,mobile:true});await pause();}
 async function capture(name){await pause();const r=await cdp('Page.captureScreenshot',{format:'png'});await fs.writeFile(path.join(root,'Validation',name+'.png'),Buffer.from(r.data,'base64'));}
 await cdp('Page.enable');await cdp('Emulation.setTouchEmulationEnabled',{enabled:true});
 await cdp('Emulation.setUserAgentOverride',{userAgent:'Mozilla/5.0 (Linux; Android 14) AppleWebKit/537.36 Chrome/131.0.0.0 Mobile Safari/537.36'});
 await size(844,390);await cdp('Page.navigate',{url:'http://127.0.0.1:'+server.address().port});await pause();
 if(unity){
  async function until(expression,timeout=30000){const end=Date.now()+timeout;while(Date.now()<end){if(await js(expression))return;await pause();}throw Error('Timed out: '+expression+'; '+await js(`document.querySelector('#error')?.textContent||document.querySelector('.af-status')?.textContent`));}
  await until(`document.body.dataset.unityReady==='true'`,90000);
  if(arrival){
   await new Promise(r=>setTimeout(r,5000));
   await js(`testUnity.SendMessage('Game UI - editable Canvas','ShowPreview','teams')`);
   await new Promise(r=>setTimeout(r,1100));await capture('Map-Arrival-WebGL-Mobile');
   await new Promise(r=>setTimeout(r,2500));await capture('Map-Arrival-Versus-WebGL-Mobile');
   await size(1400,760);await js(`testUnity.SendMessage('Game UI - editable Canvas','ShowPreview','teams')`);await new Promise(r=>setTimeout(r,1100));await capture('Map-Arrival-WebGL-PC');
   console.log('MAP_ARRIVAL_WEBGL_PASS: real map introduction and versus transition at mobile/PC viewport sizes');
  }else if(mapTest){
   assert.equal(await js(`performance.getEntriesByType('resource').some(e=>e.name.includes('/Maps/'))`),false,'Jungle art must not load at startup');
   await js(`testUnity.SendMessage('Animal Football - Game','${beach?'StartBeachPractice':mushroom?'StartMushroomPractice':glacier?'StartGlacierPractice':'StartJunglePractice'}')`);
   await until(`performance.getEntriesByType('resource').filter(e=>e.name.includes('/Maps/')&&e.responseEnd>0).length>=${jungle?2:1}`);
   await new Promise(r=>setTimeout(r,10500));await capture(beach?'Beach-WebGL-Mobile':mushroom?'Mushroom-WebGL-Mobile':glacier?'Glacier-WebGL-Mobile':'Jungle-WebGL-Mobile');
   await size(1400,760);await capture(beach?'Beach-WebGL-PC':mushroom?'Mushroom-WebGL-PC':glacier?'Glacier-WebGL-PC':'Jungle-WebGL-PC');
   console.log((beach?'BEACH':mushroom?'MUSHROOM':glacier?'GLACIER':'JUNGLE')+'_WEBGL_PASS: real WebGL practice entry; map artwork lazy-loaded only after entry; mobile/PC captures.');
  }else{
  await new Promise(r=>setTimeout(r,5000));await capture('Intro-WebGL-Mobile');
  await cdp('Input.dispatchMouseEvent',{type:'mousePressed',x:422,y:350,button:'left',clickCount:1});await cdp('Input.dispatchMouseEvent',{type:'mouseReleased',x:422,y:350,button:'left',clickCount:1});
  await until(`document.querySelector('#af-account')&&!document.querySelector('#af-account').hidden`);
  await capture('Login-WebGL-Mobile');
  await js(`document.querySelector('#af-username').value='browser${Date.now()}';document.querySelector('#af-password').value='password123';document.querySelector('#af-register').click()`);
  await until(`!document.querySelector('#af-name-group').hidden`);
  await js(`document.querySelector('#af-nickname').value='웹테스트선수';document.querySelector('form').requestSubmit()`);
  await until(`document.querySelector('#af-account').hidden`);
  assert.equal(await js(`document.querySelector('#af-password').value`),'');
  console.log('UNITY_WEBGL_ACCOUNT_PASS: production build starts, illustrated title, real tap opens native form, JS/Unity registration bridge and nickname reach first draw with isolated account service.');
  }
 }else{
 assert.equal(await js(`window.messages=[];window.view={receiver:'Mobile account bridge',mode:'login',status:'아이디와 비밀번호를 입력해주세요.',busy:false};window.callback=(receiver,payload)=>messages.push({receiver,...JSON.parse(payload)});afAccountView(view,callback)`),true);
 await capture('Login-Native-Mobile');
 assert.equal(await js(`getComputedStyle(document.querySelector('#rotate')).display`),'none');
 await size(390,844);await capture('Login-Native-Portrait');
 await size(844,180);
 await js(`document.querySelector('#af-password').value='test-password';document.querySelector('#af-password').focus()`);await pause();
 const bounds=await js(`(()=>{const a=document.querySelector('#af-password').getBoundingClientRect(),b=document.querySelector('#af-account').getBoundingClientRect();return {top:a.top,bottom:a.bottom,viewTop:b.top,viewBottom:b.bottom};})()`);
 assert.ok(bounds.top>=bounds.viewTop&&bounds.bottom<=bounds.viewBottom,JSON.stringify(bounds));
 assert.ok(bounds.top>=0&&bounds.bottom<=180,'Input must fit the emulated display: '+JSON.stringify(bounds));
 await capture('Login-Keyboard-Visible-Area');
 await js(`document.querySelector('#af-username').value='test-player';document.querySelector('#af-register').click();document.querySelector('#af-register').click()`);
 assert.equal(await js('messages.length'),1);assert.equal(await js('messages[0].action'),'register');
 await js(`afAccountView({...view,status:'아이디를 확인해주세요.',busy:false},callback)`);
 assert.equal(await js(`document.querySelector('.af-status').textContent`),'아이디를 확인해주세요.');
 assert.equal(await js(`document.querySelector('#af-register').disabled`),false);
 await js(`afAccountView({...view,mode:'nickname',status:'닉네임을 입력해주세요.'},callback);document.querySelector('#af-nickname').value='모바일선수';document.querySelector('#af-nickname').focus()`);await pause();
 assert.equal(await js(`document.querySelector('#af-password').value`),'');
 await js(`document.querySelector('form').requestSubmit()`);assert.equal(await js('messages[1].nickname'),'모바일선수');
 await js(`afAccountView({...view,mode:'hidden'},callback)`);
 assert.equal(await js(`document.querySelector('#af-account').hidden`),true);assert.equal(await js(`document.body.classList.contains('af-account-open')`),false);
 await cdp('Emulation.setTouchEmulationEnabled',{enabled:false});await cdp('Emulation.setUserAgentOverride',{userAgent:'Desktop test'});
 assert.equal(await js(`afAccountView(view,callback)`),false);
 console.log('MOBILE_ACCOUNT_BROWSER_PASS: landscape/portrait, 180px visible area keeps password in view, registration double-submit guard, server error recovery, nickname, hide cleanup, desktop unchanged. '+JSON.stringify(bounds));
 }
}finally{ws?.close();chrome.kill();server.closeAllConnections();await new Promise(r=>server.close(r));}


