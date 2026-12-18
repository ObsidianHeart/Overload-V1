using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overload
{
    public interface IEnemyState
    {
        void Enter(EnemyBase enemy);
        void Tick(EnemyBase enemy, float dt);
        void Exit(EnemyBase enemy);
    }

    public abstract class EnemyBase : MonoBehaviour, IDamageable
    {
        public static readonly List<EnemyBase> Active = new List<EnemyBase>(16);
        /// <summary>Raised for every enemy death so systems like the pickup spawner can react.</summary>
        public static event System.Action<EnemyBase> AnyDied;

        /// <summary>
        /// Clears the static registry and the death event at the start of a Play session. Needed
        /// because the project runs with Domain Reload disabled, so these statics otherwise keep
        /// destroyed enemies and subscribers from the previous session.
        /// </summary>
        public static void ResetStatics()
        {
            Active.Clear();
            AnyDied = null;
        }

        public EnemyStats Stats { get; private set; }
        public Health Health { get; private set; }
        public GameContext Ctx { get; private set; }
        public PlayerController Player => Ctx != null ? Ctx.Player : null;
        public FxManager Fx => Ctx != null ? Ctx.Fx : null;
        public AudioManager Audio => Ctx != null ? Ctx.Audio : null;
        public GameFeel Feel => Ctx != null ? Ctx.Feel : null;
        public PoolManager Pool => Ctx != null ? Ctx.Pool : null;
        public Arena Arena => Ctx != null ? Ctx.Arena : null;
        public GameManager Game => Ctx != null ? Ctx.Game : null;
        public bool IsDead { get; protected set; }
        public bool IsAlive => !IsDead && Health != null && !Health.IsDead;
        public Transform DamageTransform => transform;
        /// <summary>Enemy health bars appear from the first hit and hide again after 3 s without damage.</summary>
        public bool ShowHealthBar => !IsDead && Time.time < _healthBarShowUntil;
        public bool IsTelegraphing => _telegraphOn;
        public float Radius => Stats != null ? Stats.radius : 0.5f;
        public Color Accent { get; private set; }
        public float StateTime { get; private set; }
        public IEnemyState State => _state;
        public Transform VisualRoot { get; private set; }
        public Renderer[] Renderers { get; private set; }

        public Vector3 Center => transform.position + Vector3.up * (Stats != null ? Stats.height * 0.5f : 0.8f);
        public Vector3 HealthBarPosition =>
            transform.position + Vector3.up * (Stats != null ? Stats.height + 0.3f : 1.5f);
        public Vector3 PlayerCenter => Player != null ? Player.transform.position + Vector3.up * 0.9f : Center;
        public bool IsStunned => !IsDead && Time.time < _stunUntil;
        public float StunRemaining => Mathf.Max(0f, _stunUntil - Time.time);
        public bool IsSlowed => !IsDead && Time.time < _slowUntil;
        public float SpeedScale => IsSlowed ? _slowScale : 1f;

        public event System.Action<EnemyBase> Died;

        private IEnemyState _state;
        private float _stunUntil;
        private float _slowUntil;
        private float _slowScale = 1f;
        private float _stunFxTimer;
        private float _healthBarShowUntil;
        private float _flashTimer;
        private bool _flashing;
        private bool _wasStunned;
        private bool _telegraphOn;
        private Color _telegraphColor;
        private Collider _collider;
        private MaterialPropertyBlock _mpb;
        private Vector3 _visualBase;

        public virtual void BuildVisuals(MaterialLibrary mats)
        {
        }

        public void SetupVisualRoot(Transform root)
        {
            VisualRoot = root;
            _visualBase = root != null ? root.localPosition : Vector3.zero;
        }

        public void CacheRenderers()
        {
            Renderers = GetComponentsInChildren<Renderer>(true);
            _mpb = new MaterialPropertyBlock();
        }

        public void SetupCollider()
        {
            _collider = GetComponent<Collider>();
        }

        public virtual void Initialize(EnemyStats stats, GameContext ctx)
        {
            Stats = stats;
            Ctx = ctx;
            Accent = stats.accentColor;
            Health = GetComponent<Health>();
            _collider = GetComponent<Collider>();
            if (Renderers == null)
            {
                CacheRenderers();
            }
            if (Health == null)
            {
                Health = gameObject.AddComponent<Health>();
            }
        }

        public virtual void ResetForSpawn(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
            IsDead = false;
            _healthBarShowUntil = 0f;
            _stunUntil = 0f;
            _slowUntil = 0f;
            _slowScale = 1f;
            _flashTimer = 0f;
            _flashing = false;
            _wasStunned = false;
            _telegraphOn = false;
            _state = null;
            StateTime = 0f;
            if (_collider != null)
            {
                _collider.enabled = true;
            }
            if (Health != null)
            {
                Health.Initialize(Stats.maxHealth);
            }
            if (VisualRoot != null)
            {
                VisualRoot.localPosition = _visualBase;
            }
            ClearTint();
            OnSpawn();
        }

        public virtual void OnSpawn()
        {
        }

        public void ChangeState(IEnemyState next)
        {
            if (next == null || _state == next)
            {
                return;
            }
            _state?.Exit(this);
            _state = next;
            StateTime = 0f;
            _state.Enter(this);
        }

        public virtual void Tick(float dt)
        {
            if (IsDead)
            {
                return;
            }

            UpdateFlash(dt);

            if (Time.time < _stunUntil)
            {
                _wasStunned = true;
                if (VisualRoot != null)
                {
                    float wobble = Mathf.Sin(Time.time * 22f) * 4f;
                    VisualRoot.localRotation = Quaternion.Euler(0f, 0f, wobble);
                }
                // Electric crackle so a stunned enemy is readable at a glance.
                _stunFxTimer -= dt;
                if (_stunFxTimer <= 0f)
                {
                    _stunFxTimer = 0.28f;
                    Fx?.HitSparks(Center, GameColors.StunYellow, 2);
                }
                return;
            }

            if (_wasStunned)
            {
                _wasStunned = false;
                if (VisualRoot != null)
                {
                    VisualRoot.localRotation = Quaternion.identity;
                }
                OnStunEnd();
            }

            StateTime += dt;
            _state?.Tick(this, dt);
        }

        public virtual void OnStunEnd()
        {
        }

        public virtual void Stun(float duration)
        {
            if (IsDead)
            {
                return;
            }
            _stunUntil = Mathf.Max(_stunUntil, Time.time + duration);
            _stunFxTimer = 0f;
            _healthBarShowUntil = Time.time + 3f;
            SetTelegraph(false, Color.white);
            if (Audio != null)
            {
                Audio.Play(SfxId.Stun, 1f, 0.95f);
            }
        }

        /// <summary>Movement slow used instead of a stun on the Core Warden.</summary>
        public void ApplySlow(float multiplier, float duration)
        {
            if (IsDead || duration <= 0f)
            {
                return;
            }
            _slowScale = Mathf.Clamp(multiplier, 0.1f, 1f);
            _slowUntil = Mathf.Max(_slowUntil, Time.time + duration);
            _healthBarShowUntil = Time.time + 3f;
            if (Audio != null)
            {
                Audio.Play(SfxId.Stun, 0.8f, 0.7f);
            }
        }

        public virtual void TakeDamage(DamageInfo info)
        {
            if (IsDead || Health == null)
            {
                return;
            }

            if (TryBlock(info))
            {
                OnBlocked(info);
                return;
            }

            float amount = info.amount * DamageMultiplier(info);
            Health.ApplyDamage(amount);
            _healthBarShowUntil = Time.time + 3f;
            Flash();
            if (Fx != null)
            {
                Fx.HitSparks(info.hitPoint, Accent, 6);
            }
            if (Audio != null)
            {
                Audio.Play(SfxId.Hit, 1f, 0.92f + Random.value * 0.18f);
            }
            if (Feel != null)
            {
                Feel.Shake(0.035f);
            }

            if (Health.IsDead)
            {
                Die();
            }
        }

        protected virtual bool TryBlock(DamageInfo info)
        {
            return false;
        }

        protected virtual float DamageMultiplier(DamageInfo info)
        {
            return 1f;
        }

        protected virtual void OnBlocked(DamageInfo info)
        {
            if (Fx != null)
            {
                Fx.HitSparks(info.hitPoint, GameColors.Cyan, 5);
            }
            if (Audio != null)
            {
                Audio.Play(SfxId.Block, 1f, 1.05f);
            }
            if (Feel != null)
            {
                Feel.Shake(0.04f);
            }
        }

        protected virtual void Die()
        {
            if (IsDead)
            {
                return;
            }

            IsDead = true;
            _healthBarShowUntil = 0f;
            SetTelegraph(false, Color.white);
            Died?.Invoke(this);
            AnyDied?.Invoke(this);

            if (Fx != null)
            {
                Fx.DeathBurst(Center, Accent, Stats != null ? Stats.debrisCount : 10);
            }
            if (Audio != null)
            {
                Audio.Play(SfxId.EnemyDeath, 1f, 0.85f + Random.value * 0.3f);
            }
            if (Feel != null)
            {
                Feel.Shake(0.08f);
            }
            if (_collider != null)
            {
                _collider.enabled = false;
            }
            if (Pool != null)
            {
                Pool.ReturnEnemy(this);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        public void Flash()
        {
            _flashTimer = 0.08f;
            _flashing = true;
            RefreshTint();
        }

        public void SetTelegraph(bool on, Color color)
        {
            _telegraphOn = on;
            _telegraphColor = color;
            RefreshTint();
        }

        protected void ClearTint()
        {
            if (Renderers == null)
            {
                return;
            }
            for (int i = 0; i < Renderers.Length; i++)
            {
                if (Renderers[i] != null)
                {
                    Renderers[i].SetPropertyBlock(null);
                }
            }
        }

        private void UpdateFlash(float dt)
        {
            if (_flashTimer <= 0f)
            {
                return;
            }
            _flashTimer -= dt;
            if (_flashTimer <= 0f)
            {
                _flashing = false;
                RefreshTint();
            }
        }

        private void RefreshTint()
        {
            if (Renderers == null || Renderers.Length == 0)
            {
                return;
            }
            if (_mpb == null)
            {
                _mpb = new MaterialPropertyBlock();
            }

            if (_flashing)
            {
                _mpb.SetColor("_BaseColor", Color.white);
                _mpb.SetColor("_EmissionColor", new Color(2f, 2f, 2f, 1f));
                for (int i = 0; i < Renderers.Length; i++)
                {
                    if (Renderers[i] != null)
                    {
                        Renderers[i].SetPropertyBlock(_mpb);
                    }
                }
                return;
            }

            if (_telegraphOn)
            {
                _mpb.SetColor("_BaseColor", GameColors.Hdr(_telegraphColor, 0.35f));
                _mpb.SetColor("_EmissionColor", GameColors.Hdr(_telegraphColor, 2.4f));
                for (int i = 0; i < Renderers.Length; i++)
                {
                    if (Renderers[i] != null)
                    {
                        Renderers[i].SetPropertyBlock(_mpb);
                    }
                }
                return;
            }

            ClearTint();
        }

        public bool HasLineOfSight()
        {
            if (Player == null)
            {
                return false;
            }
            Vector3 origin = transform.position + Vector3.up * (Stats != null ? Stats.height * 0.65f : 1f);
            Vector3 target = PlayerCenter;
            if (Physics.Linecast(origin, target, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            {
                return hit.collider.GetComponentInParent<PlayerController>() != null;
            }
            return false;
        }

        public void FacePlayer(float dt, float speed = 10f)
        {
            if (Player == null)
            {
                return;
            }
            FaceDirection(Player.transform.position - transform.position, dt, speed);
        }

        public void FaceDirection(Vector3 direction, float dt, float speed = 10f)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
            {
                return;
            }
            Quaternion target = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, dt * speed);
        }

        public void MoveTowardsPlayer(float speed, float dt, float stopDistance = 0.2f)
        {
            if (Player == null)
            {
                return;
            }
            MoveTowards(Player.transform.position, speed, dt, stopDistance);
        }

        public void MoveTowards(Vector3 target, float speed, float dt, float stopDistance = 0.2f)
        {
            Vector3 delta = target - transform.position;
            delta.y = 0f;
            float distance = delta.magnitude;
            if (distance <= stopDistance)
            {
                return;
            }

            speed *= SpeedScale;
            Vector3 direction = delta / distance;
            direction = AvoidObstacles(direction, Mathf.Max(0.9f, speed * dt + 0.7f));
            direction = Separation(direction);
            transform.position += direction * Mathf.Min(speed * dt, distance);
            transform.position = Arena != null
                ? Arena.ClampToBounds(transform.position, Radius)
                : transform.position;
        }

        public bool MoveDirection(Vector3 direction, float speed, float dt, bool stopOnWall)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
            {
                return false;
            }
            direction.Normalize();
            speed *= SpeedScale;

            if (stopOnWall && Physics.SphereCast(transform.position + Vector3.up * (Radius * 0.8f), Radius * 0.75f,
                    direction, out RaycastHit hit, speed * dt + 0.3f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<PlayerController>() == null)
                {
                    return true;
                }
            }

            transform.position += direction * speed * dt;
            transform.position = Arena != null
                ? Arena.ClampToBounds(transform.position, Radius)
                : transform.position;
            return false;
        }

        private Vector3 AvoidObstacles(Vector3 direction, float lookAhead)
        {
            Vector3 origin = transform.position + Vector3.up * (Radius * 0.7f);
            if (Physics.SphereCast(origin, Radius * 0.8f, direction, out RaycastHit hit, lookAhead, ~0,
                    QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<PlayerController>() == null &&
                    hit.collider.GetComponentInParent<EnemyBase>() == null)
                {
                    Vector3 steer = Vector3.Cross(Vector3.up, hit.normal);
                    if (Vector3.Dot(steer, direction) < 0f)
                    {
                        steer = -steer;
                    }
                    direction = (direction + hit.normal * 1.1f + steer * 0.55f).normalized;
                }
            }
            return direction;
        }

        private Vector3 Separation(Vector3 direction)
        {
            Vector3 repulsion = Vector3.zero;
            for (int i = 0; i < Active.Count; i++)
            {
                EnemyBase other = Active[i];
                if (other == null || other == this || other.IsDead)
                {
                    continue;
                }
                Vector3 away = transform.position - other.transform.position;
                away.y = 0f;
                float min = Radius + other.Radius + 0.25f;
                float sqr = away.sqrMagnitude;
                if (sqr > 0.0001f && sqr < min * min)
                {
                    repulsion += away.normalized * (1f - Mathf.Sqrt(sqr) / min);
                }
            }
            return (direction + repulsion * 1.4f).normalized;
        }

        public void SpawnProjectile(Vector3 origin, Vector3 direction, float speed, float damage, float radius,
            Color color)
        {
            Pool?.SpawnProjectile(origin, direction, speed, damage, radius, color);
        }

        public void PlaySound(SfxId id, float volume = 1f, float pitch = 1f)
        {
            Audio?.Play(id, volume, pitch);
        }

        public void TelegraphRing(float radius, float duration)
        {
            Fx?.WarningRing(transform, radius, duration, GameColors.Orange);
        }

        public void TelegraphLine(Vector3 target, float duration, float width)
        {
            Fx?.WarningLine(transform, target, duration, width);
        }

        private void OnEnable()
        {
            if (!Active.Contains(this))
            {
                Active.Add(this);
            }
        }

        private void OnDisable()
        {
            Active.Remove(this);
        }
    }
}
