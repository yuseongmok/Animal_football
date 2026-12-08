import fs from 'node:fs/promises';
import path from 'node:path';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..');
const source=process.argv[2]?path.resolve(process.argv[2]):path.join(root,'Builds/UnityWeb'),dest=path.join(root,'web/dist');
await fs.access(path.join(source,'index.html'));
await fs.mkdir(dest,{recursive:true});
// Remove only obsolete generated hash files, so old builds are not re-uploaded.
const oldBuild=path.join(dest,'unity/Build');
for(const entry of await fs.readdir(oldBuild,{withFileTypes:true}).catch(error=>{if(error.code==='ENOENT')return [];throw error})){
 if(entry.isFile()&&/^[a-f0-9]{32}\.(?:data(?:\.br)?|wasm(?:\.br)?|framework\.js(?:\.br)?|loader\.js)$/.test(entry.name))await fs.unlink(path.join(oldBuild,entry.name));
}
await fs.cp(source,path.join(dest,'unity'),{recursive:true});
// New URLs prevent clients reusing responses cached before the encoding fix.
const indexPath=path.join(dest,'unity/index.html');
let html=await fs.readFile(indexPath,'utf8');
for(const name of await fs.readdir(oldBuild)){
 if(!html.includes(name)&&/^[a-f0-9]{32}\./.test(name)){await fs.unlink(path.join(oldBuild,name));continue;}
 if(!name.endsWith('.br'))continue;
 const renamed=createHash('sha256').update('cf-manual-br-v1:'+name).digest('hex').slice(0,32)+name.slice(32);
 await fs.rename(path.join(oldBuild,name),path.join(oldBuild,renamed));
 html=html.replaceAll(name,renamed);
}
await fs.writeFile(indexPath,html);

await fs.writeFile(path.join(dest,'index.html'),'<!doctype html><html lang="ko"><meta charset="utf-8"><meta http-equiv="refresh" content="0;url=/unity/"><title>와일드 킥 Unity</title><a href="/unity/">게임 시작</a></html>');
await fs.writeFile(path.join(dest,'_headers'),`/*
  X-Content-Type-Options: nosniff
/unity/Build/*
  Cache-Control: public, max-age=31536000, immutable
/unity/index.html
  Cache-Control: no-cache
/unity/
  Cache-Control: no-cache
`);
let bytes=0;async function count(dir){for(const e of await fs.readdir(dir,{withFileTypes:true})){const p=path.join(dir,e.name);if(e.isDirectory())await count(p);else bytes+=(await fs.stat(p)).size}}await count(source);
console.log(`Unity web player packaged at web/dist/unity (${(bytes/1024/1024).toFixed(2)} MiB on disk).`);
