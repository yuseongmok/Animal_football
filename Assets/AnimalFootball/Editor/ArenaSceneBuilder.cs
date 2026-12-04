using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace AnimalFootball.Editor
{
    /// <summary>Authoring tool: creates real, saved scene objects, prefabs and editable clips.</summary>
    public static class ArenaSceneBuilder
    {
        const string Root = "Assets/AnimalFootball";
        public const string ScenePath = Root + "/Scenes/AnimalFootball.unity";
        [Serializable] class RigPart { public string name, animal, part; public float[] pivot, anchor; }
        [Serializable] class RigManifest { public RigPart[] items; }
        static RigPart[] parts;
        static Material material;
        static Font font;
        static Sprite circle, ring;
        static readonly Color Ink = new Color(.12f, .25f, .2f), Cream = new Color(1, .98f, .9f), Green = new Color(.12f, .3f, .23f);

        [MenuItem("Animal Football/Open Arena Scene")]
        public static void OpenScene() { EditorSceneManager.OpenScene(ScenePath); }

        [MenuItem("Animal Football/Rebuild Authored Scene and Animations")]
        public static void BuildAll()
        {
            foreach (var dir in new[] { "Scenes", "Prefabs", "Animations", "Materials" }) Directory.CreateDirectory(Root + "/" + dir);
            AssetDatabase.Refresh();
            parts = JsonUtility.FromJson<RigManifest>("{\"items\":" + File.ReadAllText(Root + "/Art/rig-manifest.json") + "}").items;
            ImportArt();
            OctopusAuthoring.ImportArt();
            ElephantAuthoring.ImportArt();
            TurtleAuthoring.ImportArt();TrexAuthoring.ImportArt();MonkeyAuthoring.ImportArt();FoxAuthoring.ImportArt();CatAuthoring.ImportArt();UnicornAuthoring.ImportArt();RudolphAuthoring.ImportArt();
            material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/SpriteUnlit.mat");
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
                material = new Material(shader); AssetDatabase.CreateAsset(material, Root + "/Materials/SpriteUnlit.mat");
            }
            font = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/WildKickKR.ttf");
            if (font == null) throw new InvalidOperationException("Run Tools/subset_unity_font.py before scene generation.");
            circle = Sprite("circle"); ring = Sprite("ring");
            var prefabs = new AnimalView[AnimalInfo.Ids.Length];
            for (int i = 0; i < AnimalInfo.Ids.Length; i++) prefabs[i] = BuildAnimal((AnimalKind)i);
            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // NewScene may unload assets referenced only by this method's local variables.
            for (int i = 0; i < AnimalInfo.Ids.Length; i++) prefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/" + ((AnimalKind)i) + ".prefab").GetComponent<AnimalView>();
            material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/SpriteUnlit.mat");
            font = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/WildKickKR.ttf");
            circle = Sprite("circle"); ring = Sprite("ring");
            var cameraObject = new GameObject("Main Camera"); cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>(); camera.orthographic = true; camera.orthographicSize = 7.6f;
            camera.transform.position = new Vector3(0, 0, -10); camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.34f, .5f, .25f);
            cameraObject.AddComponent<AudioListener>();
            var pitch = new GameObject("Pitch");
            MakeSprite("Grass and field markings", pitch.transform, Sprite("pitch"), Vector3.zero, -100);
            MakeSprite("Left goal", pitch.transform, Sprite("goal"), new Vector3(-12.6f, 0), -10);
            MakeSprite("Right goal", pitch.transform, Sprite("goal"), new Vector3(12.6f, 0), -10);
            var root = new GameObject("Animal Football - Game");
            var arena = root.AddComponent<ArenaController>(); var network = root.AddComponent<ArenaNetwork>();
            arena.gameCamera = camera; arena.network = network; arena.animalPrefabs = prefabs; arena.spriteMaterial = material;
            arena.actorsRoot = Child("Players", null); arena.effectsRoot = Child("Effects - pooled at runtime", null);
            arena.circleSprite = circle; arena.ringSprite = ring; arena.penguinSprite = Sprite("penguin");
            arena.scenePlayers = new AnimalView[2];
            for (int i = 0; i < 2; i++)
            {
                var actor = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i].gameObject, arena.actorsRoot);
                actor.name = i == 0 ? "Player 1 - Goat" : "Player 2 - Penguin"; actor.transform.position = ArenaSimulation.World(i == 0 ? 530 : 870, 380);
                arena.scenePlayers[i] = actor.GetComponent<AnimalView>();
            }
            arena.ballRoot = Child("Football", null);
            arena.ballShadow = MakeSprite("Shadow", arena.ballRoot, circle, new Vector3(0, -.08f), 3).transform;
            arena.ballShadow.localScale = new Vector3(.4f, .15f, 1); arena.ballShadow.GetComponent<SpriteRenderer>().color = new Color(.1f, .2f, .13f, .4f);
            arena.ballGraphic = MakeSprite("Ball sprite", arena.ballRoot, Sprite("ball"), new Vector3(0, .15f), 1200).transform;
            arena.ui = BuildUI(arena);
            ArenaFrontEndBuilder.Build(arena);
            var events = new GameObject("EventSystem"); events.AddComponent<EventSystem>(); events.AddComponent<InputSystemUIInputModule>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            var previous = EditorBuildSettings.scenes; var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (var existing in previous) if (existing.path != ScenePath) scenes.Add(new EditorBuildSettingsScene(existing.path, false));
            EditorBuildSettings.scenes = scenes.ToArray();
            ConfigureWeb(); AssetDatabase.SaveAssets();
            ValidateRules();
            Debug.Log("ANIMAL_FOOTBALL_READY: " + ScenePath + " | 4 articulated prefabs | 40 animation clips | keyboard/touch + server client");
        }

        static void ImportArt()
        {
            foreach (var file in Directory.GetFiles(Root + "/Art", "*.png"))
            {
                string path = file.Replace('\\', '/'); var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false; importer.alphaIsTransparency = true; importer.isReadable = false;
                importer.filterMode = FilterMode.Bilinear; importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Compressed; importer.maxTextureSize = 2048;
                string name = Path.GetFileNameWithoutExtension(path);
                importer.spritePixelsPerUnit = name == "pitch" || name == "goal" ? 50 : name == "ball" ? 200 : name == "circle" || name == "ring" ? 64 : 128;
                var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Center; settings.spritePivot = new Vector2(.5f, .5f);
                var part = Array.Find(parts, p => p.name == name);
                if (part != null) { settings.spriteAlignment = (int)SpriteAlignment.Custom; settings.spritePivot = new Vector2(part.pivot[0], part.pivot[1]); }
                if (name.EndsWith("-pose"))
                {
                    importer.maxTextureSize = 512; settings.spritePixelsPerUnit = name.StartsWith("giraffe") ? 450 : 500;
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = name.StartsWith("giraffe") ? new Vector2(.36f, .47f) : new Vector2(.5f, .45f);
                    if (name.EndsWith("-transition-pose"))
                    {
                        settings.spritePixelsPerUnit = name.StartsWith("giraffe") ? 470 : 550;
                        settings.spritePivot = name.StartsWith("giraffe") ? new Vector2(.36f, .40f) : new Vector2(.5f, .32f);
                    }
                }
                importer.SetTextureSettings(settings); importer.SaveAndReimport();
            }
        }
        static AnimalView BuildAnimal(AnimalKind animal)
        {
            string id = AnimalInfo.Ids[(int)animal]; var root = new GameObject(animal + " - articulated rig");
            var view = root.AddComponent<AnimalView>(); view.kind = animal; view.sortingGroup = root.AddComponent<SortingGroup>();
            var shadow = MakeSprite("Shadow", root.transform, circle, new Vector3(0, -.08f), -10); shadow.transform.localScale = new Vector3(.55f, .15f, 1); shadow.color = new Color(.15f, .25f, .1f, .4f);
            view.teamRing = MakeSprite("Team ring", root.transform, ring, new Vector3(0, -.04f), -9); view.teamRing.transform.localScale = new Vector3(.64f, .23f, 1); view.teamRing.color = new Color(.6f, 1, .8f, .9f);
            view.aura = MakeSprite("Ultimate aura", root.transform, ring, new Vector3(0, .1f), -8); view.aura.enabled = false;
            view.facing = Child("Facing", root.transform);
            if (animal == AnimalKind.Penguin || animal == AnimalKind.Giraffe)
            {
                view.groundPose = MakeSprite("Dedicated prone pose", root.transform, Sprite(id + (animal == AnimalKind.Penguin ? "-slide-pose" : "-spin-pose")), Vector3.zero, 6);
                view.groundPose.enabled = false;
                view.transitionPose = MakeSprite("Crouch and rise pose", root.transform, Sprite(id + "-transition-pose"), Vector3.zero, 7);
                view.transitionPose.enabled = false;
            }
            var plane = animal == AnimalKind.Giraffe || animal == AnimalKind.Penguin ? Child("Ground plane", view.facing) : view.facing;
            var motion = Child("Motion", plane);
            var bones = new Dictionary<string, Transform>();
            if (animal == AnimalKind.Octopus) { var octo=root.AddComponent<OctopusView>();octo.poses=OctopusAuthoring.Frames();octo.body=MakeSprite("Body",motion,octo.poses[0],Vector3.zero,4); }
            if(animal==AnimalKind.Rudolph){var r=root.AddComponent<RudolphView>();r.poses=RudolphAuthoring.Frames();r.body=MakeSprite("Body",motion,r.poses[0],Vector3.zero,4);}
            if(animal==AnimalKind.Unicorn){var u=root.AddComponent<UnicornView>();u.poses=UnicornAuthoring.Frames();u.body=MakeSprite("Body",motion,u.poses[0],Vector3.zero,4);}
            if(animal==AnimalKind.Cat){var cat=root.AddComponent<CatView>();cat.poses=CatAuthoring.Frames();cat.paw=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Resources/Cat/paw.png");cat.body=MakeSprite("Body",motion,cat.poses[0],Vector3.zero,4);}
            if(animal==AnimalKind.Fox){var fox=root.AddComponent<FoxView>();fox.poses=FoxAuthoring.Frames();fox.body=MakeSprite("Body",motion,fox.poses[0],Vector3.zero,4);}
            if(animal==AnimalKind.Monkey){var monkey=root.AddComponent<MonkeyView>();monkey.poses=MonkeyAuthoring.Frames();monkey.peel=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Resources/Monkey/peel.png");monkey.body=MakeSprite("Body",motion,monkey.poses[0],Vector3.zero,4);}
            if(animal==AnimalKind.Trex){var trex=root.AddComponent<TrexView>();trex.poses=TrexAuthoring.Frames();trex.body=MakeSprite("Body",motion,trex.poses[0],Vector3.zero,4);}
            if (animal == AnimalKind.Turtle) { var turtle=root.AddComponent<TurtleView>();turtle.poses=TurtleAuthoring.Frames();turtle.body=MakeSprite("Body",motion,turtle.poses[0],Vector3.zero,4); }
            if (animal == AnimalKind.Elephant) { var ele=root.AddComponent<ElephantView>();ele.poses=ElephantAuthoring.Frames();ele.body=MakeSprite("Body",motion,ele.poses[0],Vector3.zero,4); }
            foreach (var part in parts)
            {
                if (part.animal != id) continue;
                var bone = Child(part.part, motion); bone.localPosition = new Vector3((part.anchor[0] - 80) / 80, (145 - part.anchor[1]) / 80);
                var sr = bone.gameObject.AddComponent<SpriteRenderer>(); sr.sprite = Sprite(part.name); sr.sharedMaterial = material;
                sr.sortingOrder = part.part == "BackLeg" || part.part == "FarLeg" || part.part == "LeftArm" ? 0 : part.part == "Body" ? 2 : part.part == "Neck" ? 3 : part.part == "Head" ? 5 : 4;
                bones[part.part] = bone;
            }
            if (animal == AnimalKind.Giraffe && bones.TryGetValue("Neck", out Transform neck)) bones["Head"].SetParent(neck, true);
            var controllerPath = Root + "/Animations/" + animal + ".controller";
            var animatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (animatorController == null) animatorController = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            if (animatorController.layers.Length == 0) animatorController.AddLayer("Base Layer");
            var machine = animatorController.layers[0].stateMachine;
            foreach (var state in machine.states) machine.RemoveState(state.state);
            var motions = new[] { "Idle", "Run", "Attack", "Dash", "Skill", "Cast", "Ultimate", "Aim", "Kick", "Hit" };
            foreach (var state in motions)
            {
                var clip = BuildClip(animal, state, view.facing);
                var node = machine.AddState(state); node.motion = clip; node.writeDefaultValues = false;
                if (state == "Idle") machine.defaultState = node;
            }
            EditorUtility.SetDirty(machine); EditorUtility.SetDirty(animatorController);
            view.animator = view.facing.gameObject.AddComponent<Animator>(); view.animator.runtimeAnimatorController = animatorController; view.animator.applyRootMotion = false; view.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/" + animal + ".prefab"); UnityEngine.Object.DestroyImmediate(root);
            return prefab.GetComponent<AnimalView>();
        }
        static AnimationClip BuildClip(AnimalKind animal, string state, Transform rig)
        {
            float duration = state switch { "Idle" => 1.2f, "Run" => .44f, "Attack" => .4f, "Dash" => .24f, "Cast" => .7f, "Aim" => 1.8f, "Kick" => .75f, "Hit" => .25f, "Skill" => animal == AnimalKind.Penguin ? 1.6f : animal == AnimalKind.Giraffe ? .65f : .34f, "Ultimate" => animal == AnimalKind.Giraffe ? .6f : .8f, _ => 1 };
            string path = Root + "/Animations/" + animal + "_" + state + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
            clip.ClearCurves(); clip.name = animal + "_" + state; clip.frameRate = 30;
            foreach (Transform bone in rig.GetComponentsInChildren<Transform>())
            {
                if (bone == rig) continue;
                string binding = AnimationUtility.CalculateTransformPath(bone, rig);
                Vector3 position = bone.localPosition;
                Curve(clip, binding, "m_LocalPosition.x", duration, position.x, position.x, position.x, position.x, position.x);
                Curve(clip, binding, "m_LocalPosition.y", duration, position.y, position.y, position.y, position.y, position.y);
                Curve(clip, binding, "m_LocalScale.x", duration, 1, 1, 1, 1, 1);
                Curve(clip, binding, "m_LocalScale.y", duration, 1, 1, 1, 1, 1);
                Curve(clip, binding, "localEulerAnglesRaw.z", duration, 0, 0, 0, 0, 0);
            }
            void Rotate(string bone, params float[] values) { string b = FindPath(rig, bone); if (b != null) Curve(clip, b, "localEulerAnglesRaw.z", duration, values); }
            void Scale(string bone, string axis, params float[] values) { string b = FindPath(rig, bone); if (b != null) Curve(clip, b, "m_LocalScale." + axis, duration, values); }
            void Offset(string bone, string axis, params float[] values)
            {
                string b = FindPath(rig, bone); if (b == null) return; var t = rig.Find(b); float original = axis == "x" ? t.localPosition.x : t.localPosition.y;
                float[] final = Array.ConvertAll(values, v => original + v); Curve(clip, b, "m_LocalPosition." + axis, duration, final);
            }
            switch (state)
            {
                case "Idle": Scale("Body", "y", 1, 1.015f, 1.025f, 1.015f, 1); Rotate("Head", 0, -2, 0, 2, 0); Rotate("LeftArm", 0, 4, 0, -4, 0); break;
                case "Run":
                    Offset("Motion", "y", 0, .07f, 0, .07f, 0); Rotate("LeftFoot", -24, 0, 24, 0, -24); Rotate("RightFoot", 24, 0, -24, 0, 24);
                    Rotate("BackLeg", 24, 0, -24, 0, 24); Rotate("FarLeg", -24, 0, 24, 0, -24); Rotate("Head", -3, 2, 4, 0, -3); Rotate("LeftArm", -18, 0, 18, 0, -18); Rotate("RightArm", 18, 0, -18, 0, 18); break;
                case "Attack":
                    Offset("Motion", "x", 0, -.12f, .28f, .1f, 0); Scale("Motion", "x", 1, .9f, 1.15f, 1.05f, 1); Scale("Motion", "y", 1, 1.05f, .86f, .95f, 1);
                    Rotate("Head", 0, 22, -38, -10, 0); Rotate("Neck", 0, 18, -28, -8, 0); Rotate("Body", 0, 9, -15, -5, 0);
                    Rotate("RightFoot", 0, 20, -40, -10, 0); Rotate("LeftArm", 0, -25, 50, 10, 0); Rotate("RightArm", 0, 25, -50, -10, 0); break;
                case "Dash":
                    Scale("Motion", "x", 1, 1.22f, 1.22f, 1.1f, 1); Scale("Motion", "y", 1, .75f, .75f, .9f, 1); Rotate("Motion", 0, -12, -12, -8, 0); Rotate("LeftFoot", 0, 35, -35, 20, 0); Rotate("RightFoot", 0, -35, 35, -20, 0); break;
                case "Skill":
                    if (animal == AnimalKind.Goat) { Rotate("Head", 18, -42, -42, -25, 0); Rotate("Body", 5, -12, -12, -5, 0); Scale("Motion", "y", 1, .82f, .82f, .92f, 1); }
                    else if (animal == AnimalKind.Penguin) { Rotate("Motion", 0, -76, -82, -75, 0); Offset("Motion", "y", 0, -.2f, -.2f, -.18f, 0); Rotate("LeftArm", 0, -50, -35, -50, 0); Rotate("RightArm", 0, 55, 35, 55, 0); Rotate("LeftFoot", 0, 45, 30, 45, 0); }
                    else if (animal == AnimalKind.Rabbit) { Offset("Motion", "y", 0, -.12f, .25f, .08f, 0); Rotate("LeftFoot", 0, 45, -55, -15, 0); Rotate("RightFoot", 0, 35, -65, -15, 0); Rotate("Head", 0, 12, -18, -8, 0); Scale("Body", "y", 1, .75f, 1.15f, 1, 1); }
                    else { Rotate("Neck", 0, 55, -80, -25, 0); Rotate("Head", 0, 15, -30, -10, 0); Rotate("Body", 0, 10, -20, -5, 0); Offset("Motion", "x", 0, -.08f, .18f, .06f, 0); }
                    break;
                case "Cast": Scale("Motion", "x", 1, 1.06f, 1.12f, 1.08f, 1); Scale("Motion", "y", 1, .9f, .85f, .95f, 1); Rotate("Head", 0, 10, 18, 8, 0); Rotate("LeftArm", 0, -25, -55, -40, 0); Rotate("RightArm", 0, 25, 55, 40, 0); break;
                case "Ultimate":
                    if (animal == AnimalKind.Giraffe)
                    {
                        // Rotate a splayed prone pose in the ground plane, not an upright silhouette.
                        // Projection stays outside the spinning pivot so the orbit remains flat.
                        Scale("Ground plane", "y", .48f, .48f);
                        Offset("Ground plane", "y", .10f, .10f);
                        Scale("Motion", "x", 1.2f, 1.2f); Scale("Motion", "y", 1.2f, 1.2f);
                        Offset("Body", "x", .10f, .10f); Offset("Body", "y", -.4375f, -.4375f);
                        Scale("Body", "y", .72f, .72f);
                        Offset("Neck", "y", -.40f, -.40f); Rotate("Neck", -82, -82);
                        Scale("Neck", "y", 1.15f, 1.15f); Rotate("Head", 12, 12);
                        Offset("BackLeg", "y", -.20f, -.20f); Rotate("BackLeg", -115, -115);
                        Offset("FarLeg", "y", -.20f, -.20f); Rotate("FarLeg", 135, 135);
                        Offset("LeftFoot", "y", -.36f, -.36f); Rotate("LeftFoot", -55, -55);
                        Offset("RightFoot", "y", -.36f, -.36f); Rotate("RightFoot", 60, 60);
                        var spin = AnimationCurve.Linear(0, 0, duration, -360);
                        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(FindPath(rig, "Motion"), typeof(Transform), "localEulerAnglesRaw.z"), spin);
                    }
                    else if (animal == AnimalKind.Goat) { Rotate("Head", -40, -44, -40, -44, -40); Rotate("Motion", -12, -15, -12, -15, -12); Scale("Motion", "x", 1.12f, 1.2f, 1.12f, 1.2f, 1.12f); Rotate("LeftFoot", -30, 30, -30, 30, -30); Rotate("RightFoot", 30, -30, 30, -30, 30); }
                    else { Rotate("Motion", 0, -45, -180, -325, -360); Rotate("LeftArm", 0, -60, -80, -60, 0); Rotate("RightArm", 0, 60, 80, 60, 0); Offset("Motion", "y", 0, .2f, .35f, .2f, 0); }
                    break;
                case "Aim": Offset("Motion", "y", 0, .65f, .8f, .75f, .8f); Rotate("RightFoot", 0, 55, 65, 60, 65); Rotate("LeftFoot", 0, -20, -25, -20, -25); Rotate("Body", 0, 15, 20, 15, 20); Rotate("Head", 0, -5, -10, -5, -10); break;
                case "Kick": Offset("Motion", "y", .8f, 1.2f, .6f, -.08f, 0); Rotate("Motion", 0, 18, -35, -10, 0); Rotate("RightFoot", 60, 25, -100, -40, 0); Rotate("LeftFoot", -20, -45, 35, 10, 0); Scale("Body", "y", 1, 1.1f, 1, .8f, 1); break;
                case "Hit": Rotate("Motion", 0, 18, -12, 6, 0); Scale("Motion", "x", 1, .8f, 1.1f, .95f, 1); Scale("Motion", "y", 1, 1.15f, .9f, 1.03f, 1); break;
            }
            if ((animal == AnimalKind.Rudolph || animal == AnimalKind.Unicorn || animal == AnimalKind.Cat || animal == AnimalKind.Fox || animal == AnimalKind.Monkey || animal == AnimalKind.Trex || animal == AnimalKind.Turtle || animal == AnimalKind.Octopus || animal == AnimalKind.Elephant) && (state == "Ultimate" || state == "Skill" || state == "Cast" || (animal == AnimalKind.Elephant && (state == "Aim" || state == "Kick")))) { Rotate("Motion", 0, 0, 0, 0, 0); Offset("Motion", "x", 0, 0, 0, 0, 0); Offset("Motion", "y", 0, 0, 0, 0, 0); Scale("Motion", "x", 1, 1, 1, 1, 1); Scale("Motion", "y", 1, 1, 1, 1, 1); }
            if (animal == AnimalKind.Goat)
            {
                switch (state)
                {
                    case "Run":
                        Offset("Motion", "y", 0, .09f, 0, .09f, 0);
                        Rotate("Body", -3, 2, -3, 2, -3); Rotate("Head", -7, -2, -7, -2, -7);
                        Rotate("LeftFoot", -32, 0, 32, 0, -32); Rotate("RightFoot", 32, 0, -32, 0, 32); break;
                    case "Attack":
                        // Charge supplies anticipation. Release hits immediately, without a visual lunge.
                        Offset("Motion", "x", 0, 0, 0, 0, 0);
                        Scale("Motion", "x", 1.08f, 1.03f, .97f, 1, 1); Scale("Motion", "y", .86f, .92f, 1.04f, 1, 1);
                        Rotate("Head", -44, -34, 10, -4, 0); Rotate("Body", -8, -5, 4, -2, 0);
                        Rotate("BackLeg", -20, -12, 8, 0, 0); Rotate("RightFoot", 18, 10, -8, 0, 0); break;
                    case "Skill":
                        Rotate("Head", -24, -48, -40, -18, 0); Rotate("Body", -5, -13, -9, -3, 0);
                        Scale("Motion", "x", 1.02f, 1.17f, 1.12f, 1.04f, 1); Scale("Motion", "y", .92f, .78f, .83f, .95f, 1);
                        Rotate("BackLeg", 26, 44, 20, -10, 0); Rotate("FarLeg", -15, -35, -15, 10, 0);
                        Rotate("LeftFoot", 18, 35, 12, -10, 0); Rotate("RightFoot", -18, -35, -12, 10, 0); break;
                    case "Cast":
                        Offset("Motion", "y", 0, -.05f, -.12f, -.10f, -.10f);
                        Rotate("Head", 0, 8, -20, -28, -28); Rotate("Body", 0, 3, -6, -6, -6);
                        Rotate("BackLeg", 0, -24, 12, -24, 0); Rotate("LeftFoot", 0, -18, 8, -18, 0); break;
                    case "Ultimate":
                        Rotate("Head", -46, -49, -46, -49, -46); Rotate("Body", -10, -12, -10, -12, -10);
                        Offset("Motion", "y", -.08f, -.04f, -.08f, -.04f, -.08f);
                        Scale("Motion", "x", 1.16f, 1.22f, 1.16f, 1.22f, 1.16f); Scale("Motion", "y", .82f, .78f, .82f, .78f, .82f);
                        Rotate("BackLeg", -40, 35, -40, 35, -40); Rotate("FarLeg", 35, -40, 35, -40, 35); break;
                    case "Hit":
                        Rotate("Head", 16, 28, -14, 6, 0); Rotate("Body", 8, 15, -8, 4, 0);
                        Rotate("BackLeg", -18, -30, 18, -8, 0); Rotate("FarLeg", 18, 30, -18, 8, 0); break;
                }
            }
            if (animal == AnimalKind.Penguin)
            {
                switch (state)
                {
                    case "Run":
                        Rotate("Motion", -7, 0, 7, 0, -7); Offset("Motion", "y", 0, .055f, 0, .055f, 0);
                        Rotate("LeftArm", -14, -5, 12, -5, -14); Rotate("RightArm", 12, -5, -14, -5, 12);
                        Rotate("LeftFoot", -30, 0, 30, 0, -30); Rotate("RightFoot", 30, 0, -30, 0, 30); break;
                    case "Cast":
                        Scale("Motion", "x", 1, 1.08f, 1.14f, 1.12f, 1.12f); Scale("Motion", "y", 1, .9f, .82f, .85f, .85f);
                        Rotate("LeftArm", 0, -35, -70, -62, -62); Rotate("RightArm", 0, 35, 70, 62, 62);
                        Rotate("LeftFoot", 0, -12, -20, -18, -18); Rotate("RightFoot", 0, 12, 20, 18, 18); break;
                    case "Attack":
                        Offset("Motion", "x", 0, 0, 0, 0, 0); Rotate("Motion", -14, -8, 7, -3, 0);
                        Scale("Motion", "x", 1.16f, 1.08f, .94f, 1.02f, 1); Scale("Motion", "y", .83f, .9f, 1.08f, .98f, 1);
                        Rotate("LeftArm", 42, 18, -28, -8, 0); Rotate("RightArm", -42, -18, 28, 8, 0); break;
                    case "Skill":
                        // Hold the belly-down pose until slide ends; no mid-slide stand-up.
                        Scale("Ground plane", "y", .55f, .55f); Offset("Ground plane", "y", .08f, .08f);
                        Rotate("Motion", -76, -82, -78, -82, -78); Offset("Motion", "y", .03f, .03f, .03f, .03f, .03f);
                        Scale("Motion", "y", .8f, .8f, .8f, .8f, .8f);
                        Rotate("LeftArm", -58, -38, -58, -38, -58); Rotate("RightArm", 58, 38, 58, 38, 58);
                        Rotate("LeftFoot", 55, 45, 55, 45, 55); Rotate("RightFoot", 35, 50, 35, 50, 35); break;
                    case "Ultimate":
                        // Recoil from firing the two ice penguins; the shooter does not somersault.
                        Rotate("Motion", 12, 8, -8, 3, 0); Offset("Motion", "x", -.12f, -.08f, .03f, 0, 0);
                        Offset("Motion", "y", .03f, .09f, .02f, 0, 0);
                        Scale("Motion", "x", .9f, .94f, 1.08f, 1.02f, 1); Scale("Motion", "y", 1.08f, 1.05f, .92f, .98f, 1);
                        Rotate("LeftArm", -80, -60, 30, 10, 0); Rotate("RightArm", 80, 60, -30, -10, 0);
                        Rotate("LeftFoot", -22, -12, 8, 0, 0); Rotate("RightFoot", 22, 12, -8, 0, 0); break;
                    case "Hit":
                        Rotate("Motion", 8, 20, -12, 6, 0); Rotate("LeftArm", -30, -65, 20, -10, 0); Rotate("RightArm", 30, 65, -20, 10, 0); break;
                }
            }
            if (animal == AnimalKind.Rabbit)
            {
                switch (state)
                {
                    case "Run":
                        Offset("Motion", "y", 0, .16f, 0, .16f, 0); Scale("Body", "y", .93f, 1.08f, .93f, 1.08f, .93f);
                        Rotate("Head", 6, -8, 6, -8, 6); Rotate("LeftFoot", 30, -40, 30, -40, 30); Rotate("RightFoot", 20, -30, 20, -30, 20); break;
                    case "Dash": case "Skill":
                        Rotate("Motion", -10, -15, -12, -5, 0); Offset("Motion", "y", -.08f, .10f, .14f, .05f, 0);
                        Scale("Body", "x", 1.12f, 1.2f, 1.12f, 1.04f, 1); Scale("Body", "y", .76f, .82f, .9f, 1.05f, 1);
                        Rotate("Head", 20, 28, 18, -8, 0); Rotate("LeftFoot", 45, -65, -40, 15, 0); Rotate("RightFoot", 35, -55, -30, 10, 0);
                        Rotate("LeftArm", -25, -55, -40, -10, 0); Rotate("RightArm", 25, 55, 40, 10, 0); break;
                    case "Cast":
                        Offset("Motion", "y", 0, -.12f, -.2f, -.16f, -.16f); Scale("Body", "y", 1, .85f, .7f, .74f, .74f);
                        Rotate("Head", 0, 8, 14, 10, 10); Rotate("LeftFoot", 0, 25, 45, 40, 40); Rotate("RightFoot", 0, -20, -35, -30, -30); break;
                    case "Attack":
                        Offset("Motion", "x", 0, 0, 0, 0, 0); Rotate("Head", -24, -14, 12, -5, 0);
                        Rotate("LeftFoot", 25, 10, -15, 5, 0); Rotate("RightFoot", -25, -10, 15, -5, 0); break;
                    case "Aim":
                        Offset("Motion", "y", .12f, .85f, .90f, .85f, .90f);
                        Rotate("Head", -10, -18, -10, -14, -10); Rotate("RightFoot", -20, 60, 70, 65, 70);
                        Rotate("LeftFoot", 10, -35, -40, -35, -40); Rotate("LeftArm", -20, -55, -45, -55, -45); Rotate("RightArm", 20, 45, 35, 45, 35); break;
                    case "Kick":
                        Offset("Motion", "y", .85f, 1.05f, .45f, -.1f, 0); Rotate("Motion", 12, -18, -32, 8, 0);
                        Rotate("RightFoot", 65, -100, -85, 25, 0); Rotate("LeftFoot", -35, -55, -30, 20, 0);
                        Rotate("Head", -12, -24, 10, 15, 0); Scale("Body", "y", 1.05f, 1.15f, 1, .72f, 1); break;
                    case "Hit": Rotate("Head", 12, 28, -18, 8, 0); Rotate("LeftArm", -20, -55, 25, -8, 0); Rotate("RightArm", 20, 55, -25, 8, 0); break;
                }
            }
            var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = state == "Idle" || state == "Run" || (state == "Ultimate" && (animal == AnimalKind.Goat || animal == AnimalKind.Giraffe)); AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip); return clip;
        }
        static string FindPath(Transform rig, string name)
        {
            foreach (Transform t in rig.GetComponentsInChildren<Transform>()) if (t.name == name) return AnimationUtility.CalculateTransformPath(t, rig); return null;
        }
        [MenuItem("Animal Football/Rebuild Giraffe Ground Spin")]
        public static void RebuildGiraffe()
        {
            parts = JsonUtility.FromJson<RigManifest>("{\"items\":" + File.ReadAllText(Root + "/Art/rig-manifest.json") + "}").items;
            material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/SpriteUnlit.mat");
            circle = Sprite("circle"); ring = Sprite("ring");
            BuildAnimal(AnimalKind.Giraffe); AssetDatabase.SaveAssets();
            ArenaValidation.Animations();
        }
        [MenuItem("Animal Football/Rebuild Goat Polish")]
        public static void RebuildGoat()
        {
            parts = JsonUtility.FromJson<RigManifest>("{\"items\":" + File.ReadAllText(Root + "/Art/rig-manifest.json") + "}").items;
            material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/SpriteUnlit.mat");
            circle = Sprite("circle"); ring = Sprite("ring");
            BuildAnimal(AnimalKind.Goat); AssetDatabase.SaveAssets(); ArenaValidation.Animations();
        }
        static void Curve(AnimationClip clip, string path, string property, float duration, params float[] values)
        {
            var keys = new Keyframe[values.Length];
            for (int i = 0; i < values.Length; i++) keys[i] = new Keyframe(duration * i / (values.Length - 1), values[i]);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property), new AnimationCurve(keys));
        }
        [MenuItem("Animal Football/Rebuild Penguin Polish")]
        public static void RebuildPenguin()
        {
            parts = JsonUtility.FromJson<RigManifest>("{\"items\":" + File.ReadAllText(Root + "/Art/rig-manifest.json") + "}").items;
            material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/SpriteUnlit.mat");
            circle = Sprite("circle"); ring = Sprite("ring");
            BuildAnimal(AnimalKind.Penguin); AssetDatabase.SaveAssets(); ArenaValidation.Animations();
        }
        [MenuItem("Animal Football/Rebuild Rabbit Polish")]
        public static void RebuildRabbit()
        {
            parts = JsonUtility.FromJson<RigManifest>("{\"items\":" + File.ReadAllText(Root + "/Art/rig-manifest.json") + "}").items;
            material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/SpriteUnlit.mat");
            circle = Sprite("circle"); ring = Sprite("ring");
            BuildAnimal(AnimalKind.Rabbit); AssetDatabase.SaveAssets(); ArenaValidation.Animations();
        }
        static Transform Child(string name, Transform parent)
        {
            var go = new GameObject(name); if (parent != null) go.transform.SetParent(parent, false); return go.transform;
        }
        [MenuItem("Animal Football/Rebuild Dedicated Ground Poses")]
        public static void RebuildGroundPoses()
        {
            AssetDatabase.Refresh();
            parts = JsonUtility.FromJson<RigManifest>("{\"items\":" + File.ReadAllText(Root + "/Art/rig-manifest.json") + "}").items;
            ImportArt(); material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/SpriteUnlit.mat"); circle = Sprite("circle"); ring = Sprite("ring");
            BuildAnimal(AnimalKind.Penguin); BuildAnimal(AnimalKind.Giraffe); AssetDatabase.SaveAssets();
        }
        static Sprite Sprite(string name) { if(name=="rudolph")return RudolphAuthoring.Frames()[0];if(name=="rudolph-ultimate")return AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Resources/Cutins/rudolph-character.png"); if(name=="unicorn")return UnicornAuthoring.Frames()[0];if(name=="unicorn-ultimate")return AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Resources/Cutins/unicorn-character.png");if(name=="cat")return CatAuthoring.Frames()[0];if(name=="cat-ultimate")return AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Resources/Cutins/cat-character.png");if(name=="fox")return FoxAuthoring.Frames()[0];if(name=="fox-ultimate")return AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Resources/Cutins/fox-character.png");if(name=="monkey")return MonkeyAuthoring.Frames()[0];if(name=="monkey-ultimate")return AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Resources/Cutins/monkey-character.png");if(name=="trex")return TrexAuthoring.Frames()[0];if(name=="trex-ultimate")return AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Resources/Cutins/trex-character.png"); if(name=="turtle")return TurtleAuthoring.Frames()[0];if(name=="turtle-ultimate")return AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Resources/Cutins/turtle-character.png"); if(name=="elephant")return ElephantAuthoring.Frames()[0];if(name=="elephant-ultimate")return AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Resources/Cutins/elephant-character.png");if(name=="octopus")return OctopusAuthoring.Frames()[0];if(name=="octopus-ultimate")return AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Resources/Cutins/octopus-character.png"); return AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/" + name + ".png"); }
        static SpriteRenderer MakeSprite(string name, Transform parent, Sprite sprite, Vector3 position, int order)
        {
            var t = Child(name, parent); t.localPosition = position; var sr = t.gameObject.AddComponent<SpriteRenderer>(); sr.sprite = sprite; sr.sharedMaterial = material; sr.sortingOrder = order; return sr;
        }

        static ArenaUI BuildUI(ArenaController arena)
        {
            var canvasObject = new GameObject("Game UI - editable Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1400, 760); scaler.matchWidthOrHeight = .5f;
            var ui = canvasObject.AddComponent<ArenaUI>(); var root = (RectTransform)canvas.transform;
            ui.portraits = new Sprite[AnimalInfo.Ids.Length]; ui.cutinSprites = new Sprite[AnimalInfo.Ids.Length]; for (int i = 0; i < AnimalInfo.Ids.Length; i++) { ui.portraits[i] = Sprite(AnimalInfo.Ids[i]); ui.cutinSprites[i] = Sprite(AnimalInfo.Ids[i] + "-ultimate"); }
            var lobby = Panel("Lobby", root, new Vector2(1170, 620), Vector2.zero, new Color(.97f, .98f, .9f, .96f)); ui.lobby = lobby.gameObject;
            Label("Brand", lobby, "와일드 킥", 52, new Vector2(-340, 225), new Vector2(440, 80), Ink, TextAnchor.MiddleLeft);
            Label("Subtitle", lobby, "작은 발로, 큰 한 방.", 32, new Vector2(-340, 150), new Vector2(440, 60), Green, TextAnchor.MiddleLeft);
            Label("Intro", lobby, "동물의 특별한 스킬로 즐기는 축구 대전\nUnity 2D · 모바일 터치 / PC 키보드", 20, new Vector2(-340, 85), new Vector2(440, 70), Ink, TextAnchor.MiddleLeft);
            ui.practice = Button("AI practice", lobby, "AI와 연습 경기", new Vector2(-340, -15), new Vector2(440, 65), new Color(1, .81f, .32f));
            ui.motionLab = Button("Motion lab", lobby, "모션 연습 · 궁극기 바로 체험", new Vector2(-340, -95), new Vector2(440, 65), new Color(.73f, .9f, .82f));
            ui.localVersus = Button("Local two players", lobby, "한 PC에서 2인 대전", new Vector2(-340, -175), new Vector2(440, 60), new Color(.87f, .92f, .78f));
            ui.online = Button("Online", lobby, "로그인 · 온라인 대전", new Vector2(-340, -250), new Vector2(440, 55), Green, Cream);
            ui.accountLabel = ui.online.GetComponentInChildren<Text>();
            Label("Roster title", lobby, "오늘의 선수", 27, new Vector2(235, 240), new Vector2(550, 50), Ink);
            ui.animalButtons = new Button[AnimalInfo.Ids.Length]; ui.animalBorders = new Image[AnimalInfo.Ids.Length];
            for (int i = 0; i < AnimalInfo.Ids.Length; i++)
            {
                float x = 30 + i * 140;
                var b = Button(AnimalInfo.Names[i], lobby, "", new Vector2(x, 110), new Vector2(126, 170), new Color(.88f, .93f, .81f));
                ui.animalButtons[i] = b; ui.animalBorders[i] = b.GetComponent<Image>();
                Picture("Portrait", b.transform, ui.portraits[i], new Vector2(0, 16), new Vector2(118, 118), Color.white);
                Label("Name", b.transform, AnimalInfo.Names[i], 21, new Vector2(0, -62), new Vector2(120, 35), Ink);
            }
            ui.animalName = Label("Selected animal", lobby, "염소", 32, new Vector2(240, -25), new Vector2(510, 45), Ink, TextAnchor.MiddleLeft);
            ui.skillDescription = Label("Skill name", lobby, "일반 스킬 · 들이받기", 24, new Vector2(240, -85), new Vector2(510, 40), Green, TextAnchor.MiddleLeft);
            ui.ultimateDescription = Label("Ultimate name", lobby, "궁극기 · 사탄화", 24, new Vector2(240, -130), new Vector2(510, 40), Ink, TextAnchor.MiddleLeft);
            ui.animalHelp = Label("Animal help", lobby, "", 19, new Vector2(240, -210), new Vector2(510, 105), Ink, TextAnchor.MiddleLeft);
            ui.help = Button("Help", root, "조작 도움말", new Vector2(-560, 348), new Vector2(180, 45), Green, Cream);
            ui.coins = Label("Coins", root, "0 C", 24, new Vector2(545, 348), new Vector2(150, 40), Cream);

            var hud = Rect("Match HUD", root, Vector2.zero, Vector2.zero); Stretch(hud); ui.hud = hud.gameObject;
            var board = Panel("Scoreboard", hud, new Vector2(450, 80), new Vector2(0, -55), new Color(.08f, .22f, .17f, .92f)); Anchor(board, .5f, 1);
            ui.score = Label("Score", board, "0   :   0", 38, new Vector2(-60, -4), new Vector2(240, 55), Cream);
            ui.timer = Label("Time", board, "02:00", 28, new Vector2(145, -8), new Vector2(130, 45), Cream);
            ui.modeLabel = Label("Mode", board, "PRACTICE", 13, new Vector2(0, 25), new Vector2(410, 22), new Color(.85f, .93f, .7f));
            ui.back = Button("Back to lobby", hud, "로비", new Vector2(75, -45), new Vector2(110, 45), Green, Cream); Anchor((RectTransform)ui.back.transform, 0, 1);
            ui.controlsHint = Label("Controls hint", hud, "", 15, new Vector2(0, 21), new Vector2(1100, 30), Cream); Anchor((RectTransform)ui.controlsHint.transform, .5f, 0);
            ui.motionLabel = Label("Current motion", hud, "", 18, new Vector2(0, -115), new Vector2(1100, 35), Cream); Anchor((RectTransform)ui.motionLabel.transform, .5f, 1);
            var joystick = Picture("Movement joystick", hud, ring, new Vector2(200, 185), new Vector2(230, 230), new Color(.93f, 1, .83f, .6f)); Anchor((RectTransform)joystick.transform, 0, 0); joystick.raycastTarget = true;
            var fill = Picture("Base", joystick.transform, circle, Vector2.zero, new Vector2(222, 222), new Color(.93f, 1, .83f, .16f));
            var handle = Picture("Handle", joystick.transform, circle, Vector2.zero, new Vector2(112, 112), new Color(.94f, 1, .87f, .65f));
            ui.joystick = joystick.gameObject.AddComponent<ArenaJoystick>(); ui.joystick.handle = (RectTransform)handle.transform;
            ui.ultimate = Action(hud, "Ultimate", "궁극기", "ult", new Vector2(-265, 285), 135, new Color(1, .79f, .27f), Ink);
            ui.skill = Action(hud, "Skill", "스킬", "skill", new Vector2(-105, 260), 125, new Color(0, .7f, .63f), Color.white);
            ui.dash = Action(hud, "Dash", "대쉬", "dash", new Vector2(-270, 125), 130, new Color(.1f, .46f, .95f), Color.white);
            ui.bump = Action(hud, "Headbutt", "박치기", "bump", new Vector2(-105, 100), 155, new Color(1, .39f, .3f), Color.white);
            ui.charge = Button("Charge ultimate", hud, "궁극기 충전", new Vector2(-100, 65), new Vector2(170, 40), Green, Cream); Anchor((RectTransform)ui.charge.transform, .5f, 0);
            ui.bringBall = Button("Bring ball", hud, "공 가져오기", new Vector2(100, 65), new Vector2(170, 40), Green, Cream); Anchor((RectTransform)ui.bringBall.transform, .5f, 0);
            hud.gameObject.SetActive(false);

            var cutin = Panel("Ultimate cut-in", root, new Vector2(1600, 320), Vector2.zero, new Color(.09f, .12f, .2f, .97f)); ui.cutin = cutin.gameObject;
            ui.cutinPortrait = Picture("Ultimate artwork", cutin, ui.cutinSprites[0], new Vector2(-300, 0), new Vector2(760, 330), Color.white);
            ui.ultAnimal = Label("Animal title", cutin, "염소 · ULTIMATE", 27, new Vector2(320, 75), new Vector2(500, 55), new Color(1, .85f, .5f));
            ui.ultName = Label("Ultimate title", cutin, "사탄화", 74, new Vector2(320, -10), new Vector2(600, 130), Cream); cutin.gameObject.SetActive(false);

            var online = Panel("Account and Online", root, new Vector2(720, 650), Vector2.zero, Cream); ui.onlinePanel = online.gameObject;
            Label("Title", online, "함께하면 더 와일드하게", 32, new Vector2(0, 270), new Vector2(650, 60), Ink);
            ui.accountClose = Button("Close online", online, "닫기", new Vector2(280, 280), new Vector2(90, 40), new Color(.84f, .9f, .78f));
            ui.username = Input("Username", online, "아이디: 영문·숫자 3~20자", new Vector2(-170, 190), new Vector2(300, 55));
            ui.password = Input("Password", online, "비밀번호: 8자 이상", new Vector2(165, 190), new Vector2(300, 55)); ui.password.contentType = InputField.ContentType.Password;
            ui.login = Button("Login", online, "로그인", new Vector2(-225, 115), new Vector2(180, 48), Green, Cream);
            ui.register = Button("Register", online, "회원가입", new Vector2(-20, 115), new Vector2(180, 48), new Color(1, .83f, .4f));
            ui.logout = Button("Logout", online, "로그아웃", new Vector2(190, 115), new Vector2(180, 48), new Color(.83f, .9f, .77f));
            ui.room = Input("Room code", online, "친구의 6자리 방 코드", new Vector2(-120, 30), new Vector2(380, 55));
            ui.joinRoom = Button("Join room", online, "입장", new Vector2(220, 30), new Vector2(170, 55), Green, Cream);
            ui.createRoom = Button("Create room", online, "새 방 만들기", new Vector2(0, -45), new Vector2(620, 55), new Color(1, .83f, .4f));
            ui.onlineStatus = Label("Connection status", online, "Editor에서는 먼저 web 서버를 실행해주세요.", 20, new Vector2(0, -118), new Vector2(620, 85), Ink);
            ui.unlock = Button("Unlock selected animal", online, "해금", new Vector2(-160, -205), new Vector2(300, 50), new Color(.8f, .9f, .75f));
            ui.shop = Button("Demo shop", online, "체험 코인 상점", new Vector2(165, -205), new Vector2(300, 50), new Color(.8f, .9f, .75f));
            Label("Data note", online, "계정·전적·플레이 이벤트 저장 / 가입 보상 150 C\n기본 동물: 염소·펭귄 / 토끼 300 C · 기린 450 C", 16, new Vector2(0, -275), new Vector2(650, 65), Ink); online.gameObject.SetActive(false);

            var shop = Panel("Demo shop panel", root, new Vector2(700, 430), Vector2.zero, Cream); ui.shopPanel = shop.gameObject;
            Label("Title", shop, "체험 코인 상점", 34, new Vector2(0, 155), new Vector2(600, 60), Ink);
            ui.shopClose = Button("Close shop", shop, "닫기", new Vector2(280, 170), new Vector2(90, 40), new Color(.84f, .9f, .78f));
            ui.ad = Button("Demo ad", shop, "5초 더미 광고 · +50 C", new Vector2(0, 65), new Vector2(600, 60), new Color(.73f, .9f, .82f));
            ui.payment = Button("Demo purchase", shop, "모의 결제 실행 · +300 C", new Vector2(0, -15), new Vector2(600, 60), new Color(1, .83f, .4f));
            ui.shopStatus = Label("Shop status", shop, "실제 광고·과금 없음", 21, new Vector2(0, -110), new Vector2(620, 95), Ink); shop.gameObject.SetActive(false);

            var result = Panel("Match result", root, new Vector2(700, 420), Vector2.zero, Cream); ui.resultPanel = result.gameObject;
            ui.resultTitle = Label("Result title", result, "경기 종료", 38, new Vector2(0, 130), new Vector2(650, 70), Ink);
            ui.resultScore = Label("Final score", result, "0 : 0", 64, new Vector2(0, 30), new Vector2(600, 90), Green);
            ui.resultReward = Label("Reward", result, "", 21, new Vector2(0, -65), new Vector2(650, 55), Ink);
            ui.resultHome = Button("Return to lobby", result, "라커룸으로 돌아가기", new Vector2(0, -145), new Vector2(550, 60), new Color(1, .83f, .4f)); result.gameObject.SetActive(false);

            var help = Panel("Help panel", root, new Vector2(900, 520), Vector2.zero, Cream); ui.helpPanel = help.gameObject;
            Label("Title", help, "발은 작아도, 한 방은 크게!", 36, new Vector2(0, 185), new Vector2(850, 70), Ink);
            Label("Instructions", help, "이동 WASD / 방향키 · 대쉬 SPACE · 박치기 Q · 스킬 E · 궁극기 R\n\n공 가까이에서 박치기하면 강하게 슛해요.\n토끼 궁극기: 공 가까이에서 R → 마우스·터치로 조준 → R로 발사\n궁극기 컷인 중에는 경기 시간과 공·선수가 함께 멈춰요.\n\n로컬 2인: P1 WASD + Q / SPACE / E / R\nP2 방향키 + J / K / L / U (토끼 조준도 방향키)", 23, new Vector2(0, -10), new Vector2(820, 330), Ink, TextAnchor.MiddleLeft);
            ui.helpClose = Button("Close help", help, "알겠어요", new Vector2(0, -210), new Vector2(350, 55), Green, Cream); help.gameObject.SetActive(false);
            var portrait = Panel("Rotate phone hint", root, new Vector2(880, 65), new Vector2(0, 240), new Color(.08f, .2f, .15f, .9f)); ui.portraitWarning = portrait.gameObject;
            Label("Hint", portrait, "가로로 돌리면 경기장이 더 넓게 보여요", 28, Vector2.zero, new Vector2(850, 60), Cream); portrait.gameObject.SetActive(false);
            ui.status = Label("Toast and game notices", root, "", 25, new Vector2(0, -320), new Vector2(1100, 70), Cream); ui.status.raycastTarget = false;
            return ui;
        }
        static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform)); var rect = (RectTransform)go.transform; rect.SetParent(parent, false); rect.sizeDelta = size; rect.anchoredPosition = position; return rect;
        }
        static void Anchor(RectTransform rect, float x, float y) { rect.anchorMin = rect.anchorMax = new Vector2(x, y); }
        static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.sizeDelta = Vector2.zero; }
        static RectTransform Panel(string name, Transform parent, Vector2 size, Vector2 position, Color color)
        {
            var r = Rect(name, parent, size, position); var image = r.gameObject.AddComponent<Image>(); image.color = color; return r;
        }
        static Text Label(string name, Transform parent, string content, int size, Vector2 position, Vector2 dimensions, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var r = Rect(name, parent, dimensions, position); var text = r.gameObject.AddComponent<Text>(); text.font = font; text.text = content; text.fontSize = size;
            text.alignment = anchor; text.color = color; text.raycastTarget = false; text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate; return text;
        }
        static Image Picture(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 size, Color color)
        {
            var r = Rect(name, parent, size, position); var img = r.gameObject.AddComponent<Image>(); img.sprite = sprite; img.color = color; img.preserveAspect = true; img.raycastTarget = false; return img;
        }
        static Button Button(string name, Transform parent, string caption, Vector2 position, Vector2 size, Color color, Color? textColor = null)
        {
            var r = Panel(name, parent, size, position, color); var button = r.gameObject.AddComponent<Button>(); button.targetGraphic = r.GetComponent<Image>();
            Label("Label", r, caption, 22, Vector2.zero, size - new Vector2(12, 6), textColor ?? Ink); return button;
        }
        static InputField Input(string name, Transform parent, string placeholder, Vector2 position, Vector2 size)
        {
            var r = Panel(name, parent, size, position, new Color(.9f, .94f, .84f)); var input = r.gameObject.AddComponent<InputField>();
            var text = Label("Text", r, "", 21, Vector2.zero, size - new Vector2(22, 8), Ink, TextAnchor.MiddleLeft);
            var hint = Label("Placeholder", r, placeholder, 18, Vector2.zero, size - new Vector2(22, 8), new Color(.4f, .5f, .35f), TextAnchor.MiddleLeft);
            input.textComponent = text; input.placeholder = hint; input.characterLimit = name == "Password" ? 128 : name == "Room code" ? 6 : 20; return input;
        }
        static ArenaActionButton Action(Transform parent, string name, string caption, string action, Vector2 position, float diameter, Color color, Color textColor)
        {
            var shadow = Picture(name + " shadow", parent, circle, position + new Vector2(0, -7), Vector2.one * diameter, new Color(.15f, .28f, .16f, .5f)); Anchor((RectTransform)shadow.transform, 1, 0);
            var bg = Picture(name, parent, circle, position, Vector2.one * diameter, color); Anchor((RectTransform)bg.transform, 1, 0); bg.raycastTarget = true;
            Picture("Border", bg.transform, ring, Vector2.zero, Vector2.one * diameter, new Color(.17f, .13f, .16f, 1));
            var cool = Picture("Cooldown radial", bg.transform, circle, Vector2.zero, Vector2.one * (diameter - 6), new Color(.06f, .2f, .17f, .5f)); cool.type = Image.Type.Filled; cool.fillMethod = Image.FillMethod.Radial360; cool.fillOrigin = 2; cool.fillAmount = 0;
            Label("Action name", bg.transform, caption, 24, new Vector2(0, -32), new Vector2(diameter, 42), textColor);
            var status = Label("Status", bg.transform, "", 15, new Vector2(0, 35), new Vector2(diameter - 12, 30), textColor);
            var icon = Picture("Action icon", bg.transform, Sprite("ball"), new Vector2(0, 6), new Vector2(48, 48), Color.white);
            if (action == "dash") { icon.gameObject.SetActive(false); Label("Speed", bg.transform, ">>", 33, new Vector2(0, 3), new Vector2(80, 50), textColor); }
            var component = bg.gameObject.AddComponent<ArenaActionButton>(); component.icon = icon; component.action = action; component.cooldown = cool; component.status = status; return component;
        }
        [MenuItem("Animal Football/Validate Gameplay Rules")]
        public static void ValidateRules()
        {
            void Require(bool condition, string message) { if (!condition) throw new Exception("Validation failed: " + message); }
            void Advance(ArenaSimulation sim, float seconds) { for (int i = 0; i < Mathf.CeilToInt(seconds * 60); i++) sim.Tick(1f / 60); }
            float ChargeDistance(float hold)
            {
                var sim = new ArenaSimulation(AnimalKind.Goat, AnimalKind.Penguin); sim.State.players[1].y = 600;
                Require(sim.Action(0, "bump_start"), "charge begins"); Advance(sim, hold); var player = sim.State.players[0]; float start = player.x;
                Require(player.mode == "charge" && player.bumpCharge <= 1, "charge stays capped until release"); Require(sim.Action(0, "bump_release"), "charge releases"); Advance(sim, .4f); return player.x - start;
            }
            float shortBump = ChargeDistance(0), fullBump = ChargeDistance(1);
            var heldCharge = new ArenaSimulation(AnimalKind.Giraffe, AnimalKind.Goat); heldCharge.State.players[1].x = 645;
            heldCharge.Action(1, "bump_start"); Advance(heldCharge, .5f); float storedCharge = heldCharge.State.players[1].bumpCharge;
            heldCharge.Action(0, "skill"); Require(heldCharge.State.players[1].mode == "charge" && heldCharge.State.players[1].bumpCharge >= storedCharge, "hit preserves charge");
            heldCharge.Action(1, "bump_release"); heldCharge.Tick(1f / 60); Require(heldCharge.State.players[1].mode == "charge", "stunned release waits"); Advance(heldCharge, heldCharge.State.players[1].stun + .02f); Require(heldCharge.State.players[1].mode == "headbutt", "release after recovery");
            var bounce = new ArenaSimulation(AnimalKind.Goat, AnimalKind.Penguin); bounce.State.ball.y = 60; bounce.State.ball.vy = -500; bounce.Tick(1f / 60);
            Require(bounce.State.ball.y >= ArenaSimulation.Top + ArenaSimulation.BallRadius && bounce.State.ball.vy > 0, "large ball wall bounce");
            Require(shortBump == 0 && fullBump == 0 && ChargeDistance(4) == 0, "headbutt does not propel player");
            foreach (int direction in new[] { -1, 1 })
            {
                var shot = new ArenaSimulation(AnimalKind.Goat, AnimalKind.Penguin); var striker = shot.State.players[0]; striker.x = 700; striker.fx = direction; striker.mode = "satan"; striker.modeTime = 2; shot.State.players[1].y = 600;
                shot.State.ball.x = 700 + direction * 35; shot.State.ball.y = 398; shot.Tick(1f / 60);
                Require(shot.State.ball.vx * direction > 1450 && shot.State.ball.vy == 0, "satan sends offset ball forward"); Advance(shot, .15f);
                Require((shot.State.ball.x - striker.x) * direction > 70, "ball stays ahead of charge");
            }
            var feel = new ArenaSimulation(AnimalKind.Goat, AnimalKind.Penguin); feel.Input(0, Vector2.right); feel.Tick(1f / 60);
            Require(feel.State.players[0].runSpeed >= 220, "original speed on first input"); Advance(feel, .7f); Require(feel.State.players[0].runSpeed == 340, "running cap");
            feel.Input(0, Vector2.zero); feel.Tick(1f / 60); Require(feel.State.players[0].runSpeed == 0, "release resets acceleration");
            feel = new ArenaSimulation(AnimalKind.Goat, AnimalKind.Penguin); var attacker = feel.State.players[0]; var victim = feel.State.players[1]; attacker.mode = "satan"; attacker.modeTime = 2; victim.x = attacker.x + 55;
            feel.Tick(1f / 60); Require(victim.carriedBy == attacker.id && victim.stun > 0 && !feel.Action(1, "dash"), "ultimate tumble and action lock");
            int impact = victim.impactId; victim.x = attacker.x + 30; feel.Tick(1f / 60); Require(victim.impactId == impact, "anti chain stun protection");
            attacker.mode = ""; attacker.x = 150; feel.State.ball.x = 700; feel.State.ball.vx = 0; Advance(feel, 1.3f); Require(victim.stun == 0 && victim.tumble == 0, "stun recovery");
            var goat = new ArenaSimulation(AnimalKind.Goat, AnimalKind.Penguin); goat.State.players[0].energy = 100;
            Require(goat.Action(0, "ult"), "goat ultimate starts"); float time = goat.State.remaining; Advance(goat, .3f); Require(goat.State.remaining == time, "cut-in freezes clock"); Advance(goat, .5f); Require(goat.State.players[0].mode == "satan", "satan rush");
            var rabbit = new ArenaSimulation(AnimalKind.Rabbit, AnimalKind.Goat);
            for (int side = 0; side < 2; side++)
            {
                var check = new ArenaSimulation(AnimalKind.Rabbit, AnimalKind.Rabbit); var rp = check.State.players[side];
                rp.energy = 100; check.State.ball.x = rp.x; check.State.ball.y = rp.y;
                Require(check.Action(side, "ult"), "rabbit range start"); Advance(check, .75f);
                check.Input(side, Vector2.zero, new V2(99999, -99999));
                Require(Vector2.Distance(new Vector2(rp.x, rp.y), new Vector2(rp.aim.x, rp.aim.y)) <= ArenaSimulation.RabbitRange + .01f, "rabbit diagonal range");
                rp.aim = new V2(-99999, 99999); rp.modeTime = .001f; check.Tick(1f / 60);
                var destination = check.State.ball.flight.to;
                Require(Vector2.Distance(new Vector2(rp.x, rp.y), new Vector2(destination.x, destination.y)) <= ArenaSimulation.RabbitRange + .01f, "rabbit timeout final clamp");
            }
            for (int i = 0; i < 3; i++) { Require(rabbit.Action(0, "dash"), "rabbit chain " + i); Advance(rabbit, .3f); }
            Require(!rabbit.Action(0, "dash"), "rabbit cooldown after third dash");
            rabbit = new ArenaSimulation(AnimalKind.Rabbit, AnimalKind.Goat); rabbit.State.players[0].energy = 100;
            Require(!rabbit.Action(0, "ult"), "rabbit needs nearby ball"); rabbit.State.ball.x = 560; Require(rabbit.Action(0, "ult"), "rabbit loft"); Advance(rabbit, .8f);
            Require(rabbit.State.ball.held == "local", "ball held in air"); rabbit.Input(0, Vector2.zero, new V2(1200, 350)); rabbit.Action(0, "ult"); Advance(rabbit, .8f); Require(rabbit.State.ball.z == 0, "rabbit landing");
            var penguin = new ArenaSimulation(AnimalKind.Penguin, AnimalKind.Goat); penguin.State.players[0].energy = 100; penguin.Action(0, "ult"); Advance(penguin, .9f); Require(penguin.State.projectiles.Count == 2 && penguin.State.ice.Count > 0, "penguin ice projectiles");
            var giraffe = new ArenaSimulation(AnimalKind.Giraffe, AnimalKind.Goat); giraffe.State.players[1].x = 640; giraffe.Action(0, "skill"); Require(giraffe.State.players[1].vx > 0, "neck knockback");
            var goals = new ArenaSimulation(AnimalKind.Goat, AnimalKind.Penguin); goals.State.ball.x = 1310; goals.State.ball.vx = 600; goals.Tick(1f / 60); Require(goals.State.score[0] == 1, "goal scoring"); Advance(goals, 2); Require(goals.State.ball.x == 700, "kickoff reset");
            goals.State.kickoff = 0; goals.State.remaining = .01f; goals.Tick(1f / 60); Require(goals.State.phase == "finished", "full time");
            Debug.Log("ANIMAL_FOOTBALL_RULES_PASS: freeze, goat rush, rabbit chain/aim/landing, penguin ice, giraffe sweep, goal/reset/full-time.");
        }
        public static void ConfigureWeb()
        {
            PlayerSettings.companyName = "Wild Kick"; PlayerSettings.productName = "Wild Kick - Animal Football";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli; PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = true; PlayerSettings.WebGL.nameFilesAsHashes = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.defaultWebScreenWidth = 1400; PlayerSettings.defaultWebScreenHeight = 760;
        }
        [MenuItem("Animal Football/Build Optimized Web Player")]
        public static void BuildWeb()
        {
            BuildWebWithHttpPolicy(InsecureHttpOption.NotAllowed);
        }
        [MenuItem("Animal Football/Build Local WiFi Test Player")]
        public static void BuildLocalWeb()
        {
            BuildWebWithHttpPolicy(InsecureHttpOption.AlwaysAllowed);
        }
        static void BuildWebWithHttpPolicy(InsecureHttpOption policy)
        {
            ConfigureWeb();
            var previousPolicy = PlayerSettings.insecureHttpOption;
            try
            {
            PlayerSettings.insecureHttpOption = policy;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, target = BuildTarget.WebGL, locationPathName = "Builds/UnityWeb", options = BuildOptions.None });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Unity Web build failed: " + report.summary.result);
            Debug.Log("ANIMAL_FOOTBALL_WEB_BUILD: " + report.summary.totalSize + " bytes");
            }
            finally { PlayerSettings.insecureHttpOption = previousPolicy; }
        }
    }
}
