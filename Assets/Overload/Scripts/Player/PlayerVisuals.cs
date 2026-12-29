using UnityEngine;

namespace Overload
{
    /// <summary>
    /// Drives the modelled player visuals from the existing gameplay state machine. The FBX
    /// (with the third-person wrench) lives under Player/Visual; first person swaps it for the
    /// PlayerFP viewmodel on its own overlay camera. Nothing here changes gameplay.
    /// </summary>
    public class PlayerVisuals : MonoBehaviour
    {
        private const float AttackLength = 9f / 30f;
        private const float DashLength = 5f / 30f;
        private const float ShockwaveLength = 18f / 30f;
        private const float HitLength = 8f / 30f;
        private const float DeathLength = 36f / 30f;
        private const float ViewFade = 0.1f;
        // The sprint clip is authored for a 20-frame cycle; a touch faster keeps pace with 6 m/s movement.
        private const float RunSpeed = 1.15f;

        private PlayerController _controller;
        private Transform _visual;
        private ArtAnimationDriver _thirdPerson;
        private TrailRenderer _trail;
        private Renderer[] _renderers;
        private bool _firstPerson;
        private PlayerViewmodel _viewmodel;
        private MaterialPropertyBlock _mpb;
        private float _flashTimer;
        private bool _flashing;

        private bool _wasAttacking;
        private int _wasCombo = -1;
        private bool _wasDashing;
        private bool _wasDead;
        private bool _wasChargeFull;
        private int _lastGrenades = -1;

        public void Setup(PlayerController controller, Transform visual, ArtAnimationDriver thirdPerson,
            TrailRenderer trail)
        {
            _controller = controller;
            _visual = visual;
            _thirdPerson = thirdPerson;
            _trail = trail;
            _renderers = visual != null ? visual.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            _firstPerson = false;
            _mpb = new MaterialPropertyBlock();
        }

        public void Flash()
        {
            _flashTimer = 0.09f;
            if (!_flashing)
            {
                _flashing = true;
                ApplyFlash(true);
            }
            if (_controller == null || !_controller.IsAlive)
            {
                return;
            }
            if (_firstPerson)
            {
                if (_viewmodel != null && _viewmodel.Driver != null)
                {
                    _viewmodel.Driver.PlayOneShot("fp_hit", 6f / 30f, 0.05f);
                }
            }
            else if (_thirdPerson != null)
            {
                _thirdPerson.SetSpeed(1f);
                _thirdPerson.PlayOneShot("hit", HitLength, 0.05f);
            }
        }

