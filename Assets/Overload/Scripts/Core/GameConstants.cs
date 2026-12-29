using UnityEngine;

namespace Overload
{
    public static class GameColors
    {
        public static readonly Color Cyan = new Color(0.18f, 0.92f, 1f, 1f);
        public static readonly Color CyanDim = new Color(0.05f, 0.32f, 0.38f, 1f);
        public static readonly Color Orange = new Color(1f, 0.46f, 0.12f, 1f);
        public static readonly Color Red = new Color(1f, 0.15f, 0.22f, 1f);
        public static readonly Color Green = new Color(0.25f, 1f, 0.55f, 1f);
        public static readonly Color ShieldBlue = new Color(0.25f, 0.55f, 1f, 1f);
        public static readonly Color StunYellow = new Color(1f, 0.85f, 0.2f, 1f);
        public static readonly Color BufferPurple = new Color(0.72f, 0.35f, 1f, 1f);
        public static readonly Color Panel = new Color(0.025f, 0.05f, 0.065f, 0.94f);
        public static readonly Color PanelLight = new Color(0.05f, 0.10f, 0.13f, 0.96f);
        public static readonly Color Ink = new Color(0.78f, 0.90f, 0.94f, 1f);
        public static readonly Color Muted = new Color(0.42f, 0.56f, 0.61f, 1f);

        public static Color Alpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        public static Color Hdr(Color c, float intensity)
        {
            return new Color(c.r * intensity, c.g * intensity, c.b * intensity, 1f);
        }
    }

    public static class GameConfig
    {
        public const string SceneName = "Overload";
        public const string GameTitle = "OVERLOAD";

        public const float ArenaRadius = 15.6f;
        public const float ArenaApothem = 14.15f;
        public const float FloorY = 0f;

        public const float PlayerMaxHealth = 100f;
        public const float PlayerSpeed = 6f;
        public const float PlayerRadius = 0.45f;
        public const float PlayerHeight = 1.8f;

        public const float DashDistance = 4f;
        public const float DashDuration = 0.15f;
        public const float DashCooldown = 0.8f;

        public const float MeleeRange = 2.1f;
        public const float MeleeArc = 120f;
        public const float MeleeComboWindow = 0.85f;

        public const float ShockwaveRadius = 6f;
        public const float ShockwaveDamage = 40f;
        public const float ShockwaveStun = 2f;

        public const float ChargeMax = 100f;
        public const float ChargePerDash = 10f;
        public const float ChargePerHit = 8f;
        public const float ChargeDrainPerSecond = 5f;
        public const float ChargeDrainDelay = 1f;

        public const float CameraPitch = 55f;
        public const float CameraDistance = 10.5f;
        public const float CameraFov = 60f;

        // First-person view.
        public const float FirstPersonHeight = 1.45f;
        public const float FirstPersonFov = 80f;
        public const float FirstPersonPitchLimit = 60f;
        public const float ViewSwitchDuration = 0.25f;
        public const float ViewSwitchLock = 0.25f;
        public const float DefaultMouseSensitivity = 1f;

        // Stun grenade.
        public const float GrenadeRange = 10f;
        public const float GrenadeFlightTime = 0.5f;
        public const float GrenadeStunRadius = 4f;
        public const float GrenadeStunDuration = 2.5f;
        public const float GrenadeBossSlowMultiplier = 0.7f;
        public const float GrenadeBossSlowDuration = 2f;

        public const float HitPauseMelee = 0.05f;
        public const float HitPauseShockwave = 0.1f;

        public const int MaxEnemiesAlive = 12;
        public const float WaveHealAmount = 25f;
    }
}
