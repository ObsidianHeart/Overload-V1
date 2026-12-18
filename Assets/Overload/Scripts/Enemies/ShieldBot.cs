using UnityEngine;

namespace Overload
{
    public class ShieldBot : EnemyBase
    {
        private Transform _shield;
        private Vector3 _shieldUpPosition;
        private Quaternion _shieldUpRotation;
        private bool _shieldUp;
        private Vector3 _chargeDirection;
        private bool _chargeHit;

        public override void BuildVisuals(MaterialLibrary mats)
        {
            var visual = new GameObject("Visual");
            visual.transform.SetParent(transform, false);
            SetupVisualRoot(visual.transform);

            PrimitiveFactory.Box(visual.transform, "Body", new Vector3(0f, 1.15f, 0f),
                new Vector3(1.15f, 1.15f, 0.85f), mats.Metal);
            PrimitiveFactory.Box(visual.transform, "Chest", new Vector3(0f, 1.26f, 0.4f),
                new Vector3(0.8f, 0.55f, 0.18f), mats.DarkMetal);
            PrimitiveFactory.Box(visual.transform, "Chest Light", new Vector3(0f, 1.28f, 0.5f),
                new Vector3(0.3f, 0.08f, 0.02f), mats.OrangeGlow);

            PrimitiveFactory.Box(visual.transform, "Head", new Vector3(0f, 1.86f, 0.05f),
                new Vector3(0.62f, 0.42f, 0.58f), mats.Metal);
            PrimitiveFactory.Box(visual.transform, "Visor", new Vector3(0f, 1.88f, 0.36f),
                new Vector3(0.42f, 0.1f, 0.04f), mats.OrangeGlow);

            for (int side = -1; side <= 1; side += 2)
            {
                PrimitiveFactory.Box(visual.transform, "Shoulder",
                    new Vector3(side * 0.72f, 1.48f, 0f), new Vector3(0.28f, 0.32f, 0.65f), mats.Metal);
                PrimitiveFactory.Box(visual.transform, "Leg",
                    new Vector3(side * 0.3f, 0.43f, 0f), new Vector3(0.34f, 0.85f, 0.42f), mats.DarkMetal);
                PrimitiveFactory.Box(visual.transform, "Foot",
                    new Vector3(side * 0.3f, 0.09f, 0.08f), new Vector3(0.4f, 0.18f, 0.56f), mats.Metal);
            }

            _shield = new GameObject("Shield").transform;
            _shield.SetParent(visual.transform, false);
            _shield.localPosition = new Vector3(0f, 1.15f, 0.62f);
            _shieldUpPosition = _shield.localPosition;
            _shieldUpRotation = _shield.localRotation;

            PrimitiveFactory.Box(_shield, "Shield Plate", Vector3.zero, new Vector3(1.65f, 1.9f, 0.13f),
                mats.DarkMetal);
            PrimitiveFactory.Box(_shield, "Shield Glow Top", new Vector3(0f, 0.9f, 0.08f),
                new Vector3(1.5f, 0.07f, 0.03f), mats.ShieldGlow);
            PrimitiveFactory.Box(_shield, "Shield Glow Bottom", new Vector3(0f, -0.9f, 0.08f),
                new Vector3(1.5f, 0.07f, 0.03f), mats.ShieldGlow);
            PrimitiveFactory.Box(_shield, "Shield Glow Left", new Vector3(-0.78f, 0f, 0.08f),
                new Vector3(0.07f, 1.7f, 0.03f), mats.ShieldGlow);
            PrimitiveFactory.Box(_shield, "Shield Glow Right", new Vector3(0.78f, 0f, 0.08f),
                new Vector3(0.07f, 1.7f, 0.03f), mats.ShieldGlow);
            PrimitiveFactory.Box(_shield, "Shield Cross", new Vector3(0f, 0f, 0.08f),
                new Vector3(0.55f, 0.08f, 0.03f), mats.ShieldGlow);

            var lightObject = new GameObject("Shield Light");
            lightObject.transform.SetParent(_shield, false);
            lightObject.transform.localPosition = new Vector3(0f, 0f, 0.25f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.2f, 0.7f, 1f);
            light.range = 3.5f;
            light.intensity = 0.6f;
            light.shadows = LightShadows.None;

            var collider = gameObject.AddComponent<CapsuleCollider>();
            collider.radius = 0.88f;
            collider.height = 2.05f;
            collider.center = new Vector3(0f, 1.02f, 0f);
            collider.isTrigger = true;
        }

        public override void OnSpawn()
        {
            SetShield(false);
            ChangeState(ApproachState.Instance);
        }

        public void SetShield(bool up)
        {
            _shieldUp = up;
            if (_shield == null)
            {
                return;
            }
            _shield.localPosition = up ? _shieldUpPosition : new Vector3(0f, 0.55f, 0.38f);
            _shield.localRotation = up ? _shieldUpRotation : Quaternion.Euler(68f, 0f, 0f);
        }

