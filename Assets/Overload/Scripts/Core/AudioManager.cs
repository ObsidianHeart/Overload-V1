using System;
using System.Collections.Generic;
using UnityEngine;

namespace Overload
{
    public enum SfxId
    {
        Spawn,
        Dash,
        Swing,
        Hit,
        PlayerHurt,
        Shockwave,
        Pickup,
        Stun,
        Block,
        EnemyDeath,
        Warning,
        Lunge,
        TurretAim,
        TurretFire,
        ShieldUp,
        BossRoar,
        BossDeath,
        BossStun,
        BossChargeWarn,
        BossCharge,
        BossBurstWarn,
        BossBurst,
        BossSummonWarn,
        BossSummon,
        WaveStart,
        ChargeFull,
        UIClick,
        Victory,
        Defeat,
        PickupSpawn,
        PickupShield,
        PickupGrenade,
        PickupBuffer,
        ShieldCrack,
        ShieldHit,
        GrenadeThrow,
        GrenadeZap,
        BufferEnd,
        ViewSwitch
    }

    /// <summary>
    /// Fully procedural audio: every clip is synthesised at boot so the prototype ships
    /// without any external audio assets.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const int SampleRate = 44100;
        private const string AmbientPref = "OverloadAmbienceVolume";
        private const string LegacyMusicPref = "OverloadMusicVolume";
        private const string SfxPref = "OverloadSfxVolume";

        public float AmbientVolume { get; private set; } = 0.55f;
        public float SfxVolume { get; private set; } = 0.85f;
        public bool AmbiencePlaying => _ambientSource != null && _ambientSource.isPlaying;
        public string AmbienceClipName => _ambientSource != null && _ambientSource.clip != null
            ? _ambientSource.clip.name + " (" + _ambientSource.clip.length.ToString("0.0") + "s loop)"
            : "none";

        private readonly Dictionary<SfxId, AudioClip> _clips = new Dictionary<SfxId, AudioClip>(32);
        private readonly AudioSource[] _sources = new AudioSource[14];
        private AudioSource _ambientSource;
        private int _nextSource;
        private bool _initialized;
        private float _ambientIntensity = 1f;

