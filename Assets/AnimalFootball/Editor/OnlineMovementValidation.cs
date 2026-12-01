using System;
using UnityEditor;
using UnityEngine;
namespace AnimalFootball.Editor
{
    public static class OnlineMovementValidation
    {
        static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
        public static void Run()
        {
            var state = new ArenaSimulation(AnimalKind.Goat, AnimalKind.Penguin, 120).State;
            var p = state.players[0]; var prediction = new OnlineMovement();
            prediction.Receive(state, 0, 1, .1f, true);
            float x = p.x; prediction.Step(Vector2.right, 1f / 60, 1.016f);
            Check(prediction.Position.x > x, "Movement must respond before a server snapshot");
            Check(p.x == x, "Prediction must never mutate authoritative state");
            var stopped = prediction.Position; prediction.Step(Vector2.zero, 1f / 60, 1.032f);
            Check(Vector2.Distance(prediction.Position, stopped) < 8, "Release may retract at most one fractional preview tick");
            stopped = prediction.Position;
            prediction.Step(Vector2.right, .05f, 2);
            Check(prediction.Position == stopped, "Stale network must not extrapolate indefinitely");
            p.stun = .5f; p.vx = 800; prediction.Receive(state, 0, 2, .1f);
            Check(!prediction.Predicting && prediction.Position.x == p.x, "Knockback must restore authority");
            p.stun = p.vx = 0; state.freeze = .7f; prediction.Receive(state, 0, 3, .1f);
            Check(!prediction.Predicting, "Cutscene must freeze prediction");
            state.freeze = 0; p.x = ArenaSimulation.Right - 24; prediction.Receive(state, 0, 4, .1f, true);
            prediction.Step(Vector2.right, .05f, 4.05f);
            Check(prediction.Position.x <= ArenaSimulation.Right - 24, "Prediction must stay within walls");
            state.ice.Add(new IceState { x = p.x, y = p.y }); prediction.Receive(state, 0, 5, .1f);
            Check(!prediction.Predicting, "Ice must retain authoritative movement");
            Debug.Log("ONLINE_MOVEMENT_VALIDATION_PASS");
        }
        public static void Build() { Run(); ArenaSceneBuilder.BuildWeb(); }
    }
}
