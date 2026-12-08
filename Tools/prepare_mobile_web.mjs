import fs from 'node:fs/promises';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
const root=process.argv[2]?path.resolve(process.argv[2]):path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..','Builds','UnityWeb');
const files=await fs.readdir(path.join(root,'Build'));
const generatedHtml=await fs.readFile(path.join(root,'index.html'),'utf8');
const pick=suffix=>{const matches=files.filter(f=>f.endsWith(suffix)&&generatedHtml.includes(f));if(matches.length!==1)throw Error('Expected one current build reference: '+suffix);return 'Build/'+matches[0]};
const config={dataUrl:pick('.data.br'),frameworkUrl:pick('.framework.js.br'),codeUrl:pick('.wasm.br'),streamingAssetsUrl:'StreamingAssets',companyName:'Wild Kick',productName:'Wild Kick - Animal Football',productVersion:'1.0'};
const loader=pick('.loader.js');
await fs.copyFile(new URL('./mobile_account_overlay.js',import.meta.url),path.join(root,'mobile-account.js'));
await fs.writeFile(path.join(root,'index.html'),`<!doctype html>
<html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover"><meta name="theme-color" content="#174f45"><title>와일드 킥 · 모바일 테스트</title>
<style>*{box-sizing:border-box}html,body{margin:0;width:100%;height:100%;overflow:hidden;background:#102c29;color:#fff9df;font-family:system-ui,sans-serif}#stage{position:fixed;inset:0;padding:env(safe-area-inset-top) env(safe-area-inset-right) env(safe-area-inset-bottom) env(safe-area-inset-left)}canvas{width:100%;height:100%;display:block;touch-action:none}#loading,#rotate{position:fixed;inset:0;display:flex;align-items:center;justify-content:center;flex-direction:column;background:#174f45;gap:14px;text-align:center;padding:24px}h1{font-size:clamp(32px,6vw,64px);margin:0;color:#ffd028}p{margin:0;line-height:1.6}progress{width:min(360px,80vw);height:18px;accent-color:#ffd028}button{padding:12px 22px;border:2px solid #302823;border-radius:12px;background:#ffd028;color:#302823;font-weight:bold}#rotate{display:none;background:#174f45f5;z-index:3}#debug{display:none;position:fixed;bottom:4px;left:4px;background:#000c;padding:6px;pointer-events:none;font-size:12px;z-index:5}#error{max-width:700px;color:#ffe5a8;white-space:pre-wrap}@media(orientation:portrait){#rotate{display:flex}}</style></head>
<body><div id="stage"><canvas id="game" tabindex="0" aria-label="와일드 킥 게임"></canvas></div>
<section id="loading"><h1>와일드 킥</h1><p>선수들이 경기장을 준비하고 있어요</p><progress id="progress" max="1" value="0"></progress><p id="message">처음 접속할 때는 조금 더 걸릴 수 있어요.</p><p id="error"></p><button id="retry" hidden>다시 시도</button></section>
<section id="rotate"><h1>가로로 돌려주세요</h1><p>넓은 경기장에서 함께 뛰어요!</p><button id="fullscreen">전체 화면으로 보기</button></section><output id="debug"></output>
<script src="mobile-account.js?v=1"></script><script>
const start=performance.now(),canvas=document.getElementById('game'),loading=document.getElementById('loading'),debug=document.getElementById('debug');
// Warm the illustration cache without blocking the engine or competing with its first download.
let introPreview;
function warmIntro(progress){if(progress>.8&&!introPreview){introPreview=new Image();introPreview.fetchPriority='low';introPreview.src='StreamingAssets/Events/intro-illustration-v1.png'}}
const config=${JSON.stringify(config)};
config.devicePixelRatio=Math.min(window.devicePixelRatio||1,1.5);
config.showBanner=(message,type)=>{if(type==='error')fail(message);else console.warn(message)};
function fail(message){loading.style.display='flex';document.getElementById('message').textContent='게임을 불러오지 못했어요.';document.getElementById('error').textContent=String(message);document.getElementById('retry').hidden=false}
document.getElementById('retry').onclick=()=>location.reload();
document.getElementById('fullscreen').onclick=async()=>{try{await document.documentElement.requestFullscreen();await screen.orientation?.lock?.('landscape')}catch{}};
const script=document.createElement('script');script.src=${JSON.stringify(loader)};script.onerror=()=>fail('연결을 확인하고 다시 시도해주세요.');
script.onload=()=>createUnityInstance(canvas,config,progress=>{warmIntro(progress);document.getElementById('progress').value=progress;document.getElementById('message').textContent=progress>.9?'경기장을 여는 중…':Math.round(progress*100)+'%'}).then(instance=>{
 const seconds=((performance.now()-start)/1000).toFixed(2);loading.style.display='none';canvas.focus();
 document.body.dataset.readySeconds=seconds;document.body.dataset.unityReady='true';
 if(new URLSearchParams(location.search).has('debug')){
  debug.style.display='block';debug.style.whiteSpace='pre-line';
  let frames=0,fps=0,stamp=performance.now(),lastFrame=stamp,maxFrame=0,framePeak=0,longTask=0;
  function measure(now){frames++;maxFrame=Math.max(maxFrame,now-lastFrame);lastFrame=now;if(now-stamp>=1000){fps=Math.round(frames*1000/(now-stamp));framePeak=Math.round(maxFrame);frames=0;maxFrame=0;stamp=now}requestAnimationFrame(measure)}requestAnimationFrame(measure);
  try{new PerformanceObserver(list=>{for(const e of list.getEntries())longTask=Math.max(longTask,Math.round(e.duration))}).observe({type:'longtask',buffered:false})}catch{}
  setInterval(()=>{const n=window.afNetworkDiagnostics?.();debug.textContent='브라우저 갱신 '+fps+'회/s · 프레임 최대 '+framePeak+'ms · 긴 작업 최대 '+longTask+'ms'+(n?'\\n핑 '+n.rtt+'ms (최근 '+n.lastRtt+' / 최대 '+n.peakRtt+') · 수신 간격 '+n.stateGap+'ms (최대 '+n.peakStateGap+')\\n서버 틱 '+n.serverTickGap+'ms · 수신 대기 '+n.stateAge+'ms · 송신 대기 '+n.sendQueue+'B · '+n.kibPerSecond+' KiB/s':' · 엔진 준비 '+seconds+'초')},500);
 }
}).catch(fail);document.body.appendChild(script);
</script></body></html>`);
const report=[];for(const name of files){const stat=await fs.stat(path.join(root,'Build',name));report.push({name,bytes:stat.size})}
await fs.writeFile(path.join(root,'build-size.json'),JSON.stringify({generatedAt:new Date().toISOString(),files:report,totalBytes:report.reduce((s,f)=>s+f.bytes,0)},null,2));
console.log(JSON.stringify(report,null,2));
