using UnityEngine;

namespace Overload
{
    public static class EnemyFactory
    {
        public static EnemyBase Create(EnemyKind kind, MaterialLibrary mats)
        {
            var go = new GameObject(kind.ToString());
            EnemyBase enemy;
            switch (kind)
            {
                case EnemyKind.SparkDrone:
                    enemy = go.AddComponent<SparkDrone>();
                    break;
                case EnemyKind.Turret:
                    enemy = go.AddComponent<TurretEnemy>();
                    break;
                case EnemyKind.ShieldBot:
                    enemy = go.AddComponent<ShieldBot>();
                    break;
                default:
                    enemy = go.AddComponent<CoreWarden>();
                    break;
            }

            go.AddComponent<Health>();
            enemy.BuildVisuals(mats);
            enemy.CacheRenderers();
            enemy.SetupCollider();
            return enemy;
        }
    }
}