        private void Update()
        {
            if (_controller == null)
            {
                return;
            }
            float dt = Time.deltaTime;

            // First person takes over halfway through the camera blend so the body is not popped out early.
            ArenaCamera rig = _controller.CameraRig;
            bool fp = _controller.IsFirstPerson && (rig == null || rig.ViewBlend01 > 0.5f);
            SetFirstPerson(fp);

            bool alive = _controller.IsAlive;
            PlayerCombat combat = _controller.Combat;
            ChargeMeter charge = _controller.Charge;
            PlayerEffects effects = _controller.Effects;
            ArtAnimationDriver third = _thirdPerson;
            ArtAnimationDriver vm = _firstPerson && _viewmodel != null ? _viewmodel.Driver : null;
            ArtAnimationDriver active = _firstPerson ? vm : third;

            float attackSpeed = effects != null && effects.AttackSpeedMultiplier > 0.1f
                ? effects.AttackSpeedMultiplier
                : 1f;
            bool attacking = alive && combat != null && combat.IsAttacking;
            int combo = combat != null ? combat.ComboIndex : 0;
            bool dashing = alive && _controller.IsDashing;

            if (!alive)
            {
                if (!_wasDead)
                {
                    _wasDead = true;
                    _wasAttacking = false;
                    _wasCombo = -1;
                    _wasDashing = false;
                    if (third != null)
                    {
                        third.SetSpeed(1f);
                        third.PlayOneShot("death", DeathLength, 0.08f);
                    }
                    if (_viewmodel != null)
                    {
                        _viewmodel.SetVisible(false, false);
                    }
                }
                _lastGrenades = effects != null ? effects.Grenades : 0;
                _wasChargeFull = charge != null && charge.IsFull;
            }
            else
            {
                if (_wasDead)
                {
                    _wasDead = false;
                    if (third != null)
                    {
                        third.SetSpeed(1f);
                        third.Invalidate();
                    }
                    if (_firstPerson && _viewmodel != null)
                    {
                        _viewmodel.SetVisible(true, true);
                    }
                }

                if (active != null)
                {
                    if (dashing && !_wasDashing)
                    {
                        active.SetSpeed(1f);
                        active.PlayOneShot(_firstPerson ? "fp_dash" : "dash", DashLength, 0.05f);
                    }
                    if (attacking && (!_wasAttacking || combo != _wasCombo))
                    {
                        active.SetSpeed(attackSpeed);
                        active.PlayOneShot((_firstPerson ? "fp_attack" : "attack") + (combo + 1),
                            AttackLength / attackSpeed, 0.05f);
                    }
                }

                // Shockwave spends a full charge in one frame; normal drain is gradual.
                float chargeValue = charge != null ? charge.Current : 0f;
                bool chargeFull = charge != null && charge.IsFull;
                if (active != null && _wasChargeFull && !chargeFull && chargeValue <= 1f)
                {
                    active.SetSpeed(1f);
                    active.PlayOneShot(_firstPerson ? "fp_shockwave" : "shockwave", ShockwaveLength, 0.05f);
                }
                _wasChargeFull = chargeFull;

                int grenades = effects != null ? effects.Grenades : 0;
                if (_firstPerson && vm != null && _lastGrenades >= 0 && grenades == _lastGrenades - 1)
                {
                    vm.SetSpeed(1f);
                    vm.PlayOneShot("fp_throw", 10f / 30f, 0.05f);
                }
                _lastGrenades = grenades;

                _wasAttacking = attacking;
                _wasCombo = attacking ? combo : -1;
                _wasDashing = dashing;

                // Locomotion fills the gaps between one-shot clips.
                if (third != null)
                {
                    bool thirdAttack = attacking && !_firstPerson;
                    float thirdSpeed = 1f;
                    if (thirdAttack)
                    {
                        thirdSpeed = attackSpeed;
                    }
                    else if (!third.OneShotActive && _controller.Speed01 > 0.3f)
                    {
                        thirdSpeed = RunSpeed;
                    }
                    third.SetSpeed(thirdSpeed);
                }
                if (active != null && !active.OneShotActive)
                {
                    bool running = _controller.Speed01 > 0.3f;
                    if (_firstPerson)
                    {
                        active.SetSpeed(1f);
                        active.PlayLoop(running ? "fp_run" : "fp_idle", ViewFade);
                    }
                    else
                    {
                        active.PlayLoop(running ? "run" : "idle", ViewFade);
                    }
                }
            }

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f && _flashing)
                {
                    _flashing = false;
                    ApplyFlash(false);
                }
            }
        }

        public void SetFirstPerson(bool on)
        {
            if (_firstPerson == on)
            {
                return;
            }
            _firstPerson = on;
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] != null)
                    {
                        _renderers[i].enabled = !on;
                    }
                }
            }
            if (on)
            {
                _viewmodel = PlayerViewmodel.Ensure(Camera.main);
                if (_viewmodel != null)
                {
                    _viewmodel.SetVisible(_controller != null && _controller.IsAlive, true);
                }
            }
            else
            {
                if (_viewmodel != null)
                {
                    _viewmodel.SetVisible(false, false);
                }
                if (_thirdPerson != null)
                {
                    _thirdPerson.SetSpeed(1f);
                    _thirdPerson.Invalidate();
                }
            }
            if (_trail != null)
            {
                // The dash trail starts at chest height and would cut across the first-person view.
                _trail.enabled = !on;
            }
        }

        private void ApplyFlash(bool on)
        {
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] == null)
                    {
                        continue;
                    }
                    if (on)
                    {
                        _mpb.SetColor("_BaseColor", Color.white);
                        _mpb.SetColor("_EmissionColor", new Color(1.6f, 1.6f, 1.6f, 1f));
                        _renderers[i].SetPropertyBlock(_mpb);
                    }
                    else
                    {
                        _renderers[i].SetPropertyBlock(null);
                    }
                }
            }
            if (_viewmodel != null)
            {
                _viewmodel.ApplyFlash(on);
            }
        }

        /// <summary>
        /// Hides the first-person viewmodel (arm + wrench). Call when returning to main menu
        /// or switching back to third-person view.
        /// </summary>
        public void HideViewmodel()
        {
            // Reset the cached mode so the next first-person entry runs SetFirstPerson(true) again
            // (hides the third-person body and re-shows the viewmodel). Without this, restarting a
            // run from the title while first person is saved leaves the body around the camera and
            // the arm/wrench hidden.
            _firstPerson = false;
            if (_viewmodel != null)
            {
                _viewmodel.SetVisible(false, false);
            }
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] != null)
                    {
                        _renderers[i].enabled = true;
                    }
                }
            }
            if (_trail != null)
            {
                _trail.enabled = true;
            }
        }
    }
}
