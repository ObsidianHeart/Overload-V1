using UnityEngine;

namespace Overload
{
    public class SparkDrone : EnemyBase
    {
        private Vector3 _visualHome;
        private float _orbitAngle;
        private float _bobPhase;
        private Vector3 _lungeDirection;
        private bool _lungeHit;

        public override void BuildVisuals(MaterialLibrary mats)
        {
            var visual = new GameObject("Visual");
            visual.transform.SetParent(transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.92f, 0f);
            SetupVisualRoot(visual.transform);
            _visualHome = visual.transform.localPosition;

            PrimitiveFactory.Sphere(visual.transform, "Body", Vector3.zero, 0.68f, mats.Metal);
            PrimitiveFactory.Sphere(visual.transform, "Eye", new Vector3(0f, 0f, 0.33f), 0.2f, mats.OrangeGlow);
            PrimitiveFactory.Cylinder(visual.transform, "Eye Ring", new Vector3(0f, 0f, 0.3f), 0.13f, 0.04f,
                mats.DarkMetal, false, Quaternion.Euler(90f, 0f, 0f));

            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveFactory.Cylinder(visual.transform, "Prong",
                    new Vector3(side * 0.2f, 0.02f, 0.35f), 0.022f, 0.34f, mats.OrangeGlow,
                    false, Quaternion.Euler(90f, 0f, 0f));
                PrimitiveFactory.Sphere(visual.transform, "Prong Tip",
                    new Vector3(side * 0.2f, 0.02f, 0.54f), 0.07f, mats.WhiteGlow);
                PrimitiveFactory.Box(visual.transform, "Fin",
                    new Vector3(side * 0.36f, 0.02f, -0.08f), new Vector3(0.12f, 0.24f, 0.26f), mats.DarkMetal);
            }

            PrimitiveFactory.Cylinder(visual.transform, "Hover Ring", new Vector3(0f, -0.3f, 0f), 0.28f, 0.05f,
                mats.OrangeGlow);

            var lightObject = new GameObject("Drone Light");
            lightObject.transform.SetParent(visual.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 0f, 0.4f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = GameColors.Orange;
            light.range = 2.2f;
            light.intensity = 0.4f;
            light.shadows = LightShadows.None;

            var collider = gameObject.AddComponent<SphereCollider>();
            collider.radius = 0.52f;
            collider.center = new Vector3(0f, 0.92f, 0f);
            collider.isTrigger = true;
        }

