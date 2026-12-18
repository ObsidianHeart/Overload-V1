using UnityEngine;
using UnityEngine.InputSystem;

namespace Overload
{
    public class PlayerController : MonoBehaviour
    {
        public PlayerVisuals Visuals { get; private set; }
        public TrailRenderer Trail { get; private set; }
        public LineRenderer AimLine { get; private set; }
        public PlayerHealth Health { get; private set; }
        public ChargeMeter Charge { get; private set; }
        public PlayerCombat Combat { get; private set; }
        public PlayerEffects Effects { get; private set; }
        public ArenaCamera CameraRig => _cameraRig;
        public bool IsFirstPerson => _cameraRig != null && _cameraRig.IsFirstPerson;
        public Vector3 AimPoint { get; private set; }
        public float Speed01 { get; private set; }
        public bool IsDashing { get; private set; }
        public bool IsAlive => Health != null && Health.IsAlive;
        public bool AutoPlay;

        private GameContext _ctx;
        private GameManager _game;
        private Arena _arena;
        private ArenaCamera _cameraRig;
        private FxManager _fx;
        private AudioManager _audio;
        private GameFeel _feel;
        private CharacterController _cc;
        private Transform _aimMarker;
        private Vector3 _dashDirection;
        private float _dashTime;
        private float _dashCooldown;
        private float _verticalVelocity;
        private Plane _groundPlane = new Plane(Vector3.up, Vector3.zero);
        private float _autoTimer;
        private float _autoDashTimer;
        private bool _wasMoving;

        public void SetupVisuals(PlayerVisuals visuals, TrailRenderer trail, LineRenderer aimLine)
        {
            Visuals = visuals;
            Trail = trail;
            AimLine = aimLine;
            AimLine.useWorldSpace = false;
            _aimMarker = aimLine.transform;
            _aimMarker.gameObject.SetActive(false);
        }

        public void Initialize(GameContext ctx)
        {
            _ctx = ctx;
            _game = ctx.Game;
            _arena = ctx.Arena;
            _cameraRig = ctx.CameraRig;
            _fx = ctx.Fx;
            _audio = ctx.Audio;
            _feel = ctx.Feel;
            _cc = GetComponent<CharacterController>();
            Health = GetComponent<PlayerHealth>();
            Charge = GetComponent<ChargeMeter>();
            Combat = GetComponent<PlayerCombat>();
            Effects = GetComponent<PlayerEffects>();
            if (Effects != null)
            {
                Effects.Initialize(ctx, this);
            }
            Health.Setup(this, _feel, _audio, _game, Visuals);
            Combat.Initialize(ctx, this);
            if (_cameraRig != null)
            {
                _cameraRig.ViewChanged += OnViewChanged;
            }
            AimPoint = transform.position + transform.forward * 5f;
        }

        private void OnDestroy()
        {
            if (_cameraRig != null)
            {
                _cameraRig.ViewChanged -= OnViewChanged;
            }
        }

        private void OnViewChanged(ViewMode mode)
        {
            if (_cameraRig == null)
            {
                return;
            }
            if (mode == ViewMode.FirstPerson)
            {
                // Snap the robot to the camera yaw so melee and the aim arc point where the player looks.
                transform.rotation = Quaternion.Euler(0f, _cameraRig.Yaw, 0f);
                if (_aimMarker != null)
                {
                    _aimMarker.gameObject.SetActive(false);
                }
            }
            else
            {
                if (_aimMarker != null)
                {
                    _aimMarker.gameObject.SetActive(true);
                }
                AimPoint = transform.position + transform.forward * 5f;
            }
            if (_audio != null)
            {
                _audio.Play(SfxId.ViewSwitch, 0.6f, mode == ViewMode.FirstPerson ? 1.15f : 0.9f);
            }
        }

        public void ResetForRun()
        {
            gameObject.SetActive(true);
            _cc.enabled = false;
            transform.position = new Vector3(0f, 0.12f, 0f);
            transform.rotation = Quaternion.identity;
            _cc.enabled = true;
            _verticalVelocity = 0f;
            _dashTime = 0f;
            _dashCooldown = 0f;
            IsDashing = false;
            Speed01 = 0f;
            Health.ResetHealth();
            Charge.Reset();
            Combat.ResetCombat();
            if (Effects != null)
            {
                Effects.ResetEffects();
            }
            if (Trail != null)
            {
                Trail.Clear();
                Trail.emitting = false;
            }
            if (_aimMarker != null)
            {
                _aimMarker.gameObject.SetActive(!IsFirstPerson);
            }
            if (IsFirstPerson && _cameraRig != null)
            {
                transform.rotation = Quaternion.Euler(0f, _cameraRig.Yaw, 0f);
            }
            AimPoint = transform.position + transform.forward * 5f;
            if (_cameraRig != null)
            {
                _cameraRig.ApplyCursor(_game != null && _game.State == GameState.Playing);
            }
        }

