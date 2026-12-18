using UnityEngine;

namespace Overload
{
    public class ReactorCore : MonoBehaviour
    {
        public Renderer Core;
        public Renderer[] Rings;
        public Light GlowLight;

        private MaterialPropertyBlock _mpb;
        private float _waveFactor = 1f;
        private float _alarm;
        private float _alarmTarget;

        public void Initialize()
        {
            _mpb = new MaterialPropertyBlock();
        }

        public void SetWave(int wave)
        {
            _waveFactor = 0.9f + wave * 0.16f;
        }

        public void SetAlarm(bool alarm)
        {
            _alarmTarget = alarm ? 1f : 0f;
        }

        private void Update()
        {
            if (_mpb == null)
            {
                _mpb = new MaterialPropertyBlock();
            }

            _alarm = Mathf.MoveTowards(_alarm, _alarmTarget, Time.deltaTime * 2f);
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * (1.3f + _waveFactor * 0.4f));
            float flicker = 0.92f + Mathf.PerlinNoise(Time.time * 7f, 0.37f) * 0.12f;
            Color baseColor = Color.Lerp(new Color(0.08f, 0.8f, 1f), GameColors.Red, _alarm);
            Color emission = GameColors.Hdr(baseColor, 3.4f * _waveFactor * pulse * flicker);

            if (Core != null)
            {
                _mpb.SetColor("_BaseColor", GameColors.Hdr(baseColor, 0.18f));
                _mpb.SetColor("_EmissionColor", emission);
                Core.SetPropertyBlock(_mpb);
            }

            if (Rings != null)
            {
                for (int i = 0; i < Rings.Length; i++)
                {
                    if (Rings[i] == null)
                    {
                        continue;
                    }
                    _mpb.SetColor("_EmissionColor", GameColors.Hdr(baseColor, 2.2f * _waveFactor * pulse));
                    Rings[i].SetPropertyBlock(_mpb);
                }
            }

            if (GlowLight != null)
            {
                GlowLight.color = baseColor;
                GlowLight.intensity = 2.2f * _waveFactor * pulse * flicker;
            }
        }
    }
}
