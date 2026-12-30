using UnityEngine;

namespace Overload
{
    public class TurretEnemy : EnemyBase
    {
        private Transform _head;
        private Transform _barrelTip;
        private LineRenderer _laser;
        private LineRenderer _rangeLine;
        private Material _laserMaterial;
        private Vector3 _lockedTarget;
        private bool _hasLockedTarget;
        private const float AimDuration = 1f;
        private const float RecoverDuration = 1f;

        public bool HasLockedTarget => _hasLockedTarget;
        public Vector3 LockedTarget => _lockedTarget;

        public override void BuildVisuals(MaterialLibrary mats)
        {
            var visual = new GameObject("Visual");
            visual.transform.SetParent(transform, false);
            SetupVisualRoot(visual.transform);

            PrimitiveFactory.Cylinder(visual.transform, "Base", new Vector3(0f, 0.16f, 0f), 0.62f, 0.32f, mats.DarkMetal);
            PrimitiveFactory.Cylinder(visual.transform, "Base Glow", new Vector3(0f, 0.34f, 0f), 0.46f, 0.06f,
                mats.OrangeGlow);

            for (int i = 0; i < 3; i++)
            {
                float a = Mathf.Deg2Rad * (90f + i * 120f);
                var leg = PrimitiveFactory.Cylinder(visual.transform, "Leg",
                    new Vector3(Mathf.Cos(a) * 0.48f, 0.38f, Mathf.Sin(a) * 0.48f),
                    0.07f, 0.75f, mats.Metal, false, Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 12f));
                leg.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            PrimitiveFactory.Cylinder(visual.transform, "Neck", new Vector3(0f, 0.82f, 0f), 0.24f, 0.55f, mats.Metal);

            _head = new GameObject("Head").transform;
            _head.SetParent(visual.transform, false);
            _head.localPosition = new Vector3(0f, 1.15f, 0f);

            PrimitiveFactory.Cylinder(_head, "Head Shell", Vector3.zero, 0.38f, 0.36f, mats.Metal);
            PrimitiveFactory.Sphere(_head, "Eye", new Vector3(0f, 0.02f, 0.52f), 0.18f, mats.OrangeGlow);
            PrimitiveFactory.Cylinder(_head, "Barrel", new Vector3(0f, 0f, 0.34f), 0.065f, 0.7f, mats.DarkMetal,
                false, Quaternion.Euler(90f, 0f, 0f));
            PrimitiveFactory.Cylinder(_head, "Barrel Ring", new Vector3(0f, 0f, 0.58f), 0.1f, 0.06f, mats.OrangeGlow,
                false, Quaternion.Euler(90f, 0f, 0f));

            _barrelTip = new GameObject("Barrel Tip").transform;
            _barrelTip.SetParent(_head, false);
            _barrelTip.localPosition = new Vector3(0f, 0f, 0.7f);

            var laserObject = new GameObject("Laser Sight");
            laserObject.transform.SetParent(transform, false);
            _laser = PrimitiveFactory.Line(laserObject, mats.Additive, 0.09f);
            _laser.positionCount = 2;
            _laser.enabled = false;
            _laserMaterial = mats.Additive;

            // A flat fire-lane line on the floor reads clearly from the low first-person camera.
            var rangeObject = new GameObject("Fire Lane");
            rangeObject.transform.SetParent(transform, false);
            _rangeLine = PrimitiveFactory.Line(rangeObject, mats.Additive, 0.075f);
            _rangeLine.positionCount = 2;
            _rangeLine.enabled = false;

            var collider = gameObject.AddComponent<CapsuleCollider>();
            collider.radius = 0.62f;
            collider.height = 1.7f;
            collider.center = new Vector3(0f, 0.85f, 0f);
            collider.isTrigger = true;
        }

        public override void OnSpawn()
        {
            ClearLock();
            SetLaser(false, Color.white);
            ChangeState(IdleState.Instance);
        }

