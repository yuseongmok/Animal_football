(() => {
  'use strict';
  let root, form, view, send, mode='hidden', pending=false, lastViewportHeight=0;
  const mobile=()=>matchMedia('(pointer: coarse)').matches || /Android|iPhone|iPad/i.test(navigator.userAgent);
  function build(){
    const style=document.createElement('style');
    style.textContent=`
    body.af-account-open #rotate{display:none!important}
    #af-account{box-sizing:border-box;position:fixed;z-index:20;left:0;top:0;width:100%;height:100%;overflow:auto;overscroll-behavior:contain;touch-action:pan-y;color:#18352e;background:linear-gradient(#123e3866,#123e38bb),url('StreamingAssets/Events/intro-illustration-v1.png') center/cover;font-family:system-ui,sans-serif;padding:16px max(16px,env(safe-area-inset-right)) max(16px,env(safe-area-inset-bottom)) max(16px,env(safe-area-inset-left));-webkit-overflow-scrolling:touch}
    #af-account[hidden]{display:none}#af-account *{box-sizing:border-box}
    #af-account .af-wrap{min-height:100%;display:flex;align-items:center;justify-content:center;gap:24px;max-width:1000px;margin:auto}
    #af-account .af-brand{flex:1;min-width:0;text-align:center;color:#fffbe5;text-shadow:0 3px 0 #174f45}
    #af-account .af-brand strong{display:block;font-size:clamp(32px,6vw,56px);font-weight:950;letter-spacing:-2px;color:#ffda3c}
    #af-account .af-brand p{font-size:15px;margin:10px 0}
    #af-account form{width:min(100%,430px);flex-shrink:0;background:#fff9e5;border:3px solid #314d3d;border-radius:24px;box-shadow:0 7px 0 #143d3e66,0 16px 50px #0a2e3866;padding:22px;position:relative}
    #af-account .af-eyebrow{color:#0d8574;font-size:11px;font-weight:900;letter-spacing:2px;margin:0 0 5px}
    #af-account h2{font-size:26px;letter-spacing:-1px;line-height:1.2;margin:0 0 8px;font-weight:900}
    #af-account .af-hint{font-size:13px;line-height:1.5;color:#52695d;margin:0 0 14px}
    #af-account label{display:block;font-size:12px;font-weight:800;margin:10px 0 5px}
    #af-account input{display:block;width:100%;min-height:46px;padding:10px 13px;border:2px solid #c6d7c6;border-radius:12px;background:white;color:#18352e;font:500 17px system-ui;outline:none;scroll-margin:14px;touch-action:manipulation}
    #af-account input:focus{border-color:#0fae95;box-shadow:0 0 0 3px #10b89b25}
    #af-account .af-actions{display:flex;gap:10px;margin-top:16px}
    #af-account button{cursor:pointer;min-height:46px;border-radius:13px;border:2px solid #31503d;font-size:15px;padding:10px 16px;font-weight:850;touch-action:manipulation}
    #af-account .af-primary{flex:1;background:#ffce28;box-shadow:0 3px 0 #c88e16}
    #af-account .af-secondary{background:#e4f4e8;box-shadow:0 3px 0 #b4cfc0}
    #af-account button:active{transform:translateY(2px);box-shadow:none}#af-account button:disabled{opacity:.65}
    #af-account .af-status{font-size:12px;color:#52695d;line-height:1.4;min-height:17px;margin:12px 0 0;white-space:pre-line;overflow-wrap:anywhere}
    #af-account .af-back{background:transparent;border:0;min-height:32px;padding:6px 0;margin-top:7px;font-size:12px;color:#52695d;box-shadow:none}
    #af-account [hidden]{display:none!important}
    #af-account.af-short form{padding:12px 18px}#af-account.af-short .af-hint{margin-bottom:8px}#af-account.af-short label{margin-top:6px}#af-account.af-short .af-actions{margin-top:12px}#af-account.af-short .af-back{min-height:24px;padding:3px 0;margin-top:4px}
    #af-account.af-compact .af-brand{display:none}#af-account.af-compact .af-wrap{align-items:flex-start}#af-account.af-compact form{padding:12px 18px;border-radius:16px}#af-account.af-compact .af-hint,#af-account.af-compact .af-eyebrow{display:none}#af-account.af-compact h2{font-size:19px;margin-bottom:6px}
    @media(max-width:620px){#af-account .af-wrap{flex-direction:column;gap:14px}#af-account .af-brand{flex:0}#af-account .af-brand p{display:none}#af-account form{padding:20px}#af-account .af-brand strong{font-size:32px}}
    @media(prefers-reduced-motion:no-preference){#af-account form{animation:af-welcome .25s ease-out}@keyframes af-welcome{from{opacity:0;transform:translateY(12px)}to{opacity:1;transform:translateY(0)}}}`;
    document.head.append(style);
    root=document.createElement('section');root.id='af-account';root.hidden=true;root.setAttribute('aria-label','선수 로그인');
    root.innerHTML=`<div class="af-wrap"><div class="af-brand"><strong>와일드 킥</strong><p>작은 발로, 큰 한 방!</p></div><form aria-labelledby="af-heading"><p class="af-eyebrow">ANIMAL FOOTBALL CLUB</p><h2 id="af-heading">반가워요, 선수님!</h2><p class="af-hint">나만의 동물 선수와 함께 킥오프!</p><div id="af-credentials"><label for="af-username">아이디</label><input id="af-username" name="username" autocomplete="username" autocapitalize="none" spellcheck="false" enterkeyhint="next" placeholder="아이디 입력" maxlength="80"><label for="af-password">비밀번호</label><input id="af-password" name="password" type="password" autocomplete="current-password" enterkeyhint="go" placeholder="비밀번호 입력" maxlength="256"></div><div id="af-name-group" hidden><label for="af-nickname">선수 닉네임</label><input id="af-nickname" name="nickname" autocomplete="nickname" enterkeyhint="done" placeholder="닉네임 · 2~10자" maxlength="10"></div><div class="af-actions"><button class="af-primary" type="submit" id="af-login">로그인</button><button class="af-secondary" type="button" id="af-register">회원가입</button></div><p class="af-status" role="status" aria-live="polite"></p><button class="af-back" type="button">‹ 타이틀로 돌아가기</button></form></div>`;
    document.body.append(root);form=root.querySelector('form');
    form.addEventListener('submit',e=>{e.preventDefault();submit(mode==='nickname'?'nickname':'login');});
    root.querySelector('#af-register').onclick=()=>submit('register');
    root.querySelector('.af-back').onclick=()=>{if(!pending)send(view.receiver,JSON.stringify({action:'back'}));};
    root.querySelector('#af-username').addEventListener('keydown',e=>{if(e.key==='Enter'&&!e.isComposing){e.preventDefault();root.querySelector('#af-password').focus();}});
    root.addEventListener('focusin',()=>{requestAnimationFrame(layout);setTimeout(layout,280);});
    window.visualViewport?.addEventListener('resize',layout);window.visualViewport?.addEventListener('scroll',layout);
    window.addEventListener('resize',layout);window.addEventListener('orientationchange',()=>setTimeout(layout,200));
  }
  function layout(){
    if(!root||root.hidden)return;
    const v=window.visualViewport,h=v?.height||innerHeight;
    root.style.top=(v?.offsetTop||0)+'px';root.style.left=(v?.offsetLeft||0)+'px';
    root.style.height=h+'px';root.style.width=(v?.width||innerWidth)+'px';root.classList.toggle('af-compact',h<330);root.classList.toggle('af-short',h<450);
    const focused=document.activeElement;
    if(root.contains(focused)&&focused.tagName==='INPUT'){
      // Scroll only the overlay; scrolling the document can move the Unity canvas.
      const a=focused.getBoundingClientRect(),b=root.getBoundingClientRect();
      if(h<330)root.scrollTop+=a.top-(b.top+Math.max(14,(h-a.height)*.33));
      else if(a.bottom>b.bottom-14)root.scrollTop+=a.bottom-b.bottom+14;
      else if(a.top<b.top+14)root.scrollTop-=b.top+14-a.top;
    }else if(h>lastViewportHeight+80)root.scrollTop=0;
    lastViewportHeight=h;
  }
  function busy(value){pending=value;for(const b of root.querySelectorAll('button'))b.disabled=value;}
  function submit(action){
    if(pending||!view)return;
    const value=id=>root.querySelector(id).value;
    const payload=action==='nickname'?{action,nickname:value('#af-nickname')}:{action,username:value('#af-username'),password:value('#af-password')};
    if(action==='nickname'?!payload.nickname.trim():!payload.username.trim()||!payload.password){root.querySelector('.af-status').textContent=action==='nickname'?'닉네임을 입력해주세요.':'아이디와 비밀번호를 입력해주세요.';return;}
    busy(true);root.querySelector('.af-status').textContent='잠시만 기다려주세요…';
    document.activeElement?.blur();
    send(view.receiver,JSON.stringify(payload));
  }
  window.afAccountView=(state,callback)=>{
    if(!mobile())return false;
    if(!root)build();view=state;send=callback;
    const changed=mode!==state.mode;mode=state.mode;
    if(mode==='hidden'){
      if(root.contains(document.activeElement))document.activeElement.blur();
      root.hidden=true;document.body.classList.remove('af-account-open');root.querySelector('#af-password').value='';busy(false);return false;
    }
    root.hidden=false;document.body.classList.add('af-account-open');
    root.querySelector('#af-credentials').hidden=mode==='nickname';root.querySelector('#af-name-group').hidden=mode!=='nickname';root.querySelector('#af-register').hidden=mode==='nickname';
    root.querySelector('#af-heading').textContent=mode==='nickname'?'나의 선수 이름':'반가워요, 선수님!';
    root.querySelector('#af-login').textContent=mode==='nickname'?'이 이름으로 시작':'로그인';
    root.querySelector('.af-status').textContent=state.status||'';busy(!!state.busy);
    if(changed){root.scrollTop=0;root.querySelector('#af-password').value='';if(mode==='nickname')root.querySelector('#af-nickname').value='';}
    layout();return true;
  };
})();
