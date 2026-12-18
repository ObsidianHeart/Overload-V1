using UnityEngine;
using UnityEngine.Rendering;

namespace Overload
{
    public class CoreWarden : EnemyBase
    {
        private Transform _armL;
        private Transform _armR;
        private Transform _chest;
        private Light _coreLight;
        private Vector3 _visualHome;
        private Quaternion _armLBase;
        private Quaternion _armRBase;
        private Vector3 _chargeDirection;
        private bool _chargeHit;
        private bool _phase2;
        private float _cooldownScale = 1f;
        private float _speedMultiplier = 1f;
        private float _nextAttackTime;
        private int _attackIndex;
        private readonly Collider[] _hits = new Collider[16];

        public override void BuildVisuals(MaterialLibrary mats)
        {
            var visual = new GameObject("Visual");
            visual.transform.SetParent(transform, false);
            SetupVisualRoot(visual.transform);
            _visualHome = visual.transform.localPosition;

            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveFactory.Box(visual.transform, "Leg", new Vector3(side * 0.72f, 1.0f, 0f),
                    new Vector3(0.62f, 2.0f, 0.8f), mats.DarkMetal);
                PrimitiveFactory.Box(visual.transform, "Foot", new Vector3(side * 0.72f, 0.12f, 0.18f),
                    new Vector3(0.8f, 0.24f, 1.1f), mats.Metal);
                PrimitiveFactory.Box(visual.transform, "Knee Light", new Vector3(side * 0.72f, 1.15f, 0.42f),
                    new Vector3(0.3f, 0.08f, 0.03f), mats.RedGlow);
            }

            PrimitiveFactory.Box(visual.transform, "Torso", new Vector3(0f, 2.55f, 0f),
                new Vector3(2.15f, 2.1f, 1.45f), mats.Metal);
            PrimitiveFactory.Box(visual.transform, "Abdomen", new Vector3(0f, 1.63f, 0f),
                new Vector3(1.35f, 0.6f, 1.05f), mats.DarkMetal);

            _chest = new GameObject("Chest").transform;
            _chest.SetParent(visual.transform, false);
            _chest.localPosition = new Vector3(0f, 2.7f, 0.72f);
            PrimitiveFactory.Cylinder(_chest, "Chest Core", Vector3.zero, 0.52f, 0.12f, mats.RedGlow,
                false, Quaternion.Euler(90f, 0f, 0f));
            PrimitiveFactory.Cylinder(_chest, "Chest Ring", new Vector3(0f, 0f, -0.06f), 0.72f, 0.08f, mats.DarkMetal,
                false, Quaternion.Euler(90f, 0f, 0f));

            PrimitiveFactory.Box(visual.transform, "Head", new Vector3(0f, 3.85f, 0.05f),
                new Vector3(0.95f, 0.72f, 0.85f), mats.DarkMetal);
            PrimitiveFactory.Box(visual.transform, "Visor", new Vector3(0f, 3.88f, 0.5f),
                new Vector3(0.7f, 0.14f, 0.05f), mats.RedGlow);
            PrimitiveFactory.Box(visual.transform, "Crest", new Vector3(0f, 4.25f, 0f),
                new Vector3(0.24f, 0.4f, 0.6f), mats.Metal);

            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveFactory.Box(visual.transform, "Shoulder", new Vector3(side * 1.48f, 3.0f, 0f),
                    new Vector3(0.72f, 0.82f, 1.2f), mats.Metal);
                PrimitiveFactory.Box(visual.transform, "Shoulder Light", new Vector3(side * 1.48f, 3.0f, 0.61f),
                    new Vector3(0.24f, 0.08f, 0.02f), mats.RedGlow);
            }

            _armL = new GameObject("Arm L").transform;
            _armL.SetParent(visual.transform, false);
            _armL.localPosition = new Vector3(-1.55f, 2.75f, 0f);
            PrimitiveFactory.Box(_armL, "Arm L Mesh", new Vector3(0f, -0.72f, 0f),
                new Vector3(0.52f, 1.5f, 0.52f), mats.DarkMetal);
            PrimitiveFactory.Box(_armL, "Fist L", new Vector3(0f, -1.55f, 0.05f),
                new Vector3(0.65f, 0.52f, 0.65f), mats.Metal);
            _armLBase = _armL.localRotation;