        public override void OnSpawn()
        {
            _orbitAngle = Random.value * Mathf.PI * 2f;
            _bobPhase = Random.value * 10f;
            _lungeHit = false;
            ChangeState(PatrolState.Instance);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (VisualRoot != null && !IsStunned && !IsDead)
            {
                float bob = Mathf.Sin(Time.time * 3.1f + _bobPhase) * 0.09f;
                VisualRoot.localPosition = _visualHome + Vector3.up * bob;
                VisualRoot.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 2f) * 3f, 0f,
                    Mathf.Cos(Time.time * 2.4f) * 3f);
            }
        }

        protected override float DamageMultiplier(DamageInfo info)
        {
            Vector3 toSource = info.sourcePosition - transform.position;
            toSource.y = 0f;
            if (toSource.sqrMagnitude > 0.001f &&
                Vector3.Dot(transform.forward, toSource.normalized) < -0.25f)
            {
                return 1.5f;
            }
            return 1f;
        }

        public override void OnStunEnd()
        {
            SetTelegraph(false, Color.white);
            ChangeState(ChaseState.Instance);
        }

        private class PatrolState : IEnemyState
        {
            public static readonly PatrolState Instance = new PatrolState();

            public void Enter(EnemyBase enemy)
            {
            }

            public void Tick(EnemyBase enemy, float dt)
            {
                var drone = (SparkDrone)enemy;
                if (enemy.Player == null)
                {
                    return;
                }

                drone._orbitAngle += dt * 0.75f;
                Vector3 offset = new Vector3(Mathf.Cos(drone._orbitAngle), 0f, Mathf.Sin(drone._orbitAngle)) * 8.5f;
                Vector3 target = enemy.Player.transform.position + offset;
                enemy.MoveTowards(target, enemy.Stats.moveSpeed * 0.85f, dt, 0.5f);
                enemy.FaceDirection(enemy.Player.transform.position - enemy.transform.position, dt, 5f);

                if (enemy.StateTime > 1.4f)
                {
                    enemy.ChangeState(ChaseState.Instance);
                }
            }

            public void Exit(EnemyBase enemy)
            {
            }
        }

        private class ChaseState : IEnemyState
        {
            public static readonly ChaseState Instance = new ChaseState();

            public void Enter(EnemyBase enemy)
            {
            }

            public void Tick(EnemyBase enemy, float dt)
            {
                if (enemy.Player == null)
                {
                    return;
                }

                float distance = Vector3.Distance(enemy.transform.position, enemy.Player.transform.position);
                enemy.FacePlayer(dt, 8f);

                if (distance > 2.4f)
                {
                    enemy.MoveTowardsPlayer(enemy.Stats.moveSpeed, dt, 2.1f);
                }
                else
                {
                    Vector3 away = enemy.transform.position - enemy.Player.transform.position;
                    away.y = 0f;
                    enemy.MoveDirection(away.normalized, enemy.Stats.moveSpeed * 0.7f, dt, false);
                }

                if (distance < enemy.Stats.attackRange && enemy.StateTime > 0.55f && enemy.HasLineOfSight())
                {
                    enemy.ChangeState(TelegraphState.Instance);
                }
            }

            public void Exit(EnemyBase enemy)
            {
            }
        }

        private class TelegraphState : IEnemyState
        {
            public static readonly TelegraphState Instance = new TelegraphState();

            public void Enter(EnemyBase enemy)
            {
                enemy.SetTelegraph(true, GameColors.Orange);
                enemy.TelegraphRing(2.0f, enemy.Stats.telegraphTime);
                enemy.PlaySound(SfxId.Warning, 0.7f, 1.2f);
            }

            public void Tick(EnemyBase enemy, float dt)
            {
                var drone = (SparkDrone)enemy;
                enemy.FacePlayer(dt, 14f);
                if (enemy.StateTime >= enemy.Stats.telegraphTime)
                {
                    enemy.ChangeState(LungeState.Instance);
                }
            }

            public void Exit(EnemyBase enemy)
            {
                enemy.SetTelegraph(false, Color.white);
            }
        }

        private class LungeState : IEnemyState
        {
            public static readonly LungeState Instance = new LungeState();

            public void Enter(EnemyBase enemy)
            {
                var drone = (SparkDrone)enemy;
                drone._lungeHit = false;
                Vector3 dir = enemy.Player != null
                    ? enemy.Player.transform.position - enemy.transform.position
                    : enemy.transform.forward;
                dir.y = 0f;
                drone._lungeDirection = dir.normalized;
                enemy.FaceDirection(drone._lungeDirection, 1f, 30f);
                enemy.PlaySound(SfxId.Lunge, 0.8f, 1.05f);
            }

            public void Tick(EnemyBase enemy, float dt)
            {
                var drone = (SparkDrone)enemy;
                bool hitWall = enemy.MoveDirection(drone._lungeDirection, 8f, dt, true);
                if (!drone._lungeHit && enemy.Player != null)
                {
                    Vector3 delta = enemy.Player.transform.position - enemy.transform.position;
                    delta.y = 0f;
                    if (delta.sqrMagnitude < 1.15f * 1.15f)
                    {
                        drone._lungeHit = true;
                        enemy.Player.Health.TakeDamage(DamageInfo.EnemyHit(enemy.Stats.attackDamage,
                            enemy.transform.position, enemy.Player.transform.position, DamageType.Charge));
                        if (enemy.Feel != null)
                        {
                            enemy.Feel.Shake(0.15f);
                        }
                    }
                }

                if (hitWall || enemy.StateTime >= 0.3f)
                {
                    enemy.ChangeState(RecoverState.Instance);
                }
            }

            public void Exit(EnemyBase enemy)
            {
            }
        }

        private class RecoverState : IEnemyState
        {
            public static readonly RecoverState Instance = new RecoverState();

            public void Enter(EnemyBase enemy)
            {
            }

            public void Tick(EnemyBase enemy, float dt)
            {
                enemy.FacePlayer(dt, 4f);
                if (enemy.StateTime >= 0.8f)
                {
                    enemy.ChangeState(ChaseState.Instance);
                }
            }

            public void Exit(EnemyBase enemy)
            {
            }
        }
    }
}