        public override void Stun(float duration)
        {
            base.Stun(duration);
            if (IsStunned)
            {
                // Cancel the aim/fire sequence immediately: the laser goes dark while stunned.
                ClearLock();
                SetLaser(false, Color.white);
            }
        }

        public override void OnStunEnd()
        {
            ClearLock();
            SetLaser(false, Color.white);
            ChangeState(IdleState.Instance);
        }

        public bool LaserOn => _laser != null && _laser.enabled;

        private void LockTarget(Vector3 point)
        {
            _lockedTarget = point;
            _hasLockedTarget = true;
        }

        private void ClearLock()
        {
            _hasLockedTarget = false;
            _lockedTarget = Vector3.zero;
        }

        protected override void Die()
        {
            ClearLock();
            SetLaser(false, Color.white);
            base.Die();
        }

        public void SetLaser(bool on, Color color)
        {
            if (_laser == null)
            {
                return;
            }
            _laser.enabled = on;
            if (_rangeLine != null)
            {
                _rangeLine.enabled = false;
            }
            if (!on)
            {
                return;
            }
            UpdateLaser(color);
        }

        private void UpdateLaser(Color color)
        {
            if (_laser == null)
            {
                return;
            }
            Vector3 start = _barrelTip != null ? _barrelTip.position : _head.position;
            // During the orange lock-in telegraph the beam stays pinned to the locked point,
            // not the player's current position, so strafing out of it actually dodges the shot.
            Vector3 end = _hasLockedTarget ? _lockedTarget : PlayerCenter;
            if (_laser.enabled)
            {
                _laser.SetPosition(0, start);
                _laser.SetPosition(1, end);
                _laser.startColor = GameColors.Alpha(color, 0.9f);
                _laser.endColor = GameColors.Alpha(color, 0.35f);
            }
            if (_rangeLine != null && _rangeLine.enabled && Player != null)
            {
                Vector3 laneStart = transform.position + Vector3.up * 0.06f;
                Vector3 laneEnd;
                if (_hasLockedTarget)
                {
                    laneEnd = new Vector3(_lockedTarget.x, 0.06f, _lockedTarget.z);
                }
                else
                {
                    laneEnd = Player.transform.position + Vector3.up * 0.06f;
                }
                _rangeLine.SetPosition(0, laneStart);
                _rangeLine.SetPosition(1, laneEnd);
                _rangeLine.startColor = GameColors.Alpha(color, 0.55f);
                _rangeLine.endColor = GameColors.Alpha(color, 0.3f);
            }
        }

        private class IdleState : IEnemyState
        {
            public static readonly IdleState Instance = new IdleState();

            public void Enter(EnemyBase enemy)
            {
                var turret = (TurretEnemy)enemy;
                turret.ClearLock();
                turret.SetLaser(false, Color.white);
            }

            public void Tick(EnemyBase enemy, float dt)
            {
                var turret = (TurretEnemy)enemy;
                if (enemy.Player == null)
                {
                    return;
                }
                enemy.FacePlayer(dt, 2f);
                float distance = Vector3.Distance(enemy.transform.position, enemy.Player.transform.position);
                if (distance <= enemy.Stats.attackRange && enemy.HasLineOfSight())
                {
                    enemy.ChangeState(AimState.Instance);
                }
            }

            public void Exit(EnemyBase enemy)
            {
            }
        }

        private class AimState : IEnemyState
        {
            public static readonly AimState Instance = new AimState();

            public void Enter(EnemyBase enemy)
            {
                var turret = (TurretEnemy)enemy;
                turret.ClearLock();
                // Tracking beam: cyan/blue while the turret locks onto the target.
                turret.SetLaser(true, GameColors.Cyan);
                enemy.PlaySound(SfxId.TurretAim, 0.6f, 1.1f);
            }

