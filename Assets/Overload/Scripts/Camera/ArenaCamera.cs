using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Overload
{
    public enum ViewMode
    {
        ThirdPerson,
        FirstPerson
    }

    /// <summary>
    /// Camera rig with two view modes. Third person follows from 14 m at a fixed 55 degree pitch;
    /// first person sits at the robot's head (1.45 m, FOV 80) and looks with the mouse.
    /// Switching blends between both poses in 0.25 s and keeps full player control.
    /// </summary>
    public class ArenaCamera : MonoBehaviour
    {
        public const string ViewKey = "OverloadViewMode";
        public const string SensitivityKey = "OverloadMouseSensitivity";

        public Camera Cam;
        public Transform Target;
        public GameManager Game;
        public bool ShakeEnabled = true;
        public float BaseFov = GameConfig.CameraFov;

        public ViewMode View { get; private set; } = ViewMode.ThirdPerson;
        public bool IsFirstPerson => View == ViewMode.FirstPerson;
        /// <summary>0 = third person pose, 1 = first person pose.</summary>
        public float ViewBlend01 => _blend;
        public float Yaw => _yaw;
        public float Pitch => _pitch;
        public float Sensitivity => _sensitivity;
        public bool IsSwitching => _switchLock > 0f;

        public Vector3 FlatForward
        {
            get
            {
                Vector3 f = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
                f.y = 0f;
                return f.normalized;
            }
        }

        public event Action<ViewMode> ViewChanged;

        private enum Mode
        {
            Title,
            Follow
        }

        private Mode _mode = Mode.Title;
        private Vector3 _offset;
        private Vector3 _velocity;
        private float _trauma;
        private float _fovKick;
        private float _titleAngle;
        private float _yaw;
        private float _pitch;
        private float _blend;
        private float _switchLock;
        private float _sensitivity = GameConfig.DefaultMouseSensitivity;
        // Renderers faded because they sit between the third-person camera and the player.
        private sealed class FadeInfo
        {
            public Material Original;
            public Material Instance;
        }
        private readonly Dictionary<Renderer, FadeInfo> _faded = new Dictionary<Renderer, FadeInfo>(8);

        public void Initialize(Camera cam, Transform target)
        {
            Cam = cam;
            Target = target;
            ShakeEnabled = PlayerPrefs.GetInt("OverloadCameraShake", 1) == 1;
            _sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, GameConfig.DefaultMouseSensitivity),
                0.2f, 3f);
            View = PlayerPrefs.GetInt(ViewKey, 0) == 1 ? ViewMode.FirstPerson : ViewMode.ThirdPerson;
            _blend = View == ViewMode.FirstPerson ? 1f : 0f;
            _offset = Quaternion.Euler(GameConfig.CameraPitch, 0f, 0f) * new Vector3(0f, 0f, -GameConfig.CameraDistance);
            _yaw = target != null ? target.eulerAngles.y : 0f;
            _pitch = 0f;
            Cam.fieldOfView = Mathf.Lerp(BaseFov, GameConfig.FirstPersonFov, _blend);
            Cam.nearClipPlane = 0.25f;
            _titleAngle = 210f;
            _mode = Mode.Title;
            transform.position = TitlePosition();
            transform.LookAt(new Vector3(0f, 3f, 2f));
        }

        public void FollowTarget()
        {
            _mode = Mode.Follow;
            _velocity = Vector3.zero;
            _pitch = 0f;
            _blend = IsFirstPerson ? 1f : 0f;
            if (Target != null)
            {
                _yaw = Target.eulerAngles.y;
                transform.position = Target.position + _offset;
                // Fixed third-person rotation: pitched down, yaw locked to 0 so the view never
                // swings while strafing. The LookRotation drift that pulled the near wall into a
                // third of the screen is gone.
                transform.rotation = Quaternion.Euler(GameConfig.CameraPitch, 0f, 0f);
            }
        }

        public void TitleView()
        {
            _mode = Mode.Title;
            _titleAngle = 210f;
            _pitch = 0f;
            _switchLock = 0f;
        }

        public void ToggleView()
        {
            if (_switchLock > 0f)
            {
                return;
            }
            SetView(IsFirstPerson ? ViewMode.ThirdPerson : ViewMode.FirstPerson);
        }

        public void SetView(ViewMode mode, bool instant = false)
        {
            if (mode == View)
            {
                return;
            }
            if (_switchLock > 0f && !instant)
            {
                return;
            }

            View = mode;
            PlayerPrefs.SetInt(ViewKey, mode == ViewMode.FirstPerson ? 1 : 0);
            PlayerPrefs.Save();
            _switchLock = instant ? 0f : GameConfig.ViewSwitchLock;
            if (instant)
            {
                _blend = mode == ViewMode.FirstPerson ? 1f : 0f;
            }
            if (mode == ViewMode.FirstPerson)
            {
                _pitch = 0f;
                if (Target != null)
                {
                    _yaw = Target.eulerAngles.y;
                }
            }
            ViewChanged?.Invoke(mode);
            ApplyCursor(Game != null && Game.State == GameState.Playing);
        }

        public void AddLook(Vector2 delta)
        {
            if (!IsFirstPerson)
            {
                return;
            }
            float scale = 0.12f * _sensitivity;
            _yaw = Mathf.Repeat(_yaw + delta.x * scale, 360f);
            _pitch = Mathf.Clamp(_pitch - delta.y * scale, -GameConfig.FirstPersonPitchLimit,
                GameConfig.FirstPersonPitchLimit);
        }

        public void SetSensitivity(float value)
        {
            _sensitivity = Mathf.Clamp(value, 0.2f, 3f);
            PlayerPrefs.SetFloat(SensitivityKey, _sensitivity);
        }

        /// <summary>Ground point under the mouse (third person) or under the screen centre (first person).</summary>
        public Vector3 AimPointFromCursor(float fallbackDistance)
        {
            if (Cam == null)
            {
                return Target != null ? Target.position + Vector3.forward * fallbackDistance : Vector3.zero;
            }

            Ray ray;
            if (IsFirstPerson || Mouse.current == null)
            {
                ray = Cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            }
            else
            {
                ray = Cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            }

            var ground = new Plane(Vector3.up, Vector3.zero);
            if (ground.Raycast(ray, out float enter) && enter > 0f)
            {
                return ray.GetPoint(enter);
            }

            Vector3 origin = Target != null ? Target.position : transform.position;
            return origin + FlatForward * fallbackDistance;
        }

        public void ApplyCursor(bool playing)
        {
            bool locked = playing && IsFirstPerson;
            Cursor.visible = !locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        }

        public void AddShake(float amount)
        {
            if (!ShakeEnabled)
            {
                return;
            }
            float scale = Mathf.Lerp(1f, 0.5f, _blend);
            _trauma = Mathf.Clamp01(_trauma + amount * scale);
        }

        public void FovKick(float amount)
        {
            _fovKick = Mathf.Max(_fovKick, amount);
        }

        public void SetShakeEnabled(bool enabled)
        {
            ShakeEnabled = enabled;
            if (!enabled)
            {
                _trauma = 0f;
            }
        }

        private Vector3 TitlePosition()
        {
            float a = _titleAngle * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a) * 20f, 11.5f, Mathf.Sin(a) * 20f);
        }

        private void LateUpdate()
        {
            if (Cam == null)
            {
                return;
            }

            float unscaled = Time.unscaledDeltaTime;
            if (_switchLock > 0f)
            {
                _switchLock = Mathf.Max(0f, _switchLock - unscaled);
            }

            if (_mode == Mode.Title)
            {
                _titleAngle += unscaled * 3.2f;
                Vector3 desired = TitlePosition();
                transform.position = Vector3.Lerp(transform.position, desired, unscaled * 2f);
                transform.LookAt(new Vector3(0f, 3.2f, 4f));
                Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, BaseFov, unscaled * 6f);
                Cam.nearClipPlane = 0.25f;
                return;
            }

            float targetBlend = IsFirstPerson ? 1f : 0f;
            _blend = Mathf.MoveTowards(_blend, targetBlend,
                unscaled / Mathf.Max(0.01f, GameConfig.ViewSwitchDuration));

            if (Target != null)
            {
                // Third person: fixed rotation + exact offset (no lerp lag, no LookAt swing).
                Quaternion thirdRotation = Quaternion.Euler(GameConfig.CameraPitch, 0f, 0f);
                Vector3 thirdPosition = Target.position + _offset;

                // Fade walls/rails between camera and player so the near wall never fills a
                // third of the screen or hides the player.
                HandleNearWalls(thirdPosition, Target.position + Vector3.up * 1.15f);

                Quaternion headRotation = Quaternion.Euler(_pitch, _yaw, 0f);
                Vector3 headPosition = Target.position + Vector3.up * GameConfig.FirstPersonHeight +
                                       headRotation * new Vector3(0f, 0f, 0.12f);

                float t = Mathf.SmoothStep(0f, 1f, _blend);
                transform.position = Vector3.Lerp(thirdPosition, headPosition, t);
                transform.rotation = Quaternion.Slerp(thirdRotation, headRotation, t);
            }
            else
            {
                // No target: restore anything we faded.
                ClearNearFades();
            }

            if (ShakeEnabled && _trauma > 0.001f)
            {
                float shake = _trauma * _trauma;
                float t = Time.unscaledTime * 32f;
                float x = (Mathf.PerlinNoise(t, 0.37f) - 0.5f) * 1.6f * shake;
                float y = (Mathf.PerlinNoise(0.71f, t) - 0.5f) * 1.2f * shake;
                transform.position += transform.right * x + transform.up * y;
                _trauma = Mathf.MoveTowards(_trauma, 0f, unscaled * 1.6f);
            }

            _fovKick = Mathf.MoveTowards(_fovKick, 0f, unscaled * 55f);
            float baseFov = Mathf.Lerp(BaseFov, GameConfig.FirstPersonFov, _blend);
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, baseFov + _fovKick, unscaled * 12f);
            Cam.nearClipPlane = Mathf.Lerp(0.25f, 0.05f, _blend);

            // Fully first person: nothing sits between camera and player, so clear any fades.
            if (IsFirstPerson && _blend >= 0.99f)
            {
                ClearNearFades();
            }
        }

        /// <summary>Raycast from camera to player; fade any wall/prop/rail hit close to the camera.</summary>
        private void HandleNearWalls(Vector3 cameraPosition, Vector3 playerPosition)
        {
            Vector3 toPlayer = playerPosition - cameraPosition;
            float distance = toPlayer.magnitude;
            if (distance <= 0.1f)
            {
                return;
            }
            Vector3 direction = toPlayer / distance;

            var touched = new List<Renderer>(4);

            // Spherecast catches walls and rails that would otherwise fill the near view.
            if (Physics.SphereCast(cameraPosition, 0.5f, direction, out RaycastHit hit, distance,
                    ~0, QueryTriggerInteraction.Ignore))
            {
                Renderer renderer = hit.collider.GetComponentInParent<Renderer>();
                if (renderer != null)
                {
                    // Never fade the player itself.
                    if (renderer.GetComponentInParent<PlayerController>() == null)
                    {
                        string name = renderer.gameObject.name;
                        if (IsNearWallName(name))
                        {
                            FadeRenderer(renderer);
                            touched.Add(renderer);
                        }
                    }
                }
            }

            // Restore anything faded last frame that isn't hit this frame.
            var toRestore = new List<Renderer>();
            foreach (var kvp in _faded)
            {
                bool keep = false;
                for (int i = 0; i < touched.Count; i++)
                {
                    if (touched[i] == kvp.Key)
                    {
                        keep = true;
                        break;
                    }
                }
                if (!keep)
                {
                    toRestore.Add(kvp.Key);
                }
            }
            for (int i = 0; i < toRestore.Count; i++)
            {
                RestoreRenderer(toRestore[i]);
            }
        }

        private static bool IsNearWallName(string name)
        {
            return name.StartsWith("Wall") || name.StartsWith("Crate") || name.StartsWith("Pylon") ||
                   name.StartsWith("Console") || name.StartsWith("Pipe") || name.StartsWith("Gate") ||
                   name.StartsWith("Pillar") || name.StartsWith("Frame") || name.StartsWith("Lintel") ||
                   name.StartsWith("Strip");
        }

        private void FadeRenderer(Renderer renderer)
        {
            if (_faded.ContainsKey(renderer))
            {
                return;
            }
            Material faded = new Material(renderer.sharedMaterial)
            {
                name = renderer.sharedMaterial.name + " (NearFade)"
            };
            if (faded.HasProperty("_Surface")) faded.SetFloat("_Surface", 1f);
            if (faded.HasProperty("_Blend")) faded.SetFloat("_Blend", 0f);
            if (faded.HasProperty("_SrcBlend")) faded.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (faded.HasProperty("_DstBlend")) faded.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (faded.HasProperty("_ZWrite")) faded.SetFloat("_ZWrite", 0f);
            faded.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            Color c = faded.HasProperty("_BaseColor") ? faded.GetColor("_BaseColor") : Color.white;
            c.a = 0.35f;
            faded.SetColor("_BaseColor", c);
            _faded[renderer] = new FadeInfo { Original = renderer.sharedMaterial, Instance = faded };
            renderer.material = faded;
        }

        private void RestoreRenderer(Renderer renderer)
        {
            if (!_faded.TryGetValue(renderer, out FadeInfo info))
            {
                return;
            }
            _faded.Remove(renderer);
            renderer.sharedMaterial = info.Original;
            if (info.Instance != null)
            {
                UnityEngine.Object.Destroy(info.Instance);
            }
        }

        /// <summary>Restore every faded renderer and clear the fade table.</summary>
        public void ClearNearFades()
        {
            var keys = new List<Renderer>(_faded.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                RestoreRenderer(keys[i]);
            }
        }
    }
}
