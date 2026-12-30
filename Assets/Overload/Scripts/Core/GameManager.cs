using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Overload
{
    public enum GameState
    {
        Title,
        Controls,
        Settings,
        Playing,
        Paused,
        GameOver,
        Victory
    }

    /// <summary>
    /// Owns the run state machine: title -> waves -> death/victory, pause, retry and best time.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        private const string BestTimeKey = "OverloadBestTime";
        private const string ShakeKey = "OverloadCameraShake";
        // Set to 1 once the player has chosen first vs third person on the very first run.
        private const string ViewAskedKey = "OverloadViewAsked";

        public GameState State { get; private set; } = GameState.Title;
        public int CurrentWave { get; private set; }
        public WaveSpawner Spawner => _spawner;
        public float ClearTime { get; private set; }
        public float BestTime { get; private set; } = -1f;
        public bool NewBest { get; private set; }
        public float RunTime => _runTime;
        public int EnemiesDefeated => _enemiesDefeated;

        private GameContext _ctx;
        private GameUI _ui;
        private WaveSpawner _spawner;
        private PlayerController _player;
        private float _runTime;
        private int _enemiesDefeated;
        private GameState _menuBackState = GameState.Title;
        private bool _lowHealthWarned;
        private Coroutine _waveFlow;
        private bool _tipPause;

        /// <summary>True while gameplay is frozen because a contextual tip is on screen.</summary>
        public bool TipPaused => _tipPause;

        public void Initialize(GameContext ctx, GameUI ui, WaveSpawner spawner)
        {
            _ctx = ctx;
            _ui = ui;
            _spawner = spawner;

            _spawner.WaveStarted += OnWaveStarted;
            _spawner.WaveCleared += OnWaveCleared;
            _spawner.EnemyCountChanged += OnEnemyCountChanged;
            EnemyBase.AnyDied += OnAnyEnemyDied;

            BestTime = PlayerPrefs.GetFloat(BestTimeKey, -1f);

            bool shake = PlayerPrefs.GetInt(ShakeKey, 1) == 1;
            if (_ctx.CameraRig != null)
            {
                _ctx.CameraRig.SetShakeEnabled(shake);
            }
        }

        public void BindPlayer(PlayerController player)
        {
            _player = player;
            player.Health.Changed += OnPlayerHealthChanged;
            player.Charge.Changed += _ui.SetCharge;
            player.Charge.Full += OnChargeFull;
            if (player.Combat != null)
            {
                player.Combat.HitLanded += _ui.FlashHitMarker;
            }
            if (player.Effects != null)
            {
                _ui.BindEffects(player.Effects);
            }
        }

        private void OnDestroy()
        {
            EnemyBase.AnyDied -= OnAnyEnemyDied;
            if (_player != null && _player.Combat != null && _ui != null)
            {
                _player.Combat.HitLanded -= _ui.FlashHitMarker;
            }
        }

        private void OnAnyEnemyDied(EnemyBase enemy)
        {
            if (State == GameState.Playing)
            {
                _enemiesDefeated++;
            }
        }

        private void OnPlayerHealthChanged(float current, float max)
        {
            _ui.SetHealth(current, max);
            if (State == GameState.Playing && !_lowHealthWarned && current > 0f && current <= 28f)
            {
                _lowHealthWarned = true;
                _ui.Danger("HULL CRITICAL — EVADE", 2.2f, GameColors.Red);
                _ctx.Audio.Play(SfxId.Warning, 0.9f, 0.8f);
            }
            if (current > 40f)
            {
                _lowHealthWarned = false;
            }
        }

        private void OnChargeFull()
        {
            if (State != GameState.Playing)
            {
                return;
            }
            _ctx.Audio.Play(SfxId.ChargeFull, 0.85f, 1f);
            _ui.Danger("SHOCKWAVE READY", 1.4f, GameColors.Cyan);
            _ui.NotifyShockwaveReady();
        }

        // ------------------------------------------------------------------ state
        public void ShowTitle()
        {
            StopFlow();
            Time.timeScale = 1f;
            _spawner.ResetAll();
            _ctx.Pool.ClearAllProjectiles();
            ClearPickups();
            _ctx.Pickups?.ResetForRun();
            _ctx.Feel.ResetEffects();
            _ctx.Feel.SetCamera(_ctx.CameraRig);
            _player.SetTitleState();
            _ctx.CameraRig.ApplyCursor(false);
            _ctx.CameraRig.TitleView();
            _ctx.Arena.SetAlarm(false);
            _ctx.Arena.SetWave(0);
            _ctx.Audio.SetAmbientIntensity(false);
            _menuBackState = GameState.Title;
            _ui.ShowBoss(false);
            CurrentWave = 0;
            SetState(GameState.Title);
        }

        public void ShowControls()
        {
            if (State == GameState.Paused)
            {
                _menuBackState = GameState.Paused;
            }
            else if (State == GameState.Title)
            {
                _menuBackState = GameState.Title;
            }
            else if (State != GameState.Settings && State != GameState.Controls)
            {
                return;
            }
            SetState(GameState.Controls);
        }

        public void ShowSettings()
        {
            if (State == GameState.Paused)
            {
                _menuBackState = GameState.Paused;
            }
            else if (State == GameState.Title || State == GameState.Controls)
            {
                _menuBackState = GameState.Title;
            }
            else if (State != GameState.Settings)
            {
                return;
            }
            SetState(GameState.Settings);
        }

        /// <summary>Back from controls/settings, or return to title from end screens.</summary>
        public void BackToTitle()
        {
            if (_menuBackState == GameState.Paused && (State == GameState.Controls || State == GameState.Settings))
            {
                SetState(GameState.Paused);
                return;
            }
            ShowTitle();
        }

        public void StartRun()
        {
            // First run only: ask whether the player wants first or third person before starting.
            if (PlayerPrefs.GetInt(ViewAskedKey, 0) == 0)
            {
                _ui.ShowViewModeChoice(() =>
                {
                    PlayerPrefs.SetInt(ViewAskedKey, 1);
                    PlayerPrefs.Save();
                    StartRun();
                });
                return;
            }

            StopFlow();
            Time.timeScale = 1f;

            _spawner.ResetAll();
            _ctx.Pool.ClearAllProjectiles();
            ClearPickups();
            _ctx.Pickups?.ResetForRun();
            _ctx.Feel.ResetEffects();
            _ctx.Feel.SetCamera(_ctx.CameraRig);
            _ctx.CameraRig.SetShakeEnabled(PlayerPrefs.GetInt(ShakeKey, 1) == 1);
            _ctx.CameraRig.FollowTarget();
            _ctx.Audio.SetAmbientIntensity(false);
            _ctx.Audio.PlayAmbient();
            _ctx.Arena.SetAlarm(false);

            _runTime = 0f;
            _enemiesDefeated = 0;
            _lowHealthWarned = false;
            _tipPause = false;
            CurrentWave = 1;
            ClearTime = 0f;
            NewBest = false;

            _player.ResetForRun();
            _ui.ResetHud();
            _ui.ShowBoss(false);
            _ui.SetWave(1, GameContent.Waves.Length);
            _ui.SetHealth(_player.Health.Health.Current, _player.Health.Health.Max);
            _ui.SetCharge(_player.Charge.Current, _player.Charge.Max);
            _ui.SetTimer(0f);
            _ui.SetEnemyCount(0);

            SetState(GameState.Playing);
            _ui.BeginRunTips();
            _spawner.Begin(1);
        }

        public void RestartRun()
        {
            StartRun();
        }

        public void PauseGame()
        {
            if (State != GameState.Playing)
            {
                return;
            }
            SetState(GameState.Paused);
        }

        public void ResumeGame()
        {
            if (State != GameState.Paused)
            {
                return;
            }
            SetState(GameState.Playing);
        }

        /// <summary>
        /// Freezes gameplay while a contextual tip is on screen. The run stays in the Playing state;
        /// the cursor is released so the tip's check box can be clicked.
        /// </summary>
        public void SetTipPause(bool on)
        {
            if (_tipPause == on)
            {
                return;
            }
            _tipPause = on;
            if (State == GameState.Playing)
            {
                ApplyTimeScale();
                _ctx.CameraRig.ApplyCursor(!on);
            }
        }

        private void ApplyTimeScale()
        {
            bool keepFrozen = State == GameState.Paused ||
                              ((State == GameState.Controls || State == GameState.Settings) &&
                               _menuBackState == GameState.Paused);
            if (State == GameState.Playing)
            {
                Time.timeScale = _tipPause ? 0f : 1f;
            }
            else if (keepFrozen)
            {
                Time.timeScale = 0f;
            }
            else if (State != GameState.Victory)
            {
                Time.timeScale = 1f;
            }
        }

        public void QuitToTitle()
        {
            ShowTitle();
        }

        public void PlayerDied()
        {
            if (State != GameState.Playing)
            {
                return;
            }

            StopFlow();
            _spawner.Stop();
            _ctx.Pool.ClearAllProjectiles();
            _ctx.Pickups?.ClearAll();
            _player.Effects?.ResetEffects();
            _ctx.Fx.ClearAll();
            _ctx.Feel.HurtFlash(40f);
            _ctx.Feel.FlashScreen(GameColors.Red, 0.5f);
            _ctx.Feel.Shake(0.9f);
            _ctx.Audio.Play(SfxId.Defeat, 0.9f, 1f);
            _ctx.Audio.SetAmbientIntensity(false);
            _ctx.Arena.SetAlarm(true);
            _ui.ShowBoss(false);
            _ui.Danger("", 0f);
            _ui.SetGameOver(CurrentWave, _runTime, _enemiesDefeated);
            SetState(GameState.GameOver);
        }

        public void BossDefeated(CoreWarden boss)
        {
            if (State != GameState.Playing)
            {
                return;
            }

            StopFlow();
            _spawner.Stop();
            _ctx.Pool.ClearAllProjectiles();
            ClearPickups();
            _ctx.Pickups?.ClearAll();
            _ctx.Fx.ClearAll();

            ClearTime = _runTime;
            float previousBest = PlayerPrefs.GetFloat(BestTimeKey, -1f);
            NewBest = previousBest < 0f || ClearTime < previousBest;
            BestTime = NewBest ? ClearTime : previousBest;
            if (NewBest)
            {
                PlayerPrefs.SetFloat(BestTimeKey, BestTime);
                PlayerPrefs.Save();
            }

            _ctx.Arena.SetAlarm(false);
            _ctx.Audio.SetAmbientIntensity(false);
            _ctx.Audio.Play(SfxId.Victory, 0.9f, 1f);
            _ctx.Feel.FlashScreen(GameColors.Cyan, 0.7f);
            _ctx.Feel.Shake(0.8f);
            _ui.ShowBoss(false);
            _ui.SetVictory(ClearTime, BestTime, NewBest);
            _ui.Announce("REACTOR SECURED", 2.2f, "THE CORE WARDEN HAS FALLEN");
            SetState(GameState.Victory);
            Time.timeScale = 0.35f;

            if (boss != null)
            {
                StartCoroutine(DespawnBossAfterDelay(boss, 1.4f));
            }
        }

        private IEnumerator DespawnBossAfterDelay(CoreWarden boss, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (boss != null && _ctx.Pool != null)
            {
                _ctx.Pool.ReturnEnemy(boss);
            }
        }

        public void DebugVictory()
        {
            if (State == GameState.Playing)
            {
                BossDefeated(null);
            }
        }

        private void SetState(GameState state)
        {
            State = state;
            if (state == GameState.Title || state == GameState.GameOver || state == GameState.Victory)
            {
                _tipPause = false;
            }
            if (state != GameState.Victory)
            {
                ApplyTimeScale();
            }

            if (state == GameState.Title && _player != null && _player.Visuals != null)
            {
                _player.Visuals.HideViewmodel();
            }

            _ctx.CameraRig.ApplyCursor(state == GameState.Playing && !_tipPause);
            _ui.ShowScreen(state);
        }

        private void StopFlow()
        {
            if (_waveFlow != null)
            {
                StopCoroutine(_waveFlow);
                _waveFlow = null;
            }
        }

        private void ClearPickups()
        {
            var pickups = Object.FindObjectsByType<HealthPickup>();
            for (int i = 0; i < pickups.Length; i++)
            {
                if (pickups[i] != null)
                {
                    Destroy(pickups[i].gameObject);
                }
            }
        }

        // ------------------------------------------------------------------ wave flow
        private void OnWaveStarted(int wave)
        {
            CurrentWave = wave;
            WaveDefinition definition = GameContent.Waves[wave - 1];
            _ui.SetWave(wave, GameContent.Waves.Length);
            _ui.Announce("WAVE " + wave, 1.5f, definition.teaches);
            _ctx.Audio.Play(SfxId.WaveStart, 0.8f, 1f);
            _ctx.Arena.SetWave(wave);
            _ctx.Arena.SetAlarm(definition.bossWave);
            _ctx.Audio.SetAmbientIntensity(definition.bossWave);

            if (definition.bossWave)
            {
                _ui.ShowBoss(true);
                EnemyStats stats = GameContent.Stats(EnemyKind.CoreWarden);
                _ui.SetBossHealth(stats.maxHealth, stats.maxHealth);
                _ctx.Feel.Shake(0.35f);
            }
            else
            {
                _ui.ShowBoss(false);
            }
        }

        private void OnEnemyCountChanged(int count)
        {
            _ui.SetEnemyCount(count);
        }

        private void OnWaveCleared(int wave)
        {
            if (State != GameState.Playing || wave >= GameContent.Waves.Length)
            {
                return;
            }

            _ui.SetEnemyCount(0);
            _ui.Announce("WAVE CLEARED", 1.6f, "SALVAGE CELL DEPLOYED");
            _ctx.Audio.Play(SfxId.WaveStart, 0.6f, 0.85f);
            _ctx.Arena.SetAlarm(false);

            // Restore player health on wave clear (substantial heal).
            if (_player != null && _player.Health != null && _player.Health.Health != null)
            {
                float healAmount = GameConfig.WaveHealAmount;
                _player.Health.Health.Heal(healAmount);
            }

            HealthPickup.Create(new Vector3(0f, 0f, 4.2f), _ctx.Materials, _ctx.Fx, _ctx.Audio, _player, _ui);

            if (_waveFlow != null)
            {
                StopCoroutine(_waveFlow);
            }
            _waveFlow = StartCoroutine(NextWaveAfter(wave + 1, 2.2f));
        }

        private IEnumerator NextWaveAfter(int wave, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (State == GameState.Playing)
            {
                _spawner.Begin(wave);
            }
            _waveFlow = null;
        }

        // ------------------------------------------------------------------ loop
        private void Update()
        {
            if (State == GameState.Playing)
            {
                _runTime += Time.deltaTime;
                _ui.SetTimer(_runTime);
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                switch (State)
                {
                    case GameState.Playing:
                        PauseGame();
                        break;
                    case GameState.Paused:
                        if (!_ui.CancelDialog())
                        {
                            ResumeGame();
                        }
                        break;
                    case GameState.Controls:
                    case GameState.Settings:
                        BackToTitle();
                        break;
                    case GameState.GameOver:
                    case GameState.Victory:
                        BackToTitle();
                        break;
                }
            }

            if ((State == GameState.GameOver || State == GameState.Victory) &&
                keyboard.rKey.wasPressedThisFrame)
            {
                RestartRun();
            }

            // The view can also be switched from the pause menu; the player controller handles V during play.
            if (State == GameState.Paused && keyboard.vKey.wasPressedThisFrame && !_ui.HasDialogOpen)
            {
                _ctx.CameraRig.ToggleView();
            }
        }
    }
}
