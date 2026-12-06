using System;
using System.Collections.Generic;
using UnityEngine;
namespace AnimalFootball
{
    [Serializable] public class JungleWebState {public int id;public float x,y,r=84,age;}
    [Serializable] public class JunglePeelState {public int id;public float x,y,age;}
    public sealed partial class ArenaSimulation
    {
        readonly Dictionary<object,Vector2> jungleBefore=new Dictionary<object,Vector2>();
        public static string MapName(string id)=>id=="jungle"?"거미줄 정글":id=="glacier"?"빙하 경기장":id=="mushroom"?"통통 버섯숲":id=="beach"?"꽃게 해변":"구단 경기장";
        public static float WebMultiplier(MatchState g,float x,float y)
        {
            if(g==null||g.mapId!="jungle"||g.jungleWebs==null)return 1;
            foreach(var w in g.jungleWebs)if(w.age>=2&&w.age<10&&Distance(x,y,w.x,w.y)<w.r)return .5f;
            return 1;
        }
        public static void ResetJungle(MatchState g){g.jungleWebs.Clear();g.junglePeels.Clear();g.nextJungleWeb=g.clock+6;g.nextJungleBanana=g.clock+3;}
        void UpdateJungle(float dt)
        {
            var g=State;if(g.mapId!="jungle")return;
            jungleBefore.Clear();foreach(var p in g.players)jungleBefore[p]=new Vector2(p.x,p.y);jungleBefore[g.ball]=new Vector2(g.ball.x,g.ball.y);
            foreach(var w in g.jungleWebs)w.age+=dt;foreach(var b in g.junglePeels)b.age+=dt;
            g.jungleWebs.RemoveAll(w=>w.age>=10);g.junglePeels.RemoveAll(b=>b.age>=9.4f);
            if(g.clock>=g.nextJungleWeb){
                g.nextJungleWeb=g.clock+14;g.jungleWebs.Clear();
                for(int attempt=0;attempt<64&&g.jungleWebs.Count<3;attempt++){
                    float x=UnityEngine.Random.Range(260f,1140f),y=UnityEngine.Random.Range(180f,580f);
                    if(Distance(x,y,700,380)<125||g.jungleWebs.Exists(w=>Distance(x,y,w.x,w.y)<210))continue;
                    g.jungleWebs.Add(new JungleWebState{id=++g.eventId,x=x,y=y});
                }
            }
            if(g.clock>=g.nextJungleBanana){
                g.nextJungleBanana=g.clock+UnityEngine.Random.Range(5f,7f);float x=UnityEngine.Random.Range(290f,530f),y=UnityEngine.Random.Range(180f,580f);
                for(int i=0;i<2;i++)g.junglePeels.Add(new JunglePeelState{id=++g.eventId,x=i==0?x:1400-x,y=i==0?y:760-y});
                if(g.junglePeels.Count>6)g.junglePeels.RemoveRange(0,g.junglePeels.Count-6);
            }
        }
        bool JungleContact(object key,float x,float y,JunglePeelState b,float radius)
        {
            var end=new Vector2(x,y);if(!jungleBefore.TryGetValue(key,out var start))start=end;
            var delta=end-start;float t=Mathf.Clamp01(Vector2.Dot(new Vector2(b.x,b.y)-start,delta)/Mathf.Max(.001f,delta.sqrMagnitude));
            return Vector2.Distance(new Vector2(b.x,b.y),start+delta*t)<=radius;
        }
        void JungleContacts()
        {
            var g=State;if(g.mapId!="jungle"||g.goalDelay>0)return;
            foreach(var b in g.junglePeels){
                if(b.age<1.4f||b.age>=9.4f)continue;
                foreach(var p in g.players){
                    if(p.forfeited||p.ultGuard>0||p.knockGuard>0||!string.IsNullOrEmpty(p.grabbedBy)||!string.IsNullOrEmpty(p.carriedBy)||!string.IsNullOrEmpty(p.pulledBy)||!string.IsNullOrEmpty(p.rideBy)||!JungleContact(p,p.x,p.y,b,44))continue;
                    var dir=new Vector2(p.vx+p.input.x*p.runSpeed,p.vy+p.input.y*p.runSpeed);if(dir.magnitude<1)dir=new Vector2(p.fx,p.fy);dir.Normalize();
                    p.vx=dir.x*520;p.vy=dir.y*520;p.stun=Mathf.Max(p.stun,.4f);p.tumble=Mathf.Max(p.tumble,.4f);p.knockGuard=.65f;p.runSpeed=0;p.impactId=++g.eventId;
                    if(p.mode!="charge"){p.mode="";p.modeTime=0;}JungleSlip(p.x,p.y,p.side,p.id);b.age=9.4f;break;
                }
                var ball=g.ball;
                if(b.age>=9.4f||ball.z>0||ball.flight!=null||!string.IsNullOrEmpty(ball.held)||!JungleContact(ball,ball.x,ball.y,b,48))continue;
                var v=new Vector2(ball.vx,ball.vy);if(v.magnitude<1)v=Vector2.right;v.Normalize();ball.vx=v.x*650;ball.vy=v.y*650;
                JungleSlip(ball.x,ball.y,-1,"ball");b.age=9.4f;
            }
            g.junglePeels.RemoveAll(b=>b.age>=9.4f);
        }
        void JungleSlip(float x,float y,int side,string target){Effect("jungle_slip",x,y);var e=State.effects[State.effects.Count-1];e.side=side;e.targetId=target;e.life=.4f;}
    }
}
