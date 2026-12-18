using UnityEngine;

namespace Overload
{
    public enum DamageType
    {
        Melee,
        Shockwave,
        Projectile,
        Charge,
        Contact
    }

    public struct DamageInfo
    {
        public float amount;
        public Vector3 sourcePosition;
        public Vector3 hitPoint;
        public Vector3 direction;
        public DamageType type;
        public bool fromPlayer;

        public static DamageInfo PlayerMelee(float amount, Vector3 source, Vector3 hit, Vector3 dir)
        {
            return new DamageInfo
            {
                amount = amount,
                sourcePosition = source,
                hitPoint = hit,
                direction = dir,
                type = DamageType.Melee,
                fromPlayer = true
            };
        }

        public static DamageInfo PlayerShockwave(float amount, Vector3 source, Vector3 hit)
        {
            return new DamageInfo
            {
                amount = amount,
                sourcePosition = source,
                hitPoint = hit,
                direction = (hit - source).normalized,
                type = DamageType.Shockwave,
                fromPlayer = true
            };
        }

        public static DamageInfo EnemyHit(float amount, Vector3 source, Vector3 hit, DamageType type)
        {
            return new DamageInfo
            {
                amount = amount,
                sourcePosition = source,
                hitPoint = hit,
                direction = (hit - source).normalized,
                type = type,
                fromPlayer = false
            };
        }
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        Transform DamageTransform { get; }
        void TakeDamage(DamageInfo info);
    }
}
