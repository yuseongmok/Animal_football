export const PRODUCTS=[
 {id:'coin_120',title:'코인 120개',price:'600원',coins:120,consumable:true,description:'조금 더 모으면 새로운 선수와 만나요'},
 {id:'coin_600',title:'코인 600개',price:'2,200원',coins:600,consumable:true,description:'동물 뽑기 2회분'},
 {id:'coin_1000',title:'코인 1,000개',price:'3,300원',coins:1000,consumable:true,description:'동물 뽑기 3회 + 여유 코인 100개'},
 {id:'starter_pack',title:'스타트 팩',price:'1,800원',coins:300,tickets:1,consumable:false,description:'코인 300개 + 동물 뽑기권 1장'},
 {id:'nickname_ticket',title:'닉네임 변경권',price:'600원',coins:0,nicknameTickets:1,consumable:true,description:'프로필에서 원하는 이름으로 변경해요'},
 {id:'coin_300',title:'코인 300개',price:'1,200원',coins:300,consumable:true,description:'동물 뽑기 1회에 사용할 수 있어요'},
 {id:'club_supporter',title:'구단 서포터 팩',price:'3,300원',coins:0,consumable:false,description:'금색 로비 이름표 · 구단 서포터 배지'}
];
export class Payments {
 constructor(store,firebase){this.store=store;this.firebase=firebase}
 async save(u){await this.store.put('user:'+u.id,u)}
 async enqueue(uid){const ids=await this.store.get('payment-queue')||[];if(!ids.includes(uid)){ids.push(uid);await this.store.put('payment-queue',ids)}}
 async settle(u){
  let budget=2;
  for(const o of u.payments||[]){
   if(o.state!=='Pending'||o.readyAt>Date.now())continue;
   if(budget--<=0)return;try{await this.firebase.record(u.id,o)}catch(e){console.warn('PAYMENT_SYNC_PENDING',this.firebase.stage,e.name);return}
   // Grant and receipt are a single atomic user record; retries cannot mint twice.
   o.state='Success';o.completedAt=Date.now();o.synced=false;
   u.coins+=o.coins;u.tickets=(u.tickets||0)+(o.tickets||0);u.nicknameTickets=(u.nicknameTickets||0)+(o.nicknameTickets||0);if(o.productId==='club_supporter')u.supporter=true;if(o.productId==='starter_pack')u.starterOwned=true;
   await this.save(u);
  }
  for(const o of u.payments||[]){if(o.synced||o.state==='Pending')continue;
   if(budget--<=0)return;try{await this.firebase.record(u.id,o);o.synced=true;await this.save(u)}catch{return /* persistent outbox, retried by alarm */}
  }
 }
 async retry(){
  const ids=await this.store.get('payment-queue')||[],keep=ids.slice(5);
  for(const uid of ids.slice(0,5)){const u=await this.store.get('user:'+uid);if(!u)continue;await this.settle(u);if((u.payments||[]).some(o=>!o.synced))keep.push(uid)}
  await this.store.put('payment-queue',keep);return keep.length;
 }
 async route(u,path,body){
  if(path==='/api/payments/catalog'){await this.settle(u);return {products:PRODUCTS,paymentReady:!!this.firebase?.configured,orders:u.payments||[]}}
  if(path==='/api/payments/status'){await this.settle(u);return {orders:u.payments||[],paymentReady:!!this.firebase?.configured}}
  if(path!=='/api/payments/buy')throw Error('지원하지 않는 결제 요청이에요.');
  if(!/^[a-zA-Z0-9_-]{16,80}$/.test(body.requestId||''))throw Error('거래 번호를 확인해주세요.');
  const product=PRODUCTS.find(p=>p.id===body.productId);if(!product)throw Error('없는 상품이에요.');
  u.payments??=[];const previous=u.payments.find(o=>o.id===body.requestId);
  if(previous){if(previous.productId!==product.id)throw Error('거래 상품이 달라요.');await this.settle(u);return {order:previous}}
  if(!product.consumable&&(product.id==='club_supporter'?u.supporter:u.starterOwned))return {order:{productId:product.id,state:'AlreadyOwned'}};
  if(u.payments.some(o=>o.state==='Pending'))throw Error('대기 중인 결제를 먼저 확인해주세요.');
  if(!['Normal','Cancelled','Failed','Pending'].includes(body.testMode))throw Error('결제 테스트 상태를 확인해주세요.');
  if(u.payments.length>=500)throw Error('모의 결제 체험 한도에 도달했어요.');
  const o={id:body.requestId,productId:product.id,coins:product.coins,tickets:product.tickets||0,nicknameTickets:product.nicknameTickets||0,createdAt:Date.now(),readyAt:Date.now()+(body.testMode==='Pending'?5000:0),state:body.testMode==='Cancelled'?'Cancelled':body.testMode==='Failed'?'Failed':'Pending',synced:false};
  // Queue first: a crash can leave a harmless stale queue entry, never an unqueued grant.
  await this.enqueue(u.id);u.payments.push(o);await this.save(u);await this.settle(u);return {order:o};
 }
}
