using UnityEngine;

namespace Overload
{
    public enum PickupType
    {
        Shield,
        StunGrenade,
        Buffer
    }

    /// <summary>
    /// Tunable definition for one enemy pickup type (type, weight, duration, colour, label).
    /// </summary>
    [CreateAssetMenu(menuName = "Overload/Pickup Definition", fileName = "PickupDefinition")]
    public class PickupDefinition : ScriptableObject
    {
        public PickupType type;
        public string displayName = "PICKUP";
        public float weight = 1f;
        public float duration = 8f;
        public Color color = Color.white;
    }

    /// <summary>
    /// Tunable drop rules: chances per enemy, floor limits, cooldown and bad-luck protection.
    /// </summary>
    [CreateAssetMenu(menuName = "Overload/Drop Table", fileName = "DropTable")]
    public class DropTable : ScriptableObject
    {
        public float sparkDroneChance = 0.12f;
        public float turretChance = 0.20f;
        public float shieldBotChance = 0.30f;
        public float coreWardenChance = 0f;
        public int maxOnFloor = 2;
        public float minDropInterval = 8f;
        public int badLuckKills = 8;
        public float pickupLifetime = 12f;
        public float fadeDuration = 3f;
        public float collectRadius = 1f;

        public float Chance(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.SparkDrone:
                    return sparkDroneChance;
                case EnemyKind.Turret:
                    return turretChance;
                case EnemyKind.ShieldBot:
                    return shieldBotChance;
                case EnemyKind.CoreWarden:
                    return coreWardenChance;
                default:
                    return 0f;
            }
        }
    }

    /// <summary>
    /// Runtime-created pickup definitions and drop table so every number can be tuned in one place.
    /// </summary>
    public static class PickupContent
    {
        private static PickupDefinition[] _definitions;
        private static DropTable _drops;

        public static PickupDefinition[] Definitions
        {
            get
            {
                Ensure();
                return _definitions;
            }
        }

        public static DropTable Drops
        {
            get
            {
                Ensure();
                return _drops;
            }
        }

        public static PickupDefinition Get(PickupType type)
        {
            Ensure();
            for (int i = 0; i < _definitions.Length; i++)
            {
                if (_definitions[i].type == type)
                {
                    return _definitions[i];
                }
            }
            return _definitions[0];
        }

        /// <summary>Drops the cached definitions so the next access rebuilds them (see StaticState).</summary>
        public static void ResetCache()
        {
            _definitions = null;
            _drops = null;
        }

        private static void Ensure()
        {
            // With Domain Reload disabled the static references survive Play sessions while the
            // runtime-created ScriptableObjects are destroyed, so validate the contents too.
            if (_definitions != null && _definitions.Length > 0 && _definitions[0] != null && _drops != null)
            {
                return;
            }

            var shield = ScriptableObject.CreateInstance<PickupDefinition>();
            shield.name = "Shield Pickup";
            shield.type = PickupType.Shield;
            shield.displayName = "SHIELD";
            shield.weight = 40f;
            shield.duration = 10f;
            shield.color = GameColors.ShieldBlue;

            var grenade = ScriptableObject.CreateInstance<PickupDefinition>();
            grenade.name = "Stun Grenade Pickup";
            grenade.type = PickupType.StunGrenade;
            grenade.displayName = "STUN GRENADE";
            grenade.weight = 35f;
            grenade.duration = 0f;
            grenade.color = GameColors.StunYellow;

            var buffer = ScriptableObject.CreateInstance<PickupDefinition>();
            buffer.name = "Buffer Pickup";
            buffer.type = PickupType.Buffer;
            buffer.displayName = "BUFFER";
            buffer.weight = 25f;
            buffer.duration = 8f;
            buffer.color = GameColors.BufferPurple;

            _definitions = new[] { shield, grenade, buffer };

            _drops = ScriptableObject.CreateInstance<DropTable>();
            _drops.name = "Drop Table";
            _drops.sparkDroneChance = 0.12f;
            _drops.turretChance = 0.20f;
            _drops.shieldBotChance = 0.30f;
            _drops.coreWardenChance = 0f;
            _drops.maxOnFloor = 2;
            _drops.minDropInterval = 8f;
            _drops.badLuckKills = 8;
            _drops.pickupLifetime = 12f;
            _drops.fadeDuration = 3f;
            _drops.collectRadius = 1f;
        }
    }
}
