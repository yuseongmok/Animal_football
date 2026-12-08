import http from 'node:http';
import fs from 'node:fs/promises';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {WebSocketServer} from 'ws';
import {AccountService,json} from './accounts.mjs';
import {Room,MODES} from './room.mjs';
import {MatchQueue} from './matchmaker.mjs';
import {ANIMALS} from '../shared/game.mjs';
import {unityResponse} from './unity-static.mjs';
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),dbPath=process.env.AF_DATA_FILE||path.join(root,'.local/accounts.json');
await fs.mkdir(path.dirname(dbPath),{recursive:true});let db={};try{db=JSON.parse(await fs.readFile(dbPath,'utf8'))}catch(e){if(e.code!=='ENOENT')throw e}
let writes=Promise.resolve();const save=()=>{const data=JSON.stringify(db);writes=writes.then(async()=>{await fs.writeFile(dbPath+'.tmp',data);await fs.rename(dbPath+'.tmp',dbPath)});return writes};
const store={get:async k=>db[k]?structuredClone(db[k]):undefined,put:async(k,v)=>{db[k]=structuredClone(v);await save()},delete:async k=>{delete db[k];await save()}};
const accounts=new AccountService(store,process.env),rooms=new Map();
const matcher=new MatchQueue(async(mode,members)=>{const code=crypto.randomUUID().slice(0,6).toUpperCase();const release=()=>matcher.release(code);const room=new Room(code,(...args)=>accounts.reward(...args),()=>{rooms.delete(code);void release()},mode);room.reserved=members;room.onFinished=release;rooms.set(code,room);return code});
const matchTimer=setInterval(()=>matcher.sweep(),5000);
const MIME={'.html':'text/html; charset=utf-8','.css':'text/css','.mjs':'text/javascript','.js':'text/javascript','.svg':'image/svg+xml','.json':'application/json','.webmanifest':'application/manifest+json'};
const server=http.createServer(async(req,res)=>{try{const origin=`http://${req.headers.host}`,url=new URL(req.url,origin);if(req.headers.origin&&req.headers.origin!==origin){res.writeHead(403);res.end();return}
 if(url.pathname.startsWith('/api/')){let chunks=[],size=0;for await(const chunk of req){size+=chunk.length;if(size>8192){res.writeHead(413);res.end();return}chunks.push(chunk)}const request=new Request(url,{method:req.method,headers:req.headers,...(req.method==='POST'?{body:Buffer.concat(chunks)}:{})});let result;
 if(url.pathname==='/api/room'&&req.method==='POST'){const u=await accounts.user(request);if(!u)result=json({error:'로그인이 필요해요.'},401);else{const body=await request.json().catch(()=>({})),mode=body.mode||'duel';if(!MODES.includes(mode)){res.writeHead(400);res.end(JSON.stringify({error:'지원하지 않는 모드예요.'}));return}const code=crypto.randomUUID().slice(0,6).toUpperCase();rooms.set(code,new Room(code,(...args)=>accounts.reward(...args),()=>rooms.delete(code),mode));result=json({code,mode})}}
 else result=await accounts.handle(request);res.writeHead(result.status,Object.fromEntries(result.headers));res.end(Buffer.from(await result.arrayBuffer()));return}
 const unityRoot=path.resolve(root,'../Builds/UnityWeb');
 if(url.pathname==='/'||url.pathname==='/unity'){try{await fs.access(path.join(unityRoot,'index.html'));res.writeHead(302,{location:'/unity/'});res.end();return}catch{}}
 if(url.pathname.startsWith('/unity/')){const result=await unityResponse(unityRoot,url.pathname,req.headers['accept-encoding']||'');res.writeHead(result.status,result.headers);res.end(req.method==='HEAD'?undefined:result.body);return}
 const rel=url.pathname==='/'?'index.html':decodeURIComponent(url.pathname).slice(1);const base=rel.startsWith('shared/')?root:path.join(root,'public');const file=path.resolve(base,rel);if(!file.startsWith(base+path.sep)){res.writeHead(403);res.end();return}let data;try{data=await fs.readFile(file)}catch{res.writeHead(404);res.end('Not found');return}res.writeHead(200,{'content-type':MIME[path.extname(file)]||'application/octet-stream','cache-control':'no-cache','x-content-type-options':'nosniff','referrer-policy':'same-origin'});res.end(data);
 }catch(e){console.error(e.message);res.writeHead(500);res.end('Server error')}});
const wss=new WebSocketServer({noServer:true,maxPayload:1024});
server.on('upgrade',async(req,socket,head)=>{try{
 const url=new URL(req.url,`http://${req.headers.host}`);if(req.headers.origin&&req.headers.origin!==url.origin){socket.end('HTTP/1.1 403 Forbidden\r\n\r\n');return}
 const u=await accounts.user(new Request(url,{headers:req.headers})),animal=url.searchParams.get('animal');
 if(!u||!ANIMALS[animal]||!u.unlocked.includes(animal)){socket.end('HTTP/1.1 403 Forbidden\r\n\r\n');return}
 if(url.pathname==='/ws/match'){wss.handleUpgrade(req,socket,head,ws=>{if(matcher.join(ws,u,animal)){ws.on('message',raw=>matcher.message(u.id,ws,raw));ws.on('close',()=>matcher.leave(u.id,ws))}});return}
 const room=rooms.get(url.pathname.split('/')[2]);
 if(!room||(room.reserved&&!room.reserved.some(m=>m.id===u.id&&m.animal===animal))){socket.end('HTTP/1.1 403 Forbidden\r\n\r\n');return}
 wss.handleUpgrade(req,socket,head,ws=>{if(room.join(ws,u,animal)){ws.on('message',raw=>room.message(u.id,raw));ws.on('close',()=>room.leave(u.id,ws))}})
}catch{socket.destroy()}});
const port=Number(process.env.PORT||8787);server.listen(port,'0.0.0.0',()=>console.log(`Animal Football: http://localhost:${port}`));
function stop(){clearInterval(matchTimer);for(const room of rooms.values())room.close();wss.close();server.close();process.exit()}
process.on('SIGINT',stop);process.on('SIGTERM',stop);
