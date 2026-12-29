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
        private LineRenderer _beam;
        private LineRenderer _ring;
        private Material _beamMaterial;
        private Material _ringMaterial;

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
                    // Friendly shield emblem: larger plus-shaped badge rotated 45° with four corner chevrons,
                    // reading as a protective symbol rather than a threat marker.
                    PrimitiveFactory.Box(root, "Shield Cross H", Vector3.zero, new Vector3(0.68f, 0.11f, 0.11f),
                        mats.PickupShieldGlow, false).transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    PrimitiveFactory.Box(root, "Shield Cross V", Vector3.zero, new Vector3(0.11f, 0.68f, 0.11f),
                        mats.PickupShieldGlow, false).transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    PrimitiveFactory.Cylinder(root, "Shield Core", Vector3.zero, 0.24f, 0.14f,
                        mats.PickupWhiteGlow, false, Quaternion.Euler(90f, 0f, 0f));
                    
                    // Four corner chevrons pointing outward for a defensive shield look.
                    for (int i = 0; i < 4; i++)
                    {
                        float angle = i * 90f + 45f;
                        var chevron = PrimitiveFactory.Box(root, "Chevron", new Vector3(0.36f, 0f, 0f),
                            new Vector3(0.18f, 0.09f, 0.09f), mats.PickupShieldGlow, false);
                        chevron.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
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
                    var canisterRingHost = new GameObject("Canister Ring");
                    canisterRingHost.transform.SetParent(root, false);
                    canisterRingHost.transform.localRotation = Quaternion.Euler(12f, 0f, 8f);
                    var canisterRing = PrimitiveFactory.Line(canisterRingHost, mats.Additive, 0.06f, true);
                    canisterRing.useWorldSpace = false;
                    PrimitiveFactory.SetCircle(canisterRing, Vector3.zero, 0.52f, 32);
                    canisterRing.startColor = GameColors.Alpha(GameColors.StunYellow, 0.9f);
                    canisterRing.endColor = GameColors.Alpha(GameColors.StunYellow, 0.9f);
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

            // Create per-instance additive materials for beam and ring with lower HDR alpha.
            _beamMaterial = new Material(mats.Additive);
            _beamMaterial.name = "Pickup Beam " + _type;
            _ringMaterial = new Material(mats.Additive);
            _ringMaterial.name = "Pickup Ring " + _type;
            
            // Three thin equal-brightness beams instead of gradient column.
            var beamHost = new GameObject("Pickup Beam");
            beamHost.transform.SetParent(root, false);
            _beam = PrimitiveFactory.Line(beamHost, _beamMaterial, 0.035f);
            _beam.useWorldSpace = false;
            _beam.positionCount = 2;
            _beam.SetPosition(0, new Vector3(0f, -1.1f, 0f));
            _beam.SetPosition(1, new Vector3(0f, 1.15f, 0f));
            Color beamColor = GameColors.Alpha(definition.color, 0.4f);
            _beam.startColor = beamColor;
            _beam.endColor = beamColor;

            // Landing ring with same thin width and lower alpha.
            var ringHost = new GameObject("Pickup Ring");
            ringHost.transform.SetParent(root, false);
            ringHost.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _ring = PrimitiveFactory.Line(ringHost, _ringMaterial, 0.035f, true);
            _ring.useWorldSpace = false;
            PrimitiveFactory.SetCircle(_ring, new Vector3(0f, -1.05f, 0f), 0.65f, 32);
            _ring.startColor = beamColor;
            _ring.endColor = beamColor;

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
            if (_beamMaterial != null)
            {
                Object.Destroy(_beamMaterial);
                _beamMaterial = null;
            }
            if (_ringMaterial != null)
            {
                Object.Destroy(_ringMaterial);
                _ringMaterial = null;
            }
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
            float distanceSq = delta.sqrMagnitude;
            
            if (distanceSq <= _table.collectRadius * _table.collectRadius)
            {
                Collect(player);
                return;
            }

            // Fade beam/ring/glow/light as player approaches ~4m (fully hidden near, visible beyond).
            float distance = Mathf.Sqrt(distanceSq);
            float fadeStart = 4f;
            float fadeEnd = 1.5f;
            float fadeFactor = Mathf.Clamp01((distance - fadeEnd) / (fadeStart - fadeEnd));
            
            if (_beam != null && visible)
            {
                Color beamColor = _definition != null 
                    ? GameColors.Alpha(_definition.color, 0.4f * fadeFactor)
                    : Color.clear;
                _beam.startColor = beamColor;
                _beam.endColor = beamColor;
            }
            
            if (_ring != null && visible)
            {
                Color ringColor = _definition != null 
                    ? GameColors.Alpha(_definition.color, 0.4f * fadeFactor)
                    : Color.clear;
                _ring.startColor = ringColor;
                _ring.endColor = ringColor;
            }
            
            if (_light != null)
            {
                _light.intensity = 1.05f * fadeFactor;
            }
        }

        private void Collect(PlayerController player)
        {
            _active = false;
            if (player.Effects != null)
            {
                player.Effects.Grant(_type);
            }
            if (_ctx.UI != null)
            {
                _ctx.UI.NotifyPickupCollected(_type);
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