            public void Tick(EnemyBase enemy, float dt)
            {
                var turret = (TurretEnemy)enemy;
                if (enemy.Player == null)
                {
                    return;
                }
                Vector3 dir = enemy.PlayerCenter - turret._head.position;
                if (dir.sqrMagnitude > 0.01f)
                {
                    turret._head.rotation = Quaternion.Slerp(turret._head.rotation,
                        Quaternion.LookRotation(dir.normalized, Vector3.up), dt * 6f);
                }
                // Blue beam follows the player's current position until the lock fires.
                turret.UpdateLaser(GameColors.Cyan);
                if (enemy.StateTime >= TurretEnemy.AimDuration)
                {
                    enemy.ChangeState(WarnState.Instance);
                }
            }

            public void Exit(EnemyBase enemy)
            {
            }
        }

        private class WarnState : IEnemyState
        {
            public static readonly WarnState Instance = new WarnState();

            public void Enter(EnemyBase enemy)
            {
                var turret = (TurretEnemy)enemy;
                // Lock the target point once: from here until the shot is fired the turret must
                // not track the player's new position.
                Vector3 lockedPoint = enemy.PlayerCenter;
                turret.LockTarget(lockedPoint);
                turret.SetLaser(true, GameColors.Orange);
                enemy.SetTelegraph(true, GameColors.Orange);
                enemy.PlaySound(SfxId.Warning, 0.9f, 1.1f);

                // Clearly mark the line of fire and the impact spot before the shot leaves the barrel.
                enemy.TelegraphLine(lockedPoint, enemy.Stats.telegraphTime, 0.16f);
                if (enemy.Fx != null)
                {
                    enemy.Fx.WarningRingAt(lockedPoint, 0.95f, enemy.Stats.telegraphTime,
                        GameColors.Orange);
                }
            }

            public void Tick(EnemyBase enemy, float dt)
            {
                var turret = (TurretEnemy)enemy;
                if (enemy.Player == null)
                {
                    return;
                }
                if (!turret.LaserOn)
                {
                    turret.SetLaser(true, GameColors.Orange);
                }
                if (turret._hasLockedTarget)
                {
                    Vector3 aim = turret._lockedTarget - turret._head.position;
                    if (aim.sqrMagnitude > 0.0001f)
                    {
                        turret._head.rotation = Quaternion.Slerp(turret._head.rotation,
                            Quaternion.LookRotation(aim.normalized, Vector3.up), dt * 10f);
                    }
                }
                float pulse = 0.65f + Mathf.Sin(Time.time * 28f) * 0.35f;
                turret.UpdateLaser(GameColors.Alpha(GameColors.Orange, pulse));
                if (enemy.StateTime >= enemy.Stats.telegraphTime)
                {
                    if (turret._hasLockedTarget)
                    {
                        Vector3 dir = (turret._lockedTarget - turret._barrelTip.position).normalized;
                        enemy.SpawnProjectile(turret._barrelTip.position, dir, 14f, enemy.Stats.attackDamage, 0.3f,
                            GameColors.Orange);
                        enemy.PlaySound(SfxId.TurretFire, 0.9f, 0.95f);
                        if (enemy.Feel != null)
                        {
                            enemy.Feel.Shake(0.08f);
                        }
                    }
                    enemy.ChangeState(RecoverState.Instance);
                }
            }

            public void Exit(EnemyBase enemy)
            {
                enemy.SetTelegraph(false, Color.white);
            }
        }

        private class RecoverState : IEnemyState
        {
            public static readonly RecoverState Instance = new RecoverState();

            public void Enter(EnemyBase enemy)
            {
                var turret = (TurretEnemy)enemy;
                turret.ClearLock();
                turret.SetLaser(false, Color.white);
            }

            public void Tick(EnemyBase enemy, float dt)
            {
                if (enemy.StateTime >= TurretEnemy.RecoverDuration)
                {
                    enemy.ChangeState(IdleState.Instance);
                }
            }

            public void Exit(EnemyBase enemy)
            {
            }
        }
    }
}
