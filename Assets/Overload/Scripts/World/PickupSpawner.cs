using System.Collections.Generic;
using UnityEngine;

namespace Overload
{
    /// <summary>
    /// Listens to enemy deaths and rolls the drop table. Enemy code never knows about pickups.
    /// </summary>
    public class PickupSpawner : MonoBehaviour
    {
        private GameContext _ctx;
        private readonly List<Pickup> _active = new List<Pickup>(4);
        private readonly Dictionary<PickupType, Stack<Pickup>> _pool = new Dictionary<PickupType, Stack<Pickup>>(4);
        private Transform _root;
        private float _lastDropTime = -999f;
        private int _dryKills;
        private float _nextDebugLogTime;

        public int ActiveCount => _active.Count;
        public int DryKills => _dryKills;
        public int TotalDrops { get; private set; }
        public readonly int[] DropCounts = new int[3];

        public void Initialize(GameContext ctx)
        {
            _ctx = ctx;
            _root = new GameObject("Pickups").transform;
            EnemyBase.AnyDied += OnEnemyDied;
        }

        private void OnDestroy()
        {
            EnemyBase.AnyDied -= OnEnemyDied;
        }

        public void ResetForRun()
        {
            ClearAll();
            _lastDropTime = -999f;
            _dryKills = 0;
        }

