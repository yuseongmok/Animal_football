(()=>{
const root=document.querySelector('#try-match'),canvas=root.querySelector('canvas'),c=canvas.getContext('2d'),button=root.querySelector('.demo-action'),reset=root.querySelector('.demo-reset'),title=root.querySelector('#demo-title'),copy=root.querySelector('#demo-copy');
const art={};let step=0,frame=0,token=0,loaded=false;let g;
const reduced=()=>matchMedia('(prefers-reduced-motion: reduce)').matches||document.body.classList.contains('paused');
function label(t,x,y,size=24,color='#fff9e9'){c.fillStyle=color;c.font=`bold ${size}px 'Malgun Gothic',sans-serif`;c.textAlign='center';c.fillText(t,x,y)}
function circle(x,y,r,color){c.fillStyle=color;c.beginPath();c.arc(x,y,r,0,7);c.fill()}
function sprite(key,x,y,angle=0){c.fillStyle='#25492355';c.beginPath();c.ellipse(x,y+30,34,11,0,0,7);c.fill();c.save();c.translate(x,y);c.rotate(angle);c.drawImage(art[key],-49,-66,98,98);c.restore()}
function draw(){if(!loaded)return;c.clearRect(0,0,1400,760);c.drawImage(art.pitch,0,0,1400,760);
for(const [x,col]of [[65,'#68ffd0'],[1335,'#ff8c79']]){c.fillStyle=col;c.globalAlpha=.65;c.fillRect(x-20,280,40,200);c.globalAlpha=1;c.drawImage(art.goal,x-28,280,56,200)}
label('내 골대',130,265,22,'#113e32');label('상대 골대',1250,265,22,'#6c2423');c.fillStyle='#173e31e8';c.fillRect(540,14,320,55);label(`YOU  ${g.score} : 0  RIVAL`,700,49,25);
for(const [x,y,col]of [[g.x,g.y,'#68ffd0'],[g.rx,g.ry,'#ff8c79']]){c.strokeStyle=col;c.lineWidth=3;c.beginPath();c.ellipse(x,y+29,37,12,0,0,7);c.stroke()}
if(g.charge>0){c.strokeStyle=g.charge>=1?'#ffe64c':'#70efff';c.lineWidth=6;c.beginPath();c.ellipse(g.x,g.y+30,46,17,0,-Math.PI/2,-Math.PI/2+Math.PI*2*g.charge);c.stroke();c.fillStyle='#ffe64c44';c.beginPath();c.moveTo(g.x,g.y);c.arc(g.x,g.y,92,-.55,.55);c.closePath();c.fill();if(g.charge>=1)label('CHARGED!',g.x,g.y-90,23,'#fff08a')}
sprite('goat',g.x,g.y,g.head);sprite('penguin',g.rx,g.ry,g.roll);label('나 · YOU',g.x,g.y-78,21,'#154739');label('상대',g.rx,g.ry-78,21,'#6c2423');
c.save();c.translate(g.bx,g.by);c.rotate(g.spin);c.drawImage(art.ball,-30,-30,60,60);c.restore();
if(g.hit){c.strokeStyle='#fff5a6';c.lineWidth=5;for(let i=0;i<10;i++){let a=i*Math.PI/5;c.beginPath();c.moveTo(g.hx+Math.cos(a)*25,g.hy+Math.sin(a)*25);c.lineTo(g.hx+Math.cos(a)*(25+g.hit*45),g.hy+Math.sin(a)*(25+g.hit*45));c.stroke()}}
// Familiar in-game controls, shown only as part of the guided scene.
c.globalAlpha=.5;circle(160,610,70,'#f8ffe2');circle(160+(g.moving?22:0),610,32,'#fff');c.globalAlpha=1;
for(const [x,y,r,col,t]of [[1120,550,43,'#ffd43c','궁극기'],[1240,585,43,'#00b5a8','스킬'],[1085,665,43,'#2878ee','대쉬'],[1220,685,55,'#ff6753','박치기']]){circle(x,y,r+4,'#243d33');circle(x,y,r,col);label(t,x,y+8,20)}
if(g.caption){c.fillStyle='#173e31a0';c.fillRect(420,95,560,55);label(g.caption,700,132,26)}
if(g.overlay){c.fillStyle='#173e3155';c.fillRect(0,0,1400,760);label(g.overlay,700,330,g.overlay==='GOAL!'?100:85,'#ffe454')}
if(g.confetti)for(let i=0;i<32;i++){c.fillStyle=['#ffe65b','#fff9e9','#72ffd1'][i%3];let a=i*2.4;c.fillRect(1310-Math.abs(Math.cos(a))*g.confetti*340,380+Math.sin(a)*g.confetti*230,10,18)}
}
function msg(t,d){title.textContent=t;copy.textContent=d;root.querySelectorAll('.demo-steps span').forEach((e,i)=>e.setAttribute('aria-current',i===Math.min(step,3)?'step':'false'))}
function ready(){token++;cancelAnimationFrame(frame);step=0;g={x:530,y:380,rx:870,ry:380,bx:700,by:380,score:0,charge:0,head:0,roll:0,spin:0,hit:0,overlay:'',caption:'',confetti:0,moving:false};button.disabled=!loaded;button.textContent=loaded?'① 킥오프 보기':'경기장 준비 중…';msg('경기장에 입장했어.','각자의 골대를 지키며 상대 골문에 공을 넣는 경기야.');draw()}
function animate(ms,fn){const id=token;return new Promise(resolve=>{if(reduced()){fn(1);draw();resolve(id===token);return}let start;function tick(t){if(id!==token){resolve(false);return}start??=t;const p=Math.min(1,(t-start)/ms);fn(p);draw();if(p<1)frame=requestAnimationFrame(tick);else resolve(true)}frame=requestAnimationFrame(tick)})}
const lerp=(a,b,t)=>a+(b-a)*t;
async function run(){if(button.disabled)return;button.disabled=true;const id=token;let ok;
if(step===0){msg('3, 2, 1… 킥오프!','중앙의 공을 두고 카운트다운 뒤 경기가 시작돼.');ok=await animate(2500,p=>{g.overlay=p<.3?'3':p<.6?'2':p<.9?'1':'시작!'});if(!ok)return;g.overlay='';step=1;button.textContent='② 공 쪽으로 이동하기';msg('킥오프 완료','다음 버튼으로 공을 향해 이동하는 과정을 봐.');}
else if(step===1){msg('공 가까이 이동해.','조이스틱이나 방향키로 이동해. 공이 자동으로 발에 붙는 방식은 아니야.');ok=await animate(1200,p=>{g.x=lerp(530,622,p*p);g.moving=true;g.head=Math.sin(p*24)*.035;g.rx=lerp(870,734,p);g.ry=lerp(380,318,p)});if(!ok)return;g.head=0;g.moving=false;step=2;button.textContent='③ 들이받기 사용하기';}
else if(step===2){msg('들이받기로 공격 기회를 만들어.','염소가 짧게 돌진해 상대를 밀쳐내고, 맞은 상대는 잠시 굴러가.');ok=await animate(450,p=>{g.x=lerp(622,706,p);g.y=lerp(380,318,p);g.head=.16;});if(!ok)return;ok=await animate(850,p=>{g.rx=lerp(734,970,p);g.ry=lerp(318,205,p);g.roll=reduced()?0:p*Math.PI*4;g.hit=1-p;g.hx=750;g.hy=318});if(!ok)return;g.roll=0;g.head=0;g.hit=0;g.caption='공 옆으로 이동';ok=await animate(650,p=>{g.x=lerp(706,638,p);g.y=lerp(318,380,p)});if(!ok)return;g.caption='';step=3;button.textContent='④ 박치기 차징 · 슛 보기';msg('골문이 열렸어.','이번에는 공 앞에서 박치기를 모았다가 놓는 과정을 봐.');}
else if(step===3){msg('박치기를 모았다가, 놓아!', '캐릭터 아래 차징 표시가 차오르고, 제자리 박치기로 공을 앞으로 보내.');ok=await animate(1300,p=>{g.charge=Math.min(1,p*1.3);g.head=-.14*g.charge;g.caption=g.charge>=1?'차징 완료 · 놓으면 박치기':'박치기 버튼을 누르고 차징'});if(!ok)return;g.charge=0;g.caption='';ok=await animate(220,p=>{g.head=Math.sin(p*Math.PI)*.3;g.hit=1-p;g.hx=700;g.hy=380});if(!ok)return;g.head=0;g.hit=0;ok=await animate(800,p=>{g.bx=lerp(700,1340,p);g.spin=p*9});if(!ok)return;g.score=1;msg('GOAL! 다시 중앙에서 만나요.','득점하면 골대에 폭죽이 터지고, 중앙 재배치와 카운트다운 뒤 다시 시작해.');ok=await animate(1100,p=>{g.overlay='GOAL!';g.confetti=p});if(!ok)return;g.overlay='';g.confetti=0;g.x=530;g.y=380;g.rx=870;g.ry=380;g.bx=700;g.by=380;ok=await animate(2200,p=>{g.overlay=p<.3?'3':p<.6?'2':p<.9?'1':'시작!'});if(!ok)return;g.overlay='';step=4;button.textContent='한 판의 흐름 다시 보기';}
else{ready();return}if(id!==token)return;button.disabled=false;draw();}
button.addEventListener('click',run);reset.addEventListener('click',ready);
Promise.all(['pitch','goat','penguin','ball','goal'].map(k=>new Promise((resolve,reject)=>{const im=new Image();im.onload=()=>{art[k]=im;resolve()};im.onerror=reject;im.src='images/demo-'+k+'.webp'}))).then(()=>{loaded=true;ready()}).catch(()=>{title.textContent='경기장 이미지를 불러오지 못했어.';copy.textContent='페이지를 새로고침하거나 아래 바로 플레이로 접속해 줘.';button.textContent='이미지 로딩 실패'});ready();
})();
