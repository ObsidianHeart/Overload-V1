using UnityEngine;
using UnityEngine.Rendering;

namespace Overload
{
    /// <summary>
    /// Floating enemy pickup (shield badge, stun grenade canister or buffer cell).
    /// Collects when the player walks within 1 m, blinks for the last 3 s and fades after 12 s.
    /// </summary>
    public class Pickup : MonoBehaviour
    {
        private PickupSpawner _spawner;
        private PickupType _type;
        private PickupDefinition _definition;
        private DropTable _table;
        private GameContext _ctx;
        private float _life;
        private float _bobOffset;
        private float _baseY = 1.02f;
        private bool _active;
        private bool _blinkState = true;
        private Renderer[] _renderers;
        private Light _light;

        public PickupType Type => _type;

        public void Build(PickupSpawner spawner, PickupType type, GameContext ctx)
        {
            _spawner = spawner;
            _type = type;
            _ctx = ctx;
            _definition = PickupContent.Get(type);
            _table = PickupContent.Drops;
            BuildVisual(ctx.Materials, _definition);
            _renderers = GetComponentsInChildren<Renderer>(true);
        }

        private void BuildVisual(MaterialLibrary mats, PickupDefinition definition)
        {
            Transform root = transform;
            switch (_type)
            {
                case PickupType.Shield:
                {
                    // Hexagon badge: a thick glowing disc with a bright core and three reinforcing bars
                    // that poke out on both faces so the badge reads from any spin angle.
                    PrimitiveFactory.Cylinder(root, "Badge", Vector3.zero, 0.46f, 0.14f, mats.PickupShieldGlow,
                        false, Quaternion.Euler(90f, 0f, 0f));
                    PrimitiveFactory.Cylinder(root, "Badge Core", new Vector3(0f, 0f, 0.085f), 0.28f, 0.07f,
                        mats.PickupWhiteGlow, false, Quaternion.Euler(90f, 0f, 0f));
                    PrimitiveFactory.Cylinder(root, "Badge Core Back", new Vector3(0f, 0f, -0.085f), 0.28f, 0.07f,
                        mats.PickupWhiteGlow, false, Quaternion.Euler(90f, 0f, 0f));
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 60f;
                        PrimitiveFactory.Box(root, "Badge Bar", Vector3.zero, new Vector3(0.56f, 0.07f, 0.21f),
                            mats.PickupShieldGlow, false).transform.localRotation = Quaternion.Euler(0f, 0f, a);
                    }
                    break;
                }
                case PickupType.StunGrenade:
                {
                    // Plump canister with caps, a bright band and a floating stun ring.
                    PrimitiveFactory.Cylinder(root, "Canister", Vector3.zero, 0.2f, 0.56f, mats.PickupYellowGlow);
                    PrimitiveFactory.Cylinder(root, "Canister Cap Top", new Vector3(0f, 0.33f, 0f), 0.125f, 0.1f,
                        mats.DarkMetal);
                    PrimitiveFactory.Cylinder(root, "Canister Cap Bottom", new Vector3(0f, -0.33f, 0f), 0.125f, 0.1f,
                        mats.DarkMetal);
                    PrimitiveFactory.Box(root, "Canister Band", new Vector3(0f, 0.04f, 0f),
                        new Vector3(0.44f, 0.09f, 0.44f), mats.PickupWhiteGlow);
                    var ringHost = new GameObject("Canister Ring");
                    ringHost.transform.SetParent(root, false);
                    ringHost.transform.localRotation = Quaternion.Euler(12f, 0f, 8f);
                    var ring = PrimitiveFactory.Line(ringHost, mats.Additive, 0.06f, true);
                    ring.useWorldSpace = false;
                    PrimitiveFactory.SetCircle(ring, Vector3.zero, 0.52f, 32);
                    ring.startColor = GameColors.Alpha(GameColors.StunYellow, 0.9f);
                    ring.endColor = GameColors.Alpha(GameColors.StunYellow, 0.9f);
                    break;
                }
                case PickupType.Buffer:
                {
                    // Lightning bolt in a power cell frame; bolts span the full depth so both sides glow.
                    PrimitiveFactory.Box(root, "Cell", Vector3.zero, new Vector3(0.56f, 0.72f, 0.22f), mats.DarkMetal);
                    PrimitiveFactory.Box(root, "Cell Frame Top", new Vector3(0f, 0.38f, 0f),
                        new Vector3(0.64f, 0.08f, 0.3f), mats.Metal);
                    PrimitiveFactory.Box(root, "Cell Frame Bottom", new Vector3(0f, -0.38f, 0f),
                        new Vector3(0.64f, 0.08f, 0.3f), mats.Metal);
                    PrimitiveFactory.Box(root, "Cell Rail L", new Vector3(-0.29f, 0f, 0f),
                        new Vector3(0.08f, 0.72f, 0.3f), mats.Metal);
                    PrimitiveFactory.Box(root, "Cell Rail R", new Vector3(0.29f, 0f, 0f),
                        new Vector3(0.08f, 0.72f, 0.3f), mats.Metal);
                    var b1 = PrimitiveFactory.Box(root, "Bolt 1", new Vector3(0.06f, 0.17f, 0f),
                        new Vector3(0.12f, 0.29f, 0.27f), mats.PickupPurpleGlow);
                    b1.transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
                    var b2 = PrimitiveFactory.Box(root, "Bolt 2", new Vector3(-0.03f, 0f, 0f),
                        new Vector3(0.14f, 0.27f, 0.27f), mats.PickupPurpleGlow);
                    b2.transform.localRotation = Quaternion.Euler(0f, 0f, -34f);
                    var b3 = PrimitiveFactory.Box(root, "Bolt 3", new Vector3(0.05f, -0.18f, 0f),
                        new Vector3(0.12f, 0.28f, 0.27f), mats.PickupPurpleGlow);
                    b3.transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
                    break;
                }
            }

