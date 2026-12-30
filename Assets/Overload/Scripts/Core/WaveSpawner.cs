using System;
using System.Collections.Generic;
using UnityEngine;

namespace Overload
{
    /// <summary>
    /// Wave director: spawns the GDD wave tables through the gate farthest from the player,
    /// caps the live enemy count and reports when a wave is cleared.
    /// </summary>
    public class WaveSpawner : MonoBehaviour
    {
        public event Action<int> WaveStarted;
        public event Action<int> WaveCleared;
        public event Action<int> EnemyCountChanged;

        private enum Phase
        {
            Idle,
            Spawning,
            Fighting,
            Done
        }

        private GameContext _ctx;
        private WaveDefinition _definition;
        private Phase _phase = Phase.Idle;
        private readonly List<EnemyKind> _queue = new List<EnemyKind>(16);
        private readonly List<EnemyBase> _alive = new List<EnemyBase>(16);
        private int _wave;
        private float _spawnTimer;
        private int _gateCursor;
        private bool _gateWarned;
        private SpawnGate _nextGate;
        private bool _bossSpawned;
        private int _lastReportedCount = -1;

        private const float TurretMinSeparation = 2.6f;

        public int CurrentWave => _wave;
        public int AliveCount => CountAlive();
        public int Remaining => CountAlive() + _queue.Count;
        public bool BossWave => _definition != null && _definition.bossWave;

        public void Initialize(GameContext ctx)
        {
            _ctx = ctx;
        }

        public void Begin(int wave)
        {
            if (_ctx == null)
            {
                return;
            }

            ResetAll();

            _wave = Mathf.Clamp(wave, 1, GameContent.Waves.Length);
            _definition = GameContent.Waves[_wave - 1];
            _queue.Clear();
            _phase = Phase.Spawning;
            // Add 3-4s ready delay before wave-1 first spawn; boss wave still uses 1.2s.
            _spawnTimer = _definition.bossWave ? 1.2f : (wave == 1 ? 3.5f : 0.55f);
            _gateCursor = UnityEngine.Random.Range(0, 4);
            _gateWarned = false;
            _bossSpawned = false;

            for (int i = 0; i < _definition.sparkDrones; i++)
            {
                _queue.Add(EnemyKind.SparkDrone);
            }
            for (int i = 0; i < _definition.turrets; i++)
            {
                _queue.Add(EnemyKind.Turret);
            }
            for (int i = 0; i < _definition.shieldBots; i++)
            {
                _queue.Add(EnemyKind.ShieldBot);
            }

            WaveStarted?.Invoke(_wave);
            ReportCount();
        }

        public void Stop()
        {
            _phase = Phase.Done;
            _queue.Clear();
        }

        public void ResetAll()
        {
            if (_ctx == null)
            {
                return;
            }

            for (int i = 0; i < _alive.Count; i++)
            {
                EnemyBase enemy = _alive[i];
                if (enemy == null)
                {
                    continue;
                }
                if (enemy.gameObject.activeInHierarchy)
                {
                    _ctx.Pool.ReturnEnemy(enemy);
                }
            }

            _alive.Clear();
            _queue.Clear();
            _phase = Phase.Idle;
            _wave = 0;
            _definition = null;
            _gateWarned = false;
            _bossSpawned = false;
            _lastReportedCount = -1;

            if (_ctx.Arena != null && _ctx.Arena.Gates != null)
            {
                for (int i = 0; i < _ctx.Arena.Gates.Length; i++)
                {
                    _ctx.Arena.Gates[i].SetWarning(false);
                }
            }
        }

        public void SpawnSummonedDrones(int count, Vector3 around)
        {
            if (_ctx == null)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                float angle = UnityEngine.Random.value * Mathf.PI * 2f;
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) *
                                 UnityEngine.Random.Range(2.2f, 4.2f);
                Vector3 position = _ctx.Arena.ClampToBounds(around + offset, 0.6f);
                var rotation = Quaternion.LookRotation(
                    (_ctx.Player != null ? _ctx.Player.transform.position - position : Vector3.forward)
                    .normalized, Vector3.up);
                EnemyBase drone = _ctx.Pool.SpawnEnemy(EnemyKind.SparkDrone, position, rotation);
                _alive.Add(drone);
                _ctx.Fx.SpawnFlash(position + Vector3.up * 0.8f, GameColors.Orange);
            }

