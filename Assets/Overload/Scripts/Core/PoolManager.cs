using System.Collections.Generic;
using UnityEngine;

namespace Overload
{
    public class PoolManager : MonoBehaviour
    {
        private GameContext _ctx;
        private MaterialLibrary _mats;
        private Transform _enemyRoot;
        private Transform _projectileRoot;
        private readonly Dictionary<EnemyKind, Stack<EnemyBase>> _enemyPools =
            new Dictionary<EnemyKind, Stack<EnemyBase>>(4);
        private readonly List<Projectile> _activeProjectiles = new List<Projectile>(32);
        private ObjectPool<Projectile> _projectilePool;

        public void Initialize(GameContext ctx)
        {
            _ctx = ctx;
            _mats = ctx.Materials;
            _enemyRoot = new GameObject("Enemies").transform;
            _projectileRoot = new GameObject("Projectiles").transform;

            _projectilePool = new ObjectPool<Projectile>(CreateProjectile, 24, _projectileRoot, null,
                projectile => projectile.OnRelease());
        }

        private Projectile CreateProjectile()
        {
            var go = new GameObject("Energy Orb");
            go.transform.SetParent(_projectileRoot, false);
            var projectile = go.AddComponent<Projectile>();

            var orb = PrimitiveFactory.Sphere(go.transform, "Orb", Vector3.zero, 0.44f, _mats.FxLit);
            var meshRenderer = orb.GetComponent<MeshRenderer>();
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var trail = go.AddComponent<TrailRenderer>();
            trail.material = _mats.Additive;
            trail.time = 0.22f;
            trail.minVertexDistance = 0.04f;
            trail.widthMultiplier = 1f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.28f), new Keyframe(1f, 0f));
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.autodestruct = false;
            trail.emitting = false;

            projectile.Setup(_ctx, trail, meshRenderer);
            return projectile;
        }

        public EnemyBase SpawnEnemy(EnemyKind kind, Vector3 position, Quaternion rotation)
        {
            if (!_enemyPools.TryGetValue(kind, out var stack))
            {
                stack = new Stack<EnemyBase>(4);
                _enemyPools[kind] = stack;
            }

            EnemyBase enemy = stack.Count > 0 ? stack.Pop() : EnemyFactory.Create(kind, _mats);
            enemy.transform.SetParent(_enemyRoot, true);
            enemy.gameObject.SetActive(true);
            enemy.Initialize(GameContent.Stats(kind), _ctx);
            enemy.ResetForSpawn(position, rotation);
            return enemy;
        }

        public void ReturnEnemy(EnemyBase enemy)
        {
            if (enemy == null)
            {
                return;
            }

            EnemyKind kind = enemy.Stats != null ? enemy.Stats.kind : EnemyKind.SparkDrone;
            if (!_enemyPools.TryGetValue(kind, out var stack))
            {
                stack = new Stack<EnemyBase>(4);
                _enemyPools[kind] = stack;
            }
            enemy.gameObject.SetActive(false);
            stack.Push(enemy);
        }

        public void SpawnProjectile(Vector3 origin, Vector3 direction, float speed, float damage, float radius,
            Color color)
        {
            Projectile projectile = _projectilePool.Get();
            projectile.transform.SetParent(_projectileRoot, true);
            projectile.Initialize(origin, direction, speed, damage, radius, color);
            _activeProjectiles.Add(projectile);
        }

        public void ReturnProjectile(Projectile projectile)
        {
            _activeProjectiles.Remove(projectile);
            _projectilePool.Release(projectile);
        }

        public void ClearAllProjectiles()
        {
            for (int i = _activeProjectiles.Count - 1; i >= 0; i--)
            {
                Projectile projectile = _activeProjectiles[i];
                if (projectile != null)
                {
                    projectile.Despawn(false);
                }
            }
            _activeProjectiles.Clear();
        }

        public void ClearProjectilesNear(Vector3 center, float radius)
        {
            float sqr = radius * radius;
            for (int i = _activeProjectiles.Count - 1; i >= 0; i--)
            {
                Projectile projectile = _activeProjectiles[i];
                if (projectile == null)
                {
                    continue;
                }
                if ((projectile.transform.position - center).sqrMagnitude <= sqr)
                {
                    projectile.Despawn(true);
                }
            }
        }

        /// <summary>
        /// Single central tick for every live enemy. Keeping it here avoids a per-enemy
        /// MonoBehaviour.Update call and guarantees the AI stops outside of the Playing state.
        /// </summary>
        private void Update()
        {
            if (_ctx == null || _ctx.Game == null || _ctx.Game.State != GameState.Playing)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            var active = EnemyBase.Active;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                EnemyBase enemy = active[i];
                if (enemy != null && enemy.gameObject.activeInHierarchy)
                {
                    enemy.Tick(dt);
                }
            }
        }
    }
}
