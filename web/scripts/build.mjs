import fs from 'node:fs/promises';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {gzipSync} from 'node:zlib';
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),out=path.join(root,'dist');
await fs.mkdir(out,{recursive:true});await fs.cp(path.join(root,'public'),out,{recursive:true});await fs.cp(path.join(root,'shared'),path.join(out,'shared'),{recursive:true});
let raw=0,gzip=0,files=[];async function walk(dir){for(const entry of await fs.readdir(dir,{withFileTypes:true})){const file=path.join(dir,entry.name);if(entry.isDirectory())await walk(file);else{const data=await fs.readFile(file);raw+=data.length;gzip+=gzipSync(data).length;files.push({file:path.relative(out,file),bytes:data.length,gzip:gzipSync(data).length})}}}await walk(out);const report={raw,gzip,files};await fs.writeFile(path.join(root,'bundle-report.json'),JSON.stringify(report,null,2));if(gzip>300000)throw Error('Compressed assets exceed 300 KB budget');console.log(`Build ready: ${files.length} files, ${(raw/1024).toFixed(1)} KB raw, ${(gzip/1024).toFixed(1)} KB gzip (entire asset collection)`);