        public void SetTitleState()
        {
            gameObject.SetActive(false);
            if (_aimMarker != null)
            {
                _aimMarker.gameObject.SetActive(false);
            }
            IsDashing = false;
            if (Trail != null)
            {
                Trail.emitting = false;
            }
        }

        public void Heal(float amount)
        {
            Health?.Heal(amount);
        }

        private void Update()
        {
            if (_game == null || _game.State != GameState.Playing)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (keyboard != null && keyboard.vKey.wasPressedThisFrame)
            {
                _cameraRig.ToggleView();
            }

            if (IsFirstPerson && mouse != null)
            {
                _cameraRig.AddLook(mouse.delta.ReadValue());
            }

            ReadAim();
            Vector3 input = ReadMovement();
            bool moving = input.sqrMagnitude > 0.01f;

            if (AutoPlay)
            {
                Vector3 autoInput = AutoMovement(dt, out moving);
                if (!IsFirstPerson)
                {
                    input = autoInput;
                }
                else
                {
                    // Keep auto-play movement look-relative when the first-person test runs.
                    Vector3 forward = _cameraRig.FlatForward;
                    Vector3 right = Vector3.Cross(Vector3.up, forward);
                    float pickX = Vector3.Dot(transform.forward, right) >= 0f ? -1f : 1f;
                    input = forward + right * (pickX * 0.25f);
                    if (input.sqrMagnitude > 1f)
                    {
                        input.Normalize();
                    }
                }
                EnemyBase autoTarget = NearestEnemy();
                if (autoTarget != null)
                {
                    Vector3 toTarget = autoTarget.transform.position - transform.position;
                    toTarget.y = 0f;
                    if (IsFirstPerson && toTarget.sqrMagnitude > 0.01f && !_cameraRig.IsSwitching)
                    {
                        // Auto-play turns toward the target using the same look path as the mouse.
                        float wantedYaw = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
                        float deltaYaw = Mathf.DeltaAngle(_cameraRig.Yaw, wantedYaw);
                        _cameraRig.AddLook(new Vector2(Mathf.Clamp(deltaYaw / (0.12f * _cameraRig.Sensitivity), -40f, 40f),
                            0f));
                    }
                    AimPoint = IsFirstPerson
                        ? transform.position + _cameraRig.FlatForward * 6f
                        : autoTarget.transform.position + Vector3.up * 0.9f;
                    _autoDashTimer += dt;
                    if (_autoDashTimer > 2.2f && _dashCooldown <= 0f && !IsDashing && !Combat.IsAttacking &&
                        NearestEnemyDistance() > 4.5f)
                    {
                        _autoDashTimer = 0f;
                        StartDash(input);
                    }
                }
            }

            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame && _dashCooldown <= 0f && !IsDashing &&
                !Combat.IsAttacking)
            {
                StartDash(input);
            }

