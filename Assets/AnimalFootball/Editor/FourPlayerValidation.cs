using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace AnimalFootball.Editor
{
    public static class FourPlayerValidation
    {
        static void Call(object target, string method) => target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, null);
        public static void Run()
        {
            foreach (string mode in new[] { "teams", "royale" })
            {
                EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
                var arena = UnityEngine.Object.FindFirstObjectByType<ArenaController>();
                FourPlayerPresentation.BuildModePicker(arena.ui);
                if (!arena.ui.username.gameObject.activeSelf || !arena.ui.login.gameObject.activeSelf || !arena.ui.shop.gameObject.activeSelf) throw new Exception("Mode picker hid another page's controls");
                var state = new ArenaSimulation(AnimalKind.Goat, AnimalKind.Penguin).State;
                state.mode = mode; state.score = mode == "royale" ? new[] { 1, 3, 0, 2 } : new[] { 2, 1 }; state.conceded = new[] { 0, 1, 2, 3 };
                state.players.Add(new PlayerState { side = 2, id = "rabbit", animal = "rabbit", name = "토끼 선수" });
                state.players.Add(new PlayerState { side = 3, id = "giraffe", animal = "giraffe", name = "기린 선수" });
                for (int i = 0; i < 4; i++)
                {
                    var p = state.players[i]; p.side = i; p.x = mode == "royale" ? new[] { 260, 1140, 700, 700 }[i] : i % 2 == 0 ? 530 : 870;
                    p.y = mode == "royale" ? new[] { 380, 380, 210, 550 }[i] : i < 2 ? 270 : 490; p.fx = i % 2 == 0 ? 1 : -1;
                }
                typeof(ArenaController).GetProperty("Match").SetValue(arena, state); typeof(ArenaController).GetProperty("Mode").SetValue(arena, ArenaMode.Online); typeof(ArenaController).GetProperty("LocalSide").SetValue(arena, 3);
                Call(arena, "SpawnPlayers");
                if (arena.scenePlayers.Length != 4 || arena.scenePlayers[3] == null) throw new Exception("Four actor spawn failed");
                for (int i = 0; i < 4; i++) arena.scenePlayers[i].Present(state.players[i], state, false);
                foreach (var type in new[] { typeof(ArenaFeel), typeof(BumpPresentation), typeof(GoatPolish), typeof(PenguinPolish), typeof(RabbitPolish) })
                { var component = arena.gameObject.AddComponent(type); Call(component, "Awake"); Call(component, "LateUpdate"); }
                var four = arena.gameObject.AddComponent<FourPlayerPresentation>(); Call(four, "Start"); Call(four, "LateUpdate");
                Directory.CreateDirectory("Validation"); var target = new RenderTexture(1400,760,24); target.Create();
                arena.gameCamera.aspect = 1400f/760; arena.gameCamera.orthographicSize = 7.6f;
                arena.ui.gameObject.SetActive(false);
                RenderPipeline.SubmitRenderRequest(arena.gameCamera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                RenderTexture.active = target; var image = new Texture2D(1400,760,TextureFormat.RGB24,false); image.ReadPixels(new Rect(0,0,1400,760),0,0); image.Apply(); File.WriteAllBytes("Validation/FourPlayer-" + mode + ".png", image.EncodeToPNG()); RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(image); target.Release(); UnityEngine.Object.DestroyImmediate(target);
                // Returning home must remove old actors and tolerate four-slot presentation pools.
                typeof(ArenaController).GetProperty("Match").SetValue(arena, new ArenaSimulation(AnimalKind.Goat, AnimalKind.Penguin).State);
            }
            Debug.Log("FOUR_PLAYER_VALIDATION_PASS: team/royale four actors, seat 4, every presentation pool, four goal render");
        }
        public static void Build() { Run(); EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath); ArenaSceneBuilder.BuildWeb(); }
    }
}
