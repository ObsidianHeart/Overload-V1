using UnityEngine;
using UnityEngine.Rendering;

namespace Overload
{
    public class Projectile : MonoBehaviour
    {
        private GameContext _ctx;
        private PoolManager _pool;
        private TrailRenderer _trail;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _mpb;
        private Vector3 _velocity;
        private float _damage;
        private float _radius;
        private float _life;
        private Color _color;
        private bool _active;

        public void Setup(GameContext ctx, TrailRenderer trail, MeshRenderer renderer)
        {
            _ctx = ctx;
            _pool = ctx.Pool;
            _trail = trail;
            _renderer = renderer;
            _mpb = new MaterialPropertyBlock();
        }

        public void Initialize(Vector3 origin, Vector3 direction, float speed, float damage, float radius, Color color)
        {
            transform.position = origin;
            _velocity = direction.normalized * speed;
            _damage = damage;
            _radius = radius;
            _color = color;
            _life = 5f;
            _active = true;

            if (_renderer != null)
            {
                _mpb.SetColor("_BaseColor", GameColors.Hdr(color, 0.5f));
                _mpb.SetColor("_EmissionColor", GameColors.Hdr(color, 3.5f));
                _renderer.SetPropertyBlock(_mpb);
            }

            if (_trail != null)
            {
                _trail.Clear();
                _trail.emitting = true;
                _trail.startColor = GameColors.Alpha(color, 0.8f);
                _trail.endColor = GameColors.Alpha(color, 0f);
            }
        }

        private void Update()
        {
            if (!_active)
            {
                return;
            }

            float dt = Time.deltaTime;
            _life -= dt;
            if (_life <= 0f)
            {
                Despawn(false);
                return;
            }

            Vector3 step = _velocity * dt;
            float distance = step.magnitude;
            if (distance <= 0.0001f)
            {
                return;
            }

            Vector3 direction = step / distance;
            if (Physics.SphereCast(transform.position, _radius, direction, out RaycastHit hit, distance, ~0,
                    QueryTriggerInteraction.Ignore))
            {
                bool isPlayer = hit.collider.GetComponentInParent<PlayerController>() != null;
                if (!isPlayer)
                {
                    transform.position = hit.point;
                    Despawn(true);
                    return;
                }
            }

            transform.position += step;

            PlayerController player = _ctx.Player;
            if (player != null && player.IsAlive)
            {
                Vector3 delta = player.transform.position + Vector3.up * 0.9f - transform.position;
                if (delta.sqrMagnitude <= (_radius + 0.55f) * (_radius + 0.55f))
                {
                    if (!player.Health.IsInvulnerable)
                    {
                        player.Health.TakeDamage(DamageInfo.EnemyHit(_damage, transform.position,
                            player.transform.position, DamageType.Projectile));
                        Despawn(true);
                    }
                }
            }
        }

        public void Despawn(bool impact)
        {
            if (!_active)
            {
                return;
            }

            _active = false;
            if (impact && _ctx != null && _ctx.Fx != null)
            {
                _ctx.Fx.HitSparks(transform.position, _color, 5);
            }
            if (_trail != null)
            {
                _trail.emitting = false;
                _trail.Clear();
            }
            _pool?.ReturnProjectile(this);
        }

        public void OnRelease()
        {
            _active = false;
            if (_trail != null)
            {
                _trail.emitting = false;
                _trail.Clear();
            }
        }
    }
}
