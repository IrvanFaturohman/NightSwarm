using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace NightSwarm
{
    public enum GameState { Boot, Menu, Camp, Night, Result }

    /// <summary>
    /// Titik masuk game. Satu scene saja (Main): GameManager membangun semua sistem lewat kode
    /// dan berpindah state Menu -> Kemah (dialog Nenek Wira) -> Malam (run 5 menit) -> Hasil.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager I;
        /// <summary>Pengali kecepatan untuk smoke test (1 = normal).</summary>
        public static float DebugSpeed = 1f;

        public GameState State { get; private set; } = GameState.Boot;
        public PlayerController Player { get; private set; }
        public CameraFollow Cam { get; private set; }
        public WorldBuilder World { get; private set; }
        public UIManager UI { get; private set; }
        public LevelSystem Levels { get; private set; }
        public WeaponSystem Weapons { get; private set; }
        public DialogueRunner Dialogue { get; private set; }
        public DemoAutopilot Autopilot { get; private set; }

        public bool Paused { get; private set; }
        public bool PausedByMenu { get; private set; }
        public bool Ending { get; private set; }

        Transform actors;
        SpriteRenderer npc;
        float npcT;
        bool startNightAfterDialog, busy, bossHalfBark;

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;

            var cam = Camera.main;
            Cam = cam.GetComponent<CameraFollow>();
            if (Cam == null) Cam = cam.gameObject.AddComponent<CameraFollow>();
            cam.backgroundColor = new Color(0.05f, 0.03f, 0.08f);

            World = new GameObject("World").AddComponent<WorldBuilder>();
            World.Init();
            new GameObject("Audio").AddComponent<AudioManager>();
            UI = new GameObject("UI").AddComponent<UIManager>();
            UI.Init();
            var systems = new GameObject("Systems");
            Levels = systems.AddComponent<LevelSystem>();
            Weapons = systems.AddComponent<WeaponSystem>();
            Autopilot = systems.AddComponent<DemoAutopilot>();
            new GameObject("Enemies").AddComponent<EnemyManager>();
            new GameObject("Particles").AddComponent<Particles>();
            new GameObject("FloatingText").AddComponent<FloatingText>();
            actors = new GameObject("Actors").transform;
            XPGem.SetRoot(new GameObject("XPGems").transform);
            Dialogue = new DialogueRunner("Dialog/nenek_wira");

            foreach (var a in System.Environment.GetCommandLineArgs())
                if (a == "-autopilot") Autopilot.Enabled = true;
        }

        void Start() { StartCoroutine(Transition(EnterMenu, false)); }

        // ------------------------------------------------------------------ transisi
        IEnumerator Transition(System.Action build, bool fadeOut = true, float speed = 2.5f)
        {
            busy = true;
            if (fadeOut)
            {
                UI.FadeTo(1f, speed);
                while (!UI.FadeDone) yield return null;
            }
            SetPaused(false);
            PausedByMenu = false;
            Time.timeScale = DebugSpeed;
            build();
            yield return null;
            UI.FadeTo(0f, speed);
            busy = false;
        }

        void ClearActors()
        {
            if (Player) Destroy(Player.gameObject);
            Player = null;
            if (npc) Destroy(npc.gameObject);
            npc = null;
            EnemyManager.I.ResetRun();
            XPGem.ClearAll();
            Particles.ClearAll();
            FloatingText.ClearAll();
            Weapons.ResetAll();
            Levels.ResetAll();
            Ending = false;
        }

        public void GoToMenu() { if (!busy) StartCoroutine(Transition(EnterMenu)); }
        public void GoToCamp() { if (!busy) StartCoroutine(Transition(EnterCamp)); }

        void EnterMenu()
        {
            State = GameState.Menu;
            ClearActors();
            World.Clear();
            UI.HideAll();
            UI.ShowMenu(true);
            AudioManager.I.PlayAmbience("NS_AMB_DarkForest_Loop", 0.55f);
            AudioManager.I.PlayMusic("NS_MUS_Camp", 0.4f);
        }

        void EnterCamp()
        {
            State = GameState.Camp;
            ClearActors();
            UI.HideAll();
            RunState.StartNew(Blessing.None);
            World.Build(false);
            Player = PlayerController.Create(actors, new Vector2(-3.5f, -1.6f), false);
            Cam.target = Player.transform;
            Cam.Snap();

            npc = Art.NewSprite("NPC_NenekWira", Art.Get("Characters/nenek_wira"), actors, 2);
            npc.transform.position = new Vector3(3.2f, 0.9f, 0);
            npc.sortingOrder = -(int)(0.9f * 20f);
            var shadow = Art.NewSprite("Shadow", Art.Glow, npc.transform, 1, -31000);
            shadow.color = new Color(0, 0, 0, 0.5f);
            shadow.transform.localScale = new Vector3(1f, 0.38f, 1f);
            shadow.transform.localPosition = new Vector3(0, -0.66f, 0);
            var lantern = new GameObject("Lantern").AddComponent<Light2D>();
            lantern.transform.SetParent(npc.transform, false);
            lantern.transform.localPosition = new Vector3(-0.55f, 0.35f, 0);
            lantern.lightType = Light2D.LightType.Point;
            lantern.color = UIManager.Cyan;
            lantern.intensity = 0.9f;
            lantern.pointLightOuterRadius = 2.6f;

            startNightAfterDialog = false;
            UI.Banner("Kemah Nenek Wira", 2.5f);
            AudioManager.I.PlayAmbience("NS_AMB_DarkForest_Loop", 0.6f);
            AudioManager.I.PlayMusic("NS_MUS_Camp", 0.35f);
        }

        void EnterNight()
        {
            State = GameState.Night;
            var blessing = RunState.Current.blessing;
            ClearActors();
            UI.HideAll();
            RunState.StartNew(blessing);
            World.Build(true);
            Player = PlayerController.Create(actors, Vector2.zero, true);
            Cam.target = Player.transform;
            Cam.Snap();
            bossHalfBark = false;
            UI.ShowHud(true);
            UI.Banner("MALAM PERTAMA", 2.5f);
            var bark = Dialogue.Bark("night_start");
            if (bark != null) UI.Bark(bark.speaker, bark.text, 4.5f);
            AudioManager.I.PlayVoice("night_start");
            AudioManager.I.PlayAmbience("NS_AMB_DarkForest_Loop", 0.35f);
            AudioManager.I.PlayMusic("NS_MUS_Night", 0.42f);
        }

        // ------------------------------------------------------------------ efek dari dialog
        public void ApplyEffect(string effect)
        {
            switch (effect)
            {
                case "bless_heart": RunState.Current.blessing = Blessing.Heart; break;
                case "bless_might": RunState.Current.blessing = Blessing.Might; break;
                case "bless_magnet": RunState.Current.blessing = Blessing.Magnet; break;
                case "start_night": startNightAfterDialog = true; break;
            }
            if (effect.StartsWith("bless_") && Player) Player.RefreshMaxHp(100f);
        }

        void OnDialogEnd()
        {
            if (startNightAfterDialog && !busy)
            {
                AudioManager.I.Play("NS_SFX_CriticalStrike", 0.5f, 0f, 0.1f, 0.6f);
                StartCoroutine(Transition(EnterNight, true, 1.2f));
            }
        }

        // ------------------------------------------------------------------ event run
        public void OnBossSpawned(Enemy boss)
        {
            UI.Banner("RAJA SLIME BANGKIT!", 3f);
            UI.ShowBossBar(true);
            World.SetBossTint(true);
            Cam.Shake(0.3f, 0.6f);
            var bark = Dialogue.Bark("boss_spawn");
            if (bark != null) UI.Bark(bark.speaker, bark.text, 4.5f);
            AudioManager.I.PlayVoice("boss_spawn");
            AudioManager.I.Play("NS_SFX_BossRoar", 1f, 0f, 1f);
            AudioManager.I.Play("NS_SFX_CriticalStrike", 0.8f, 0f, 0.1f, 0.6f);
            AudioManager.I.PlayMusic("NS_MUS_Boss", 0.5f);
        }

        public void OnBossKilled(Vector2 pos)
        {
            RunState.Current.bossKilled = true;
            UI.ShowBossBar(false);
            World.SetBossTint(false);
            var bark = Dialogue.Bark("boss_death");
            if (bark != null) UI.Bark(bark.speaker, bark.text, 4f);
            AudioManager.I.PlayVoice("boss_death");
            StartCoroutine(Victory(pos));
        }

        IEnumerator Victory(Vector2 chestPos)
        {
            if (Ending) yield break;
            Ending = true;
            RunState.Current.won = true;
            EnemyManager.I.Spawning = false;
            Time.timeScale = 0.35f;
            Cam.Shake(0.4f, 0.8f);
            yield return new WaitForSecondsRealtime(0.9f);
            Time.timeScale = DebugSpeed;
            World.StartDawn();
            EnemyManager.I.ClearAll(true);
            XPGem.VacuumAll();
            UI.Banner("FAJAR MENYINGSING!", 3.5f);
            AudioManager.I.PlayMusic("NS_MUS_Dawn", 0.55f, false);
            AudioManager.I.Play("NS_SFX_LevelUp", 0.9f, 0f, 0.1f, 0.8f);
            yield return new WaitForSecondsRealtime(3.2f);
            ShowResult(true);
        }

        public void OnPlayerDied()
        {
            if (Ending) return;
            StartCoroutine(Defeat());
        }

        IEnumerator Defeat()
        {
            Ending = true;
            Time.timeScale = 0.3f;
            AudioManager.I.StopMusic();
            AudioManager.I.Play("NS_SFX_CriticalStrike", 1f, 0f, 0.1f, 0.5f);
            if (Player) Player.gameObject.SetActive(false);
            yield return new WaitForSecondsRealtime(2f);
            Time.timeScale = DebugSpeed;
            ShowResult(false);
        }

        void ShowResult(bool won)
        {
            State = GameState.Result;
            SetPaused(true);
            UI.ShowHud(false);
            var rs = RunState.Current;
            string key = won ? (rs.bossKilled ? "win_boss" : "win_dawn") : (rs.time < GameData.BossTime ? "lose_early" : "lose_boss");
            var ep = Dialogue.Epilogue(key);
            UI.ShowResult(won, rs, ep != null ? ep.speaker : "", ep != null ? ep.text : "");
            AudioManager.I.PlayVoice(key);
            Debug.Log($"[NightSwarm] RESULT won={won} time={rs.time:F1} kills={rs.kills} level={rs.level} picks=\n" + string.Join("\n", rs.pickedLog));
        }

        // ------------------------------------------------------------------ pause
        public void SetPaused(bool p)
        {
            Paused = p;
            Time.timeScale = p ? 0f : DebugSpeed;
        }

        public void TogglePause()
        {
            if (State != GameState.Night || Ending || Levels.Choosing) return;
            PausedByMenu = !PausedByMenu;
            SetPaused(PausedByMenu);
            UI.ShowPause(PausedByMenu);
        }

        // ------------------------------------------------------------------ loop
        void Update()
        {
            var k = Keyboard.current;
            var mouse = Mouse.current;
            bool confirm = k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame);
            int num = -1;
            if (k != null)
            {
                if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) num = 0;
                if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) num = 1;
                if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) num = 2;
                if (k.f8Key.wasPressedThisFrame) Autopilot.Enabled = !Autopilot.Enabled;
            }

            switch (State)
            {
                case GameState.Menu:
                    if (!busy && k != null && k.enterKey.wasPressedThisFrame) GoToCamp();
                    break;

                case GameState.Result:
                    if (!busy && k != null && k.enterKey.wasPressedThisFrame) GoToCamp();
                    break;

                case GameState.Camp:
                    UpdateCamp(k, confirm, num, mouse);
                    break;

                case GameState.Night:
                    if (k != null && k.escapeKey.wasPressedThisFrame) TogglePause();
                    if (Levels.Choosing && num >= 0) Levels.Choose(num);
                    if (!Paused && !Ending)
                    {
                        var rs = RunState.Current;
                        rs.time += Time.deltaTime;
                        var boss = EnemyManager.I.Boss;
                        if (!bossHalfBark && boss != null && boss.Alive && boss.hp < boss.maxHp * 0.5f)
                        {
                            bossHalfBark = true;
                            var bark = Dialogue.Bark("boss_half");
                            if (bark != null) UI.Bark(bark.speaker, bark.text, 3.5f);
                            AudioManager.I.PlayVoice("boss_half");
                        }
                        if (rs.time >= GameData.RunLength) StartCoroutine(Victory(Player.Pos));
                    }
                    UI.UpdateHud(RunState.Current, Player, Levels, EnemyManager.I.Boss);
                    break;
            }
        }

        void UpdateCamp(Keyboard k, bool confirm, int num, Mouse mouse)
        {
            if (!npc || !Player) return;
            npcT += Time.deltaTime;
            npc.transform.localScale = new Vector3(1f, 1f + Mathf.Sin(npcT * 2f) * 0.015f, 1f);

            if (Dialogue.Active)
            {
                Player.InputEnabled = false;
                UI.Prompt(null);
                if (num >= 0) Dialogue.Choose(num);
                else if (confirm || (mouse != null && mouse.leftButton.wasPressedThisFrame && !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))
                    Dialogue.Advance();
                return;
            }

            Player.InputEnabled = !busy;
            bool near = Vector2.Distance(Player.Pos, npc.transform.position) < 2.2f;
            UI.Prompt(near && !busy ? "[E] Bicara dengan Nenek Wira" : (busy ? null : "Dekati Nenek Wira di dekat api unggun"));
            bool talk = k != null && (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame);
            if (Autopilot.Enabled && near) talk = Autopilot.WantsTalk();
            if (near && talk && !busy)
            {
                AudioManager.I.Play("NS_SFX_UIClick", 0.6f);
                Dialogue.Begin(null, OnDialogEnd);
            }
        }

        public Vector2 NpcPos => npc ? (Vector2)npc.transform.position : Vector2.zero;
    }
}