            // A thin vertical light pillar in the pickup colour marks the drop from across the arena.
            var beamHost = new GameObject("Pickup Beam");
            beamHost.transform.SetParent(root, false);
            var beam = PrimitiveFactory.Line(beamHost, mats.Additive, 0.075f);
            beam.useWorldSpace = false;
            beam.positionCount = 2;
            beam.SetPosition(0, new Vector3(0f, -1.1f, 0f));
            beam.SetPosition(1, new Vector3(0f, 1.15f, 0f));
            Color beamColor = GameColors.Alpha(definition.color, 0.6f);
            beam.startColor = new Color(beamColor.r, beamColor.g, beamColor.b, 0.15f);
            beam.endColor = beamColor;

            var lightObject = new GameObject("Pickup Light");
            lightObject.transform.SetParent(root, false);
            lightObject.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            _light = lightObject.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = definition.color;
            _light.range = 3.2f;
            _light.intensity = 1.05f;
            _light.shadows = LightShadows.None;
        }

        public void Activate(Vector3 position)
        {
            position.y = 0f;
            transform.position = position + Vector3.up * _baseY;
            transform.rotation = Quaternion.Euler(0f, Random.value * 360f, 0f);
            _bobOffset = Random.value * 6f;
            _life = _table.pickupLifetime;
            _active = true;
            _blinkState = true;
            SetVisible(true);
            gameObject.SetActive(true);
        }

        public void Deactivate()
        {
            _active = false;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!_active || _ctx == null || _ctx.Game == null || _ctx.Game.State != GameState.Playing)
            {
                return;
            }

            float dt = Time.deltaTime;
            _life -= dt;
            if (_life <= 0f)
            {
                _spawner.ReturnPickup(this);
                return;
            }

            float bob = Mathf.Sin(Time.time * 2.6f + _bobOffset) * 0.1f;
            Vector3 basePosition = new Vector3(transform.position.x, 0f, transform.position.z);
            transform.position = basePosition + Vector3.up * (_baseY + bob);
            transform.Rotate(0f, 95f * dt, 0f, Space.World);

            bool blink = _table.fadeDuration > 0f && _life <= _table.fadeDuration;
            bool visible = !blink || Mathf.PingPong(_life * 7f, 1f) > 0.45f;
            if (visible != _blinkState || blink)
            {
                SetVisible(visible);
            }

            PlayerController player = _ctx.Player;
            if (player == null || !player.IsAlive)
            {
                return;
            }

            Vector3 delta = player.transform.position - transform.position;
            delta.y = 0f;
            if (delta.sqrMagnitude <= _table.collectRadius * _table.collectRadius)
            {
                Collect(player);
            }
        }

        private void Collect(PlayerController player)
        {
            _active = false;
            if (player.Effects != null)
            {
                player.Effects.Grant(_type);
            }
            if (_ctx.Fx != null)
            {
                _ctx.Fx.PickupBurst(transform.position - Vector3.up * 0.4f);
            }
            if (_ctx.Audio != null)
            {
                SfxId sound = _type == PickupType.Shield
                    ? SfxId.PickupShield
                    : _type == PickupType.StunGrenade
                        ? SfxId.PickupGrenade
                        : SfxId.PickupBuffer;
                _ctx.Audio.Play(sound, 1f, 1f);
            }
            _spawner.ReturnPickup(this);
        }

        private void SetVisible(bool visible)
        {
            _blinkState = visible;
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] != null)
                    {
                        _renderers[i].enabled = visible;
                    }
                }
            }
            if (_light != null)
            {
                _light.enabled = visible;
            }
        }
    }
}
