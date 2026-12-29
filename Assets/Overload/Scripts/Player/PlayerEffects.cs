using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Overload
{
    /// <summary>
    /// Holds the timed pickup effects on the player: shield value, stun grenades and the buffer timer.
    /// </summary>
    public class PlayerEffects : MonoBehaviour
    {
        public const float ShieldMax = 40f;
        public const int MaxGrenades = 2;
        public const float BufferMultiplier = 1.3f;

        public float Shield { get; private set; }
        public int Grenades { get; private set; }
        public bool BufferActive => _bufferUntil > Time.time;
        public float BufferDuration => PickupContent.Get(PickupType.Buffer).duration;
        public float BufferRemaining => Mathf.Max(0f, _bufferUntil - Time.time);

        public float ShieldFraction => Mathf.Clamp01(Shield / ShieldMax);
        public float ShieldRemaining => Shield > 0f ? Mathf.Max(0f, _shieldUntil - Time.time) : 0f;
        public float BufferFraction => BufferActive ? Mathf.Clamp01(BufferRemaining / BufferDuration) : 0f;
        public float SpeedMultiplier => BufferActive ? BufferMultiplier : 1f;
        public float AttackSpeedMultiplier => BufferActive ? BufferMultiplier : 1f;
        public bool IsAimingGrenade => _aimingGrenade;
        public bool GrenadePreviewVisible => _grenadePreview != null && _grenadePreview.Visible;
        public Vector3 AimedGrenadeTarget => _aimedGrenadeTarget;

        public event Action Changed;

        private GameContext _ctx;
        private PlayerController _player;
        private FxManager _fx;
        private AudioManager _audio;
        private GameFeel _feel;
        private ArenaCamera _rig;
        private float _shieldUntil;
        private float _bufferUntil;
        private bool _wasBufferActive;
        private float _lastShield;
        private int _lastGrenades = -1;
        private bool _lastBufferActive;
        private float _lastBufferBucket = -1f;

        private GameObject _bubbleObject;
        private Transform _bubble;
        private MeshRenderer _bubbleRenderer;
        private MaterialPropertyBlock _mpb;
        private MeshRenderer _bufferAuraRenderer;
        private Light _bufferLight;
        private GrenadePreview _grenadePreview;
        private bool _aimingGrenade;
        private Vector3 _aimedGrenadeTarget;

        public void Initialize(GameContext ctx, PlayerController player)
        {
            _ctx = ctx;
            _player = player;
            _fx = ctx.Fx;
            _audio = ctx.Audio;
            _feel = ctx.Feel;
            _rig = ctx.CameraRig;
            BuildBubble();
            if (_grenadePreview == null)
            {
                _grenadePreview = gameObject.AddComponent<GrenadePreview>();
                _grenadePreview.Initialize(ctx.Materials.Additive);
            }
        }

        private void BuildBubble()
        {
            var go = new GameObject("Shield Bubble");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            _bubbleObject = go;
            _bubble = go.transform;

            var mesh = PrimitiveFactory.Sphere(go.transform, "Bubble", Vector3.zero, 1.55f,
                _ctx.Materials.ShieldBubble);
            var renderer = mesh.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _bubbleRenderer = renderer;
            _bubbleRenderer.enabled = false;
            _mpb = new MaterialPropertyBlock();

            // A second, slightly larger shell gives the bubble a rim-like presence without custom shaders.
            var shell = PrimitiveFactory.Sphere(go.transform, "Bubble Rim", Vector3.zero, 1.68f,
                _ctx.Materials.ShieldBubble);
            var shellRenderer = shell.GetComponent<MeshRenderer>();
            shellRenderer.shadowCastingMode = ShadowCastingMode.Off;
            shellRenderer.receiveShadows = false;
            shellRenderer.enabled = false;
            _bubbleShell = shellRenderer;

            // Buffer: a soft purple shell, light and two racing halo rings while the boost lasts.
            var aura = PrimitiveFactory.Sphere(go.transform, "Buffer Aura", Vector3.zero, 1.42f,
                _ctx.Materials.BufferAura);
            _bufferAuraRenderer = aura.GetComponent<MeshRenderer>();
            _bufferAuraRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _bufferAuraRenderer.receiveShadows = false;
            _bufferAuraRenderer.enabled = false;
            _bufferMpb = new MaterialPropertyBlock();
            _bufferMpb.SetColor("_BaseColor", new Color(0.72f, 0.35f, 1f, 0.10f));
            _bufferAuraRenderer.SetPropertyBlock(_bufferMpb);

            _bufferRings = new Transform[2];
            for (int i = 0; i < _bufferRings.Length; i++)
            {
                var ringHost = new GameObject("Buffer Halo " + i);
                ringHost.transform.SetParent(transform, false);
                ringHost.transform.localPosition = new Vector3(0f, 0.95f, 0f);
                var line = PrimitiveFactory.Line(ringHost, _ctx.Materials.Additive, 0.05f, true);
                line.useWorldSpace = false;
                PrimitiveFactory.SetCircle(line, Vector3.zero, i == 0 ? 0.86f : 0.66f, 28);
                Color halo = GameColors.Alpha(GameColors.BufferPurple, i == 0 ? 0.7f : 0.55f);
                line.startColor = halo;
                line.endColor = halo;
                line.enabled = false;
                _bufferRings[i] = ringHost.transform;
            }

            var lightObject = new GameObject("Buffer Light");
            lightObject.transform.SetParent(go.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            _bufferLight = lightObject.AddComponent<Light>();
            _bufferLight.type = LightType.Point;
            _bufferLight.color = GameColors.BufferPurple;
            _bufferLight.range = 4.2f;
            _bufferLight.intensity = 1.1f;
            _bufferLight.shadows = LightShadows.None;
            _bufferLight.enabled = false;
        }

        private MaterialPropertyBlock _bufferMpb;

        private MeshRenderer _bubbleShell;
        private Transform[] _bufferRings;

        public void ResetEffects()
        {
            CancelGrenadePreview();
            Shield = 0f;
            _shieldUntil = 0f;
            Grenades = 0;
            _bufferUntil = 0f;
            _wasBufferActive = false;
            _lastShield = 0f;
            _lastGrenades = -1;
            _lastBufferActive = false;
            _lastBufferBucket = -1f;
            UpdateBubble();
            UpdateBufferVisual();
            Changed?.Invoke();
        }

        // ------------------------------------------------------------------ grants
        public void Grant(PickupType type)
        {
            switch (type)
            {
                case PickupType.Shield:
                    AddShield(ShieldMax);
                    break;
                case PickupType.StunGrenade:
                    Grenades = Mathf.Min(MaxGrenades, Grenades + 1);
                    break;
                case PickupType.Buffer:
                    _bufferUntil = Time.time + BufferDuration;
                    _wasBufferActive = true;
                    break;
            }
            NotifyIfChanged();
        }

        public void AddShield(float value)
        {
            Shield = Mathf.Min(ShieldMax, value);
            _shieldUntil = Time.time + PickupContent.Get(PickupType.Shield).duration;
            UpdateBubble();
            NotifyIfChanged();
        }

        public void AddGrenade()
        {
            Grenades = Mathf.Min(MaxGrenades, Grenades + 1);
            NotifyIfChanged();
        }

        public void ActivateBuffer()
        {
            _bufferUntil = Time.time + BufferDuration;
            _wasBufferActive = true;
            UpdateBubble();
            NotifyIfChanged();
        }

        /// <summary>Returns how much damage the shield absorbed. Shield takes damage before HP.</summary>
        public float AbsorbDamage(float amount)
        {
            if (Shield <= 0f || amount <= 0f)
            {
                return 0f;
            }

            float absorbed = Mathf.Min(Shield, amount);
            Shield -= absorbed;
            if (Shield <= 0.001f)
            {
                Shield = 0f;
                BreakShield();
            }
            UpdateBubble();
            NotifyIfChanged();
            return absorbed;
        }

        private void BreakShield()
        {
            if (_audio != null)
            {
                _audio.Play(SfxId.ShieldCrack, 1f, 1f);
            }
            if (_fx != null)
            {
                _fx.Shockwave(transform.position, 1.7f, GameColors.ShieldBlue);
            }
            if (_feel != null)
            {
                _feel.Shake(0.14f);
                _feel.FlashScreen(GameColors.ShieldBlue, 0.2f);
            }
        }

        public void DebugGrantAll()
        {
            Grant(PickupType.Shield);
            Grant(PickupType.StunGrenade);
            Grant(PickupType.StunGrenade);
            Grant(PickupType.Buffer);
        }

        // ------------------------------------------------------------------ update
        private void Update()
        {
            if (_player == null || _ctx == null)
            {
                return;
            }

            GameManager game = _ctx.Game;
            if (game == null || game.State != GameState.Playing || Time.timeScale <= 0f)
            {
                // Paused or frozen by an on-screen tip: ignore input so dismissal keys never throw.
                CancelGrenadePreview();
                UpdateBubble();
                UpdateBufferVisual();
                return;
            }

            float now = Time.time;

            if (Shield > 0f && now >= _shieldUntil)
            {
                Shield = 0f;
                NotifyIfChanged();
            }

            bool bufferNow = _bufferUntil > now;
            if (_wasBufferActive && !bufferNow)
            {
                _wasBufferActive = false;
                if (_audio != null)
                {
                    _audio.Play(SfxId.BufferEnd, 0.8f, 1f);
                }
                NotifyIfChanged();
            }

            UpdateGrenadeInput();

            UpdateBubble();
            UpdateBufferVisual();
            NotifyIfChanged();
        }

        // ------------------------------------------------------------------ stun grenade
        private void UpdateGrenadeInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                CancelGrenadePreview();
                return;
            }

            bool pressed = keyboard.gKey.wasPressedThisFrame;
            bool held = keyboard.gKey.isPressed;
            bool released = keyboard.gKey.wasReleasedThisFrame;

            if (pressed && Grenades > 0 && !_player.IsDashing)
            {
                if (_player.IsFirstPerson)
                {
                    BeginGrenadeAim();
                    if (released)
                    {
                        // Press and release landed in the same frame: still throw where shown.
                        ReleaseGrenadeAim();
                    }
                }
                else
                {
                    TryThrowGrenade();
                }
                return;
            }

            if (!_aimingGrenade)
            {
                return;
            }

            if (Grenades <= 0 || !_player.IsFirstPerson || _player.IsDashing)
            {
                CancelGrenadePreview();
                return;
            }

            if (held)
            {
                _aimedGrenadeTarget = ComputeGrenadeTarget();
                if (_grenadePreview != null)
                {
                    _grenadePreview.Show(ComputeGrenadeStart(), _aimedGrenadeTarget);
                }
                return;
            }

            if (released)
            {
                ReleaseGrenadeAim();
                return;
            }

            CancelGrenadePreview();
        }

        private void BeginGrenadeAim()
        {
            _aimingGrenade = true;
            _aimedGrenadeTarget = ComputeGrenadeTarget();
            if (_grenadePreview != null)
            {
                _grenadePreview.Show(ComputeGrenadeStart(), _aimedGrenadeTarget);
            }
        }

        private void ReleaseGrenadeAim()
        {
            Vector3 target = _aimedGrenadeTarget;
            CancelGrenadePreview();
            ThrowGrenade(target);
        }

        private void CancelGrenadePreview()
        {
            _aimingGrenade = false;
            if (_grenadePreview != null)
            {
                _grenadePreview.Hide();
            }
        }

        private Vector3 ComputeGrenadeStart()
        {
            return transform.position + Vector3.up * 1.2f + transform.forward * 0.45f;
        }

        private Vector3 ComputeGrenadeTarget()
        {
            Vector3 target = _rig != null
                ? _rig.AimPointFromCursor(GameConfig.GrenadeRange)
                : _player.AimPoint;
            Vector3 origin = transform.position;
            Vector3 delta = target - origin;
            delta.y = 0f;
            if (delta.magnitude > GameConfig.GrenadeRange)
            {
                delta = delta.normalized * GameConfig.GrenadeRange;
            }
            return origin + delta;
        }

        public bool TryThrowGrenade()
        {
            return ThrowGrenade(ComputeGrenadeTarget());
        }

        private bool ThrowGrenade(Vector3 target)
        {
            if (Grenades <= 0 || _ctx == null || _ctx.Game == null || _ctx.Game.State != GameState.Playing)
            {
                return false;
            }

            Vector3 start = ComputeGrenadeStart();
            StunGrenade.Throw(start, target, _ctx, _player);
            Grenades = Mathf.Max(0, Grenades - 1);
            if (_audio != null)
            {
                _audio.Play(SfxId.GrenadeThrow, 0.9f, 1f);
            }
            NotifyIfChanged();
            return true;
        }

        private void UpdateBubble()
        {
            if (_bubbleRenderer == null)
            {
                return;
            }

            bool visible = Shield > 0f && _rig != null && !_rig.IsFirstPerson && gameObject.activeInHierarchy;
            if (_bubbleRenderer.enabled != visible)
            {
                _bubbleRenderer.enabled = visible;
                if (_bubbleShell != null)
                {
                    _bubbleShell.enabled = visible;
                }
            }
            if (!visible)
            {
                return;
            }

            float fraction = ShieldFraction;
            float crack = 1f - fraction;
            float pulse = 0.9f + Mathf.Sin(Time.time * (4f + crack * 16f)) * (0.05f + crack * 0.12f);
            _bubble.localScale = Vector3.one * (0.86f + fraction * 0.14f) * pulse;

            Color c = Color.Lerp(GameColors.Red, GameColors.ShieldBlue, Mathf.Clamp01(fraction * 1.5f));
            float alpha = 0.09f + fraction * 0.12f;
            _mpb.SetColor("_BaseColor", new Color(c.r, c.g, c.b, alpha));
            _bubbleRenderer.SetPropertyBlock(_mpb);

            if (_bubbleShell != null)
            {
                // The rim reddens as the shield weakens so incoming chip damage reads as cracking.
                Color rim = Color.Lerp(GameColors.Red, GameColors.ShieldBlue, Mathf.Clamp01(fraction * 1.35f));
                _mpb.SetColor("_BaseColor", new Color(rim.r, rim.g, rim.b, 0.04f + crack * 0.13f));
                _bubbleShell.SetPropertyBlock(_mpb);
            }
        }

        private void UpdateBufferVisual()
        {
            if (_bufferAuraRenderer == null)
            {
                return;
            }
            bool buffer = BufferActive;
            bool showAura = buffer && !_player.IsFirstPerson && gameObject.activeInHierarchy;
            if (_bufferAuraRenderer.enabled != showAura)
            {
                _bufferAuraRenderer.enabled = showAura;
            }
            if (_bufferLight != null && _bufferLight.enabled != buffer)
            {
                _bufferLight.enabled = buffer;
            }
            if (_bufferRings != null)
            {
                for (int i = 0; i < _bufferRings.Length; i++)
                {
                    if (_bufferRings[i] == null)
                    {
                        continue;
                    }
                    LineRenderer line = _bufferRings[i].GetComponent<LineRenderer>();
                    if (line != null && line.enabled != showAura)
                    {
                        line.enabled = showAura;
                    }
                }
            }
            if (buffer)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 9f) * 0.05f;
                _bufferAuraRenderer.transform.localScale = Vector3.one * pulse;
                if (_bufferLight != null)
                {
                    _bufferLight.intensity = 0.9f + Mathf.Sin(Time.time * 9f) * 0.25f;
                }
                if (_bufferRings != null)
                {
                    for (int i = 0; i < _bufferRings.Length; i++)
                    {
                        Transform ring = _bufferRings[i];
                        if (ring == null)
                        {
                            continue;
                        }
                        float dir = i == 0 ? 1f : -1f;
                        ring.localRotation = Quaternion.Euler(i == 0 ? 18f : -22f, Time.time * 320f * dir, 0f);
                    }
                }
            }
        }

        private void NotifyIfChanged()
        {
            bool bufferNow = BufferActive;
            float bufferBucket = bufferNow ? Mathf.Ceil(BufferRemaining * 10f) : 0f;
            bool changed = !Mathf.Approximately(Shield, _lastShield) || Grenades != _lastGrenades ||
                           bufferNow != _lastBufferActive || !Mathf.Approximately(bufferBucket, _lastBufferBucket);
            if (!changed)
            {
                return;
            }

            _lastShield = Shield;
            _lastGrenades = Grenades;
            _lastBufferActive = bufferNow;
            _lastBufferBucket = bufferBucket;
            Changed?.Invoke();
        }
    }
}