            _armR = new GameObject("Arm R").transform;
            _armR.SetParent(visual.transform, false);
            _armR.localPosition = new Vector3(1.55f, 2.75f, 0f);
            PrimitiveFactory.Box(_armR, "Arm R Mesh", new Vector3(0f, -0.72f, 0f),
                new Vector3(0.52f, 1.5f, 0.52f), mats.DarkMetal);
            PrimitiveFactory.Box(_armR, "Fist R", new Vector3(0f, -1.55f, 0.05f),
                new Vector3(0.65f, 0.52f, 0.65f), mats.Metal);
            _armRBase = _armR.localRotation;

            PrimitiveFactory.Box(visual.transform, "Back Pack", new Vector3(0f, 2.75f, -0.9f),
                new Vector3(1.5f, 1.5f, 0.45f), mats.DarkMetal);
            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveFactory.Cylinder(visual.transform, "Exhaust", new Vector3(side * 0.48f, 3.55f, -0.92f),
                    0.16f, 0.8f, mats.Metal);
            }

            var lightObject = new GameObject("Core Light");
            lightObject.transform.SetParent(_chest, false);
            lightObject.transform.localPosition = new Vector3(0f, 0f, 0.6f);
            _coreLight = lightObject.AddComponent<Light>();
            _coreLight.type = LightType.Point;
            _coreLight.color = GameColors.Red;
            _coreLight.range = 7f;
            _coreLight.intensity = 1.4f;
            _coreLight.shadows = LightShadows.None;

            var collider = gameObject.AddComponent<CapsuleCollider>();
            collider.radius = 1.5f;
            collider.height = 4f;
            collider.center = new Vector3(0f, 2f, 0f);
            collider.isTrigger = true;
        }

        public override void OnSpawn()
        {
            _phase2 = false;
            _cooldownScale = 1f;
            _speedMultiplier = 1f;
            _nextAttackTime = Time.time + 1.5f;
            _attackIndex = 0;
            _chargeHit = false;
            SetTelegraph(false, Color.white);
            ChangeState(WalkState.Instance);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);

            if (IsDead)
            {
                return;
            }

            if (VisualRoot != null && !IsStunned)
            {
                float sway = Mathf.Sin(Time.time * 1.4f) * 0.025f;
                VisualRoot.localPosition = _visualHome + Vector3.up * sway;
                float swing = Mathf.Sin(Time.time * 1.8f) * 5f;
                _armL.localRotation = Quaternion.Slerp(_armL.localRotation,
                    _armLBase * Quaternion.Euler(swing, 0f, 0f), dt * 4f);
                _armR.localRotation = Quaternion.Slerp(_armR.localRotation,
                    _armRBase * Quaternion.Euler(-swing, 0f, 0f), dt * 4f);
            }

            if (_coreLight != null)
            {
                float pulse = 0.8f + Mathf.Sin(Time.time * 3.2f) * 0.2f;
                _coreLight.intensity = (_phase2 ? 2.0f : 1.4f) * pulse;
                _coreLight.color = _phase2 ? GameColors.Orange : GameColors.Red;
            }
        }

        public override void TakeDamage(DamageInfo info)
        {
            base.TakeDamage(info);

            if (IsDead)
            {
                return;
            }

            if (Ctx.UI != null)
            {
                Ctx.UI.SetBossHealth(Health.Current, Health.Max);
            }

            if (!_phase2 && Health.Normalized <= 0.5f)
            {
                _phase2 = true;
                _cooldownScale = 2f / 3f;
                _speedMultiplier = 1.2f;
                if (Fx != null)
                {
                    Fx.Shockwave(transform.position, 7f, GameColors.Orange);
                }
                if (Audio != null)
                {
                    Audio.Play(SfxId.BossRoar, 1f, 0.9f);
                }
                if (Feel != null)
                {
                    Feel.Shake(0.7f);
                }
                Ctx.UI?.Announce("CORE WARDEN // OVERDRIVE", 1.4f);
            }
        }

        protected override void Die()
        {
            if (IsDead)
            {
                return;
            }

            IsDead = true;
            SetTelegraph(false, Color.white);
            if (Fx != null)
            {
                Fx.Shockwave(transform.position, 10f, GameColors.Orange);
                Fx.DeathBurst(Center, GameColors.Red, 55);
            }
            if (Audio != null)
            {
                Audio.Play(SfxId.BossDeath, 1f, 0.8f);
            }
            if (Feel != null)
            {
                Feel.Shake(0.9f);
                Feel.HitPause(0.15f);
            }
            var collider = GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
            }
            if (Ctx.Game != null)
            {
                Ctx.Game.BossDefeated(this);
            }
        }

        private void CheckPillarImpact()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 1.2f, 1.8f, _hits, ~0,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (_hits[i] != null && _hits[i].GetComponentInParent<Pillar>() != null)
                {
                    if (Fx != null)
                    {
                        Fx.Shockwave(transform.position, 4f, GameColors.Orange);
                        Fx.HitSparks(transform.position + Vector3.up * 1.5f, GameColors.Orange, 18);
                    }
                    if (Audio != null)
                    {
                        Audio.Play(SfxId.BossStun, 1f, 0.9f);
                    }
                    ChangeState(WalkState.Instance);
                    Stun(2f);
                    return;
                }
            }
        }

        private void BeginAttackCooldown()
        {
            _nextAttackTime = Time.time + Stats.attackCooldown * _cooldownScale;
            _attackIndex++;
        }

        private class WalkState : IEnemyState
        {
            public static readonly WalkState Instance = new WalkState();

            public void Enter(EnemyBase enemy)
            {
            }

            public void Tick(EnemyBase enemy, float dt)
            {
                var boss = (CoreWarden)enemy;
                if (enemy.Player == null)
                {
                    return;
                }

                enemy.FacePlayer(dt, 4f);
                float distance = Vector3.Distance(enemy.transform.position, enemy.Player.transform.position);
                if (distance > 6f)
                {
                    enemy.MoveTowardsPlayer(enemy.Stats.moveSpeed * boss._speedMultiplier, dt, 5f);
                }

                if (Time.time < boss._nextAttackTime)
                {
                    return;
                }

                if (distance > 9f)
                {
                    enemy.ChangeState(ChargeWarnState.Instance);
                }
                else if (boss._attackIndex % 3 == 0)
                {
                    enemy.ChangeState(BurstWarnState.Instance);
                }
                else if (boss._attackIndex % 3 == 1)
                {
                    enemy.ChangeState(SummonWarnState.Instance);
                }
                else
                {
                    enemy.ChangeState(ChargeWarnState.Instance);
                }
            }

            public void Exit(EnemyBase enemy)
            {
            }
        }

        private class ChargeWarnState : IEnemyState
        {
            public static readonly ChargeWarnState Instance = new ChargeWarnState();

            public void Enter(EnemyBase enemy)
            {
                enemy.SetTelegraph(true, GameColors.Orange);
                if (enemy.Player != null)
                {
                    enemy.TelegraphLine(enemy.Player.transform.position, 0.8f, 0.9f);
                }
                enemy.PlaySound(SfxId.BossChargeWarn, 1f, 0.9f);
            }

            public void Tick(EnemyBase enemy, float dt)
            {
                enemy.FacePlayer(dt, 8f);
                if (enemy.StateTime >= 0.8f)
                {
                    enemy.ChangeState(ChargeState.Instance);
                }
            }

            public void Exit(EnemyBase enemy)
            {
                enemy.SetTelegraph(false, Color.white);
            }
        }

        private class ChargeState : IEnemyState
        {
            public static readonly ChargeState Instance = new ChargeState();

            public void Enter(EnemyBase enemy)
            {
                var boss = (CoreWarden)enemy;
                boss._chargeHit = false;
                Vector3 dir = enemy.Player != null
                    ? enemy.Player.transform.position - enemy.transform.position
                    : enemy.transform.forward;
                dir.y = 0f;
                boss._chargeDirection = dir.normalized;
                enemy.FaceDirection(boss._chargeDirection, 1f, 30f);
                enemy.PlaySound(SfxId.BossCharge, 1f, 0.9f);
            }

            public void Tick(EnemyBase enemy, float dt)
            {
                var boss = (CoreWarden)enemy;
                bool hitWall = enemy.MoveDirection(boss._chargeDirection, 12f, dt, true);
                boss.CheckPillarImpact();

                if (enemy.IsStunned)
                {
                    return;
                }

                if (!boss._chargeHit && enemy.Player != null)
                {
                    Vector3 delta = enemy.Player.transform.position - enemy.transform.position;
                    delta.y = 0f;
                    if (delta.sqrMagnitude < 2.6f * 2.6f)
                    {
                        boss._chargeHit = true;
                        enemy.Player.Health.TakeDamage(DamageInfo.EnemyHit(enemy.Stats.attackDamage,
                            enemy.transform.position, enemy.Player.transform.position, DamageType.Charge));
                        if (enemy.Feel != null)
                        {
                            enemy.Feel.Shake(0.45f);
                        }
                    }
                }

                if (hitWall || enemy.StateTime >= 1.1f)
                {
                    boss.BeginAttackCooldown();
                    enemy.ChangeState(WalkState.Instance);
                }
            }

            public void Exit(EnemyBase enemy)
            {
            }
        }

        private class BurstWarnState : IEnemyState
        {
            public static readonly BurstWarnState Instance = new BurstWarnState();

            public void Enter(EnemyBase enemy)
            {
                enemy.SetTelegraph(true, GameColors.Orange);
                enemy.TelegraphRing(4f, 0.8f);
                enemy.PlaySound(SfxId.BossBurstWarn, 1f, 0.95f);
            }

            public void Tick(EnemyBase enemy, float dt)
            {
                enemy.FacePlayer(dt, 4f);
                if (enemy.StateTime >= 0.8f)
                {
                    enemy.ChangeState(BurstState.Instance);
                }
            }

            public void Exit(EnemyBase enemy)
            {
                enemy.SetTelegraph(false, Color.white);
            }
        }

        private class BurstState : IEnemyState
        {
            public static readonly BurstState Instance = new BurstState();

            public void Enter(EnemyBase enemy)
            {
                Vector3 center = enemy.transform.position;
                Vector3 origin = center + Vector3.up * 2.7f;
                float ringRadius = 8f;
                float torsoY = 1f;
                if (enemy.Player != null)
                {
                    Vector3 toPlayer = enemy.Player.transform.position - center;
                    toPlayer.y = 0f;
                    ringRadius = Mathf.Clamp(toPlayer.magnitude, 2.5f, 12f);
                    torsoY = enemy.Player.transform.position.y + 0.9f;
                }

                // Aim each orb from the chest down onto a ring at the player's torso height and
                // distance. The ring is built around the boss's facing so the two dodge gaps sit to
                // the boss's sides instead of lining up with the player, and the previous flat ring
                // at chest height (2.7 m) no longer flies harmlessly over the player's head.
                Vector3 forward = enemy.transform.forward;
                forward.y = 0f;
                forward = forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                for (int i = 0; i < 12; i++)
                {
                    if (i == 3 || i == 9)
                    {
                        continue;
                    }
                    float a = i * 30f * Mathf.Deg2Rad;
                    Vector3 flat = forward * Mathf.Cos(a) + right * Mathf.Sin(a);
                    Vector3 start = origin + flat * 1.2f;
                    Vector3 target = center + flat * ringRadius;
                    target.y = torsoY;
                    Vector3 direction = (target - start).normalized;
                    enemy.SpawnProjectile(start, direction, 10f, 12f, 0.28f, GameColors.Orange);
                }
                enemy.PlaySound(SfxId.BossBurst, 1f, 0.9f);
                if (enemy.Feel != null)
                {
                    enemy.Feel.Shake(0.35f);
                }
                ((CoreWarden)enemy).BeginAttackCooldown();
                enemy.ChangeState(WalkState.Instance);
            }

            public void Tick(EnemyBase enemy, float dt)
            {
            }

            public void Exit(EnemyBase enemy)
            {
            }
        }

        private class SummonWarnState : IEnemyState
        {
            public static readonly SummonWarnState Instance = new SummonWarnState();

            public void Enter(EnemyBase enemy)
            {
                enemy.SetTelegraph(true, GameColors.Orange);
                enemy.TelegraphRing(5f, 0.8f);
                enemy.PlaySound(SfxId.BossSummonWarn, 1f, 0.9f);
            }

            public void Tick(EnemyBase enemy, float dt)
            {
                if (enemy.StateTime >= 0.8f)
                {
                    enemy.ChangeState(SummonState.Instance);
                }
            }

            public void Exit(EnemyBase enemy)
            {
                enemy.SetTelegraph(false, Color.white);
            }
        }

        private class SummonState : IEnemyState
        {
            public static readonly SummonState Instance = new SummonState();

            public void Enter(EnemyBase enemy)
            {
                var boss = (CoreWarden)enemy;
                if (enemy.Game != null && enemy.Game.Spawner != null)
                {
                    enemy.Game.Spawner.SpawnSummonedDrones(3, enemy.transform.position);
                }
                enemy.PlaySound(SfxId.BossSummon, 1f, 0.9f);
                if (enemy.Fx != null)
                {
                    enemy.Fx.SpawnFlash(enemy.transform.position, GameColors.Orange);
                }
                boss.BeginAttackCooldown();
                enemy.ChangeState(WalkState.Instance);
            }

            public void Tick(EnemyBase enemy, float dt)
            {
            }

            public void Exit(EnemyBase enemy)
            {
            }
        }
    }
}