            if (AutoPlay)
            {
                if (Charge.IsFull && Combat.CanShockwave())
                {
                    Combat.TryShockwave();
                }
                else if (Combat.CanAttack() && NearestEnemyDistance() < 3.2f)
                {
                    Combat.TryAttack();
                }
            }
            else if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    Combat.TryAttack();
                }
                if (mouse.rightButton.wasPressedThisFrame)
                {
                    Combat.TryShockwave();
                }
            }

            _dashCooldown = Mathf.Max(0f, _dashCooldown - dt);

            if (IsDashing)
            {
                _dashTime -= dt;
                _cc.Move(_dashDirection * (GameConfig.DashDistance / GameConfig.DashDuration) * dt);
                if (_dashTime <= 0f)
                {
                    EndDash();
                }
            }
            else
            {
                float speedScale = Effects != null ? Effects.SpeedMultiplier : 1f;
                Vector3 move = input * (GameConfig.PlayerSpeed * speedScale);
                if (_cc.isGrounded)
                {
                    _verticalVelocity = -2f;
                }
                else
                {
                    _verticalVelocity -= 20f * dt;
                }
                _cc.Move((move + Vector3.up * _verticalVelocity) * dt);
                FaceAim(dt);
            }

            if (transform.position.y < -1f)
            {
                // Safety net: never let a bad frame drop the player out of the arena.
                _cc.enabled = false;
                transform.position = new Vector3(transform.position.x, 0.12f, transform.position.z);
                _cc.enabled = true;
                _verticalVelocity = 0f;
            }

            Vector3 clamped = _arena.ClampToBounds(transform.position, GameConfig.PlayerRadius);
            if ((clamped - transform.position).sqrMagnitude > 0.0001f)
            {
                _cc.enabled = false;
                transform.position = clamped;
                _cc.enabled = true;
            }

            Speed01 = Mathf.MoveTowards(Speed01, moving ? 1f : 0f, dt * 9f);
            Charge.Tick(dt, moving, IsDashing, Combat.IsAttacking);
            Combat.Tick(dt);

            if (_aimMarker != null)
            {
                bool showMarker = !IsFirstPerson;
                if (_aimMarker.gameObject.activeSelf != showMarker)
                {
                    _aimMarker.gameObject.SetActive(showMarker);
                }
                if (showMarker)
                {
                    _aimMarker.position = AimPoint + Vector3.up * 0.04f;
                    float pulse = 1f + Mathf.Sin(Time.time * 5f) * 0.08f;
                    _aimMarker.localScale = Vector3.one * pulse;
                }
            }

            _wasMoving = moving;
        }

        private Vector3 ReadMovement()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return Vector3.zero;
            }

            float x = 0f;
            float z = 0f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) z += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) z -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) x += 1f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) x -= 1f;
            Vector3 raw = new Vector3(x, 0f, z);
            if (raw.sqrMagnitude > 1f)
            {
                raw.Normalize();
            }

            if (!IsFirstPerson)
            {
                // Third person: WASD relative to the fixed screen-facing camera.
                return raw;
            }

            // First person: WASD relative to where the player is looking.
            Vector3 forward = _cameraRig.FlatForward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 input = forward * raw.z + right * raw.x;
            return input.sqrMagnitude > 1f ? input.normalized : input;
        }

        private void ReadAim()
        {
            if (_cameraRig == null)
            {
                return;
            }

            if (IsFirstPerson)
            {
                AimPoint = transform.position + _cameraRig.FlatForward * 8f + Vector3.up * 0.9f;
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null || _ctx.MainCamera == null)
            {
                return;
            }

            Ray ray = _ctx.MainCamera.ScreenPointToRay(mouse.position.ReadValue());
            if (_groundPlane.Raycast(ray, out float enter))
            {
                AimPoint = ray.GetPoint(enter);
            }
        }

        private void FaceAim(float dt)
        {
            if (IsFirstPerson)
            {
                Quaternion targetYaw = Quaternion.Euler(0f, _cameraRig.Yaw, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetYaw, dt * 24f);
                return;
            }

            Vector3 dir = AimPoint - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.04f)
            {
                return;
            }
            Quaternion target = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, dt * 18f);
        }

        private void StartDash(Vector3 input)
        {
            _dashDirection = input.sqrMagnitude > 0.01f ? input.normalized : transform.forward;
            _dashDirection.y = 0f;
            IsDashing = true;
            _dashTime = GameConfig.DashDuration;
            _dashCooldown = GameConfig.DashCooldown;
            Health.SetDashInvulnerable(true);
            Charge.Add(GameConfig.ChargePerDash);
            if (Trail != null)
            {
                Trail.Clear();
                Trail.emitting = true;
            }
            _fx.DashBurst(transform.position, -_dashDirection);
            _audio.Play(SfxId.Dash, 1f, 0.9f + Random.value * 0.12f);
            // First person widens the field of view by 10 degrees for the dash.
            _cameraRig.FovKick(IsFirstPerson ? 10f : 7f);
            _feel.Shake(0.08f);
        }

        private void EndDash()
        {
            IsDashing = false;
            Health.SetDashInvulnerable(false);
            if (Trail != null)
            {
                Trail.emitting = false;
            }
            _fx.DashBurst(transform.position, -_dashDirection);
        }

        private Vector3 AutoMovement(float dt, out bool moving)
        {
            _autoTimer += dt;
            EnemyBase nearest = NearestEnemy();
            Vector3 input;
            if (nearest == null)
            {
                float a = _autoTimer * 0.9f;
                input = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            }
            else
            {
                Vector3 to = nearest.transform.position - transform.position;
                to.y = 0f;
                float distance = to.magnitude;
                if (distance > 2.8f)
                {
                    input = to.normalized;
                }
                else
                {
                    input = Vector3.Cross(Vector3.up, to.normalized) * 0.8f;
                }
            }

            moving = input.sqrMagnitude > 0.01f;
            return input;
        }

        private EnemyBase NearestEnemy()
        {
            EnemyBase best = null;
            float bestDistance = float.MaxValue;
            var list = EnemyBase.Active;
            for (int i = 0; i < list.Count; i++)
            {
                EnemyBase e = list[i];
                if (e == null || e.IsDead)
                {
                    continue;
                }
                float d = (e.transform.position - transform.position).sqrMagnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = e;
                }
            }
            return best;
        }

        private float NearestEnemyDistance()
        {
            EnemyBase nearest = NearestEnemy();
            if (nearest == null)
            {
                return float.MaxValue;
            }
            return Vector3.Distance(nearest.transform.position, transform.position);
        }
    }
}
