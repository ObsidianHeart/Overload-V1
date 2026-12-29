using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Overload
{
    /// <summary>
    /// Scene entry point. Everything is constructed at runtime from primitives and procedural
    /// materials so the prototype needs no external assets.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        private MaterialLibrary _materials;
        private AudioManager _audio;
        private FxManager _fx;
        private Arena _arena;
        private PoolManager _pool;
        private WaveSpawner _spawner;
        private GameManager _game;
        private GameUI _ui;
        private WorldHealthBars _bars;
        private GameFeel _feel;
        private ArenaCamera _rig;
        private Camera _camera;
        private PlayerController _player;
        private GameContext _ctx;

        private bool _autoTest;
        private bool _soakTest;
        private bool _soakInvulnerable;
        private bool _hitTest;
        private string _autoTestDirectory;
        private string _autoTestLog;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            // Fast Enter Play Mode keeps engine values between sessions, so never inherit a paused
            // or victory slow-motion time scale from the previous Play.
            Time.timeScale = 1f;

            ParseCommandLine();
            BuildGame();
        }

        private void Start()
        {
            if (_autoTest)
            {
                StartCoroutine(AutoTestRoutine());
            }
            else if (_soakTest)
            {
                StartCoroutine(SoakRoutine());
            }
            else if (_hitTest)
            {
                StartCoroutine(HitTestRoutine());
            }
            else
            {
                _game.ShowTitle();
            }
        }

        private void ParseCommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-autotest", StringComparison.OrdinalIgnoreCase))
                {
                    _autoTest = true;
                }
                if (string.Equals(args[i], "-soak", StringComparison.OrdinalIgnoreCase))
                {
                    _soakTest = true;
                }
                if (string.Equals(args[i], "-soakinvuln", StringComparison.OrdinalIgnoreCase))
                {
                    _soakInvulnerable = true;
                }
                if (string.Equals(args[i], "-hittest", StringComparison.OrdinalIgnoreCase))
                {
                    _hitTest = true;
                }
            }
        }

        private void BuildGame()
        {
            _materials = new MaterialLibrary();

            var audioObject = new GameObject("Audio Manager");
            _audio = audioObject.AddComponent<AudioManager>();
            _audio.Initialize();

            var fxObject = new GameObject("FX Manager");
            _fx = fxObject.AddComponent<FxManager>();
            _fx.Initialize(_materials);

            _arena = ArenaBuilder.Build(_materials, _fx, _audio);

            _pool = new GameObject("Pool Manager").AddComponent<PoolManager>();

            _ctx = new GameContext
            {
                Materials = _materials,
                Audio = _audio,
                Fx = _fx,
                Arena = _arena,
                Pool = _pool
            };

            _pool.Initialize(_ctx);

            _spawner = new GameObject("Wave Spawner").AddComponent<WaveSpawner>();
            _ctx.Spawner = _spawner;
            _spawner.Initialize(_ctx);

            var pickups = new GameObject("Pickup Spawner").AddComponent<PickupSpawner>();
            _ctx.Pickups = pickups;
            pickups.Initialize(_ctx);

            _game = new GameObject("Game Manager").AddComponent<GameManager>();
            _ctx.Game = _game;

            SetupCamera();

            _feel = _camera.gameObject.AddComponent<GameFeel>();
            _ctx.Feel = _feel;
            _feel.Initialize(_rig);

            var uiObject = new GameObject("UI Manager");
            _ui = uiObject.AddComponent<GameUI>();
            _ctx.UI = _ui;
            _ui.Initialize(_ctx, _game);

            _game.Initialize(_ctx, _ui, _spawner);
            _rig.Game = _game;

            _player = PlayerFactory.Create(_materials);
            _ctx.Player = _player;
            _player.Initialize(_ctx);

            _rig.Initialize(_camera, _player.transform);
            _game.BindPlayer(_player);

            var barsObject = new GameObject("Health Bar Manager");
            _bars = barsObject.AddComponent<WorldHealthBars>();
            _ctx.Bars = _bars;
            _bars.Initialize(_ctx);

            _feel.SetCamera(_rig);
        }

        private void SetupCamera()
        {
            _camera = Camera.main;
            if (_camera == null)
            {
                var cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                _camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }

            _camera.fieldOfView = GameConfig.CameraFov;
            _camera.nearClipPlane = 0.25f;
            _camera.farClipPlane = 120f;

            _rig = _camera.gameObject.AddComponent<ArenaCamera>();
            _ctx.MainCamera = _camera;
            _ctx.CameraRig = _rig;
        }

        // ------------------------------------------------------------------ autotest
        private IEnumerator AutoTestRoutine()
        {
            _autoTestDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "AutoTest"));
            Directory.CreateDirectory(_autoTestDirectory);
            _autoTestLog = Path.Combine(_autoTestDirectory, "autotest.log");
            Log("=== OVERLOAD AUTOTEST ===");
            Log("Screen: " + Screen.width + "x" + Screen.height + " @ " + Screen.currentResolution.refreshRateRatio);
            Log("Quality: " + QualitySettings.names[QualitySettings.GetQualityLevel()]);
            StartCoroutine(Watchdog(180f));

            yield return new WaitForSeconds(0.7f);
            yield return Shot("01_title");

            _game.ShowControls();
            yield return new WaitForSeconds(0.4f);
            yield return Shot("02_controls");

            _game.ShowSettings();
            yield return new WaitForSeconds(0.4f);
            yield return Shot("03_settings");

            _game.BackToTitle();
            yield return new WaitForSeconds(0.3f);

            _game.StartRun();
            _player.AutoPlay = true;
            _player.Health.InvulnerableOverride = true;
            Log("Run started");
            yield return new WaitForSecondsRealtime(0.4f);
            Log("Intro tip check: enabled=" + _ui.TipsEnabled + " visible=" + _ui.TipVisible + " title='" +
                _ui.TipTitle + "' bodyLen=" + _ui.TipBody.Length + " paused=" + _game.TipPaused +
                " timeScale=" + Time.timeScale);
            yield return Shot("04_wave1");
            _ui.DismissTips();
            yield return new WaitForSeconds(1.6f);

            // ---- pickups + camera switch checks -----------------------------------------------
            Log(_ctx.Pickups.SimulateRolls(200, EnemyKind.SparkDrone));
            Log(_ctx.Pickups.SimulateRolls(200, EnemyKind.Turret));
            Log(_ctx.Pickups.SimulateRolls(200, EnemyKind.ShieldBot));
            Log("View at start: " + _rig.View + " savedPref=" + PlayerPrefs.GetInt(ArenaCamera.ViewKey, 0) +
                " sensitivity=" + _rig.Sensitivity.ToString("0.0"));

            Vector3 pp = _player.transform.position;
            Pickup shieldPickup = _ctx.Pickups.DebugSpawn(PickupType.Shield, pp + new Vector3(-2.4f, 0f, 2.9f));
            _ctx.Pickups.DebugSpawn(PickupType.StunGrenade, pp + new Vector3(0f, 0f, 3.2f));
            _ctx.Pickups.DebugSpawn(PickupType.Buffer, pp + new Vector3(2.4f, 0f, 2.9f));
            MeshRenderer pickupRenderer = shieldPickup.GetComponentInChildren<MeshRenderer>();
            Material pickupMaterial = pickupRenderer != null ? pickupRenderer.sharedMaterial : null;
            Log("Spawned 3 debug pickups, active=" + _ctx.Pickups.ActiveCount + " badgeMat=" +
                (pickupMaterial != null ? pickupMaterial.name + " emission=" + pickupMaterial.GetColor("_EmissionColor") : "null"));
            yield return new WaitForSeconds(0.25f);
            yield return Shot("05_pickups");

            // Collect one by walking into it, then grant the rest for the HUD state shot.
            _ctx.Pickups.DebugSpawn(PickupType.StunGrenade, _player.transform.position + new Vector3(0.3f, 0f, 0.5f));
            yield return new WaitForSeconds(0.35f);
            Log("After stepping on grenade pickup: grenades=" + _player.Effects.Grenades +
                " active=" + _ctx.Pickups.ActiveCount);
            _player.Effects.Grant(PickupType.StunGrenade);
            _player.Effects.Grant(PickupType.Shield);
            _player.Effects.Grant(PickupType.Buffer);
            yield return new WaitForSeconds(0.3f);
            float hpBefore = _player.Health.Health.Current;
            float shieldBefore = _player.Effects.Shield;
            float absorbed = _player.Effects.AbsorbDamage(15f);
            Log("Shield absorb test: shield " + shieldBefore + " -> " + _player.Effects.Shield + " absorbed=" +
                absorbed + " hp " + hpBefore + " -> " + _player.Health.Health.Current +
                " speedMul=" + _player.Effects.SpeedMultiplier + " attackMul=" + _player.Effects.AttackSpeedMultiplier);
            yield return Shot("06_effects_hud");

            // First person: move to the open floor facing the core gate so the reticle, arm, wrench,
            // arrows and HUD icons are all clearly visible in the shot.
            _player.AutoPlay = false;
            _player.transform.position = new Vector3(0f, 0f, -6.5f);
            _player.transform.rotation = Quaternion.identity;
            _rig.FollowTarget();
            _rig.SetView(ViewMode.FirstPerson, true);
            Log("Switched to " + _rig.View + " cursorLock=" + Cursor.lockState + " cursorVisible=" + Cursor.visible +
                " savedPref=" + PlayerPrefs.GetInt(ArenaCamera.ViewKey, 0) + " switching=" + _rig.IsSwitching);
            _ctx.Pickups.ClearAll();
            Pickup fpShield = _ctx.Pickups.DebugSpawn(PickupType.Shield, new Vector3(-1.5f, 0f, -2.6f));
            Pickup fpGrenade = _ctx.Pickups.DebugSpawn(PickupType.StunGrenade, new Vector3(0f, 0f, -2.2f));
            Pickup fpBuffer = _ctx.Pickups.DebugSpawn(PickupType.Buffer, new Vector3(1.5f, 0f, -2.6f));
            LogPickupMaterial("shield", fpShield);
            LogPickupMaterial("grenade", fpGrenade);
            LogPickupMaterial("buffer", fpBuffer);
            yield return new WaitForSeconds(0.9f);
            yield return Shot("07_first_person");
            LogState("first person");

            // Toggle back with a real blend and verify that a second press inside the 0.25 s lock is ignored.
            _rig.ToggleView();
            _rig.ToggleView();
            Log("Toggle lock check: view=" + _rig.View + " switching=" + _rig.IsSwitching + " savedPref=" +
                PlayerPrefs.GetInt(ArenaCamera.ViewKey, 0));
            yield return new WaitForSeconds(0.35f);
            _rig.ToggleView();
            Log("After lock: view=" + _rig.View + " switching=" + _rig.IsSwitching + " savedPref=" +
                PlayerPrefs.GetInt(ArenaCamera.ViewKey, 0));
            _rig.SetView(ViewMode.ThirdPerson, true);
            Log("Switched back to " + _rig.View + " cursorLock=" + Cursor.lockState + " cursorVisible=" + Cursor.visible +
                " savedPref=" + PlayerPrefs.GetInt(ArenaCamera.ViewKey, 0));
            _player.transform.position = new Vector3(0f, 0f, 0f);
            _player.transform.rotation = Quaternion.identity;
            _ctx.Pickups.ResetForRun();
            _player.Effects.ResetEffects();
            _player.AutoPlay = true;
            yield return new WaitForSeconds(0.4f);

            yield return new WaitForSeconds(0.6f);
            yield return Shot("08_wave1_combat");
            LogState("wave1 combat");

            _game.PauseGame();
            Log("Paused");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("09_paused");
            _game.ResumeGame();
            Log("Resumed");

            yield return new WaitForSeconds(0.8f);
            _ctx.Spawner.Begin(3);
            Log("Forced wave 3");
            yield return new WaitForSeconds(3.6f);
            yield return Shot("10_wave3");
            LogState("wave3");

            _ctx.Spawner.Begin(5);
            Log("Forced wave 5 (boss)");
            _player.AutoPlay = false;
            _player.Health.InvulnerableOverride = false;
            float bossTestHp = _player.Health.Health.Current;
            yield return new WaitForSeconds(2.0f);
            yield return Shot("11_boss");
            LogState("boss spawn");
            yield return new WaitForSeconds(4.0f);
            yield return Shot("12_boss_fight");
            LogState("boss fight");
            Log("Boss burst test: idle player hp " + bossTestHp + " -> " + _player.Health.Health.Current +
                " (burst must be able to hit)");
            _player.Health.InvulnerableOverride = true;

            _game.DebugVictory();
            yield return new WaitForSeconds(0.9f);
            yield return Shot("13_victory");

            _game.StartRun();
            _ui.DismissTips();
            yield return new WaitForSeconds(1.4f);
            _game.PlayerDied();
            yield return new WaitForSeconds(0.8f);
            yield return Shot("14_game_over");
            LogState("game over");

            // Regression for fast Enter Play Mode (Domain Reload disabled): the runtime ScriptableObject
            // cache survives a Play session while its assets are destroyed. Destroy them on purpose and
            // confirm the accessors rebuild usable content instead of handing out dead references.
            DropTable staleDrops = PickupContent.Drops;
            EnemyStats staleStats = GameContent.Stats(EnemyKind.CoreWarden);
            Destroy(staleDrops);
            Destroy(staleStats);
            yield return null;
            PickupDefinition[] rebuiltDefinitions = PickupContent.Definitions;
            DropTable rebuiltDrops = PickupContent.Drops;
            EnemyStats rebuiltStats = GameContent.Stats(EnemyKind.CoreWarden);
            Log("Cache rebuild test: drops=" + (rebuiltDrops != null ? "ok cap=" + rebuiltDrops.maxOnFloor : "NULL") +
                " definitions=" + (rebuiltDefinitions != null && rebuiltDefinitions.Length == 3 ? "ok" : "BAD") +
                " wardenHp=" + (rebuiltStats != null ? rebuiltStats.maxHealth.ToString("0") : "NULL"));

            Log("=== AUTOTEST COMPLETE ===");
            yield return new WaitForSeconds(0.4f);
            Application.Quit();
        }

        private IEnumerator Shot(string name)
        {
            // ScreenCapture stalls on some drivers while the game is frozen, so capture with a
            // running clock and restore the previous time scale afterwards.
            float timeScale = Time.timeScale;
            Time.timeScale = 1f;
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(_autoTestDirectory, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Log("Screenshot: " + name);
            yield return null;
            Time.timeScale = timeScale;
        }

        private IEnumerator SoakRoutine()
        {
            _autoTestDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "AutoTest"));
            Directory.CreateDirectory(_autoTestDirectory);
            _autoTestLog = Path.Combine(_autoTestDirectory, "soak.log");
            Log("=== OVERLOAD SOAK ===");
            Log("Invulnerable: " + _soakInvulnerable);
            StartCoroutine(Watchdog(210f));

            yield return new WaitForSeconds(0.5f);
            _game.StartRun();
            _ui.DismissTips();
            _player.AutoPlay = true;
            _player.Health.InvulnerableOverride = _soakInvulnerable;
            Time.timeScale = 2f;
            Log("Soak started at 2x speed");

            float elapsed = 0f;
            int lastWave = 0;
            int lastEnemies = -1;

            while (elapsed < 180f)
            {
                yield return new WaitForSecondsRealtime(1f);
                elapsed += 1f;
                // Onboarding tips freeze gameplay for the player; the soak keeps the clock running.
                _ui.DismissTips();
                if (_game.State == GameState.Playing)
                {
                    Time.timeScale = 2f;
                }

                if (_game.State != GameState.Playing && _game.State != GameState.Paused)
                {
                    LogState("finished " + _game.State);
                    break;
                }

                if (_game.CurrentWave != lastWave)
                {
                    lastWave = _game.CurrentWave;
                    LogState("wave " + lastWave);
                }
                else if (EnemyBase.Active.Count != lastEnemies)
                {
                    lastEnemies = EnemyBase.Active.Count;
                    LogState("enemies " + lastEnemies);
                }
                else if (Mathf.Repeat(elapsed, 10f) < 1.01f)
                {
                    LogState("tick");
                }
            }

            LogState("soak end");
            Log("=== SOAK COMPLETE ===");
            yield return new WaitForSecondsRealtime(0.3f);
            Application.Quit();
        }

        private IEnumerator HitTestRoutine()
        {
            _autoTestDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "AutoTest"));
            Directory.CreateDirectory(_autoTestDirectory);
            _autoTestLog = Path.Combine(_autoTestDirectory, "hittest.log");
            Log("=== OVERLOAD HIT TEST ===");
            StartCoroutine(Watchdog(60f));

            yield return new WaitForSeconds(0.5f);
            _game.StartRun();
            _ui.DismissTips();
            yield return new WaitForSeconds(0.6f);
            _ctx.Spawner.ResetAll();
            _ctx.Spawner.Stop();

            Vector3 p = _player.transform.position;
            _ctx.Pool.SpawnEnemy(EnemyKind.Turret, p + new Vector3(0f, 0f, 8f),
                Quaternion.LookRotation(Vector3.back));
            _ctx.Pool.SpawnEnemy(EnemyKind.SparkDrone, p + new Vector3(3.5f, 0f, 1f), Quaternion.identity);
            _ctx.Pool.SpawnEnemy(EnemyKind.ShieldBot, p + new Vector3(-4f, 0f, 3f), Quaternion.identity);
            Log("Test enemies spawned, player idle");

            for (int i = 0; i < 22; i++)
            {
                yield return new WaitForSeconds(1f);
                LogState("hit " + i);
                if (_game.State == GameState.GameOver)
                {
                    yield return Shot("hittest_game_over");
                    break;
                }
            }

            Log("=== HIT TEST COMPLETE ===");
            yield return new WaitForSecondsRealtime(0.3f);
            Application.Quit();
        }

        private IEnumerator Watchdog(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Log("WATCHDOG TIMEOUT — quitting");
            Application.Quit();
        }

        private void LogPickupMaterial(string label, Pickup pickup)
        {
            if (pickup == null)
            {
                Log("Pickup " + label + ": missing");
                return;
            }
            MeshRenderer[] meshes = pickup.GetComponentsInChildren<MeshRenderer>(true);
            string text = "";
            for (int i = 0; i < meshes.Length && i < 3; i++)
            {
                Material m = meshes[i].sharedMaterial;
                text += " [" + meshes[i].name + "=" + (m != null ? m.name : "null") + "]";
            }
            Log("Pickup " + label + ":" + text);
        }

        private void LogState(string label)
        {
            if (_player == null)
            {
                return;
            }
            Log(label + " | wave=" + _game.CurrentWave + " state=" + _game.State +
                " enemies=" + EnemyBase.Active.Count +
                " hp=" + _player.Health.Health.Current + "/" + _player.Health.Health.Max +
                " charge=" + Mathf.RoundToInt(_player.Charge.Current) +
                " bossHp=" + BossHealth() +
                " view=" + (_rig != null ? _rig.View.ToString() : "?") +
                " shield=" + (_player.Effects != null ? _player.Effects.Shield.ToString("0") : "?") +
                " grenades=" + (_player.Effects != null ? _player.Effects.Grenades : 0) +
                " buffer=" + (_player.Effects != null && _player.Effects.BufferActive) +
                " pickups=" + (_ctx.Pickups != null ? _ctx.Pickups.ActiveCount : 0) +
                " fps=" + Mathf.RoundToInt(1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)) +
                " pos=" + _player.transform.position);
        }

        private static string BossHealth()
        {
            for (int i = 0; i < EnemyBase.Active.Count; i++)
            {
                if (EnemyBase.Active[i] is CoreWarden boss && boss.Health != null)
                {
                    return Mathf.CeilToInt(boss.Health.Current) + "/" + Mathf.CeilToInt(boss.Health.Max);
                }
            }
            return "none";
        }

        private void Log(string message)
        {
            Debug.Log("[AUTOTEST] " + message);
            if (string.IsNullOrEmpty(_autoTestLog))
            {
                return;
            }
            try
            {
                File.AppendAllText(_autoTestLog, message + Environment.NewLine);
            }
            catch (Exception)
            {
                // Logging must never break the test run.
            }
        }
    }
}
