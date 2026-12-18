using UnityEngine;

namespace Overload
{
    public class SpawnGate : MonoBehaviour
    {
        public Renderer[] Strips;
        public Light GateLight;
        public Transform SpawnPoint;
        public FxManager Fx;
        public AudioManager Audio;

        private MaterialPropertyBlock _mpb;
        private float _warning;
        private float _target;
        private float _flashTimer;

        private static readonly Color OffEmission = new Color(0.05f, 0.015f, 0.005f);
        private static readonly Color WarnEmission = GameColors.Hdr(GameColors.Orange, 3.2f);
        private static readonly Color DarkBase = new Color(0.02f, 0.015f, 0.01f);

        public void Initialize(FxManager fx, AudioManager audio)
        {
            Fx = fx;
            Audio = audio;
            _mpb = new MaterialPropertyBlock();
            _warning = 0f;
            _target = 0f;
        }

        public void SetWarning(bool on)
        {
            _target = on ? 1f : 0f;
        }

        public void Flash()
        {
            _flashTimer = 0.45f;
            _target = 1f;
            if (Fx != null)
            {
                Fx.SpawnFlash(SpawnPoint.position, GameColors.Orange);
            }
            if (Audio != null)
            {
                Audio.Play(SfxId.Spawn, 1f, 0.8f);
            }
        }

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f)
                {
                    _target = 0f;
                }
            }

            _warning = Mathf.MoveTowards(_warning, _target, Time.deltaTime * 3.5f);
            float pulse = 0.62f + 0.38f * Mathf.Sin(Time.time * 9f);
            float strength = _warning * (0.55f + pulse * 0.65f);

            if (_mpb == null)
            {
                _mpb = new MaterialPropertyBlock();
            }

            if (Strips != null)
            {
                for (int i = 0; i < Strips.Length; i++)
                {
                    if (Strips[i] == null)
                    {
                        continue;
                    }
                    Color emission = Color.Lerp(OffEmission, WarnEmission, strength);
                    _mpb.SetColor("_BaseColor", Color.Lerp(DarkBase, GameColors.Orange * 0.25f, strength));
                    _mpb.SetColor("_EmissionColor", emission);
                    Strips[i].SetPropertyBlock(_mpb);
                }
            }

            if (GateLight != null)
            {
                GateLight.color = GameColors.Orange;
                GateLight.intensity = _warning * (1.1f + pulse * 1.8f);
            }
        }
    }
}
