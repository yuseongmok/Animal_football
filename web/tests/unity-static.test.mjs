import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs/promises';
import os from 'node:os';
import path from 'node:path';
import {brotliCompressSync,gunzipSync} from 'node:zlib';
import {unityResponse} from '../server/unity-static.mjs';
test('Unity files serve correct MIME and Brotli/gzip/identity for LAN browsers',async()=>{
 const root=await fs.mkdtemp(path.join(os.tmpdir(),'wildkick-static-'));
 try{
  await fs.mkdir(path.join(root,'Build'));const original=Buffer.from('wasm fixture data');await fs.writeFile(path.join(root,'Build/test.wasm.br'),brotliCompressSync(original));
  const br=await unityResponse(root,'/unity/Build/test.wasm.br','gzip, br');assert.equal(br.headers['Content-Encoding'],'br');assert.equal(br.headers['Content-Type'],'application/wasm');
  const gz=await unityResponse(root,'/unity/Build/test.wasm.br','gzip');assert.deepEqual(gunzipSync(gz.body),original);assert.equal(gz.headers['Content-Encoding'],'gzip');
  const raw=await unityResponse(root,'/unity/Build/test.wasm.br','');assert.deepEqual(raw.body,original);assert.equal(raw.headers['Content-Encoding'],undefined);
  assert.equal((await unityResponse(root,'/unity/..%2Foutside.txt')).status,403);
  assert.equal((await unityResponse(root,'/unity/missing')).status,404);
 }finally{await fs.rm(root,{recursive:true,force:true})}
});
