using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AnimalFootball.Editor
{
    public static class NetworkReconciliationValidation
    {
        [Serializable] class Suite { public Scenario[] cases; }
        [Serializable] class Scenario { public string name; public MatchState initial; public Frame[] frames; }
        [Serializable] class Frame { public float time, x, y, expectedX, expectedY; public int seq; public MatchState[] states; }
        static void Check(bool value, string message) { if (!value) throw new Exception(message); }
        public static void Run()
        {
            var suite = JsonUtility.FromJson<Suite>(File.ReadAllText("Validation/network-scenarios.json"));
            foreach (var scenario in suite.cases)
            {
                var movement = new OnlineMovement();
                var legacy = new LegacyMovement();
                float rtt = scenario.name == "rtt400" ? .4f : scenario.name == "rtt200" ? .2f : scenario.name == "zero" ? 0 : .1f;
                movement.Receive(scenario.initial, 0, 0, 0, true);
                legacy.Receive(scenario.initial,0,rtt);
                Vector2 raw = new Vector2(scenario.initial.players[0].x, scenario.initial.players[0].y);
                float predictedError = 0, rawError = 0, legacyError = 0, peak = 0; int count = 0;
                foreach (var frame in scenario.frames)
                {
                    if (frame.seq > 0) movement.Submit(frame.seq, new Vector2(frame.x, frame.y), frame.time);
                    foreach (var state in frame.states) { movement.Receive(state, 0, frame.time, 0); legacy.Receive(state,frame.time,rtt); raw = new Vector2(state.players[0].x, state.players[0].y); }
                    movement.Step(new Vector2(frame.x, frame.y), 1f / 60, frame.time);
                    legacy.Step(new Vector2(frame.x,frame.y),1f/60,frame.time);
                    var expected = new Vector2(frame.expectedX, frame.expectedY);
                    float error = Vector2.Distance(movement.Position, expected);
                    Check(!float.IsNaN(error) && movement.PendingCount <= 16, scenario.name + " finite bounded replay");
                    if (frame.time > .3f && frame.time < 3.2f) { predictedError += error; legacyError += Vector2.Distance(legacy.Position,expected); rawError += Vector2.Distance(raw, expected); peak = Mathf.Max(peak, error); count++; }
                    if (frame.time > 5) Check(Vector2.Distance(movement.Position,raw) < 2, scenario.name + " must converge to actual server after release/burst");
                }
                if (scenario.name == "rtt100" || scenario.name == "rtt200" || scenario.name == "rtt400")
                { Check(predictedError < rawError, scenario.name + " prediction must improve mean positional lag"); Check(predictedError < legacyError,scenario.name + " must improve over previous predictor"); }
                Debug.Log($"NETWORK_SCENARIO_PASS {scenario.name}: meanError={predictedError/count:F2}, previous={legacyError/count:F2}, serverOnly={rawError/count:F2}, peakError={peak:F2} game units");
            }
            var s = new ArenaSimulation(AnimalKind.Goat, AnimalKind.Penguin).State;
            var p = s.players[0]; var predictor = new OnlineMovement(); predictor.Receive(s,0,0,0,true);
            predictor.Submit(1,Vector2.right,.033f); predictor.Submit(2,Vector2.up,.066f);
            p.inputAck=1;p.x+=7.6f;p.runSpeed=228;predictor.Receive(s,0,.1f,0);
            Check(predictor.PendingCount==1,"Only unacknowledged turn remains");
            p.stun=.5f;p.impactId++;predictor.Receive(s,0,.12f,0);
            Check(!predictor.Predicting && predictor.PendingCount==0,"Impact cancels replay");
            p.stun=0;predictor.Receive(s,0,.2f,0);predictor.Submit(3,Vector2.right,.23f);predictor.Step(Vector2.right,.016f,.24f);
            var stopped=predictor.Position;predictor.Step(Vector2.right,.05f,1);
            Check(predictor.Position==stopped,"Disconnected prediction is bounded");
            s.freeze=.7f;predictor.Receive(s,0,1,0);Check(!predictor.Predicting,"Cutscene retains authority");
            Debug.Log("NETWORK_RECONCILIATION_VALIDATION_PASS");
        }
        public static void Build() { Run(); EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath); ArenaSceneBuilder.BuildWeb(); }

        // Frozen pre-change predictor, for an honest before/after comparison on the same trace.
        sealed class LegacyMovement
        {
            public Vector2 Position;
            Vector2 correction,input; float speed,received;bool initialized;
            public void Receive(MatchState state,float now,float rtt)
            {
                var p=state.players[0];var server=new Vector2(p.x,p.y);
                if(!initialized||Vector2.Distance(Position,server)>120){Position=server;correction=Vector2.zero;speed=p.runSpeed;}
                else correction=server+input*Mathf.Max(220,speed)*Mathf.Clamp(rtt*.5f,0,.12f)-Position;
                initialized=true;received=now;
            }
            public void Step(Vector2 move,float dt,float now)
            {
                input=Vector2.ClampMagnitude(move,1);if(!initialized||now-received>.25f)return;
                speed=input.sqrMagnitude>.001f?Mathf.Min(340,Mathf.Max(220,speed)+240*dt):0;
                Position+=input*speed*dt;var adjustment=correction*(1-Mathf.Exp(-10*dt));Position+=adjustment;correction-=adjustment;
                Position=new Vector2(Mathf.Clamp(Position.x,ArenaSimulation.Left+24,ArenaSimulation.Right-24),Mathf.Clamp(Position.y,ArenaSimulation.Top+24,ArenaSimulation.Bottom-24));
            }
        }
    }
}
