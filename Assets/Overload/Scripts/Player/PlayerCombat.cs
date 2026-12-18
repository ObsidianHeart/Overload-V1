using UnityEngine;

namespace Overload
{
    public class PlayerCombat : MonoBehaviour
    {
        public bool IsAttacking { get; private set; }
        public int ComboIndex { get; private set; }
        public float AttackProgress => Mathf.Clamp01(_attackTimer / AttackDuration);

        /// <summary>Raised when a melee swing connects with at least one damageable target.</summary>
        public event System.Action HitLanded;

        private const float BaseAttackDuration = 0.3f;
        private const float BaseHitTime = 0.11f;

        // Buffer shortens the whole swing, so the combo plays 30% faster while it lasts.
        private float AttackSpeed => _player != null && _player.Effects != null
            ? _player.Effects.AttackSpeedMultiplier
            : 1f;
        private float AttackDuration => BaseAttackDuration / AttackSpeed;
        private float HitTime => BaseHitTime / AttackSpeed;

        private GameContext _ctx;
        private PlayerController _player;
        private ChargeMeter _charge;
        private FxManager _fx;
        private AudioManager _audio;
        private GameFeel _feel;
        private GameManager _game;
        private readonly Collider[] _hits = new Collider[48];
        private float _attackTimer;
        private bool _hitApplied;
        private float _lastAttackStart;
        private float _nextAttackTime;

        public void Initialize(GameContext ctx, PlayerController player)
        {
            _ctx = ctx;
            _player = player;
            _charge = player.Charge;
            _fx = ctx.Fx;
            _audio = ctx.Audio;
            _feel = ctx.Feel;
            _game = ctx.Game;
            _nextAttackTime = 0f;
        }

        public void ResetCombat()
        {
            IsAttacking = false;
            ComboIndex = 0;
            _attackTimer = 0f;
            _hitApplied = false;
            _lastAttackStart = 0f;
            _nextAttackTime = 0f;
        }

        public bool CanAttack()
        {
            return !IsAttacking && !_player.IsDashing && Time.time >= _nextAttackTime;
        }

        public bool CanShockwave()
        {
            return !IsAttacking && !_player.IsDashing && _charge != null && _charge.IsFull;
        }

        public void TryAttack()
        {
            if (_game == null || _game.State != GameState.Playing || !CanAttack())
            {
                return;
            }

            if (Time.time - _lastAttackStart > GameConfig.MeleeComboWindow)
            {
                ComboIndex = 0;
            }
            else
            {
                ComboIndex = (ComboIndex + 1) % 3;
            }

            _lastAttackStart = Time.time;
            _nextAttackTime = Time.time + 0.34f / AttackSpeed;
            IsAttacking = true;
            _attackTimer = 0f;
            _hitApplied = false;
            _audio.Play(SfxId.Swing, 1f, 0.92f + ComboIndex * 0.06f);
        }

        public void Tick(float dt)
        {
            if (!IsAttacking)
            {
                return;
            }

            _attackTimer += dt;
            if (!_hitApplied && _attackTimer >= HitTime)
            {
                _hitApplied = true;
                PerformHit();
            }

            if (_attackTimer >= AttackDuration)
            {
                IsAttacking = false;
            }
        }

        private void PerformHit()
        {
            float damage = ComboIndex == 0 ? 20f : ComboIndex == 1 ? 20f : 35f;
            Vector3 origin = transform.position + Vector3.up * 0.9f;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            forward.Normalize();

            int count = Physics.OverlapSphereNonAlloc(origin, GameConfig.MeleeRange, _hits, ~0,
                QueryTriggerInteraction.Collide);
            int hits = 0;
            Vector3 hitPoint = origin + forward * 1.3f;

            for (int i = 0; i < count; i++)
            {
                Collider col = _hits[i];
                if (col == null)
                {
                    continue;
                }

                var damageable = col.GetComponentInParent<IDamageable>();
                if (damageable == null || !damageable.IsAlive || damageable.DamageTransform == transform)
                {
                    continue;
                }

                Vector3 to = damageable.DamageTransform.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude < 0.0001f)
                {
                    to = forward;
                }

                float angle = Vector3.Angle(forward, to.normalized);
                if (angle > GameConfig.MeleeArc * 0.5f)
                {
                    continue;
                }
                if (to.magnitude > GameConfig.MeleeRange + 0.85f)
                {
                    continue;
                }

                Vector3 point = col.bounds.center;
                hitPoint = point;
                damageable.TakeDamage(DamageInfo.PlayerMelee(damage, transform.position, point, to.normalized));
                hits++;
            }

            _fx.SlashArc(transform, GameConfig.MeleeRange, GameColors.Cyan);

            if (hits > 0)
            {
                _feel.HitPause(GameConfig.HitPauseMelee);
                _feel.Shake(0.16f);
                _fx.HitSparks(hitPoint, GameColors.Cyan, 9);
                _audio.Play(SfxId.Hit, 1f, 0.94f + Random.value * 0.12f);
                _charge.Add(GameConfig.ChargePerHit * hits);
                HitLanded?.Invoke();
            }
        }

        public void TryShockwave()
        {
            if (_game == null || _game.State != GameState.Playing || !CanShockwave())
            {
                return;
            }

            _charge.SpendAll();
            _feel.HitPause(GameConfig.HitPauseShockwave);
            _feel.Shake(0.85f);
            _feel.FlashScreen(GameColors.Cyan, 0.18f);
            _audio.Play(SfxId.Shockwave, 1f, 1f);
            _fx.Shockwave(transform.position, GameConfig.ShockwaveRadius, GameColors.Cyan);
            _ctx.Pool.ClearProjectilesNear(transform.position, GameConfig.ShockwaveRadius + 1f);

            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 0.9f,
                GameConfig.ShockwaveRadius, _hits, ~0, QueryTriggerInteraction.Collide);

            for (int i = 0; i < count; i++)
            {
                Collider col = _hits[i];
                if (col == null)
                {
                    continue;
                }

                var damageable = col.GetComponentInParent<IDamageable>();
                if (damageable == null || !damageable.IsAlive || damageable.DamageTransform == transform)
                {
                    continue;
                }

                Vector3 point = col.bounds.center;
                damageable.TakeDamage(DamageInfo.PlayerShockwave(GameConfig.ShockwaveDamage, transform.position,
                    point));

                var enemy = damageable as EnemyBase;
                if (enemy != null)
                {
                    enemy.Stun(GameConfig.ShockwaveStun);
                }
            }
        }
    }
}
