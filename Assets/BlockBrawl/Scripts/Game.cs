using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BlockBrawl
{
    public enum GState { Menu, Playing, Paused, Results }

    /// <summary>Entry point. Boots itself in any scene when you press Play, builds everything from code.</summary>
    public class Game : MonoBehaviour
    {
        public static Game I;
        public GState state;
        public Camera cam; public CameraRig rig; public Light sun; public Volume volume;
        public Arena arena; public WaveManager waves; public UIManager ui;
        public PlayerController player;
        public FighterModel showcase;
        public int worldIndex; public bool endless; public int runDifficulty;
        public int Difficulty => state == GState.Menu ? Save.D.settings.difficulty : runDifficulty;
        public int runKills, runCoins, runXp, runBestCombo, runLevels;
        public float runTime;
        float hitStop;
        float achTimer;
        Bloom bloom; Vignette vignette; ChromaticAberration chroma; ColorAdjustments colorAdj;
        float chromaPulse;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            // remove the template scene's camera, lights and volumes: the game builds its own
            foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (go.GetComponentInChildren<Camera>(true) != null || go.GetComponentInChildren<Light>(true) != null || go.GetComponentInChildren<Volume>(true) != null)
                    Destroy(go);
            }
            new GameObject("BlockBrawlGame").AddComponent<Game>();
        }

        void Awake()
        {
            I = this;
            DontDestroyOnLoad(gameObject);
            Save.Load();
            AudioFx.Init(gameObject);
            FX.Init(gameObject);

            // camera
            var cg = new GameObject("Main Camera");
            cg.tag = "MainCamera";
            DontDestroyOnLoad(cg);
            cam = cg.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
            cg.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            rig = cg.AddComponent<CameraRig>();
            cg.transform.position = new Vector3(0, 4, -10);

            // sun
            var sg = new GameObject("Sun");
            DontDestroyOnLoad(sg);
            sun = sg.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;

            // post processing
            var vg = new GameObject("PostFX");
            DontDestroyOnLoad(vg);
            volume = vg.AddComponent<Volume>();
            volume.isGlobal = true; volume.priority = 10;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            var tone = prof.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
            bloom = prof.Add<Bloom>(); bloom.intensity.Override(1.1f); bloom.threshold.Override(0.95f); bloom.scatter.Override(0.72f);
            vignette = prof.Add<Vignette>(); vignette.intensity.Override(0.28f); vignette.smoothness.Override(0.45f);
            colorAdj = prof.Add<ColorAdjustments>(); colorAdj.postExposure.Override(0.25f); colorAdj.contrast.Override(14f); colorAdj.saturation.Override(18f);
            chroma = prof.Add<ChromaticAberration>(); chroma.intensity.Override(0f);
            volume.profile = prof;

            arena = gameObject.AddComponent<Arena>();
            waves = gameObject.AddComponent<WaveManager>();
            ui = gameObject.AddComponent<UIManager>();
            ui.Build();
            ApplySettings();
            GoMenu();
            CheckDailyGift();
        }

        public void ApplySettings()
        {
            var s = Save.D.settings;
            QualitySettings.vSyncCount = s.vsync ? 1 : 0;
            int[] caps = { 30, 60, 120, 144, -1 };
            Application.targetFrameRate = s.vsync ? -1 : caps[Mathf.Clamp(s.fpsCap, 0, caps.Length - 1)];
            if (Screen.fullScreen != s.fullscreen) Screen.fullScreen = s.fullscreen;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.renderScale = Mathf.Clamp(s.renderScale, 0.5f, 1.5f);
                urp.shadowDistance = s.preset switch { 0 => 35f, 1 => 50f, 2 => 70f, _ => 100f };
                urp.msaaSampleCount = s.preset switch { 0 => 1, 1 => 2, 2 => 4, _ => 8 };
            }
            var data = cam.GetUniversalAdditionalCameraData();
            data.antialiasing = s.preset == 0 ? AntialiasingMode.None : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.renderPostProcessing = s.preset > 0 || s.bloom;
            bloom.active = s.bloom;
            vignette.active = s.vignette;
            arena.ApplyShadows();
            AudioFx.ApplyVolumes();
            if (ui != null) ui.ApplyScale();
        }

        // ───────── state flow ─────────
        public void GoMenu()
        {
            Time.timeScale = 1f;
            state = GState.Menu;
            CleanupRun();
            arena.Build(Mathf.Clamp(Save.D.worldsUnlocked - 1, 0, Themes.All.Length - 1));
            worldIndex = arena.built;
            ShowShowcase(Save.D.selected);
            rig.mode = CamMode.MenuOrbit;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            AudioFx.Music(0);
            ui.ShowMain();
        }

        public void ShowShowcase(int fighter)
        {
            HideShowcase();
            var holder = new GameObject("Showcase").transform;
            holder.position = Vector3.zero;
            showcase = FighterModel.Build(holder, Fighters.All[fighter].look, 1f);
            showcase.Cheer(0.8f);
            rig.target = holder;
        }

        void HideShowcase()
        {
            if (showcase != null) Destroy(showcase.transform.parent != null ? showcase.transform.parent.gameObject : showcase.gameObject);
            showcase = null;
        }

        public void StartRun(int world, bool endlessMode)
        {
            CleanupRun();
            HideShowcase();
            endless = endlessMode;
            worldIndex = endlessMode ? 0 : world;
            runDifficulty = Save.D.settings.difficulty;
            runKills = runCoins = runXp = runBestCombo = runLevels = 0; runTime = 0;
            arena.Build(worldIndex);
            player = PlayerController.Spawn(Fighters.All[Save.D.selected], new Vector3(0, 0.5f, -4f));
            rig.SnapFollow(player.transform);
            state = GState.Playing;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            waves.Begin();
            Save.D.runs++;
            ui.ShowHUD();
            UIManager.I.Announce(endlessMode ? "ENDLESS MODE" : Themes.All[worldIndex].name, Themes.All[worldIndex].accent, 2f);
        }

        void CleanupRun()
        {
            waves.Stop();
            if (player != null) Destroy(player.gameObject);
            player = null;
            Projectile.ClearAll();
            Pickup.ClearAll();
            FX.ClearAll();
        }

        public void Pause(bool on)
        {
            if (on && state == GState.Playing) { state = GState.Paused; Time.timeScale = 0f; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; ui.ShowPause(); }
            else if (!on && state == GState.Paused) { state = GState.Playing; Time.timeScale = 1f; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; ui.ShowHUD(); }
        }

        public void OnEnemyKilled(Enemy e)
        {
            runKills++;
            Save.D.kills++;
            float cm = (1f + worldIndex * 0.9f) * (1f + runDifficulty * 0.35f) * (endless ? 1f + waves.wave * 0.03f : 1f);
            int coins = Mathf.RoundToInt(e.coinValue * cm);
            Pickup.SpawnCoins(e.transform.position, coins);
            if (Random.value < (e.type == EnemyType.Brute || e.elite ? 0.5f : 0.1f)) Pickup.SpawnHeal(e.transform.position, 0.15f);
            int xp = Mathf.RoundToInt(e.xpValue * (1f + worldIndex * 0.6f) * (1f + runDifficulty * 0.25f));
            runXp += xp;
            int lv = Save.AddXp(xp);
            if (lv > 0)
            {
                runLevels += lv;
                AudioFx.Play("levelup");
                UIManager.I.Announce("LEVEL UP!  LV " + Save.D.level, new Color(.4f, .9f, 1f), 1.5f);
                if (player != null) { player.ApplyStats(); player.Heal(player.maxHp); FX.Ring(player.transform.position, new Color(.4f, .9f, 1f), 2f, 30, 8f); }
            }
            if (e.type == EnemyType.Boss)
            {
                Save.D.bossKills++;
                Pickup.SpawnHeal(e.transform.position, 0.5f);
                UIManager.I.Announce(e.displayName + " DEFEATED!", new Color(1f, .85f, .2f), 2.5f);
                if (endless) AudioFx.Music(1);
            }
        }

        public void OnPlayerDied()
        {
            Invoke(nameof(Defeat), 1.6f);
        }

        void Defeat()
        {
            if (state != GState.Playing) return;
            FinishRun(false);
        }

        public void Victory()
        {
            if (state != GState.Playing) return;
            int w = worldIndex;
            int bonus = 500 * (w + 1) * (1 + runDifficulty);
            runCoins += bonus; Save.AddCoins(bonus);
            bool unlocked = false;
            if (w + 1 < Themes.All.Length && Save.D.worldsUnlocked < w + 2) { Save.D.worldsUnlocked = w + 2; unlocked = true; }
            Save.D.bestWave[w] = Mathf.Max(Save.D.bestWave[w], WaveManager.WavesPerWorld);
            Save.D.clearedOnDiff[w] = Mathf.Max(Save.D.clearedOnDiff[w], runDifficulty + 1);
            if (player != null) player.model.Cheer(5f);
            FinishRun(true, bonus, unlocked);
        }

        void FinishRun(bool won, int bonus = 0, bool unlocked = false)
        {
            state = GState.Results;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (endless && waves.wave - 1 > Save.D.endlessBest) Save.D.endlessBest = waves.wave - 1;
            waves.running = false;
            Save.D.playTime += runTime;
            Achievements.Check();
            Save.Write();
            AudioFx.Play(won ? "win" : "lose");
            ui.ShowResults(won, bonus, unlocked);
        }

        public static void HitStop(float t)
        {
            if (I == null || !Save.D.settings.hitStop) return;
            I.hitStop = Mathf.Max(I.hitStop, t);
            I.chromaPulse = Mathf.Max(I.chromaPulse, Mathf.Min(1f, t * 6f));
        }

        void Update()
        {
            float udt = Time.unscaledDeltaTime;
            if (state == GState.Playing)
            {
                runTime += Time.deltaTime;
                if (hitStop > 0) { hitStop -= udt; Time.timeScale = hitStop > 0 ? 0.08f : 1f; }
                if (Inp.Pause()) Pause(true);
            }
            else if (state == GState.Paused) { if (Inp.Pause()) Pause(false); }
            else if (state == GState.Menu) { if (Inp.Pause()) ui.Back(); }

            chromaPulse = Mathf.MoveTowards(chromaPulse, 0f, udt * 3f);
            float lowHp = (state == GState.Playing && player != null && !player.dead) ? Mathf.Clamp01(1f - player.hp / player.maxHp * 3f) : 0f;
            chroma.intensity.Override(Mathf.Max(chromaPulse, lowHp * 0.6f) * (Save.D.settings.shake ? 1f : 0.3f));
            vignette.color.Override(Color.Lerp(Color.black, new Color(.6f, 0, 0), lowHp));
            vignette.intensity.Override(0.28f + lowHp * 0.2f);

            achTimer -= udt;
            if (achTimer <= 0) { achTimer = 1f; Achievements.Check(); }

            if (showcase != null) showcase.transform.parent.Rotate(0, (ui.InFighterScreen ? 25f : 0f) * udt, 0);
        }

        // ───────── daily gift ─────────
        public bool GiftAvailable => Save.D.lastGift != System.DateTime.Now.ToString("yyyy-MM-dd");
        public int GiftAmount => 250 + Mathf.Min(Save.D.giftStreak, 6) * 150 + Save.D.level * 20;

        void CheckDailyGift() { }

        public int ClaimGift()
        {
            if (!GiftAvailable) return 0;
            string yesterday = System.DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
            Save.D.giftStreak = Save.D.lastGift == yesterday ? Save.D.giftStreak + 1 : 0;
            int amt = GiftAmount;
            Save.D.lastGift = System.DateTime.Now.ToString("yyyy-MM-dd");
            Save.AddCoins(amt);
            Save.Write();
            return amt;
        }

        void OnApplicationQuit() { Save.Write(); }
    }
}
