using System;
using System.IO;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace AnimalFootball.Editor
{
    public static class BumpValidation
    {
        static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
        public static void Run()
        {
            foreach (float fx in new[] { -1f, 1f })
            foreach (string quality in new[] { "clean", "light", "glance" })
            {
                var sim = new ArenaSimulation(AnimalKind.Goat, AnimalKind.Penguin);
                var p = sim.State.players[0]; p.fx = fx; p.mode = "charge"; p.bumpCharge = quality == "light" ? .2f : 1;
                sim.State.ball.x = p.x + fx * (quality == "glance" ? 40 : 85);
                sim.State.ball.y = p.y + (quality == "glance" ? 65 : 0);
                float x = p.x; sim.Action(0, "bump_release"); sim.Tick(1f / 60);
                var hit = sim.State.effects.Find(e => e.type == "bump_hit");
                Check(hit != null && hit.quality == quality && hit.side == 0, "Hit classification differs from server");
                Check(p.x == x, "Headbutt moved collision shape");
            }
            var normal = new ArenaSimulation(AnimalKind.Goat, AnimalKind.Penguin);
            var charging = new ArenaSimulation(AnimalKind.Goat, AnimalKind.Penguin);
            normal.State.players[0].input.x = charging.State.players[0].input.x = .5f;
            charging.Action(0, "bump_start");
            for (int i = 0; i < 25; i++) { normal.Tick(1f / 60); charging.Tick(1f / 60); }
            Check(normal.State.players[0].x == charging.State.players[0].x, "Charging slowed movement");
            Debug.Log("BUMP_VALIDATION_PASS: clean/light/glance, both directions, stationary strike, full speed charging");
        }
        public static void Capture()
        {
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
            var arena = UnityEngine.Object.FindFirstObjectByType<ArenaController>(); arena.ui.gameObject.SetActive(false);
            var state = new ArenaSimulation(AnimalKind.Goat, AnimalKind.Penguin).State;
            typeof(ArenaController).GetProperty("Match").SetValue(arena, state);
            typeof(ArenaController).GetProperty("Mode").SetValue(arena, ArenaMode.Practice);
            for (int i = 0; i < 2; i++) { state.players[i].mode = "charge"; state.players[i].bumpCharge = i == 0 ? 1 : .3f; arena.scenePlayers[i].Present(state.players[i], state, false); }
            var view = arena.gameObject.AddComponent<BumpPresentation>();
            typeof(BumpPresentation).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(view, null);
            typeof(BumpPresentation).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(view, null);
            Directory.CreateDirectory("Validation"); var target = new RenderTexture(1400,760,24); target.Create();
            arena.gameCamera.aspect = 1400f/760; arena.gameCamera.orthographicSize = 7.6f;
            RenderPipeline.SubmitRenderRequest(arena.gameCamera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
            RenderTexture.active = target; var image = new Texture2D(1400,760,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1400,760),0,0); image.Apply(); File.WriteAllBytes("Validation/Bump-Range.png",image.EncodeToPNG()); RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(image); target.Release(); UnityEngine.Object.DestroyImmediate(target);
        }
        public static void Build() { Run(); Capture(); EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath); ArenaSceneBuilder.BuildWeb(); }
    }
}
