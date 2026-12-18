using UnityEngine;

namespace Overload
{
    public enum EnemyKind
    {
        SparkDrone,
        Turret,
        ShieldBot,
        CoreWarden
    }

    [CreateAssetMenu(menuName = "Overload/Enemy Stats", fileName = "EnemyStats")]
    public class EnemyStats : ScriptableObject
    {
        public EnemyKind kind;
        public string displayName;
        public float maxHealth = 40f;
        public float moveSpeed = 4f;
        public float attackDamage = 10f;
        public float attackRange = 6f;
        public float attackCooldown = 1.2f;
        public float telegraphTime = 0.4f;
        public float radius = 0.5f;
        public float height = 1f;
        public Color accentColor = Color.white;
        public int debrisCount = 10;
    }

    [CreateAssetMenu(menuName = "Overload/Wave Definition", fileName = "WaveDefinition")]
    public class WaveDefinition : ScriptableObject
    {
        public int waveNumber = 1;
        public int sparkDrones;
        public int turrets;
        public int shieldBots;
        public bool bossWave;
        public string teaches;
        public float spawnInterval = 0.65f;
    }

    public static class GameContent
    {
        private static EnemyStats[] _stats;
        private static WaveDefinition[] _waves;

        public static EnemyStats Stats(EnemyKind kind)
        {
            EnsureStats();
            for (int i = 0; i < _stats.Length; i++)
            {
                if (_stats[i].kind == kind)
                {
                    return _stats[i];
                }
            }
            return _stats[0];
        }

        public static WaveDefinition[] Waves
        {
            get
            {
                EnsureWaves();
                return _waves;
            }
        }

        /// <summary>Drops the cached definitions so the next access rebuilds them (see StaticState).</summary>
        public static void ResetCache()
        {
            _stats = null;
            _waves = null;
        }

        private static void EnsureStats()
        {
            if (StatsCacheValid())
            {
                return;
            }

            var spark = ScriptableObject.CreateInstance<EnemyStats>();
            spark.name = "Spark Drone";
            spark.kind = EnemyKind.SparkDrone;
            spark.displayName = "SPARK DRONE";
            spark.maxHealth = 40f;
            spark.moveSpeed = 4f;
            spark.attackDamage = 10f;
            spark.attackRange = 6f;
            spark.attackCooldown = 1.2f;
            spark.telegraphTime = 0.4f;
            spark.radius = 0.5f;
            spark.height = 1.1f;
            spark.accentColor = GameColors.Orange;
            spark.debrisCount = 8;

            var turret = ScriptableObject.CreateInstance<EnemyStats>();
            turret.name = "Turret";
            turret.kind = EnemyKind.Turret;
            turret.displayName = "SENTRY TURRET";
            turret.maxHealth = 60f;
            turret.moveSpeed = 0f;
            turret.attackDamage = 15f;
            turret.attackRange = 18f;
            turret.attackCooldown = 2.6f;
            turret.telegraphTime = 0.6f;
            turret.radius = 0.8f;
            turret.height = 1.5f;
            turret.accentColor = GameColors.Orange;
            turret.debrisCount = 12;

            var shield = ScriptableObject.CreateInstance<EnemyStats>();
            shield.name = "Shield Bot";
            shield.kind = EnemyKind.ShieldBot;
            shield.displayName = "BULWARK UNIT";
            shield.maxHealth = 100f;
            shield.moveSpeed = 2.5f;
            shield.attackDamage = 25f;
            shield.attackRange = 4.5f;
            shield.attackCooldown = 2f;
            shield.telegraphTime = 0.5f;
            shield.radius = 0.95f;
            shield.height = 2.1f;
            shield.accentColor = GameColors.Orange;
            shield.debrisCount = 16;

            var boss = ScriptableObject.CreateInstance<EnemyStats>();
            boss.name = "Core Warden";
            boss.kind = EnemyKind.CoreWarden;
            boss.displayName = "CORE WARDEN";
            boss.maxHealth = 600f;
            boss.moveSpeed = 2.2f;
            boss.attackDamage = 30f;
            boss.attackRange = 20f;
            boss.attackCooldown = 2.4f;
            boss.telegraphTime = 0.8f;
            boss.radius = 1.65f;
            boss.height = 4f;
            boss.accentColor = GameColors.Red;
            boss.debrisCount = 40;

            _stats = new[] { spark, turret, shield, boss };
        }

        /// <summary>
        /// True only when the cache exists and every entry is still alive. With Domain Reload
        /// disabled the static array survives a Play session but its ScriptableObjects are destroyed,
        /// so checking the array alone would hand out dead stats/waves on the next Play.
        /// </summary>
        private static bool StatsCacheValid()
        {
            if (_stats == null || _stats.Length < 4)
            {
                return false;
            }
            for (int i = 0; i < _stats.Length; i++)
            {
                if (_stats[i] == null)
                {
                    return false;
                }
            }
            return true;
        }

        private static void EnsureWaves()
        {
            if (WavesCacheValid())
            {
                return;
            }

            _waves = new[]
            {
                CreateWave(1, 4, 0, 0, false, "MOVE · DASH · STRIKE"),
                CreateWave(2, 5, 1, 0, false, "DASH THROUGH SHOTS"),
                CreateWave(3, 4, 2, 1, false, "FLANK THE SHIELD"),
                CreateWave(4, 6, 2, 2, false, "USE THE SHOCKWAVE"),
                CreateWave(5, 0, 0, 0, true, "CORE WARDEN")
            };
        }

        private static bool WavesCacheValid()
        {
            if (_waves == null || _waves.Length < 5)
            {
                return false;
            }
            for (int i = 0; i < _waves.Length; i++)
            {
                if (_waves[i] == null)
                {
                    return false;
                }
            }
            return true;
        }

        private static WaveDefinition CreateWave(int number, int spark, int turret, int shield, bool boss, string teaches)
        {
            var wave = ScriptableObject.CreateInstance<WaveDefinition>();
            wave.name = "Wave " + number;
            wave.waveNumber = number;
            wave.sparkDrones = spark;
            wave.turrets = turret;
            wave.shieldBots = shield;
            wave.bossWave = boss;
            wave.teaches = teaches;
            wave.spawnInterval = number == 5 ? 1.2f : 0.65f;
            return wave;
        }
    }
}
