using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AnimalFootball.Editor
{
    [InitializeOnLoad]
    public static class ArenaPlaySmoke
    {
        const string Key = "AnimalFootball.SmokeRunning";
        static double next;
        static int step;
        static bool failed;
        static bool waitedOpening;
        static ArenaPlaySmoke()
        {
            EditorApplication.update += Update;
            Application.logMessageReceived += (message, trace, type) =>
            {
                if (trace.Contains("UnityEditor.Search.SearchDatabase")) return; // Editor indexing is unrelated to player execution.
                if (SessionState.GetBool(Key, false) && (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)) failed = true;
            };
        }
        public static void Run()
        {
            ArenaSceneBuilder.ValidateRules();
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
            SessionState.SetBool(Key, true);
            EditorApplication.EnterPlaymode();
        }
        public static void RenderPresentation()
        {
            SessionState.SetBool("AnimalFootball.PresentationOnly", true); Run();
        }
        static void Update()
        {
            if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            if (EditorApplication.timeSinceStartup < next) return;
            try
            {
                if (failed) throw new Exception("Runtime logged an error; inspect preceding log entries.");
                var arena = UnityEngine.Object.FindFirstObjectByType<ArenaController>();
                if (arena == null || arena.Match == null) throw new Exception("Arena did not initialize.");
                if (!waitedOpening) { waitedOpening = true; next = EditorApplication.timeSinceStartup + 5; return; }
                if (step == 0)
                {
                    var front = arena.GetComponent<ArenaFrontEnd>();
                    if (front != null)
                    {
                        if (!front.prompt.gameObject.activeSelf || !front.logo.gameObject.activeSelf) throw new Exception("Opening did not reach the title prompt.");
                        front.OpenSettings(); if (!front.settings.activeSelf) throw new Exception("Settings did not open."); front.CloseSettings();
                        front.ShowTitle(); front.Continue();
                        if (front.Screen != FrontScreen.Account || !front.account.activeSelf) throw new Exception("Title must lead to account screen.");
                        front.OpenLobby(); front.OpenShop(); front.SelectStore(2);
                        if (!front.store.activeSelf || front.purchase.interactable) throw new Exception("Shop must prevent unauthenticated purchases.");
                        front.OpenLobby();
                        Debug.Log("ANIMAL_FOOTBALL_FRONTEND_PASS: title/account/lobby/shop navigation and purchase guard.");
                    }
                }
                if (step == 0 && SessionState.GetBool("AnimalFootball.PresentationOnly", false)) { step = 20; SessionState.SetBool("AnimalFootball.PresentationOnly", false); }
                if (step >= 20 && step < 25)
                {
                    if (step == 20) { arena.StartMatch(ArenaMode.Practice); arena.Match.ball.x = 1310; arena.Match.ball.y = 380; arena.Match.ball.vx = 600; }
                    if (step == 21)
                    {
                        if (arena.Match.score[0] != 1 || !arena.ui.hud.transform.Find("Goal celebration").gameObject.activeSelf) throw new Exception("Goal presentation did not activate.");
                        ArenaValidation.CaptureRuntime(arena, "Unity-Goal-Celebration");
                    }
                    if (step == 22)
                    {
                        if (arena.ui.hud.transform.Find("Goal celebration").gameObject.activeSelf) throw new Exception("Goal presentation did not clear.");
                        arena.Match.remaining = .01f;
                    }
                    if (step == 23)
                    {
                        if (!arena.ui.resultPanel.activeSelf || !arena.ui.resultTitle.text.Contains("승리")) throw new Exception("Victory result missing.");
                        ArenaValidation.CaptureRuntime(arena, "Unity-Match-Result");
                        arena.ui.resultPanel.transform.Find("Play again").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                    }
                    if (step == 24)
                    {
                        if (arena.ui.resultPanel.activeSelf || arena.Match.score[0] != 0 || arena.Mode != ArenaMode.Practice) throw new Exception("Rematch did not reset.");
                        Debug.Log("ANIMAL_FOOTBALL_PRESENTATION_PASS: goal activation/cleanup, victory result, rematch reset.");
                    }
                    next = EditorApplication.timeSinceStartup + (step == 20 ? .35 : step == 21 ? 1.6 : .5); step++; return;
                }
                if (step >= 25 && step < 30)
                {
                    if (step == 25) { arena.selectedAnimal = AnimalKind.Goat; arena.StartMatch(ArenaMode.MotionLab); arena.Act("bump_start"); }
                    if (step == 26)
                    {
                        if (arena.Match.players[0].bumpCharge < .99f || arena.scenePlayers[0].facing.Find("Motion/Head").localEulerAngles.z < 300) throw new Exception("Goat charge pose missing.");
                        arena.Act("bump_release");
                    }
                    if (step == 27) arena.Act("skill");
                    if (step == 28) { arena.Charge(); arena.Act("ult"); }
                    if (step == 29)
                    {
                        int eyes = 0;
                        foreach (var sr in arena.effectsRoot.GetComponentsInChildren<SpriteRenderer>()) if (sr.name == "Satan red eye" && sr.enabled) eyes++;
                        if (eyes < 2) throw new Exception("Satan eye effect missing.");
                        ArenaValidation.CaptureRuntime(arena, "Goat-Satan-Effects");
                        Debug.Log("GOAT_POLISH_RUNTIME_PASS: full charge pose, release, ram, satan eye effects.");
                    }
                    next = EditorApplication.timeSinceStartup + (step == 25 ? 1.1 : step == 28 ? .8 : .45); step++; return;
                }
                if (step >= 30 && step < 36)
                {
                    if (step == 30) { arena.selectedAnimal = AnimalKind.Penguin; arena.StartMatch(ArenaMode.MotionLab); arena.Act("skill"); }
                    if (step == 31)
                    {
                        var pose = arena.scenePlayers[0].facing.Find("Ground plane/Motion");
                        if (arena.Match.players[0].mode != "slide" || Mathf.Abs(Mathf.DeltaAngle(pose.localEulerAngles.z, -80)) > 12) throw new Exception("Penguin must remain belly down during slide.");
                        ArenaValidation.CaptureRuntime(arena, "Penguin-Slide");
                    }
                    if (step == 32 && arena.Match.players[0].mode == "slide") throw new Exception("Penguin slide did not end.");
                    if (step == 33) { arena.Charge(); arena.Act("ult"); }
                    if (step == 34)
                    {
                        int shards = 0;
                        foreach (var sr in arena.effectsRoot.GetComponentsInChildren<SpriteRenderer>()) if (sr.name == "Penguin ice shard" && sr.enabled) shards++;
                        if (arena.Match.projectiles.Count != 2 || shards == 0) throw new Exception("Penguin ice launch effects missing.");
                        ArenaValidation.CaptureRuntime(arena, "Penguin-Ice-Launch"); arena.Home();
                    }
                    if (step == 35)
                    {
                        foreach (var sr in arena.effectsRoot.GetComponentsInChildren<SpriteRenderer>()) if ((sr.name == "Penguin ice shard" || sr.name == "Penguin slide wake") && sr.enabled) throw new Exception("Penguin effect leaked into lobby.");
                        Debug.Log("PENGUIN_POLISH_PASS: belly slide, recovery, two projectiles, ice effects, lobby cleanup.");
                    }
                    next = EditorApplication.timeSinceStartup + (step == 30 ? .8 : step == 31 ? 1 : step == 33 ? .82 : .2); step++; return;
                }
                if (step >= 36 && step < 40)
                {
                    if (step == 36) { arena.selectedAnimal = AnimalKind.Rabbit; arena.StartMatch(ArenaMode.MotionLab); arena.BringBall(); arena.Charge(); arena.Act("ult"); }
                    if (step == 37)
                    {
                        var p = arena.Match.players[0];
                        if (p.mode != "aim" || Vector2.Distance(new Vector2(p.x,p.y),new Vector2(p.aim.x,p.aim.y)) > ArenaSimulation.RabbitRange + .01f) throw new Exception("Rabbit range not enforced.");
                        ArenaValidation.CaptureRuntime(arena, "Rabbit-Aim-Range"); arena.Act("ult");
                    }
                    if (step == 38)
                    {
                        ArenaValidation.CaptureRuntime(arena, "Rabbit-Kick-Landing");
                        if (arena.Match.ball.flight != null || arena.Match.ball.z != 0) throw new Exception("Rabbit landing did not finish.");
                        arena.Home();
                    }
                    if (step == 39) Debug.Log("RABBIT_POLISH_PASS: shortened aim, kick, landing and home.");
                    next = EditorApplication.timeSinceStartup + (step == 36 ? .95 : step == 37 ? .9 : .2); step++; return;
                }
                if (step >= 40)
                {
                    Debug.Log("ANIMAL_FOOTBALL_PLAY_PASS: Awake/Update, four animals, attack, skill, ultimate, cut-ins and pooled effects.");
                    SessionState.SetBool(Key, false); EditorApplication.Exit(0); return;
                }
                int animal = step / 5, action = step % 5;
                if (action == 0) { arena.selectedAnimal = (AnimalKind)animal; arena.StartMatch(ArenaMode.MotionLab); }
                if (action == 1) arena.Act("bump");
                if (action == 2) arena.Act("skill");
                if (action == 3)
                {
                    arena.BringBall(); arena.Charge(); arena.Act("ult");
                    if (arena.Match.freeze <= 0) throw new Exception("Ultimate did not start for " + animal);
                }
                if (action == 4 && animal == 2) arena.Act("ult");
                step++; next = EditorApplication.timeSinceStartup + 1.8;
            }
            catch (Exception error)
            {
                Debug.LogException(error); SessionState.SetBool(Key, false); EditorApplication.Exit(1);
            }
        }
    }
}
