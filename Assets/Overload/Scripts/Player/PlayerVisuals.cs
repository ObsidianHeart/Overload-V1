using UnityEngine;

namespace Overload
{
    public class PlayerVisuals : MonoBehaviour
    {
        private PlayerController _controller;
        private Transform _torso;
        private Transform _head;
        private Transform _armL;
        private Transform _armR;
        private Transform _legL;
        private Transform _legR;
        private Transform _wrench;
        private TrailRenderer _trail;
        private MeshRenderer[] _renderers;
        private bool[] _firstPersonKeep;
        private bool _firstPerson;
        private MeshRenderer _handRenderer;
        private MaterialPropertyBlock _mpb;
        private float _flashTimer;
        private bool _flashing;

        private Vector3 _torsoBase;
        private Vector3 _armRBasePosition;
        private Quaternion _armLBase;
        private Quaternion _armRBase;
        private Quaternion _armRBaseRotation;
        // First-person arm pose (relative to the torso): the right arm reaches forward so the wrench
        // frames the lower-right of the head camera. The whole view-model is 60% of the old size and
        // pushed low-right so the centre third of the screen and the crosshair stay clear.
        private static readonly Vector3 FirstPersonArmPosition = new Vector3(0.47f, 0.20f, 0.27f);
        private static readonly Quaternion FirstPersonArmRotation = Quaternion.Euler(-58f, -15f, 8f);
        private const float FirstPersonArmScale = 0.48f;
        private Quaternion _legLBase;
        private Quaternion _legRBase;

        public void Setup(PlayerController controller, Transform torso, Transform head, Transform armL, Transform armR,
            Transform legL, Transform legR, Transform wrench, TrailRenderer trail)
        {
            _controller = controller;
            _torso = torso;
            _head = head;
            _armL = armL;
            _armR = armR;
            _legL = legL;
            _legR = legR;
            _wrench = wrench;
            _trail = trail;
            _renderers = GetComponentsInChildren<MeshRenderer>(true);
            _firstPersonKeep = new bool[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                // First person hides the body but keeps the wrench and right forearm visible.
                _firstPersonKeep[i] = armR != null && _renderers[i] != null &&
                                      _renderers[i].transform.IsChildOf(armR);
                // Placeholder hand mesh is hidden in first person until the real hand model exists.
                if (_renderers[i] != null && _renderers[i].name == "Hand R")
                {
                    _handRenderer = _renderers[i];
                }
            }
            _firstPerson = false;
            _mpb = new MaterialPropertyBlock();
            _torsoBase = torso.localPosition;
            _armRBasePosition = armR.localPosition;
            _armLBase = armL.localRotation;
            _armRBase = armR.localRotation;
            _armRBaseRotation = armR.localRotation;
            _legLBase = legL.localRotation;
            _legRBase = legR.localRotation;
        }

        public void Flash()
        {
            _flashTimer = 0.09f;
            if (!_flashing)
            {
                _flashing = true;
                ApplyFlash(true);
            }
        }

        private void Update()
        {
            if (_controller == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            SetFirstPerson(_controller.IsFirstPerson);
            float speed = _controller.Speed01;
            bool dashing = _controller.IsDashing;
            float t = Time.time;

            float bob = Mathf.Sin(t * 7f) * 0.015f * (1f - speed) + Mathf.Sin(t * 15f) * 0.022f * speed;
            float lean = speed * 7f + (dashing ? 24f : 0f);
            float roll = Mathf.Sin(t * 14f) * 2.4f * speed;
            _torso.localPosition = _torsoBase + Vector3.up * bob + Vector3.forward * (speed * 0.045f);
            _torso.localRotation = Quaternion.Slerp(_torso.localRotation,
                Quaternion.Euler(lean, 0f, roll), dt * 10f);

            float swing = Mathf.Sin(t * 13f) * 34f * speed;
            if (dashing)
            {
                swing = -18f;
            }
            _legL.localRotation = Quaternion.Slerp(_legL.localRotation, _legLBase * Quaternion.Euler(swing, 0f, 0f),
                dt * 12f);
            _legR.localRotation = Quaternion.Slerp(_legR.localRotation, _legRBase * Quaternion.Euler(-swing, 0f, 0f),
                dt * 12f);

            PlayerCombat combat = _controller.Combat;
            if (combat != null && combat.IsAttacking)
            {
                float p = combat.AttackProgress;
                int combo = combat.ComboIndex;
                Quaternion target = _armRBase;
                if (combo == 0)
                {
                    target = _armRBase * Quaternion.Euler(0f, Mathf.Lerp(-85f, 95f, p), 0f);
                }
                else if (combo == 1)
                {
                    target = _armRBase * Quaternion.Euler(Mathf.Lerp(-135f, 35f, p), 0f, 0f);
                }
                else
                {
                    target = _armRBase * Quaternion.Euler(Mathf.Lerp(-165f, 15f, p), 0f,
                        Mathf.Lerp(-25f, 15f, p));
                }
                _armR.localRotation = Quaternion.Slerp(_armR.localRotation, target, dt * 26f);
                _armL.localRotation = Quaternion.Slerp(_armL.localRotation,
                    _armLBase * Quaternion.Euler(Mathf.Lerp(15f, -25f, p), 0f, 0f), dt * 18f);
            }
            else
            {
                // In first person the arm is posed like a held weapon, so it only sways gently.
                float armSwing = swing * (_firstPerson ? 0.2f : 0.55f);
                _armR.localRotation = Quaternion.Slerp(_armR.localRotation,
                    _armRBase * Quaternion.Euler(armSwing, 0f, 0f), dt * 10f);
                _armL.localRotation = Quaternion.Slerp(_armL.localRotation,
                    _armLBase * Quaternion.Euler(-swing * 0.55f, 0f, 0f), dt * 10f);
            }

            if (_head != null)
            {
                _head.localRotation = Quaternion.Slerp(_head.localRotation,
                    Quaternion.Euler(-lean * 0.25f, 0f, -roll * 0.4f), dt * 8f);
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
            if (_firstPerson == on || _renderers == null)
            {
                return;
            }
            _firstPerson = on;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null)
                {
                    _renderers[i].enabled = on ? _firstPersonKeep[i] : true;
                }
            }
            if (_handRenderer != null)
            {
                _handRenderer.enabled = !on;
            }
            if (_trail != null)
            {
                // The dash trail starts at chest height and would cut across the first-person view.
                _trail.enabled = !on;
            }
            if (on)
            {
                // Swing the right arm forward so the forearm, hand and wrench frame the lower-right
                // of the view. A slightly smaller arm keeps the wrench from covering the crosshair.
                _armR.localPosition = FirstPersonArmPosition;
                _armR.localScale = Vector3.one * FirstPersonArmScale;
                _armRBase = FirstPersonArmRotation;
                _armR.localRotation = _armRBase;
                if (_wrench != null)
                {
                    _wrench.localScale = Vector3.one;
                }
            }
            else
            {
                _armRBase = _armRBaseRotation;
                _armR.localPosition = _armRBasePosition;
                _armR.localScale = Vector3.one;
                _armR.localRotation = _armRBase;
                if (_wrench != null)
                {
                    _wrench.localScale = Vector3.one;
                }
            }
        }

        private void ApplyFlash(bool on)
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
    }
}
