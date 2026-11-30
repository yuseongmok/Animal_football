using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AnimalFootball
{
    public enum ArenaMode { Lobby, Practice, MotionLab, LocalVersus, Online }

    public sealed class ArenaController : MonoBehaviour
    {
        [Header("Scene references")]
        public Camera gameCamera;
        public ArenaUI ui;
        public ArenaNetwork network;
        public Transform actorsRoot, effectsRoot, ballRoot, ballGraphic, ballShadow;
        public AnimalView[] animalPrefabs;
        public AnimalView[] scenePlayers;
        public Sprite circleSprite, ringSprite, penguinSprite;
        public Material spriteMaterial;
        [Header("Match settings")]
        public AnimalKind selectedAnimal;
        public AnimalKind opponentAnimal = AnimalKind.Penguin;
        [Range(30, 600)] public float matchSeconds = 120;
        public bool limitFrameRate = true;

        public ArenaMode Mode { get; private set; } = ArenaMode.Lobby;
        public MatchState Match { get; private set; }
        public int LocalSide { get; private set; }
        public string RoomCode { get; private set; }
        public bool InMatch => Mode != ArenaMode.Lobby;
        ArenaSimulation simulation;
        readonly List<SpriteRenderer> icePool = new List<SpriteRenderer>(), projectilePool = new List<SpriteRenderer>(), effectPool = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> aimPool = new List<SpriteRenderer>();
        LineRenderer[] aimLines;
        float accumulator, inputClock, hudClock;
        bool resultShown;
        V2 aim;
        SpriteRenderer playerMarker;
        Texture2D markerTexture;
        Sprite markerSprite;

        void Awake()
        {
            if (limitFrameRate) Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            network.Received += OnNetwork;
            network.Failed += message => ui.Notify(message);
            ui.Bind(this);
            markerTexture = new Texture2D(32, 24, TextureFormat.RGBA32, false);
            for (int y = 0; y < 24; y++) for (int x = 0; x < 32; x++) markerTexture.SetPixel(x, y, Mathf.Abs(x - 15.5f) <= y * .65f ? new Color(1, .86f, .15f) : Color.clear);
            markerTexture.Apply(); markerSprite = Sprite.Create(markerTexture, new Rect(0, 0, 32, 24), new Vector2(.5f, .5f), 60);
            var marker = new GameObject("Your player arrow"); marker.transform.SetParent(actorsRoot); playerMarker = marker.AddComponent<SpriteRenderer>(); playerMarker.sprite = markerSprite; playerMarker.sharedMaterial = spriteMaterial; playerMarker.sortingOrder = 1600;
            CreatePool(icePool, 90, circleSprite, 2);
            CreatePool(projectilePool, 4, penguinSprite, 1300);
            CreatePool(effectPool, 40, ringSprite, 1500);
            CreatePool(aimPool, 2, ringSprite, 1400);
            aimLines = new LineRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Aim direction " + i); go.transform.SetParent(effectsRoot);
                var line = go.AddComponent<LineRenderer>(); line.sharedMaterial = spriteMaterial; line.positionCount = 2;
                line.startWidth = line.endWidth = .045f; line.sortingOrder = 1399; line.useWorldSpace = true; line.enabled = false; aimLines[i] = line;
            }
            ResetPreview();
            gameObject.AddComponent<ArenaFeel>();
            gameObject.AddComponent<MatchPresentation>();
            gameObject.AddComponent<GoatPolish>();
            gameObject.AddComponent<PenguinPolish>();
            gameObject.AddComponent<RabbitPolish>();
        }
        void ResetPreview()
        {
            simulation = new ArenaSimulation(selectedAnimal, opponentAnimal, matchSeconds); Match = simulation.State;
            SpawnPlayers(); Present(); ui.ShowLobby();
        }
        void CreatePool(List<SpriteRenderer> pool, int count, Sprite sprite, int order)
        {
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject(sprite.name + " pooled " + i); go.transform.SetParent(effectsRoot);
                var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = sprite; sr.sharedMaterial = spriteMaterial; sr.sortingOrder = order; sr.enabled = false; pool.Add(sr);
            }
        }
        void SpawnPlayers()
        {
            if (scenePlayers == null || scenePlayers.Length != 2) scenePlayers = new AnimalView[2];
            for (int i = 0; i < 2; i++)
            {
                var kind = (AnimalKind)AnimalInfo.Index(Match.players[i].animal);
                if (scenePlayers[i] != null && scenePlayers[i].kind != kind) { Destroy(scenePlayers[i].gameObject); scenePlayers[i] = null; }
                if (scenePlayers[i] == null) scenePlayers[i] = Instantiate(animalPrefabs[(int)kind], actorsRoot);
                scenePlayers[i].name = (i == 0 ? "Player 1 - " : "Player 2 - ") + kind;
                scenePlayers[i].transform.position = ArenaSimulation.World(Match.players[i].x, Match.players[i].y);
            }
        }
        public void SelectAnimal(int index)
        {
            selectedAnimal = (AnimalKind)index; ui.UpdateSelection(); network.Track("animal_select", AnimalInfo.Ids[index]);
            if (Mode == ArenaMode.Lobby) ResetPreview();
            else if (Mode == ArenaMode.MotionLab) StartMatch(ArenaMode.MotionLab);
        }
        public void StartMatch(ArenaMode mode)
        {
            network.Disconnect(); Mode = mode; LocalSide = 0; resultShown = false; accumulator = 0; aim = null;
            simulation = new ArenaSimulation(selectedAnimal, opponentAnimal, mode == ArenaMode.MotionLab ? 9999 : matchSeconds); Match = simulation.State;
            Match.players[0].name = network.Profile?.name ?? "PLAYER 1";
            Match.players[1].name = mode == ArenaMode.Practice ? "PENGUIN AI" : mode == ArenaMode.MotionLab ? "TRAINING PARTNER" : "PLAYER 2";
            if (mode == ArenaMode.MotionLab) Match.players[0].energy = 100;
            SpawnPlayers(); ui.ShowMatch(mode); ui.joystick.ResetInput();
            GetComponent<MatchPresentation>()?.ResetMatch();
        }
        public void Home()
        {
            network.Disconnect(); Mode = ArenaMode.Lobby; RoomCode = null; LocalSide = 0; resultShown = false; ui.joystick.ResetInput();
            ResetPreview(); if (network.Profile != null) network.Refresh(_ => ui.UpdateAccount());
        }
        public void Connect(string code)
        {
            if (network.Profile == null) { ui.Notify("먼저 로그인해주세요."); return; }
            if (network.Profile.unlocked == null || Array.IndexOf(network.Profile.unlocked, AnimalInfo.Ids[(int)selectedAnimal]) < 0) { ui.Notify("온라인 대전에서는 해금한 동물만 선택할 수 있어요."); return; }
            if (code.Length != 6) { ui.Notify("방 코드는 6자리예요."); return; }
            RoomCode = code.Trim().ToUpperInvariant(); network.Connect(RoomCode, selectedAnimal); ui.Notify("방 " + RoomCode + " · 상대를 기다립니다.", 20);
        }
        void OnNetwork(NetworkEnvelope message)
        {
            switch (message.type)
            {
                case "welcome": LocalSide = message.side; ui.SetRoom(message.code); break;
                case "start":
                    Mode = ArenaMode.Online; Match = message.state; resultShown = false; SpawnPlayers(); ui.ShowMatch(Mode);
                    GetComponent<MatchPresentation>()?.ResetMatch();
                    network.Track("match_start", AnimalInfo.Ids[(int)selectedAnimal]); break;
                case "state": Match = message.state; break;
                case "notice": ui.Notify(message.message); break;
                case "result":
                    resultShown = true; if (Match != null) Match.phase = "finished";
                    ui.ShowResult(message.winner, message.score, message.coins, true); network.Refresh(_ => ui.UpdateAccount()); break;
            }
        }
        void Update()
        {
            gameCamera.orthographicSize = Mathf.Max(7.6f, 14 / Mathf.Max(.25f, gameCamera.aspect));
            if (Match == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            if (InMatch && !resultShown)
            {
                var keyboard = Keyboard.current;
                bool block = ui.BlocksInput;
                if (block) { Act("bump_cancel"); if (Mode == ArenaMode.LocalVersus) simulation.Action(1, "bump_cancel"); }
                Vector2 first = block ? Vector2.zero : ReadMovement(false);
                Vector2 second = block ? Vector2.zero : ReadMovement(true);
                if (!block) ReadAim();
                if (Mode == ArenaMode.Online)
                {
                    inputClock += dt;
                    if (inputClock >= 1f / 30) { inputClock = 0; network.Input(first, aim); }
                }
                else
                {
                    simulation.Input(0, first, aim);
                    if (Mode == ArenaMode.LocalVersus)
                    {
                        V2 otherAim = null; var other = Match.players[1];
                        if (other.mode == "aim") otherAim = new V2(other.aim.x + second.x * 450 * dt, other.aim.y + second.y * 450 * dt);
                        simulation.Input(1, second, otherAim);
                    }
                    accumulator = Mathf.Min(accumulator + dt, .12f);
                    while (accumulator >= 1f / 60)
                    {
                        if (Mode == ArenaMode.Practice) simulation.Bot(1);
                        simulation.Tick(1f / 60); accumulator -= 1f / 60;
                    }
                    if (Mode == ArenaMode.MotionLab) Match.remaining = 9999;
                    if (Match.phase == "finished") { resultShown = true; ui.ShowResult(Match.winner, Match.score, 0, false); }
                }
                if (!block && keyboard != null)
                {
                    if (keyboard.qKey.wasPressedThisFrame) Act("bump_start");
                    if (keyboard.qKey.wasReleasedThisFrame) Act("bump_release");
                    if (keyboard.spaceKey.wasPressedThisFrame) Act("dash");
                    if (keyboard.eKey.wasPressedThisFrame) Act("skill");
                    if (keyboard.rKey.wasPressedThisFrame) Act("ult");
                    if (Mode == ArenaMode.LocalVersus)
                    {
                        if (keyboard.jKey.wasPressedThisFrame) simulation.Action(1, "bump_start");
                        if (keyboard.jKey.wasReleasedThisFrame) simulation.Action(1, "bump_release");
                        if (keyboard.kKey.wasPressedThisFrame) simulation.Action(1, "dash");
                        if (keyboard.lKey.wasPressedThisFrame) simulation.Action(1, "skill");
                        if (keyboard.uKey.wasPressedThisFrame) simulation.Action(1, "ult");
                    }
                }
            }
            Present();
            hudClock += dt; if (hudClock > .06f) { hudClock = 0; ui.UpdateHud(Match, scenePlayers); }
        }
        Vector2 ReadMovement(bool second)
        {
            if (!second && ui.joystick.Value.sqrMagnitude > .001f) return new Vector2(ui.joystick.Value.x, -ui.joystick.Value.y);
            var k = Keyboard.current; if (k == null) return Vector2.zero;
            float x, y;
            if (second) { x = (k.rightArrowKey.isPressed ? 1 : 0) - (k.leftArrowKey.isPressed ? 1 : 0); y = (k.downArrowKey.isPressed ? 1 : 0) - (k.upArrowKey.isPressed ? 1 : 0); }
            else
            {
                x = (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0); y = (k.sKey.isPressed ? 1 : 0) - (k.wKey.isPressed ? 1 : 0);
                if (Mode != ArenaMode.LocalVersus) { x += (k.rightArrowKey.isPressed ? 1 : 0) - (k.leftArrowKey.isPressed ? 1 : 0); y += (k.downArrowKey.isPressed ? 1 : 0) - (k.upArrowKey.isPressed ? 1 : 0); }
            }
            return Vector2.ClampMagnitude(new Vector2(x, y), 1);
        }
        void ReadAim()
        {
            var p = Match.players[LocalSide]; if (p.mode != "aim") return;
            var pointer = Pointer.current; if (pointer == null) return;
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(Touchscreen.current.primaryTouch.touchId.ReadValue())) return;
            }
            else if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            Vector2 screen = pointer.position.ReadValue(); aim = ArenaSimulation.Field(gameCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10)));
        }
        public void Act(string action)
        {
            if (!InMatch || resultShown || (ui.BlocksInput && action != "bump_cancel")) return;
            if (Mode == ArenaMode.Online) { network.Input(ReadMovement(false), aim, action); return; }
            var p = Match.players[0];
            if (Mode == ArenaMode.MotionLab && Match.freeze == 0) { p.cd.bump = p.cd.dash = p.cd.skill = 0; p.energy = 100; }
            if (!simulation.Action(0, action) && action == "ult" && p.animal == "rabbit" && p.energy >= 100) ui.Notify("쩜프킥은 공 가까이에서 사용할 수 있어요.");
        }
        public void BringBall()
        {
            if (Mode == ArenaMode.Online || !InMatch || Match.freeze > 0) return;
            var p = Match.players[0]; Match.ball = new BallState { x = p.x + p.fx * 55, y = p.y + p.fy * 55 }; p.mode = "";
        }
        public void Charge()
        {
            if (Mode != ArenaMode.Online && InMatch) { Match.players[0].energy = 100; ui.Notify("궁극기 준비 완료!"); }
        }
        void Present()
        {
            if (playerMarker != null) { playerMarker.enabled = InMatch; var local = Match.players[LocalSide]; playerMarker.transform.position = ArenaSimulation.World(local.x, local.y) + new Vector3(0, 1.8f + Mathf.Sin(Time.unscaledTime * 4) * .06f, 0); }
            for (int i = 0; i < 2; i++) scenePlayers[i].Present(Match.players[i], Match, Mode == ArenaMode.Online);
            var b = Match.ball; ballRoot.position = ArenaSimulation.World(b.x, b.y);
            ballGraphic.localPosition = new Vector3(0, b.z / 75 + .15f, 0);
            if (!string.IsNullOrEmpty(b.held)) ballGraphic.localPosition += new Vector3(.75f, .65f, 0);
            ballGraphic.localScale = Vector3.one * 2 * (1 + b.z / 400);
            ballGraphic.localRotation = Quaternion.Euler(0, 0, -(b.x + b.y) * 2);
            ballShadow.localScale = new Vector3(.8f + b.z / 250, .3f, 1);
            for (int i = 0; i < icePool.Count; i++)
            {
                var sr = icePool[i]; sr.enabled = i < Match.ice.Count;
                if (!sr.enabled) continue; var ice = Match.ice[i]; sr.transform.position = ArenaSimulation.World(ice.x, ice.y);
                sr.transform.localScale = new Vector3(ice.r / 32, ice.r / 44, 1); sr.color = new Color(.65f, .94f, 1, Mathf.Min(.55f, ice.life * .5f));
            }
            for (int i = 0; i < projectilePool.Count; i++)
            {
                var sr = projectilePool[i]; sr.enabled = i < Match.projectiles.Count;
                if (!sr.enabled) continue; var s = Match.projectiles[i]; sr.transform.position = ArenaSimulation.World(s.x, s.y);
                sr.transform.localScale = Vector3.one * .7f; sr.transform.rotation = Quaternion.Euler(0, 0, Match.clock * 800); sr.color = new Color(.65f, .95f, 1);
            }
            for (int i = 0; i < effectPool.Count; i++)
            {
                var sr = effectPool[i]; sr.enabled = i < Match.effects.Count;
                if (!sr.enabled) continue; var e = Match.effects[i]; sr.enabled = e.type != "goal"; sr.transform.position = ArenaSimulation.World(e.x, e.y);
                float size = e.type == "sweep" ? 3.4f : e.type == "burst" ? (1 - e.life) * 3 : (1 - e.life) * 1.5f;
                sr.transform.localScale = new Vector3(size, size * .65f, 1); sr.color = new Color(1, .94f, .6f, Mathf.Clamp01(e.life * 2));
            }
            for (int i = 0; i < 2; i++)
            {
                var p = Match.players[i]; aimPool[i].enabled = aimLines[i].enabled = p.mode == "aim";
                if (p.mode != "aim") continue;
                Vector3 target = ArenaSimulation.World(p.aim.x, p.aim.y); aimPool[i].transform.position = target;
                aimPool[i].transform.localScale = Vector3.one * (1.4f + Mathf.Sin(Time.unscaledTime * 12) * .1f); aimPool[i].color = new Color(1, .6f, .8f);
                aimLines[i].SetPosition(0, ArenaSimulation.World(p.x, p.y)); aimLines[i].SetPosition(1, target);
                aimLines[i].startColor = aimLines[i].endColor = new Color(1, .6f, .8f, .6f);
            }
        }
        void OnApplicationFocus(bool focused)
        {
            if (!focused && InMatch) { Act("bump_cancel"); if (Mode == ArenaMode.LocalVersus) simulation.Action(1, "bump_cancel"); }
            if (!focused && Mode == ArenaMode.Online) network.Input(Vector2.zero, aim);
        }
        void OnDestroy() { if (network != null) network.Received -= OnNetwork; if (markerSprite != null) Destroy(markerSprite); if (markerTexture != null) Destroy(markerTexture); }
    }
}