            ReportCount();
        }

        private void Update()
        {
            if (_ctx == null || _phase == Phase.Idle || _phase == Phase.Done)
            {
                return;
            }

            float dt = Time.deltaTime;
            PruneDead();

            if (_phase == Phase.Spawning)
            {
                _spawnTimer -= dt;

                if (_definition != null && _definition.bossWave)
                {
                    if (!_bossSpawned && _spawnTimer <= 0f)
                    {
                        SpawnBoss();
                    }
                    return;
                }

                if (_queue.Count > 0)
                {
                    if (_spawnTimer > 0f)
                    {
                        return;
                    }

                    if (CountAlive() >= GameConfig.MaxEnemiesAlive)
                    {
                        _spawnTimer = 0.35f;
                        return;
                    }

                    if (!_gateWarned)
                    {
                        _nextGate = PickGate();
                        if (_nextGate != null)
                        {
                            _nextGate.SetWarning(true);
                        }
                        _gateWarned = true;
                        _spawnTimer = 0.45f;
                    }
                    else
                    {
                        SpawnFromGate(_nextGate);
                        _gateWarned = false;
                        _spawnTimer = _definition.spawnInterval;
                    }
                }
                else if (!_gateWarned)
                {
                    _phase = Phase.Fighting;
                }
            }

            if (_phase == Phase.Fighting)
            {
                if (CountAlive() == 0)
                {
                    _phase = Phase.Done;
                    WaveCleared?.Invoke(_wave);
                }
            }
        }

        private SpawnGate PickGate()
        {
            SpawnGate[] gates = _ctx.Arena.Gates;
            if (gates == null || gates.Length == 0)
            {
                return null;
            }

            if (_ctx.Player == null)
            {
                return gates[_gateCursor % gates.Length];
            }

            SpawnGate best = null;
            float bestDistance = -1f;
            for (int i = 0; i < gates.Length; i++)
            {
                SpawnGate gate = gates[i];
                if (gate == null || gate.SpawnPoint == null)
                {
                    continue;
                }
                float distance = (gate.SpawnPoint.position - _ctx.Player.transform.position).sqrMagnitude;
                if (distance > bestDistance)
                {
                    bestDistance = distance;
                    best = gate;
                }
            }

            _gateCursor++;
            return best ?? gates[_gateCursor % gates.Length];
        }

        private void SpawnFromGate(SpawnGate gate)
        {
            if (gate == null || gate.SpawnPoint == null || _queue.Count == 0)
            {
                _spawnTimer = 0.3f;
                return;
            }

            EnemyKind kind = _queue[0];
            _queue.RemoveAt(0);

            Vector2 jitter = UnityEngine.Random.insideUnitCircle * 0.85f;
            Vector3 position = _ctx.Arena.ClampToBounds(
                gate.SpawnPoint.position + new Vector3(jitter.x, 0f, jitter.y), 0.8f);

            // Turrets are stationary: make sure two turrets never spawn on top of each other by
            // re-rolling the spawn offset until it is clear of other live turrets.
            if (kind == EnemyKind.Turret)
            {
                position = PositionAwayFromTurrets(gate.SpawnPoint.position, position);
            }
            Vector3 look = _ctx.Player != null
                ? _ctx.Player.transform.position - position
                : Vector3.zero - position;
            look.y = 0f;
            Quaternion rotation = look.sqrMagnitude > 0.01f
                ? Quaternion.LookRotation(look.normalized, Vector3.up)
                : Quaternion.identity;

            gate.Flash();
            EnemyBase enemy = _ctx.Pool.SpawnEnemy(kind, position, rotation);
            _alive.Add(enemy);
            ReportCount();
        }

        /// <summary>Re-roll a turret spawn offset until it is separated from other live turrets.</summary>
        private Vector3 PositionAwayFromTurrets(Vector3 gatePos, Vector3 preferred)
        {
            Vector3 best = preferred;
            float bestD = DistanceToNearestTurretSqr(preferred);
            if (bestD >= TurretMinSeparation * TurretMinSeparation)
            {
                return best;
            }
            float limit = TurretMinSeparation * 1.6f;
            for (int i = 0; i < 20; i++)
            {
                Vector2 j = UnityEngine.Random.insideUnitCircle * limit;
                Vector3 p = _ctx.Arena.ClampToBounds(gatePos + new Vector3(j.x, 0f, j.y), 0.8f);
                float d = DistanceToNearestTurretSqr(p);
                if (d > bestD)
                {
                    bestD = d;
                    best = p;
                    if (d >= TurretMinSeparation * TurretMinSeparation)
                    {
                        break;
                    }
                }
            }
            return best;
        }

        private float DistanceToNearestTurretSqr(Vector3 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i < _alive.Count; i++)
            {
                EnemyBase e = _alive[i];
                if (e == null || !e.gameObject.activeInHierarchy || e.IsDead || e.Stats == null ||
                    e.Stats.kind != EnemyKind.Turret)
                {
                    continue;
                }
                float d = (e.transform.position - p).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                }
            }
            return best;
        }

        private void SpawnBoss()
        {
            _bossSpawned = true;
            Vector3 position = new Vector3(0f, 0f, 8.4f);
            Vector3 look = _ctx.Player != null
                ? _ctx.Player.transform.position - position
                : Vector3.back;
            look.y = 0f;
            Quaternion rotation = look.sqrMagnitude > 0.01f
                ? Quaternion.LookRotation(look.normalized, Vector3.up)
                : Quaternion.identity;

            EnemyBase boss = _ctx.Pool.SpawnEnemy(EnemyKind.CoreWarden, position, rotation);
            _alive.Add(boss);
            _phase = Phase.Fighting;
            _ctx.Fx.SpawnFlash(position + Vector3.up * 1.5f, GameColors.Red);
            _ctx.Audio.Play(SfxId.Spawn, 1f, 0.65f);
            _ctx.UI.ShowBoss(true);
            _ctx.UI.SetBossHealth(boss.Stats.maxHealth, boss.Stats.maxHealth);
            _ctx.UI.Danger("CORE WARDEN ONLINE", 2.2f, GameColors.Red);
            ReportCount();
        }

        private void PruneDead()
        {
            bool changed = false;
            for (int i = _alive.Count - 1; i >= 0; i--)
            {
                EnemyBase enemy = _alive[i];
                if (enemy == null || !enemy.gameObject.activeInHierarchy || enemy.IsDead)
                {
                    _alive.RemoveAt(i);
                    changed = true;
                }
            }

            if (changed)
            {
                ReportCount();
            }
        }

        private int CountAlive()
        {
            int count = 0;
            for (int i = 0; i < _alive.Count; i++)
            {
                EnemyBase enemy = _alive[i];
                if (enemy != null && enemy.gameObject.activeInHierarchy && !enemy.IsDead)
                {
                    count++;
                }
            }
            return count;
        }

        private void ReportCount()
        {
            int remaining = CountAlive() + _queue.Count;
            if (remaining == _lastReportedCount)
            {
                return;
            }
            _lastReportedCount = remaining;
            EnemyCountChanged?.Invoke(remaining);
        }
    }
}
