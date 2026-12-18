using UnityEngine;
using UnityEngine.Rendering;

namespace Overload
{
    /// <summary>
    /// Thrown stun grenade: arcs for 0.5 s, then pulses once and stuns enemies in a 4 m radius.
    /// The Core Warden is immune to the stun and is slowed instead.
    /// </summary>
    public class StunGrenade : MonoBehaviour
    {
        private GameContext _ctx;
        private PlayerController _player;
        private Vector3 _start;
        private Vector3 _target;
        private float _time;
        private float _flight = GameConfig.GrenadeFlightTime;
        private float _phase;
        private bool _pulsed;
        private readonly Collider[] _hits = new Collider[48];

        public static StunGrenade Throw(Vector3 start, Vector3 target, GameContext ctx, PlayerController player)
        {
            var go = new GameObject("Stun Grenade");
            go.transform.position = start;
            var grenade = go.AddComponent<StunGrenade>();
            grenade._ctx = ctx;
            grenade._player = player;
            grenade._start = start;
            grenade._target = target;
            grenade._flight = GameConfig.GrenadeFlightTime;
            grenade._phase = Random.value * 6f;
            grenade.BuildVisual(ctx.Materials);
            return grenade;
        }

        private void BuildVisual(MaterialLibrary mats)
        {
            var body = PrimitiveFactory.Sphere(transform, "Canister", Vector3.zero, 0.34f, mats.FxLit);
            var renderer = body.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", GameColors.Hdr(GameColors.StunYellow, 0.6f));
            mpb.SetColor("_EmissionColor", GameColors.Hdr(GameColors.StunYellow, 3f));
            renderer.SetPropertyBlock(mpb);

            PrimitiveFactory.Cylinder(transform, "Cap", new Vector3(0f, 0.15f, 0f), 0.09f, 0.1f, mats.DarkMetal);

            var trail = gameObject.AddComponent<TrailRenderer>();
            trail.material = mats.Additive;
            trail.time = 0.22f;
            trail.minVertexDistance = 0.05f;
            trail.widthMultiplier = 1f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.36f), new Keyframe(1f, 0f));
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.autodestruct = false;
            trail.startColor = GameColors.Alpha(GameColors.StunYellow, 0.85f);
            trail.endColor = GameColors.Alpha(GameColors.StunYellow, 0f);

            var lightObject = new GameObject("Grenade Light");
            lightObject.transform.SetParent(transform, false);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = GameColors.StunYellow;
            light.range = 3.5f;
            light.intensity = 1f;
            light.shadows = LightShadows.None;
        }

        private void Update()
        {
            if (_pulsed)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            _time += dt;
            float t = Mathf.Clamp01(_time / _flight);
            Vector3 flat = Vector3.Lerp(_start, _target, t);
            float height = Mathf.Sin(t * Mathf.PI) * 2.1f;
            transform.position = new Vector3(flat.x, Mathf.Lerp(_start.y, 0.35f, t) + height, flat.z);
            transform.Rotate(420f * dt, 260f * dt, 0f, Space.Self);

            if (t >= 1f)
            {
                Pulse();
            }
        }

        private void Pulse()
        {
            if (_pulsed)
            {
                return;
            }
            _pulsed = true;

            Vector3 center = new Vector3(_target.x, 0.9f, _target.z);
            if (_ctx != null && _ctx.Fx != null)
            {
                _ctx.Fx.Shockwave(_target, GameConfig.GrenadeStunRadius, GameColors.StunYellow);
                _ctx.Fx.SpawnFlash(_target + Vector3.up * 0.2f, GameColors.StunYellow);
            }
            if (_ctx != null && _ctx.Audio != null)
            {
                _ctx.Audio.Play(SfxId.GrenadeZap, 1f, 0.95f + Random.value * 0.1f);
            }
            if (_ctx != null && _ctx.Feel != null)
            {
                _ctx.Feel.Shake(0.2f);
            }

            if (_ctx != null)
            {
                int count = Physics.OverlapSphereNonAlloc(center, GameConfig.GrenadeStunRadius, _hits, ~0,
                    QueryTriggerInteraction.Collide);
                for (int i = 0; i < count; i++)
                {
                    Collider col = _hits[i];
                    if (col == null)
                    {
                        continue;
                    }
                    EnemyBase enemy = col.GetComponentInParent<EnemyBase>();
                    if (enemy == null || !enemy.IsAlive)
                    {
                        continue;
                    }

                    if (enemy is CoreWarden)
                    {
                        // The Core Warden cannot be stunned; it is slowed 30% for 2 s instead.
                        enemy.ApplySlow(GameConfig.GrenadeBossSlowMultiplier, GameConfig.GrenadeBossSlowDuration);
                    }
                    else
                    {
                        // Stuns from any angle, including shield bots.
                        enemy.Stun(GameConfig.GrenadeStunDuration);
                    }

                    if (_ctx.Fx != null)
                    {
                        _ctx.Fx.HitSparks(enemy.Center, GameColors.StunYellow, 4);
                    }
                }
            }

            Destroy(gameObject);
        }
    }
}
