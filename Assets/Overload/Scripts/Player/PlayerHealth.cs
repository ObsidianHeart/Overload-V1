using System;
using UnityEngine;

namespace Overload
{
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        public Health Health { get; private set; }
        public bool IsAlive => Health != null && !Health.IsDead;
        public Transform DamageTransform => transform;

        public event Action<float, float> Changed;

        private PlayerController _controller;
        private GameFeel _feel;
        private AudioManager _audio;
        private GameManager _game;
        private PlayerVisuals _visuals;
        private PlayerEffects _effects;
        private float _invulnerableUntil;
        private bool _dashInvulnerable;

        public bool IsInvulnerable => InvulnerableOverride || _dashInvulnerable || Time.time < _invulnerableUntil;

        public bool InvulnerableOverride;

        public void Setup(PlayerController controller, GameFeel feel, AudioManager audio, GameManager game,
            PlayerVisuals visuals)
        {
            _controller = controller;
            _feel = feel;
            _audio = audio;
            _game = game;
            _visuals = visuals;
            _effects = controller != null ? controller.Effects : null;

            Health = GetComponent<Health>();
            Health.Initialize(GameConfig.PlayerMaxHealth);
            Health.Changed += (current, max) => Changed?.Invoke(current, max);
        }

        public void ResetHealth()
        {
            _invulnerableUntil = 0f;
            _dashInvulnerable = false;
            Health.Initialize(GameConfig.PlayerMaxHealth);
            Changed?.Invoke(Health.Current, Health.Max);
        }

        public void SetDashInvulnerable(bool value)
        {
            _dashInvulnerable = value;
        }

        public void TakeDamage(DamageInfo info)
        {
            if (Health == null || Health.IsDead || IsInvulnerable)
            {
                return;
            }

            if (_game != null && _game.State != GameState.Playing)
            {
                return;
            }

            // Shield takes damage before HP. Dash invulnerability above still wins.
            float remaining = info.amount;
            if (_effects != null && _effects.Shield > 0f)
            {
                float absorbed = _effects.AbsorbDamage(remaining);
                remaining -= absorbed;
                if (absorbed > 0f)
                {
                    _visuals?.Flash();
                    _feel?.FlashScreen(GameColors.ShieldBlue, 0.18f);
                    _audio?.Play(SfxId.ShieldHit, 0.9f, 0.95f + UnityEngine.Random.value * 0.1f);
                    _invulnerableUntil = Time.time + 0.35f;
                }
            }

            if (remaining <= 0f)
            {
                return;
            }

            Health.ApplyDamage(remaining);
            _invulnerableUntil = Time.time + 0.5f;
            _visuals?.Flash();
            _feel?.HurtFlash(remaining, info.sourcePosition, transform.position);
            _audio?.Play(SfxId.PlayerHurt, 1f, 0.95f);

            if (Health.IsDead)
            {
                _game?.PlayerDied();
            }
        }

        public void Heal(float amount)
        {
            if (Health == null || Health.IsDead)
            {
                return;
            }
            Health.Heal(amount);
            Changed?.Invoke(Health.Current, Health.Max);
        }
    }
}
