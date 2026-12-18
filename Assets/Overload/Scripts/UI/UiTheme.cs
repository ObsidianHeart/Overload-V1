using System;
using UnityEngine;
using UnityEngine.UI;

namespace Overload
{
    public static class UiFonts
    {
        private static Font _title;
        private static Font _hud;
        private static Font _body;

        /// <summary>Drops cached font references so they are reloaded next Play session.</summary>
        public static void ResetCache()
        {
            _title = null;
            _hud = null;
            _body = null;
        }

        public static Font Title => _title != null ? _title : _title = Load("Fonts/Orbitron");
        public static Font Hud => _hud != null ? _hud : _hud = Load("Fonts/Rajdhani-SemiBold");
        public static Font Body => _body != null ? _body : _body = Load("Fonts/Rajdhani-Medium");
        public static Font Tiny => Body;

        private static Font Load(string path)
        {
            Font font = Resources.Load<Font>(path);
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            return font;
        }
    }

    /// <summary>
    /// Central UI theme from the UI redesign specification: every colour and type size lives
    /// here instead of being hard-coded per screen. The project builds uGUI at runtime, so this
    /// is a static theme instead of a UITheme ScriptableObject asset (deviation noted in report).
    /// </summary>
    public static class UiTheme
    {
        // Reference canvas and motion.
        public const float RefWidth = 1920f;
        public const float RefHeight = 1080f;
        public const float SafeInset = 0.05f;
        public const float PanelFade = 0.15f;
        public const float ButtonFocusFade = 0.08f;
        public const float TitleFade = 0.5f;
        public const float TitleSlide = 0.3f;

        // Type scale.
        public const int TitleSize = 96;
        public const int WaveCounterSize = 36;
        public const int ButtonSize = 28;
        public const int HealthNumberSize = 44;
        public const int BodySize = 24;
        public const int LabelSize = 18;
        public const int MinSize = 16;

        // Palette.
        public static readonly Color PanelHex = Hex(0x0B0F16);
        public static readonly Color PanelFill = Hex(0x0B0F16, 0.70f);
        public static readonly Color PanelFillStrong = Hex(0x0B0F16, 0.85f);
        public static readonly Color PanelBorder = Hex(0x27E0FF, 0.35f);
        public static readonly Color TextPrimary = Hex(0xE8F6FF);
        public static readonly Color TextSecondary = Hex(0xA9BFCC);
        public static readonly Color Cyan = Hex(0x27E0FF);
        public static readonly Color Orange = Hex(0xFF8A1E);
        public static readonly Color HealthGreen = Hex(0x4CFF7A);
        public static readonly Color CautionYellow = Hex(0xF2C230);
        public static readonly Color DangerRed = Hex(0xFF4B4B);
        public static readonly Color Disabled = Hex(0x5A6672);
        public static readonly Color DimScreen = Hex(0x05070B);

        // Sample / control surfaces.
        public static readonly Color KeycapFill = new Color(0.075f, 0.10f, 0.14f, 0.96f);
        public static readonly Color KeycapBorder = Hex(0xA9BFCC, 0.62f);
        public static readonly Color TrackFill = new Color(1f, 1f, 1f, 0.20f);

        public static Color Hex(int rgb, float alpha = 1f)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);
        }

        public static Color WithAlpha(Color c, float a)
        {
            return new Color(c.r, c.g, c.b, a);
        }

        /// <summary>Composites a translucent overlay colour over the dark panel base.</summary>
        public static Color OverPanel(Color top, float topAlpha, float alpha = 0.95f)
        {
            float k = 1f - topAlpha;
            return new Color(top.r * topAlpha + PanelHex.r * k, top.g * topAlpha + PanelHex.g * k,
                top.b * topAlpha + PanelHex.b * k, alpha);
        }
    }

    public enum UiButtonKind
    {
        Primary,
        Secondary,
        Danger,
        Slider,
        Toggle
    }

    /// <summary>Navigation entry for menus: styled button, slider row or toggle row.</summary>
    public class UiButton
    {
        public RectTransform Rect;
        public Image Background;
        public Image Border;
        public Image Accent;
        public Text Label;
        public Action Action;
        public string BaseLabel;
        public UiButtonKind Kind = UiButtonKind.Secondary;
        public bool Disabled;
        public UiSlider Slider;
        public UiToggle Toggle;
    }

    public class UiSlider
    {
        public RectTransform Track;
        public Image Fill;
        public Image Knob;
        public Text Value;
        public Text Label;
        public float Value01;
        public Action<float> OnChanged;
    }

    public class UiToggle
    {
        public Image TrackBack;
        public Image TrackFrame;
        public Image Knob;
        public Text Value;
        public Text Label;
        public bool ValueOn;
        public Action<bool> OnChanged;
    }
}
