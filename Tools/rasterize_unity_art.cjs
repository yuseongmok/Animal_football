const fs=require('fs'),path=require('path');
const sharp=require('C:/Program Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1123-915-0_26.1123.915.0_x64__3k8sg7r9htsxt/dependencies/node/node_modules/sharp');
const root=path.resolve(__dirname,'..'),dest=path.join(root,'Assets/AnimalFootball/Art');
async function main(){
 for(const f of fs.readdirSync(path.join(__dirname,'UnityVectors')).filter(f=>f.endsWith('.svg'))) await sharp(path.join(__dirname,'UnityVectors',f)).png().toFile(path.join(dest,f.replace('.svg','.png')));
 for(const f of fs.readdirSync(path.join(root,'web/public/art')).filter(f=>f.endsWith('.svg'))){await sharp(path.join(root,'web/public/art',f),{density:144}).resize(f.includes('ultimate')?768:256).png().toFile(path.join(dest,f.replace('.svg','.png')))}
 const sphere='<svg xmlns="http://www.w3.org/2000/svg" width="128" height="128" viewBox="0 0 128 128"><defs><radialGradient id="b" cx="35%" cy="25%"><stop stop-color="white"/><stop offset="1" stop-color="#cbd1d2"/></radialGradient><clipPath id="c"><circle cx="64" cy="64" r="56"/></clipPath></defs><circle cx="64" cy="64" r="58" fill="url(#b)" stroke="#202c32" stroke-width="6"/><g clip-path="url(#c)" fill="#26313c" stroke="#26313c" stroke-width="3"><path d="m64 40 24 17-9 29H49L40 57Z"/><path d="M40 57 13 49M49 86 30 110M79 86 98 111M88 57 115 48M64 40V10"/><path d="m45 9 19-12 20 12-20 13ZM0 30l22 10-3 23L0 74ZM111 39l21-9v45l-24-12ZM18 106l19-4 12 23-32 9ZM91 103l21 3 9 28-40-9Z"/></g></svg>';
 await sharp(Buffer.from(sphere)).png().toFile(path.join(dest,'ball.png'));
 const circle='<svg xmlns="http://www.w3.org/2000/svg" width="128" height="128"><circle cx="64" cy="64" r="62" fill="white"/></svg>';
 await sharp(Buffer.from(circle)).png().toFile(path.join(dest,'circle.png'));
 const ring='<svg xmlns="http://www.w3.org/2000/svg" width="128" height="128"><circle cx="64" cy="64" r="58" stroke="white" stroke-width="7" fill="none"/></svg>';
 await sharp(Buffer.from(ring)).png().toFile(path.join(dest,'ring.png'));
 let seed=91;const rnd=()=>{seed=seed*16807%2147483647;return seed/2147483647};let polys='';for(let i=0;i<100;i++){const x=rnd()*1400,y=rnd()*760;polys+=`<path d="M${x} ${y}l${rnd()*330-160} ${rnd()*220} ${rnd()*400-200} ${rnd()*300-150}Z" fill="${i%2?'#cde792':'#2f612c'}" opacity="${rnd()*.10}"/>`}
 const field=`<svg xmlns="http://www.w3.org/2000/svg" width="1400" height="760"><defs><linearGradient id="g" x2="1" y2="1"><stop stop-color="#81ad56"/><stop offset="1" stop-color="#659541"/></linearGradient></defs><path fill="url(#g)" d="M0 0H1400V760H0Z"/>${polys}<g stroke="#e7f2d3" opacity=".8" stroke-width="5" fill="none"><path d="M80 55H1320V705H80ZM700 55V705M80 155H220V605H80M1320 155H1180V605H1320"/><circle cx="700" cy="380" r="125"/><path d="M220 302Q294 380 220 458M1180 302Q1106 380 1180 458M111 55A31 31 0 0 1 80 86M1289 55A31 31 0 0 0 1320 86M80 674A31 31 0 0 1 111 705M1289 705A31 31 0 0 1 1320 674"/></g><g fill="#e7f2d3"><circle cx="180" cy="380" r="6"/><circle cx="1220" cy="380" r="6"/><circle cx="700" cy="380" r="5"/></g></svg>`;
 await sharp(Buffer.from(field)).resize(1400,760).png().toFile(path.join(dest,'pitch.png'));
 let net='';for(let i=-220;i<220;i+=14)net+=`<path d="M${i} 0l220 220M${i} 0l-220 220"/>`;
 await sharp(Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="64" height="220"><path fill="#426d3f" opacity=".4" d="M0 0H64V220H0Z"/><g stroke="#f5ffe9" stroke-width="1.6" opacity=".85">${net}</g><path d="M3 3H61V217H3Z" fill="none" stroke="#f7ffe8" stroke-width="6"/></svg>`)).png().toFile(path.join(dest,'goal.png'));
 fs.copyFileSync(path.join(__dirname,'UnityVectors/manifest.json'),path.join(dest,'rig-manifest.json'));
 console.log('Unity PNG sprites and cut-ins generated.');
}
main().catch(e=>{console.error(e);process.exit(1)});