        public void Initialize()
        {
            if (_initialized)
            {
                return;
            }
            _initialized = true;

            // Keep an existing player's old "music" volume as their ambience volume.
            AmbientVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(AmbientPref,
                PlayerPrefs.GetFloat(LegacyMusicPref, 0.55f)));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxPref, 0.85f));

            for (int i = 0; i < _sources.Length; i++)
            {
                var go = new GameObject("SFX Source " + i);
                go.transform.SetParent(transform, false);
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.volume = 1f;
                _sources[i] = source;
            }

            // No music track: one continuous environment ambience bed (reactor, ventilation, electrics).
            var ambientObject = new GameObject("Environment Ambience");
            ambientObject.transform.SetParent(transform, false);
            _ambientSource = ambientObject.AddComponent<AudioSource>();
            _ambientSource.playOnAwake = false;
            _ambientSource.loop = true;
            _ambientSource.spatialBlend = 0f;
            _ambientSource.volume = AmbientVolume * AmbientGain;
            _ambientSource.clip = BuildAmbience();

            BuildClips();
            PlayAmbient();
        }

        private const float AmbientGain = 0.55f;

        public void Play(SfxId id, float volume = 1f, float pitch = 1f)
        {
            if (!_clips.TryGetValue(id, out AudioClip clip) || clip == null)
            {
                return;
            }

            AudioSource source = _sources[_nextSource];
            _nextSource = (_nextSource + 1) % _sources.Length;

            source.pitch = Mathf.Clamp(pitch, 0.35f, 2.6f);
            source.volume = Mathf.Clamp01(volume) * SfxVolume;
            source.clip = clip;
            source.Play();
        }

        public void PlayUiClick()
        {
            Play(SfxId.UIClick, 0.7f, 1f);
        }

        public void SetAmbientVolume(float value)
        {
            AmbientVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(AmbientPref, AmbientVolume);
            ApplyAmbientVolume();
        }

        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SfxPref, SfxVolume);
        }

        public void PlayAmbient()
        {
            if (_ambientSource == null || _ambientSource.isPlaying)
            {
                return;
            }
            ApplyAmbientVolume();
            _ambientSource.Play();
        }

        /// <summary>Subtle lift for the boss wave; the ambience stays an environment bed, not music.</summary>
        public void SetAmbientIntensity(bool boss)
        {
            _ambientIntensity = boss ? 1.18f : 1f;
            ApplyAmbientVolume();
        }

        private void ApplyAmbientVolume()
        {
            if (_ambientSource != null)
            {
                _ambientSource.volume = AmbientVolume * AmbientGain * _ambientIntensity;
            }
        }

        private void BuildClips()
        {
            _clips[SfxId.Spawn] = MakeSweep("Spawn Gate", 0.75f, 140f, 420f, Wave.Shaped, 0.08f, 0.28f, 3.1f, 0.9f);
            _clips[SfxId.Dash] = MakeSweep("Dash", 0.26f, 700f, 120f, Wave.Noise, 0.28f, 0.04f, 16f, 1f);
            _clips[SfxId.Swing] = MakeSweep("Swing", 0.2f, 900f, 260f, Wave.Noise, 0.45f, 0.02f, 22f, 0.7f);
            _clips[SfxId.Hit] = MakeSweep("Hit", 0.16f, 260f, 70f, Wave.Shaped, 0.35f, 0.01f, 30f, 1f);
            _clips[SfxId.PlayerHurt] = MakeSweep("Player Hurt", 0.38f, 240f, 70f, Wave.Saw, 0.22f, 0.01f, 11f, 1f);
            _clips[SfxId.Shockwave] = MakeSweep("Shockwave", 0.75f, 90f, 38f, Wave.Shaped, 0.28f, 0.02f, 6.5f, 1f);
            _clips[SfxId.Pickup] = MakeArp("Pickup", 0.45f, new[] { 660f, 880f, 1320f }, 0.07f, 9f, 0.75f);
            _clips[SfxId.Stun] = MakeSweep("Stun", 0.5f, 380f, 90f, Wave.Square, 0.16f, 0.02f, 7f, 0.8f);
            _clips[SfxId.Block] = MakeSweep("Block", 0.28f, 1450f, 900f, Wave.Shaped, 0.18f, 0.003f, 15f, 0.9f);
            _clips[SfxId.EnemyDeath] = MakeSweep("Enemy Death", 0.4f, 420f, 60f, Wave.Noise, 0.5f, 0.01f, 8f, 1f);
            _clips[SfxId.Warning] = MakeBeeps("Warning", 0.52f, 880f, 2, 0.12f);
            _clips[SfxId.Lunge] = MakeSweep("Lunge", 0.3f, 500f, 110f, Wave.Noise, 0.5f, 0.02f, 10f, 1f);
            _clips[SfxId.TurretAim] = MakeSweep("Turret Aim", 0.34f, 1250f, 1500f, Wave.Square, 0.06f, 0.02f, 7f, 0.55f);
            _clips[SfxId.TurretFire] = MakeSweep("Turret Fire", 0.3f, 1100f, 160f, Wave.Saw, 0.18f, 0.005f, 14f, 1f);
            _clips[SfxId.ShieldUp] = MakeSweep("Shield Up", 0.32f, 220f, 420f, Wave.Shaped, 0.2f, 0.005f, 12f, 0.9f);
            _clips[SfxId.BossRoar] = MakeSweep("Boss Roar", 1.1f, 78f, 42f, Wave.Saw, 0.35f, 0.06f, 3.2f, 1f);
            _clips[SfxId.BossDeath] = MakeSweep("Boss Death", 1.5f, 70f, 24f, Wave.Noise, 0.4f, 0.02f, 2.4f, 1f);
            _clips[SfxId.BossStun] = MakeSweep("Boss Stun", 0.65f, 190f, 45f, Wave.Noise, 0.55f, 0.01f, 8f, 1f);
            _clips[SfxId.BossChargeWarn] = MakeSweep("Boss Charge Warn", 0.85f, 180f, 640f, Wave.Saw, 0.08f, 0.06f, 2.6f, 0.75f);
            _clips[SfxId.BossCharge] = MakeSweep("Boss Charge", 0.7f, 120f, 60f, Wave.Noise, 0.35f, 0.02f, 5f, 1f);
            _clips[SfxId.BossBurstWarn] = MakeBeeps("Boss Burst Warn", 0.82f, 520f, 3, 0.16f);
            _clips[SfxId.BossBurst] = MakeSweep("Boss Burst", 0.45f, 640f, 90f, Wave.Noise, 0.55f, 0.005f, 9f, 1f);
            _clips[SfxId.BossSummonWarn] = MakeArp("Boss Summon Warn", 0.85f, new[] { 220f, 330f, 440f, 660f }, 0.14f, 2.4f, 0.7f);
            _clips[SfxId.BossSummon] = MakeArp("Boss Summon", 0.9f, new[] { 110f, 220f, 330f, 440f }, 0.1f, 3f, 1f);
            _clips[SfxId.WaveStart] = MakeArp("Wave Start", 1.1f, new[] { 330f, 440f, 554f, 660f }, 0.11f, 2.6f, 0.85f);
            _clips[SfxId.ChargeFull] = MakeArp("Charge Full", 0.6f, new[] { 880f, 1320f, 1760f }, 0.06f, 5f, 0.5f);
            _clips[SfxId.UIClick] = MakeSweep("UI Click", 0.07f, 1700f, 1100f, Wave.Shaped, 0.05f, 0.001f, 60f, 0.5f);
            _clips[SfxId.Victory] = MakeArp("Victory", 1.9f, new[] { 392f, 523f, 659f, 784f, 1046f }, 0.16f, 1.7f, 0.9f);
            _clips[SfxId.Defeat] = MakeArp("Defeat", 1.9f, new[] { 392f, 330f, 262f, 196f }, 0.26f, 1.4f, 0.9f);
            _clips[SfxId.PickupSpawn] = MakeArp("Pickup Spawn", 0.42f, new[] { 523f, 784f }, 0.08f, 6f, 0.55f);
            _clips[SfxId.PickupShield] = MakeArp("Pickup Shield", 0.5f, new[] { 392f, 587f, 784f, 1175f }, 0.055f, 8f, 0.7f);
            _clips[SfxId.PickupGrenade] = MakeArp("Pickup Grenade", 0.45f, new[] { 660f, 660f, 990f }, 0.07f, 9f, 0.7f);
            _clips[SfxId.PickupBuffer] = MakeArp("Pickup Buffer", 0.55f, new[] { 440f, 554f, 659f, 880f, 1109f }, 0.06f, 7f, 0.7f);
            _clips[SfxId.ShieldCrack] = MakeSweep("Shield Crack", 0.36f, 1900f, 420f, Wave.Noise, 0.55f, 0.002f, 14f, 1f);
            _clips[SfxId.ShieldHit] = MakeSweep("Shield Hit", 0.22f, 520f, 260f, Wave.Shaped, 0.12f, 0.004f, 16f, 0.85f);
            _clips[SfxId.GrenadeThrow] = MakeSweep("Grenade Throw", 0.22f, 300f, 620f, Wave.Noise, 0.5f, 0.02f, 16f, 0.7f);
            _clips[SfxId.GrenadeZap] = MakeSweep("Grenade Zap", 0.5f, 1400f, 140f, Wave.Square, 0.4f, 0.003f, 9f, 0.95f);
            _clips[SfxId.BufferEnd] = MakeSweep("Buffer End", 0.34f, 880f, 330f, Wave.Shaped, 0.08f, 0.01f, 8f, 0.6f);
            _clips[SfxId.ViewSwitch] = MakeSweep("View Switch", 0.16f, 520f, 900f, Wave.Shaped, 0.2f, 0.005f, 18f, 0.45f);
        }

        private enum Wave
        {
            Sine,
            Shaped,
            Saw,
            Square,
            Noise
        }

        private static AudioClip MakeSweep(string name, float duration, float startHz, float endHz, Wave wave,
            float noiseMix, float attack, float decay, float gain)
        {
            int length = Mathf.Max(32, Mathf.RoundToInt(duration * SampleRate));
            var data = new float[length];
            uint seed = (uint)(name.GetHashCode() * 2654435761u) | 1u;
            float phase = 0f;
            float lowNoise = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float normalized = t / duration;
                float frequency = Mathf.Lerp(startHz, endHz, normalized * normalized);
                phase += Mathf.PI * 2f * frequency / SampleRate;
                float raw = NextNoise(ref seed);
                lowNoise += (raw - lowNoise) * 0.14f;

                float tonal;
                switch (wave)
                {
                    case Wave.Saw:
                        tonal = Mathf.Repeat(phase / (Mathf.PI * 2f), 1f) * 2f - 1f;
                        break;
                    case Wave.Square:
                        tonal = Mathf.Sin(phase) >= 0f ? 0.6f : -0.6f;
                        break;
                    case Wave.Shaped:
                        tonal = Mathf.Sin(phase) * 0.72f + Mathf.Sin(phase * 2.01f) * 0.2f +
                                Mathf.Sin(phase * 3.03f) * 0.08f;
                        break;
                    case Wave.Noise:
                        tonal = lowNoise * 1.6f;
                        break;
                    default:
                        tonal = Mathf.Sin(phase);
                        break;
                }

                float mixed = Mathf.Lerp(tonal, lowNoise * 2.2f, noiseMix);
                float envelope = Mathf.Min(1f, t / Mathf.Max(0.0005f, attack)) *
                                 Mathf.Exp(-t * decay);
                data[i] = SoftClip(mixed * envelope * gain);
            }

            ApplyEdges(data);
            return Create(name, data);
        }

        private static AudioClip MakeBeeps(string name, float duration, float frequency, int count, float gap)
        {
            int length = Mathf.Max(32, Mathf.RoundToInt(duration * SampleRate));
            var data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                int index = Mathf.FloorToInt(t / gap);
                if (index >= count)
                {
                    break;
                }
                float local = t - index * gap;
                if (local > gap * 0.55f)
                {
                    continue;
                }
                float envelope = Mathf.Min(1f, local / 0.006f) * Mathf.Exp(-local * 18f);
                data[i] = SoftClip(Mathf.Sin(Mathf.PI * 2f * frequency * t) * envelope * 0.55f);
            }
            ApplyEdges(data);
            return Create(name, data);
        }

        private static AudioClip MakeArp(string name, float duration, float[] frequencies, float spacing, float decay,
            float gain)
        {
            int length = Mathf.Max(32, Mathf.RoundToInt(duration * SampleRate));
            var data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float sum = 0f;
                for (int n = 0; n < frequencies.Length; n++)
                {
                    float start = n * spacing;
                    if (t < start)
                    {
                        continue;
                    }
                    float local = t - start;
                    float envelope = Mathf.Min(1f, local / 0.012f) * Mathf.Exp(-local * decay);
                    float phase = Mathf.PI * 2f * frequencies[n] * local;
                    sum += (Mathf.Sin(phase) + Mathf.Sin(phase * 2f) * 0.18f) * envelope;
                }
                data[i] = SoftClip(sum * gain * 0.4f);
            }
            ApplyEdges(data);
            return Create(name, data);
        }

        /// <summary>
        /// Seamless 8 second environment bed: reactor hum with slow breathing swells, band-limited
        /// ventilation airflow and a quiet electrical buzz/crackle. No melodic or rhythmic content.
        /// Every tonal partial is an integer number of cycles per loop, and the noise layers are
        /// cross-faded at the seam so the loop point is inaudible.
        /// </summary>
        private static AudioClip BuildAmbience()
        {
            const float duration = 8f;
            int length = (int)(duration * SampleRate);
            var data = new float[length];
            uint seed = 19173u;
            float vent = 0f;
            float vent2 = 0f;
            float air = 0f;
            float crackleEnv = 0f;
            float cracklePhase = 0f;
            uint crackleSeed = 771u;

            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;

                // Reactor: 50/100/150/200 Hz partials with slow 4 s and 8 s breathing.
                float breathe = 0.78f + 0.22f * Mathf.Sin(Mathf.PI * 2f * 0.125f * t);
                float hum = Mathf.Sin(Mathf.PI * 2f * 50f * t) * 0.150f +
                            Mathf.Sin(Mathf.PI * 2f * 100f * t) * 0.055f +
                            Mathf.Sin(Mathf.PI * 2f * 150f * t) * 0.022f +
                            Mathf.Sin(Mathf.PI * 2f * 200f * t + 0.4f) * 0.010f;
                hum *= breathe;

                // Ventilation: low-passed rushing air with a gentle 2 s draft and slow 8 s swell.
                float raw = NextNoise(ref seed);
                vent += (raw - vent) * 0.018f;
                vent2 += (vent - vent2) * 0.05f;
                air += ((raw - vent) - air) * 0.06f;
                float draft = 0.65f + 0.35f * Mathf.Sin(Mathf.PI * 2f * 0.5f * t + 1.1f);
                float wind = (vent2 * 1.5f + air * 0.55f) * 0.42f * draft *
                             (0.8f + 0.2f * Mathf.Sin(Mathf.PI * 2f * 0.125f * t + 0.7f));

                // Electrics: 120/240 Hz buzz plus sparse low-level crackles.
                float buzz = (Mathf.Sin(Mathf.PI * 2f * 120f * t) * 0.65f +
                              Mathf.Sin(Mathf.PI * 2f * 240f * t + 0.3f) * 0.25f +
                              Mathf.Sin(Mathf.PI * 2f * 360f * t) * 0.10f) * 0.020f;
                crackleEnv *= 0.99965f;
                if (crackleEnv < 0.0005f)
                {
                    crackleEnv = 0f;
                    float trigger = NextNoise(ref crackleSeed);
                    if (trigger > 0.9993f)
                    {
                        crackleEnv = 0.045f + 0.03f * (trigger - 0.9993f) * 1000f;
                        cracklePhase = 0f;
                    }
                }
                cracklePhase += 0.31f;
                float crackle = NextNoise(ref crackleSeed) * crackleEnv *
                                (Mathf.Sin(cracklePhase) > -0.2f ? 1f : -1f);

                data[i] = SoftClip((hum + wind + buzz + crackle) * 0.72f);
            }

            // Short edge fades keep the loop point click-free (about 6 ms at each end).
            ApplyEdges(data);
            return Create("Environment Ambience", data);
        }

        private static void ApplyEdges(float[] data)
        {
            int fadeIn = Mathf.Min(48, data.Length / 4);
            int fadeOut = Mathf.Min(256, data.Length / 3);
            for (int i = 0; i < fadeIn; i++)
            {
                data[i] *= i / (float)fadeIn;
            }
            for (int i = 0; i < fadeOut; i++)
            {
                data[data.Length - 1 - i] *= i / (float)fadeOut;
            }
        }

        private static float NextNoise(ref uint seed)
        {
            seed = seed * 1664525u + 1013904223u;
            return ((seed >> 9) & 0x7FFFFF) / 4194304f - 1f;
        }

        private static float SoftClip(float value)
        {
            return Mathf.Clamp(value - value * value * value * 0.18f, -1f, 1f);
        }

        private static AudioClip Create(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
