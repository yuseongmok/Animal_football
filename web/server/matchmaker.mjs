export class MatchQueue {
 constructor(createRoom,persist=async()=>{},random=()=>crypto.getRandomValues(new Uint32Array(1))[0]/4294967296){this.createRoom=createRoom;this.persist=persist;this.random=random;this.waiting=new Map();this.assigned=new Map();this.busy=false}
 send(socket,data){try{if(socket.readyState===1)socket.send(JSON.stringify(data))}catch{}}
 notify(){for(const c of this.waiting.values())this.send(c.socket,{type:'match_waiting',count:Math.min(4,this.waiting.size),capacity:4})}
 join(socket,user,animal){
  const old=this.assigned.get(user.id);if(old&&old.until>Date.now()){this.send(socket,{type:'error',message:'이미 배정된 경기가 있어요. 경기가 끝난 뒤 다시 매칭해주세요.'});socket.close(1000);return false}
  if(this.waiting.has(user.id)){this.send(socket,{type:'error',message:'이 계정은 이미 매칭을 기다리고 있어요.'});socket.close(1000);return false}
  this.assigned.delete(user.id);this.waiting.set(user.id,{socket,user,animal,lastSeen:Date.now()});this.send(socket,{type:'welcome',mode:'queue'});this.notify();void this.drain();return true;
 }
 message(id,socket,raw){const c=this.waiting.get(id);if(!c||c.socket!==socket||String(raw).length>1024)return;try{const m=JSON.parse(String(raw));if(m.type==='ping'){c.lastSeen=Date.now();this.send(socket,{type:'pong',at:m.at})}}catch{}}
 leave(id,socket){if(this.waiting.get(id)?.socket===socket){this.waiting.delete(id);this.notify()}}
 sweep(){for(const [id,c] of this.waiting)if(c.socket.readyState!==1||Date.now()-c.lastSeen>45000){this.waiting.delete(id);try{c.socket.close(1000,'Queue expired')}catch{}}this.notify()}
 async release(code){for(const [id,a]of this.assigned)if(a.code===code)this.assigned.delete(id);await this.persist(this.assigned)}
 async drain(){
  if(this.busy)return;this.busy=true;
  try{while(this.waiting.size>=4){
   const group=[...this.waiting.values()].slice(0,4);for(const c of group)this.waiting.delete(c.user.id);
   // Reserve accounts before asynchronous room creation so duplicate connections cannot enter.
   const ticket=crypto.randomUUID();for(const c of group)this.assigned.set(c.user.id,{code:ticket,until:Date.now()+300000});
   for(let i=3;i>0;i--){const j=Math.floor(this.random()*(i+1));[group[i],group[j]]=[group[j],group[i]]}
   const mode=this.random()<.5?'teams':'royale';
   try{
    const code=await this.createRoom(mode,group.map(c=>({id:c.user.id,animal:c.animal})));
    if(group.some(c=>c.socket.readyState!==1)){
     for(const c of group){this.assigned.delete(c.user.id);if(c.socket.readyState===1)this.waiting.set(c.user.id,c)}
     await this.persist(this.assigned);this.notify();continue;
    }
    for(const c of group)this.assigned.set(c.user.id,{code,until:Date.now()+300000});
    await this.persist(this.assigned);
    for(const c of group)this.send(c.socket,{type:'matched',code,mode});
   }catch{
    for(const c of group){this.assigned.delete(c.user.id);this.send(c.socket,{type:'error',message:'경기를 준비하지 못했어요. 다시 매칭해주세요.'});try{c.socket.close(1000)}catch{}}
    await this.persist(this.assigned);
   }
   this.notify();
  }}finally{this.busy=false}
 }
}
