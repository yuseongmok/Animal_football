// Isolated localhost UI fixture. Never imported by the production worker.
import http from 'node:http';
import {AccountService} from '../server/accounts.mjs';
const db=new Map();const store={get:async k=>structuredClone(db.get(k)),put:async(k,v)=>db.set(k,structuredClone(v))};
const s=new AccountService(store,{}, {configured:true,record:async()=>{}});
http.createServer(async(req,res)=>{let raw='';for await(const c of req)raw+=c;const r=await s.handle(new Request('http://127.0.0.1:8793'+req.url,{method:req.method,headers:req.headers,...(req.method==='POST'?{body:raw}:{})}));
 // Prevent first-player onboarding from covering the payment UI in screenshots.
 let text=await r.text();if(r.headers.get('content-type')?.includes('json')){const data=JSON.parse(text);if(data.user){const u=db.get('user:'+data.user.id);u.unlocked=['goat'];u.nicknameSet=true;data.user.unlocked=['goat'];data.user.nicknameSet=true;}text=JSON.stringify(data)}
 res.writeHead(r.status,Object.fromEntries(r.headers));res.end(text);
}).listen(8793,'127.0.0.1',()=>console.log('Payment UI fixture 8793 (Firebase mocked)'));