        public void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                ReturnPickup(_active[i]);
            }
            _active.Clear();
        }

        private void OnEnemyDied(EnemyBase enemy)
        {
            if (_ctx == null || _ctx.Game == null || _ctx.Game.State != GameState.Playing || enemy == null ||
                enemy.Stats == null)
            {
                return;
            }

            EnemyKind kind = enemy.Stats.kind;
            // The Core Warden drops nothing; its summoned drones drop as normal Spark Drones.
            if (kind == EnemyKind.CoreWarden)
            {
                return;
            }

            // Resolve the table every death so a rebuilt cache after a Play session is picked up.
            DropTable table = PickupContent.Drops;
            if (table == null)
            {
                return;
            }

            // Hard floor limit: never more than two pickups waiting at once.
            if (_active.Count >= table.maxOnFloor)
            {
                return;
            }

            bool badLuck = _dryKills >= table.badLuckKills;
            if (Time.time - _lastDropTime < table.minDropInterval)
            {
                // Never drop again within 8 s of the last pickup. Bad luck waits for the cooldown to end,
                // every other kill still counts as a dry kill.
                if (!badLuck)
                {
                    _dryKills++;
                }
                return;
            }
            if (!badLuck)
            {
                float chance = table.Chance(kind);
                if (chance <= 0f || Random.value > chance)
                {
                    _dryKills++;
                    return;
                }
            }

            Vector3 position = _ctx.Arena != null
                ? _ctx.Arena.ClampToBounds(enemy.transform.position, 0.7f)
                : enemy.transform.position;
            Drop(ChooseType(), position);
        }

        private PickupType ChooseType()
        {
            PickupDefinition[] definitions = PickupContent.Definitions;
            float total = 0f;
            for (int i = 0; i < definitions.Length; i++)
            {
                total += Mathf.Max(0f, definitions[i].weight);
            }
            float roll = Random.value * total;
            for (int i = 0; i < definitions.Length; i++)
            {
                roll -= Mathf.Max(0f, definitions[i].weight);
                if (roll <= 0f)
                {
                    return definitions[i].type;
                }
            }
            return definitions[definitions.Length - 1].type;
        }

        private void Drop(PickupType type, Vector3 position)
        {
            Pickup pickup = Get(type);
            pickup.Activate(position);
            _active.Add(pickup);
            _lastDropTime = Time.time;
            _dryKills = 0;
            TotalDrops++;
            DropCounts[(int)type]++;
            if (_ctx.Audio != null)
            {
                _ctx.Audio.Play(SfxId.PickupSpawn, 0.65f, 1f);
            }
        }

        private Pickup Get(PickupType type)
        {
            if (!_pool.TryGetValue(type, out Stack<Pickup> stack))
            {
                stack = new Stack<Pickup>(2);
                _pool[type] = stack;
            }
            if (stack.Count > 0)
            {
                return stack.Pop();
            }

            var go = new GameObject("Pickup " + type);
            go.transform.SetParent(_root, false);
            var pickup = go.AddComponent<Pickup>();
            pickup.Build(this, type, _ctx);
            go.SetActive(false);
            return pickup;
        }

        public void ReturnPickup(Pickup pickup)
        {
            if (pickup == null)
            {
                return;
            }
            _active.Remove(pickup);
            pickup.Deactivate();
            if (!_pool.TryGetValue(pickup.Type, out Stack<Pickup> stack))
            {
                stack = new Stack<Pickup>(2);
                _pool[pickup.Type] = stack;
            }
            stack.Push(pickup);
        }

        /// <summary>Test hook used by the autotest harness to show pickups on demand.</summary>
        public Pickup DebugSpawn(PickupType type, Vector3 position)
        {
            Pickup pickup = Get(type);
            pickup.Activate(position);
            _active.Add(pickup);
            return pickup;
        }

        /// <summary>
        /// Mirrors the live drop rules without touching the scene, used by the autotest harness to log
        /// drop rates and verify bad-luck protection over a large number of kills.
        /// </summary>
        public string SimulateRolls(int kills, EnemyKind kind)
        {
            DropTable table = PickupContent.Drops;
            float tableChance = table.Chance(kind);

            // 1) Raw table rolls: one roll per kill with only the per-enemy drop chance applied.
            int rawDrops = 0;
            int[] rawCounts = new int[3];
            for (int i = 0; i < kills; i++)
            {
                if (Random.value <= tableChance)
                {
                    rawDrops++;
                    rawCounts[(int)ChooseType()]++;
                }
            }

            // 2) Full live rules: 0.6 s between kills, pickups collected now and then, 8 s cooldown,
            //    max 2 on the floor and bad-luck protection after 8 dry kills.
            int active = 0;
            float lastDrop = -999f;
            int dry = 0;
            int drops = 0;
            int badLuckTriggers = 0;
            for (int i = 0; i < kills; i++)
            {
                float now = i * 0.6f;
                if (active > 0 && i % 6 == 5)
                {
                    active--;
                }
                if (active >= table.maxOnFloor)
                {
                    continue;
                }
                bool badLuck = dry >= table.badLuckKills;
                bool cooledDown = now - lastDrop >= table.minDropInterval;
                bool dropped = cooledDown && (badLuck || Random.value <= tableChance);
                if (dropped)
                {
                    ChooseType();
                    drops++;
                    if (badLuck)
                    {
                        badLuckTriggers++;
                    }
                    dry = 0;
                    lastDrop = now;
                    active++;
                }
                else if (!badLuck)
                {
                    dry++;
                }
            }

            // 3) Type weights: 400 pure type rolls to check the 40 / 35 / 25 split.
            int[] weightCounts = new int[3];
            const int weightRolls = 400;
            for (int i = 0; i < weightRolls; i++)
            {
                weightCounts[(int)ChooseType()]++;
            }

            float rawRate = rawDrops * 100f / Mathf.Max(1, kills);
            float liveRate = drops * 100f / Mathf.Max(1, kills);
            return "Simulated " + kills + " " + kind + " kills: table=" + (tableChance * 100f).ToString("0") +
                   "% rawRolls=" + rawDrops + " (" + rawRate.ToString("0.0") + "%) [shield=" + rawCounts[0] +
                   " stun=" + rawCounts[1] + " buffer=" + rawCounts[2] + "]" +
                   " liveRules@0.6s/kill: drops=" + drops + " (" + liveRate.ToString("0.0") +
                   "%) badLuckDrops=" + badLuckTriggers +
                   " | typeWeights(" + weightRolls + " rolls) shield=" + weightCounts[0] + " stun=" +
                   weightCounts[1] + " buffer=" + weightCounts[2];
        }
    }
}
