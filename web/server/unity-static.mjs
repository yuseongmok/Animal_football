import fs from 'node:fs/promises';
import path from 'node:path';
import {brotliDecompress,gzip} from 'node:zlib';
import {promisify} from 'node:util';
const decode=promisify(brotliDecompress),encode=promisify(gzip),cache=new Map();
const types={'.html':'text/html; charset=utf-8','.js':'application/javascript','.wasm':'application/wasm','.data':'application/octet-stream','.css':'text/css','.png':'image/png','.ico':'image/x-icon','.json':'application/json'};
export async function unityResponse(base,pathname,acceptEncoding=''){
 let rel;try{rel=decodeURIComponent(pathname.slice('/unity/'.length)||'index.html')}catch{return{status:400,headers:{},body:'Bad path'}}
 const file=path.resolve(base,rel),root=path.resolve(base)+path.sep;
 if(!file.startsWith(root))return{status:403,headers:{},body:'Forbidden'};
 let stat;try{stat=await fs.stat(file);if(!stat.isFile())throw Error()}catch{return{status:404,headers:{},body:'Unity build file not found'}}
 const compressed=file.endsWith('.br'),extension=path.extname(compressed?file.slice(0,-3):file);
 const headers={'Content-Type':types[extension]||'application/octet-stream','Cache-Control':/[/\\]Build[/\\]/.test(file)?'public, max-age=31536000, immutable':'no-cache','Vary':'Accept-Encoding','X-Content-Type-Options':'nosniff'};
 let body;
 if(compressed){
  if(/\bbr\b/.test(acceptEncoding)){body=await fs.readFile(file);headers['Content-Encoding']='br'}
  else{
   // LAN HTTP browsers may not advertise Brotli. Cache a gzip alternative once per build file.
   const key=file+':'+stat.mtimeMs+':'+stat.size;
   if(!cache.has(key)){if(cache.size>=12)cache.clear();cache.set(key,encode(await decode(await fs.readFile(file)),{level:6}))}
   const zipped=await cache.get(key);
   if(/\bgzip\b/.test(acceptEncoding)){body=zipped;headers['Content-Encoding']='gzip'}else body=await decode(await fs.readFile(file));
  }
 }else body=await fs.readFile(file);
 headers['Content-Length']=body.length;
 return{status:200,headers,body};
}
