using System.Collections.Generic;
using UnityEngine;

namespace AnimalFootball
{
    // Presentation-only fixed-tick replay. Ball, contacts, skills and scoring stay authoritative.
    public sealed class OnlineMovement
    {
        public const float Tick = 1f / 30;
        const float PredictionLimit = .45f;
        struct Command { public int sequence; public Vector2 move; }
        readonly List<Command> pending = new List<Command>(32);
        public Vector2 Position { get; private set; }
        public bool Predicting { get; private set; }
        public int PendingCount => pending.Count;
        Vector2 predicted, visualOffset;
        float speed, receivedAt, submittedAt;
        bool initialized;MatchState predictionState;PlayerState predictionPlayer;
        int impact, lastAck, lastSubmitted;

        void Advance(ref Vector2 position, ref float runSpeed, Vector2 move, float dt)
        {
            move = Vector2.ClampMagnitude(move, 1);
            runSpeed = move.sqrMagnitude > 0 ? Mathf.Min(340, Mathf.Max(220, runSpeed) + 240 * dt) : 0;
            position = Clamp(position + move * runSpeed * RainbowMultiplier(position) * ArenaSimulation.WebMultiplier(predictionState,position.x,position.y) * dt);
        }
        float RainbowMultiplier(Vector2 pos)=>predictionState!=null&&predictionPlayer!=null&&ArenaSimulation.OnRainbowAt(predictionState,predictionPlayer,pos.x,pos.y)?1.25f:1;
        static Vector2 Clamp(Vector2 p) => new Vector2(Mathf.Clamp(p.x, ArenaSimulation.Left + 24, ArenaSimulation.Right - 24), Mathf.Clamp(p.y, ArenaSimulation.Top + 24, ArenaSimulation.Bottom - 24));

        public void Submit(int sequence, Vector2 movement, float now)
        {
            if (sequence <= lastSubmitted) return;
            lastSubmitted = sequence; submittedAt = now;
            if (!initialized || !Predicting || now - receivedAt > PredictionLimit) return;
            // Bound both replay work and how far ahead a disconnected client can move.
            if (pending.Count >= 16) { pending.Clear(); Predicting = false; return; }
            movement = Vector2.ClampMagnitude(movement, 1);
            pending.Add(new Command { sequence = sequence, move = movement });
            Advance(ref predicted, ref speed, movement, Tick);
        }

        public void Receive(MatchState state, int side, float now, float rtt, bool reset = false)
        {
            var p = state.players[side];predictionState=state;predictionPlayer=p;
            if (!reset && p.inputAck < lastAck) return;
            var server = new Vector2(p.x, p.y);
            var previousPrediction = predicted;
            bool ordinary = state.phase == "playing" && state.freeze <= 0 && state.goalDelay <= 0 && state.kickoff <= 0 && p.stun <= 0 && p.springTime <= 0 && p.surfTime <= 0 && string.IsNullOrEmpty(p.grabbedBy) && string.IsNullOrEmpty(p.pulledBy) && string.IsNullOrEmpty(p.carriedBy) && string.IsNullOrEmpty(p.rideBy) && !p.forfeited && (string.IsNullOrEmpty(p.mode) || p.mode == "charge");
            foreach(var tree in state.trees)if(tree.fall<=0&&tree.life>0&&tree.owner!=p.id&&!(state.mode=="teams"&&tree.side%2==p.side%2)&&Vector2.Distance(server,new Vector2(tree.x,tree.y))<180)ordinary=false;
            foreach (var ice in state.ice) if (Vector2.Distance(server, new Vector2(ice.x, ice.y)) < ice.r + 24) ordinary = false;
            if(ArenaSimulation.OnGlacier(state,p.x,p.y,100))ordinary=false;
            if(state.mapId=="mushroom"){if(p.x<180||p.x>1220||p.y<155||p.y>605)ordinary=false;foreach(var m in state.mushrooms)if(m.usedAt<0&&Vector2.Distance(server,new Vector2(m.x,m.y))<160)ordinary=false;}
            if(state.mapId=="beach"){if(ArenaSimulation.InSurf(state,p.x,p.y,130))ordinary=false;foreach(var c in state.crabs)if(Vector2.Distance(server,new Vector2(c.x,c.y))<170)ordinary=false;}
            ordinary &= new Vector2(p.vx, p.vy).sqrMagnitude < 400;
            bool hardReset = !initialized || reset || !ordinary || !Predicting || impact != p.impactId;
            if (reset) { lastSubmitted = 0; submittedAt = now; }
            if (hardReset) pending.Clear();
            else pending.RemoveAll(command => command.sequence <= p.inputAck);
            predicted = server; speed = p.runSpeed;
            if (ordinary) foreach (var command in pending) Advance(ref predicted, ref speed, command.move, Tick);
            // Physics corrections are exact; only the rendered offset decays.
            visualOffset = hardReset || Vector2.Distance(Position, predicted) > 120 ? Vector2.zero : visualOffset + previousPrediction - predicted;
            Position = Clamp(predicted + visualOffset);
            initialized = true; Predicting = ordinary; receivedAt = now; impact = p.impactId; lastAck = p.inputAck;
        }

        public void Step(Vector2 movement, float dt, float now)
        {
            if (!initialized || !Predicting || now - receivedAt > PredictionLimit) return;
            movement = Vector2.ClampMagnitude(movement, 1);
            float fraction = Mathf.Clamp(now - submittedAt, 0, Tick);
            var render = predicted;
            // Fractional preview keeps render/input response independent of the 30Hz send clock.
            if (movement.sqrMagnitude > 0) render += movement * Mathf.Max(220, speed) * RainbowMultiplier(render) * ArenaSimulation.WebMultiplier(predictionState,render.x,render.y) * fraction;
            visualOffset *= Mathf.Exp(-20 * Mathf.Clamp(dt, 0, .05f));
            Position = Clamp(render + visualOffset);
        }
    }
}
