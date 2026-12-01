using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace AnimalFootball.Editor
{
    public static class ArenaValidation
    {
        const string Root = "Assets/AnimalFootball";
        [MenuItem("Animal Football/Validate All Animation Clips")]
        public static void Animations()
        {
            int count = 0;
            foreach (AnimalKind kind in Enum.GetValues(typeof(AnimalKind)))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/" + kind + ".prefab");
                if (prefab == null) throw new Exception("Missing prefab: " + kind);
                var instance = UnityEngine.Object.Instantiate(prefab); var view = instance.GetComponent<AnimalView>(); view.animator.enabled = false;
                try
                {
                    foreach (var state in new[] { "Idle", "Run", "Attack", "Dash", "Skill", "Cast", "Ultimate", "Aim", "Kick", "Hit" })
                    {
                        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "/Animations/" + kind + "_" + state + ".anim");
                        if (clip == null || clip.length <= 0) throw new Exception("Missing animation: " + kind + " " + state);
                        clip.SampleAnimation(view.facing.gameObject, 0);
                        var transforms = view.facing.GetComponentsInChildren<Transform>(); var first = new Matrix4x4[transforms.Length];
                        for (int i = 0; i < transforms.Length; i++) first[i] = transforms[i].localToWorldMatrix;
                        clip.SampleAnimation(view.facing.gameObject, clip.length * .4f);
                        bool changed = false; for (int i = 0; i < transforms.Length; i++) if (first[i] != transforms[i].localToWorldMatrix) changed = true;
                        if (!changed) throw new Exception("Animation has no articulated movement: " + kind + " " + state);
                        foreach (var renderer in instance.GetComponentsInChildren<SpriteRenderer>()) if (renderer.sprite == null) throw new Exception("Missing sprite on " + renderer.name);
                        count++;
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(instance); }
            }
            Debug.Log("ANIMAL_FOOTBALL_ANIMATIONS_PASS: " + count + " clips sampled with moving transforms and assigned sprites.");
        }

        [MenuItem("Animal Football/Render Scene and Motion Previews")]
        public static void RenderPreviews()
        {
            Animations();
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
            var arena = UnityEngine.Object.FindFirstObjectByType<ArenaController>();
            arena.ui.Bind(arena); arena.ui.ShowLobby();
            Directory.CreateDirectory("Validation");
            var camera = arena.gameCamera; var canvas = arena.ui.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            canvas.sortingOrder = 5000;
            var front = arena.GetComponent<ArenaFrontEnd>();
            if (front != null)
            {
                arena.ui.lobby.SetActive(false);
                front.Show(FrontScreen.Opening); Capture(camera, "Validation/Unity-Title.png", 1400, 760);
                front.Show(FrontScreen.Account); Capture(camera, "Validation/Unity-Account.png", 1400, 760);
                front.Show(FrontScreen.Shop); front.SelectStore(2); Capture(camera, "Validation/Unity-Shop.png", 1400, 760);
                front.Show(FrontScreen.Lobby);
            }
            Capture(camera, "Validation/Unity-Lobby.png", 1400, 760);
            if (front != null) front.home.SetActive(false);
            arena.StartMatch(ArenaMode.MotionLab); arena.ui.UpdateHud(arena.Match, arena.scenePlayers);
            Capture(camera, "Validation/Unity-Match.png", 1400, 760);
            canvas.gameObject.SetActive(false);
            foreach (var view in arena.scenePlayers) view.gameObject.SetActive(false);
            arena.ballRoot.gameObject.SetActive(false);
            var sheet = new GameObject("Motion contact sheet");
            string[] states = { "Idle", "Run", "Attack", "Skill", "Ultimate", "Kick" };
            for (int row = 0; row < 4; row++) for (int col = 0; col < states.Length; col++)
            {
                var view = UnityEngine.Object.Instantiate(arena.animalPrefabs[row], sheet.transform); view.animator.enabled = false;
                view.transform.position = new Vector3(-10 + col * 4, 4.2f - row * 3.1f, 0);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "/Animations/" + ((AnimalKind)row) + "_" + states[col] + ".anim");
                clip.SampleAnimation(view.facing.gameObject, clip.length * .45f);
            }
            Capture(camera, "Validation/Unity-Motions.png", 1400, 760);
            UnityEngine.Object.DestroyImmediate(sheet);
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
            Debug.Log("ANIMAL_FOOTBALL_PREVIEWS_READY: Validation/Unity-Lobby.png, Unity-Match.png, Unity-Motions.png");
        }
        public static void CaptureRuntime(ArenaController arena, string name, int width = 1400, int height = 760)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            Directory.CreateDirectory("Validation");
            var canvas = arena.ui.GetComponent<Canvas>();
            var oldMode = canvas.renderMode; var oldCamera = canvas.worldCamera; float oldDistance = canvas.planeDistance; int oldOrder = canvas.sortingOrder;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = arena.gameCamera; canvas.planeDistance = 1;
            canvas.sortingOrder = 5000;
            try { Capture(arena.gameCamera, "Validation/" + name + ".png", width, height); }
            finally { canvas.renderMode = oldMode; canvas.worldCamera = oldCamera; canvas.planeDistance = oldDistance; canvas.sortingOrder = oldOrder; }
        }
        public static void RenderGiraffeSpin()
        {
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
            var arena = UnityEngine.Object.FindFirstObjectByType<ArenaController>();
            arena.ui.gameObject.SetActive(false);
            foreach (var view in arena.scenePlayers) if (view != null) view.gameObject.SetActive(false);
            arena.ballRoot.gameObject.SetActive(false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Giraffe.prefab");
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "/Animations/Giraffe_Ultimate.anim");
            for (int i = 0; i < 4; i++)
            {
                var go = UnityEngine.Object.Instantiate(prefab); var view = go.GetComponent<AnimalView>(); view.animator.enabled = false;
                go.transform.position = new Vector3(-9 + i * 6, 0, 0); go.transform.localScale = Vector3.one * 2;
                clip.SampleAnimation(view.facing.gameObject, clip.length * i / 4);
                var plane = view.facing.Find("Ground plane");
                if (plane == null || plane.localScale.y > .5f || plane.localPosition.y > .15f) throw new Exception("Giraffe must remain projected onto the ground.");
            }
            Directory.CreateDirectory("Validation"); Capture(arena.gameCamera, "Validation/Giraffe-Ground-Spin.png", 1400, 760);
            Debug.Log("GIRAFFE_GROUND_SPIN_PASS: four phases rendered with fixed ground projection.");
        }
        public static void RenderGoatPolish()
        {
            RenderAnimalPolish("Goat");
        }
        public static void RenderPenguinPolish() { RenderAnimalPolish("Penguin"); }
        public static void RenderRabbitPolish() { RenderAnimalPolish("Rabbit"); }
        static void RenderAnimalPolish(string animal)
        {
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
            var arena = UnityEngine.Object.FindFirstObjectByType<ArenaController>();
            arena.ui.gameObject.SetActive(false);
            foreach (var view in arena.scenePlayers) if (view != null) view.gameObject.SetActive(false);
            arena.ballRoot.gameObject.SetActive(false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/" + animal + ".prefab");
            string[] states = { "Run", "Cast", "Attack", "Skill", "Ultimate", "Hit" };
            if (animal == "Rabbit") states = new[] { "Run", "Cast", "Skill", "Aim", "Kick", "Hit" };
            float[] phase = { .25f, .8f, .05f, .25f, .35f, .25f };
            for (int i = 0; i < states.Length; i++)
            {
                var go = UnityEngine.Object.Instantiate(prefab); var view = go.GetComponent<AnimalView>(); view.animator.enabled = false;
                go.transform.position = new Vector3(-8 + i % 3 * 8, i < 3 ? 2 : -3, 0); go.transform.localScale = Vector3.one * 2;
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "/Animations/" + animal + "_" + states[i] + ".anim");
                clip.SampleAnimation(view.facing.gameObject, clip.length * phase[i]);
                var motion = view.facing.Find("Motion") ?? view.facing.Find("Ground plane/Motion");
                if (states[i] == "Attack" && Mathf.Abs(motion.localPosition.x) > .001f) throw new Exception("Headbutt must not lunge.");
            }
            Directory.CreateDirectory("Validation"); Capture(arena.gameCamera, "Validation/" + animal + "-Polish-Poses.png", 1400, 760);
            Debug.Log(animal + "_POLISH_POSES_PASS: run, charge, stationary attack, skill, ultimate, hit.");
        }
        static void Capture(Camera camera, string path, int width, int height)
        {
            var texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32); texture.Create();
            camera.targetTexture = texture; camera.aspect = (float)width / height; camera.orthographicSize = 7.6f;
            foreach (var text in UnityEngine.Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
                if (text.font != null) text.font.RequestCharactersInTexture(text.text, text.fontSize, text.fontStyle);
            Canvas.ForceUpdateCanvases();
            // URP renders synchronously into the requested texture, including camera-space UI.
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = texture };
            RenderPipeline.SubmitRenderRequest(camera, request);
            var previous = RenderTexture.active; RenderTexture.active = texture;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
            RenderTexture.active = previous; camera.targetTexture = null; texture.Release(); UnityEngine.Object.DestroyImmediate(texture); UnityEngine.Object.DestroyImmediate(image);
        }
    }
}