        public override void TakeDamage(DamageInfo info)
        {
            bool fromBehind = false;
            if (info.fromPlayer)
            {
                Vector3 toSource = info.sourcePosition - transform.position;
                toSource.y = 0f;
                if (toSource.sqrMagnitude > 0.001f)
                {
                    fromBehind = Vector3.Angle(transform.forward, toSource.normalized) > 100f;
                }
            }

            base.TakeDamage(info);

            if (fromBehind && IsAlive)
            {
                SetShield(false);
                Stun(1.5f);
            }
        }

        protected override bool TryBlock(DamageInfo info)
        {
            if (!_shieldUp)
            {
                return false;
            }

            Vector3 toSource = info.sourcePosition - transform.position;
            toSource.y = 0f;
            if (toSource.sqrMagnitude < 0.001f)
            {
                return true;
            }
            return Vector3.Angle(transform.forward, toSource.normalized) <= 60f;
        }

        public override void OnStunEnd()
        {
            SetShield(false);
            ChangeState(CooldownState.Instance);
        }

        private class ApproachState : IEnemyState
        {
            public static readonly ApproachState Instance = new ApproachState();

            public void Enter(EnemyBase enemy)
            {
                ((ShieldBot)enemy).SetShield(false);
            }

            public void Tick(EnemyBase enemy, float dt)
            {
                if (enemy.Player == null)
                {
                    return;
                }
                enemy.FacePlayer(dt, 7f);
                enemy.MoveTowardsPlayer(enemy.Stats.moveSpeed, dt, 3.2f);
                float distance = Vector3.Distance(enemy.transform.position, enemy.Player.transform.position);
                if (distance <= 4.3f)
                {
                    enemy.ChangeState(BlockState.Instance);
                }
            }

            public void Exit(EnemyBase enemy)
            {
            }
        }

        private class BlockState : IEnemyState
        {
            public static readonly BlockState Instance = new BlockState();

            public void Enter(EnemyBase enemy)
            {
                ((ShieldBot)enemy).SetShield(true);
                enemy.PlaySound(SfxId.ShieldUp, 0.8f, 0.95f);
            }

            public void Tick(EnemyBase enemy, float dt)
            {
                enemy.FacePlayer(dt, 9f);
                if (enemy.StateTime >= 1f)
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
                ((ShieldBot)enemy).SetShield(true);
                enemy.SetTelegraph(true, GameColors.Orange);
                enemy.TelegraphRing(3.4f, 0.5f);
                enemy.PlaySound(SfxId.Warning, 0.85f, 0.95f);
            }

            public void Tick(EnemyBase enemy, float dt)
            {
                enemy.FacePlayer(dt, 12f);
                if (enemy.StateTime >= 0.5f)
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
                var bot = (ShieldBot)enemy;
                bot._chargeHit = false;
                Vector3 dir = enemy.Player != null
                    ? enemy.Player.transform.position - enemy.transform.position
                    : enemy.transform.forward;
                dir.y = 0f;
                bot._chargeDirection = dir.normalized;
                enemy.FaceDirection(bot._chargeDirection, 1f, 30f);
                enemy.PlaySound(SfxId.Lunge, 0.9f, 0.8f);
            }

            public void Tick(EnemyBase enemy, float dt)
            {
                var bot = (ShieldBot)enemy;
                bool blocked = enemy.MoveDirection(bot._chargeDirection, 9f, dt, true);
                if (!bot._chargeHit && enemy.Player != null)
                {
                    Vector3 delta = enemy.Player.transform.position - enemy.transform.position;
                    delta.y = 0f;
                    if (delta.sqrMagnitude < 1.8f * 1.8f)
                    {
                        bot._chargeHit = true;
                        enemy.Player.Health.TakeDamage(DamageInfo.EnemyHit(enemy.Stats.attackDamage,
                            enemy.transform.position, enemy.Player.transform.position, DamageType.Charge));
                        if (enemy.Feel != null)
                        {
                            enemy.Feel.Shake(0.2f);
                        }
                    }
                }

                if (blocked || enemy.StateTime >= 0.7f)
                {
                    enemy.ChangeState(CooldownState.Instance);
                }
            }

            public void Exit(EnemyBase enemy)
            {
            }
        }

        private class CooldownState : IEnemyState
        {
            public static readonly CooldownState Instance = new CooldownState();

            public void Enter(EnemyBase enemy)
            {
                ((ShieldBot)enemy).SetShield(false);
            }

            public void Tick(EnemyBase enemy, float dt)
            {
                enemy.FacePlayer(dt, 5f);
                if (enemy.StateTime >= 2f)
                {
                    enemy.ChangeState(ApproachState.Instance);
                }
            }

            public void Exit(EnemyBase enemy)
            {
            }
        }
    }
}
