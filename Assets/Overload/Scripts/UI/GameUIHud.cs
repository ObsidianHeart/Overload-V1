using UnityEngine;
using UnityEngine.UI;

namespace Overload
{
    /// <summary>HUD half of GameUI: every HUD group sits on a panel inside the 5% safe area.</summary>
    public partial class GameUI
    {
        private CanvasGroup _hudGroup;
        private GameObject _hudRoot;
        private RectTransform _hudSafe;
        private float _hudTargetAlpha = 1f;
        private float _firstPlayTime = -1f;

        // Health panel (bottom-left, 520 x 96).
        private Image _hpBorder;
        private Image _hpFill;
        private Image _hpTrail;
        private Text _hpText;
        private float _hpTarget01 = 1f;
        private float _hpShown01 = 1f;
        private float _hpTrail01 = 1f;
        private float _hpTrailDelay = 0f;
        private RectTransform _hpPanel;

        // Shockwave charge (bottom-centre, 480 x 16, 10 segments).
        private Image _chargeGlow;
        private readonly Image[] _chargeSegments = new Image[10];
        private Text _chargeReady;
        private float _chargeTarget01;
        private float _chargeShown01;

        // Wave panel (top-right, 300 x 110).
        private Text _waveText;
        private Text _timerText;
        private Text _hostileText;
        private float _lastTimerValue = -1f;

        // Boss bar (top-centre, wave 5 only, 800 x 18).
        private GameObject _bossRoot;
        private RectTransform _bossRect;
        private CanvasGroup _bossGroup;
        private Image _bossFill;
        private float _bossTarget01 = 1f;
        private float _bossShown01 = 1f;
        private float _bossSlide;

        // Effect icons (64 x 64, 12 px apart, 16 px above the health panel).
        private const int EffectIconCount = 3;
        private const float EffectIconStep = 76f;
        private PlayerEffects _effects;
        private readonly EffectIcon[] _effectIcons = new EffectIcon[EffectIconCount];
        private RectTransform _grenadeKeycap;

        private class EffectIcon
        {
            public GameObject Root;
            public RectTransform Rect;
            public CanvasGroup Group;
            public Image Ring;
            public Text Value;
            public bool Shown;
            public float Pop;
        }

        // Danger line above the hints.
        private GameObject _dangerRoot;
        private CanvasGroup _dangerGroup;
        private Image _dangerBorder;
        private Text _dangerText;
        private float _dangerTimer;
        private Color _dangerColor = UiTheme.Orange;

        // Control hints row (first 20 s of a session).
        private RectTransform _hintsRow;
        private RectTransform _chargeRect;
        private float _hudSafeWidth = -1f;
        private const float HintsRowHalfWidth = 334f;

        // Wave banner (140 px band at y 230..370, centre 300).
        private CanvasGroup _announceGroup;
        private Text _announceTitle;
        private Text _announceSub;
        private float _announceTimer;
        private float _announceDuration;
        private const float AnnounceFade = 0.2f;

        // First-person overlay.
        private GameObject _crosshairRoot;
        private GameObject _hitMarkerRoot;
        private CanvasGroup _hitMarkerGroup;
        private float _hitMarkerTimer;
        private const int MaxEnemyArrows = 8;
        private const float ArrowRadius = 260f;
        private readonly Image[] _enemyArrows = new Image[MaxEnemyArrows];
        private readonly EnemyBase[] _arrowEnemies = new EnemyBase[MaxEnemyArrows];
        private readonly float[] _arrowLife = new float[MaxEnemyArrows];

        // ------------------------------------------------------------------ build
        private void BuildHud()
        {
            _hudRoot = CreateRect("HUD", _canvas.transform).gameObject;
            Stretch((RectTransform)_hudRoot.transform);
            _hudGroup = _hudRoot.AddComponent<CanvasGroup>();
            _hudGroup.alpha = 0f;
            _hudGroup.interactable = false;
            _hudGroup.blocksRaycasts = false;

            // Every HUD group is anchored inside the 5% safe area; the wave banner and reticle
            // stay full-canvas inside the same fading group.
            _hudSafe = CreateRect("HUD Safe Area", _hudRoot.transform);
            _hudSafe.anchorMin = new Vector2(UiTheme.SafeInset, UiTheme.SafeInset);
            _hudSafe.anchorMax = new Vector2(1f - UiTheme.SafeInset, 1f - UiTheme.SafeInset);
            _hudSafe.offsetMin = Vector2.zero;
            _hudSafe.offsetMax = Vector2.zero;

            BuildHealthPanel();
            BuildEffectIcons();
            BuildChargeBlock();
            BuildWavePanel();
            BuildBossBar();
            BuildDanger();
            BuildHints();
            BuildTips();
            BuildAnnouncement();
            BuildFirstPersonOverlay();
        }

        private void BuildHealthPanel()
        {
            RectTransform panel = CreatePanel(_hudSafe, "Health Panel", new Vector2(0f, 0f), new Vector2(0f, 0f),
                Vector2.zero, new Vector2(520f, 96f), 0.70f, out _hpBorder);
            _hpPanel = panel;

            Text label = CreateText(panel, "Label", "HULL INTEGRITY", UiTheme.LabelSize, UiTheme.TextSecondary,
                TextAnchor.MiddleLeft, UiFonts.Hud);
            Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -12f),
                new Vector2(320f, 24f));

            _hpText = CreateText(panel, "Value", "100", UiTheme.HealthNumberSize, UiTheme.HealthGreen,
                TextAnchor.MiddleRight, UiFonts.Hud);
            _hpText.fontStyle = FontStyle.Bold;
            Place(_hpText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -4f),
                new Vector2(160f, 52f));

            RectTransform trackRect = CreateRect("Bar Track", panel);
            Place(trackRect, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 14f), new Vector2(360f, 20f));
            var track = trackRect.gameObject.AddComponent<Image>();
            track.sprite = UiSprites.Bar;
            track.type = Image.Type.Sliced;
            track.color = UiTheme.TrackFill;
            track.raycastTarget = false;

            _hpTrail = CreateFilledImage(trackRect, "Trail", new Color(1f, 0.90f, 0.84f, 0.85f), UiSprites.White,
                Image.FillMethod.Horizontal, true, 0);
            StretchInset(_hpTrail.rectTransform, 2f);
            _hpTrail.fillAmount = 1f;

            _hpFill = CreateFilledImage(trackRect, "Fill", UiTheme.HealthGreen, UiSprites.White,
                Image.FillMethod.Horizontal, true, 0);
            StretchInset(_hpFill.rectTransform, 2f);
            _hpFill.fillAmount = 1f;
        }

        private static void StretchInset(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        private void BuildEffectIcons()
        {
            RectTransform row = CreateRect("Effects", _hudSafe);
            Place(row, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 96f + 16f), new Vector2(272f, 64f));

            _effectIcons[0] = BuildEffectIcon(row, "Shield", 0f, GameColors.ShieldBlue, UiSprites.Hexagon);
            _effectIcons[1] = BuildEffectIcon(row, "Buffer", EffectIconStep, GameColors.BufferPurple, UiSprites.Bolt);
            _effectIcons[2] = BuildEffectIcon(row, "Grenade", EffectIconStep * 2f, GameColors.StunYellow,
                UiSprites.Canister);

            _grenadeKeycap = CreateKeycap(row, "G", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(EffectIconStep * 2f + 64f + 8f, 12f));
            _grenadeKeycap.gameObject.SetActive(false);
        }

        private EffectIcon BuildEffectIcon(Transform parent, string name, float x, Color tint, Sprite glyphSprite)
        {
            RectTransform root = CreateRect(name + " Icon", parent);
            Place(root, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(x, 0f), new Vector2(64f, 64f));
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            var back = root.gameObject.AddComponent<Image>();
            back.sprite = UiSprites.Panel;
            back.type = Image.Type.Sliced;
            back.color = UiTheme.WithAlpha(UiTheme.PanelHex, 0.86f);
            back.raycastTarget = false;

            Image frame = CreateImage(root, "Border", UiTheme.PanelBorder, UiSprites.Frame, Image.Type.Sliced);
            Stretch(frame.rectTransform);

            Image track = CreateImage(root, "Ring Track", new Color(1f, 1f, 1f, 0.16f), UiSprites.Ring);
            Stretch(track.rectTransform);

            Image ring = CreateFilledImage(root, "Ring", tint, UiSprites.Ring, Image.FillMethod.Radial360, false,
                (int)Image.Origin360.Top);
            ring.fillAmount = 1f;
            Stretch(ring.rectTransform);

            Image glyph = CreateImage(root, name + " Glyph", tint, glyphSprite);
            Place(glyph.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f),
                new Vector2(28f, 28f));

            Text value = CreateText(root, "Value", "", 18, UiTheme.TextPrimary, TextAnchor.MiddleCenter, UiFonts.Hud);
            Place(value.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f),
                new Vector2(60f, 22f));

            root.gameObject.SetActive(false);
            return new EffectIcon { Root = root.gameObject, Rect = root, Group = group, Ring = ring, Value = value };
        }

        private void BuildChargeBlock()
        {
            _chargeRect = CreateRect("Charge", _hudSafe);
            RectTransform group = _chargeRect;
            Place(group, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(480f, 64f));

            _chargeGlow = CreateImage(group, "Glow", UiTheme.WithAlpha(UiTheme.Cyan, 0f), UiSprites.Bar,
                Image.Type.Sliced);
            Place(_chargeGlow.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f),
                new Vector2(484f, 18f));

            Image back = CreateImage(group, "Bar Back", UiTheme.WithAlpha(UiTheme.PanelHex, 0.86f), UiSprites.Bar,
                Image.Type.Sliced);
            Place(back.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f),
                new Vector2(480f, 16f));

            const float inset = 2f;
            const float gap = 3f;
            float segWidth = (480f - inset * 2f - gap * 9f) / 10f;
            for (int i = 0; i < _chargeSegments.Length; i++)
            {
                Image seg = CreateFilledImage(group, "Segment " + i, UiTheme.Cyan, UiSprites.White,
                    Image.FillMethod.Horizontal, true, 0);
                Place(seg.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(inset + i * (segWidth + gap), 2f), new Vector2(segWidth, 12f));
                seg.fillAmount = 0f;
                _chargeSegments[i] = seg;
            }

            Text label = CreateText(group, "Label", "SHOCKWAVE", UiTheme.LabelSize, UiTheme.TextSecondary,
                TextAnchor.MiddleLeft, UiFonts.Hud);
            Place(label.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0.5f), new Vector2(0f, 36f),
                new Vector2(220f, 24f));

            _chargeReady = CreateText(group, "Ready", "", 20, Color.white, TextAnchor.MiddleRight, UiFonts.Hud);
            Place(_chargeReady.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0.5f), new Vector2(-48f, 36f),
                new Vector2(180f, 24f));

            CreateKeycap(group, "Mouse", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 16f),
                20, 40f, UiSprites.Mouse);
        }

        private void BuildWavePanel()
        {
            Image border;
            RectTransform panel = CreatePanel(_hudSafe, "Wave Panel", new Vector2(1f, 1f), new Vector2(1f, 1f),
                Vector2.zero, new Vector2(300f, 110f), 0.70f, out border);

            _waveText = CreateText(panel, "Wave", "WAVE 1 / 5", UiTheme.WaveCounterSize, UiTheme.TextPrimary,
                TextAnchor.MiddleLeft, UiFonts.Title);
            Place(_waveText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -10f),
                new Vector2(268f, 46f));

            _timerText = CreateText(panel, "Timer", "00:00.0", 24, UiTheme.TextPrimary, TextAnchor.MiddleLeft,
                UiFonts.Hud);
            Place(_timerText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 14f),
                new Vector2(126f, 28f));

            _hostileText = CreateText(panel, "Hostiles", "HOSTILES 0", 20, UiTheme.TextSecondary,
                TextAnchor.MiddleRight, UiFonts.Hud);
            Place(_hostileText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-42f, 14f),
                new Vector2(140f, 28f));

            Image icon = CreateImage(panel, "Hostile Icon", UiTheme.TextSecondary, UiSprites.Diamond);
            Place(icon.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-16f, 18f),
                new Vector2(20f, 20f));
        }

        private void BuildBossBar()
        {
            _bossRoot = CreateRect("Boss Bar", _hudSafe).gameObject;
            _bossRect = (RectTransform)_bossRoot.transform;
            Place(_bossRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 48f), new Vector2(800f, 54f));
            _bossGroup = _bossRoot.AddComponent<CanvasGroup>();
            _bossGroup.alpha = 0f;
            _bossGroup.interactable = false;
            _bossGroup.blocksRaycasts = false;

            Text bossName = CreateText(_bossRect, "Name", "CORE WARDEN", 24, UiTheme.TextPrimary,
                TextAnchor.MiddleCenter, UiFonts.Title);
            Place(bossName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero,
                new Vector2(800f, 30f));

            Image back = CreateImage(_bossRect, "Back", UiTheme.WithAlpha(UiTheme.PanelHex, 0.86f), UiSprites.Bar,
                Image.Type.Sliced);
            Place(back.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 9f),
                new Vector2(800f, 18f));

            _bossFill = CreateFilledImage(back.transform, "Fill", UiTheme.DangerRed, UiSprites.White,
                Image.FillMethod.Horizontal, true, 0);
            StretchInset(_bossFill.rectTransform, 2f);
            _bossFill.fillAmount = 1f;

            // Notch at 50% where phase 2 starts.
            Image notch = CreateImage(back.transform, "Notch", new Color(1f, 1f, 1f, 0.85f), UiSprites.White);
            Place(notch.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(2f, 22f));

            _bossRoot.SetActive(false);
        }

        private void BuildDanger()
        {
            Image border;
            _dangerRoot = CreatePanel(_hudSafe, "Danger", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 112f), new Vector2(640f, 44f), 0.80f, out border).gameObject;
            _dangerBorder = border;
            _dangerGroup = _dangerRoot.AddComponent<CanvasGroup>();
            _dangerGroup.alpha = 0f;
            _dangerGroup.interactable = false;
            _dangerGroup.blocksRaycasts = false;
            _dangerText = CreateText(_dangerRoot.transform, "Text", "", 24, UiTheme.Orange, TextAnchor.MiddleCenter,
                UiFonts.Hud);
            Stretch(_dangerText.rectTransform);
            _dangerText.rectTransform.offsetMin = new Vector2(16f, 0f);
            _dangerText.rectTransform.offsetMax = new Vector2(-16f, 0f);
            _dangerBorder.color = UiTheme.PanelBorder;
            _dangerRoot.SetActive(false);
        }

        private void BuildHints()
        {
            _hintsRow = CreateRect("Control Hints", _hudSafe);
            Place(_hintsRow, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 66f), new Vector2(820f, 56f));

            string[][] groups =
            {
                new[] { "W", "A", "S", "D" },
                new[] { "LMB" },
                new[] { "RMB" },
                new[] { "SPACE" },
                new[] { "G" },
                new[] { "V" },
                new[] { "ESC" }
            };
            string[] labels = { "Move", "Strike", "Shockwave", "Dash", "Throw", "View", "Pause" };
            
            const float height = 46f;
            const int fontSize = 24;
            const int labelSize = 20;
            const float keyGap = 4f;
            const float groupGap = 18f;
            
            // Calculate total width with labels (the RMB key is shown as a square mouse icon).
            float total = 0f;
            for (int g = 0; g < groups.Length; g++)
            {
                float groupWidth = 0f;
                for (int k = 0; k < groups[g].Length; k++)
                {
                    groupWidth += groups[g][k] == "RMB" ? height : KeycapWidth(groups[g][k], height, fontSize);
                    if (k < groups[g].Length - 1)
                    {
                        groupWidth += keyGap;
                    }
                }
                total += groupWidth;
                if (g < groups.Length - 1)
                {
                    total += groupGap;
                }
            }

            float x = -total * 0.5f;
            for (int g = 0; g < groups.Length; g++)
            {
                float groupWidth = 0f;
                for (int k = 0; k < groups[g].Length; k++)
                {
                    groupWidth += groups[g][k] == "RMB" ? height : KeycapWidth(groups[g][k], height, fontSize);
                    if (k < groups[g].Length - 1)
                    {
                        groupWidth += keyGap;
                    }
                }
                
                float groupStartX = x;
                for (int k = 0; k < groups[g].Length; k++)
                {
                    string key = groups[g][k];
                    // The shockwave hint shows a mouse icon instead of the "RMB" text so it is
                    // clear to everyone what the right-click action is.
                    Sprite icon = key == "RMB" ? UiSprites.Mouse : null;
                    float width = icon != null ? height : KeycapWidth(key, height, fontSize);
                    CreateKeycap(_hintsRow, key, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x, 4f),
                        fontSize, height, icon);
                    x += width + keyGap;
                }
                
                // Add label below the key group.
                Text label = CreateText(_hintsRow, labels[g] + " Label", labels[g], labelSize, 
                    UiTheme.TextSecondary, TextAnchor.MiddleCenter, UiFonts.Hud);
                Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 
                    new Vector2(groupStartX + groupWidth * 0.5f - keyGap * 0.5f, -16f),
                    new Vector2(groupWidth + 20f, 20f));
                
                x += groupGap - keyGap;
            }
            _hintsRow.gameObject.SetActive(false);
        }

        private void BuildAnnouncement()
        {
            RectTransform root = CreateRect("Announcement", _hudRoot.transform);
            // Top-anchored so the band centre sits 300 px below the top edge on every aspect
            // ratio and can never meet the boss bar on 21:9 screens.
            root.anchorMin = new Vector2(0f, 1f);
            root.anchorMax = new Vector2(1f, 1f);
            root.pivot = new Vector2(0.5f, 1f);
            root.anchoredPosition = new Vector2(0f, -230f);
            root.sizeDelta = new Vector2(0f, 140f);
            _announceGroup = root.gameObject.AddComponent<CanvasGroup>();
            _announceGroup.alpha = 0f;
            _announceGroup.interactable = false;
            _announceGroup.blocksRaycasts = false;

            Image band = CreateImage(root, "Band", new Color(0.02f, 0.027f, 0.043f, 0.55f));
            Stretch(band.rectTransform);

            Image topRule = CreateImage(root, "Top Rule", UiTheme.WithAlpha(UiTheme.Cyan, 0.35f));
            RectTransform tr = topRule.rectTransform;
            tr.anchorMin = new Vector2(0f, 1f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.pivot = new Vector2(0.5f, 1f);
            tr.offsetMin = new Vector2(0f, -1f);
            tr.offsetMax = new Vector2(0f, 0f);

            Image bottomRule = CreateImage(root, "Bottom Rule", UiTheme.WithAlpha(UiTheme.Cyan, 0.35f));
            RectTransform br = bottomRule.rectTransform;
            br.anchorMin = new Vector2(0f, 0f);
            br.anchorMax = new Vector2(1f, 0f);
            br.pivot = new Vector2(0.5f, 0f);
            br.offsetMin = new Vector2(0f, 0f);
            br.offsetMax = new Vector2(0f, 1f);

            _announceTitle = CreateText(root, "Title", "", UiTheme.TitleSize, Color.white, TextAnchor.MiddleCenter,
                UiFonts.Title);
            Place(_announceTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f),
                new Vector2(1600f, 104f));

            _announceSub = CreateText(root, "Subtitle", "", 32, UiTheme.Cyan, TextAnchor.MiddleCenter, UiFonts.Hud);
            Place(_announceSub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -102f),
                new Vector2(1600f, 36f));
        }

        private void BuildFirstPersonOverlay()
        {
            // Off-screen enemy arrows on a 260 px ring, drawn BEFORE HUD safe area so they go behind hints.
            RectTransform arrowRoot = CreateRect("Enemy Arrows", _hudRoot.transform);
            Stretch(arrowRoot);
            for (int i = 0; i < MaxEnemyArrows; i++)
            {
                Image arrow = CreateImage(arrowRoot, "Enemy Arrow " + i, UiTheme.Orange, UiSprites.Arrow);
                Place(arrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(36f, 36f));
                arrow.gameObject.SetActive(false);
                _enemyArrows[i] = arrow;
            }

            // Reticle: 28 px ring + 6 px dot, white at 80% with dark 1 px outlines.
            _crosshairRoot = CreateRect("Crosshair", _hudRoot.transform).gameObject;
            RectTransform crossRect = (RectTransform)_crosshairRoot.transform;
            Place(crossRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f));

            Image ringOutline = CreateImage(crossRect, "Ring Outline", new Color(0f, 0f, 0f, 0.55f), UiSprites.Ring);
            Place(ringOutline.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(32f, 32f));
            Image ring = CreateImage(crossRect, "Ring", new Color(1f, 1f, 1f, 0.80f), UiSprites.Ring);
            Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(28f, 28f));
            Image dotOutline = CreateImage(crossRect, "Dot Outline", new Color(0f, 0f, 0f, 0.55f));
            Place(dotOutline.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(8f, 8f));
            Image dot = CreateImage(crossRect, "Dot", new Color(1f, 1f, 1f, 0.95f));
            Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(6f, 6f));

            _hitMarkerRoot = CreateRect("Hit Marker", crossRect).gameObject;
            Stretch((RectTransform)_hitMarkerRoot.transform);
            _hitMarkerGroup = _hitMarkerRoot.AddComponent<CanvasGroup>();
            _hitMarkerGroup.interactable = false;
            _hitMarkerGroup.blocksRaycasts = false;
            for (int i = 0; i < 2; i++)
            {
                float angle = i == 0 ? 45f : -45f;
                Image outline = CreateImage(_hitMarkerRoot.transform, "Hit Outline " + i,
                    new Color(0f, 0f, 0f, 0.6f));
                Place(outline.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(3f, 24f));
                outline.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                Image bar = CreateImage(_hitMarkerRoot.transform, "Hit Bar " + i, Color.white);
                Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(1.6f, 24f));
                bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
            _hitMarkerRoot.SetActive(false);

            _crosshairRoot.SetActive(false);
        }

        private void UpdateSafeLayout()
        {
            if (_hudSafe == null)
            {
                return;
            }
            float safeWidth = _hudSafe.rect.width;
            if (Mathf.Abs(safeWidth - _hudSafeWidth) < 0.5f)
            {
                return;
            }
            _hudSafeWidth = safeWidth;
            // On narrower aspect ratios (16:10, 4:3) nudge the bottom-centre column right so the
            // charge bar, hints row and danger line never run under the health panel.
            // Updated HintsRowHalfWidth for wider hints with labels.
            const float HintsRowHalfWidth = 410f;
            float shift = Mathf.Max(0f, 530f + HintsRowHalfWidth - safeWidth * 0.5f);
            if (_chargeRect != null)
            {
                _chargeRect.anchoredPosition = new Vector2(shift, 0f);
            }
            if (_hintsRow != null)
            {
                _hintsRow.anchoredPosition = new Vector2(shift, 66f);
            }
            if (_dangerRoot != null)
            {
                ((RectTransform)_dangerRoot.transform).anchoredPosition = new Vector2(shift, 112f);
            }
        }

        // ------------------------------------------------------------------ per-frame HUD update
        private void UpdateHud(float dt)
        {
            if (_hudRoot == null || !_hudRoot.activeSelf)
            {
                return;
            }

            UpdateSafeLayout();
            // First person: scale the lower HUD (hull panel + charge bar) and drop the transient
            // key-hint bar so the lower view stays clear. Third person is unchanged.
            bool fp = _shownState == GameState.Playing && _ctx.CameraRig != null &&
                _ctx.CameraRig.IsFirstPerson;
            float fpScale = fp ? 0.85f : 1f;
            if (_hpPanel != null && _hpPanel.localScale.x != fpScale)
            {
                _hpPanel.localScale = Vector3.one * fpScale;
            }
            if (_chargeRect != null && _chargeRect.localScale.x != fpScale)
            {
                _chargeRect.localScale = Vector3.one * fpScale;
            }
            // First person: drop the transient key-hint bar so the lower view stays clear.
            // Third person keeps it; UpdateHints re-enables it when not in FP.
            if (fp && _hintsRow != null && _hintsRow.gameObject.activeInHierarchy)
            {
                _hintsRow.gameObject.SetActive(false);
            }
            _hudGroup.alpha = Mathf.MoveTowards(_hudGroup.alpha, _hudTargetAlpha, dt / UiTheme.PanelFade);

            // Health: fill eases toward target, pale trail waits 0.6 s then drains.
            _hpShown01 = Mathf.MoveTowards(_hpShown01, _hpTarget01, dt * 3f);
            if (_hpTrailDelay > 0f)
            {
                _hpTrailDelay -= dt;
            }
            else
            {
                _hpTrail01 = Mathf.MoveTowards(_hpTrail01, _hpShown01, dt * 1.6f);
            }
            if (_hpTrail01 < _hpShown01)
            {
                _hpTrail01 = _hpShown01;
            }
            _hpFill.fillAmount = _hpShown01;
            _hpTrail.fillAmount = _hpTrail01;

            Color hpColor = HealthColor(_hpTarget01);
            if (_hpTarget01 > 0f && _hpTarget01 < 0.25f)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(_uiTime * Mathf.PI * 2f); // 1 Hz
                hpColor = Color.Lerp(UiTheme.DangerRed, new Color(1f, 0.72f, 0.70f, 1f), pulse * 0.8f);
                _hpBorder.color = Color.Lerp(UiTheme.PanelBorder, UiTheme.WithAlpha(UiTheme.DangerRed, 0.8f),
                    0.35f + pulse * 0.65f);
            }
            else
            {
                _hpBorder.color = UiTheme.PanelBorder;
            }
            _hpFill.color = hpColor;
            _hpText.color = hpColor;

            // Charge: ten segments, 1 Hz glow + READY at full.
            _chargeShown01 = Mathf.MoveTowards(_chargeShown01, _chargeTarget01, dt * 6f);
            bool full = _chargeTarget01 >= 0.999f;
            float glow = 0.5f + 0.5f * Mathf.Sin(_uiTime * Mathf.PI * 2f);
            Color segColor = full ? Color.Lerp(UiTheme.Cyan, Color.white, 0.30f + glow * 0.65f) : UiTheme.Cyan;
            for (int i = 0; i < _chargeSegments.Length; i++)
            {
                _chargeSegments[i].fillAmount = Mathf.Clamp01(_chargeShown01 * 10f - i);
                _chargeSegments[i].color = segColor;
            }
            _chargeGlow.color = UiTheme.WithAlpha(UiTheme.Cyan, full ? 0.10f + glow * 0.26f : 0f);
            _chargeReady.color = new Color(1f, 1f, 1f, full ? 0.70f + glow * 0.30f : 0.5f);

            // Boss bar: slide-in 0.4 s, eased fill, orange below 50%.
            if (_bossRoot != null && _bossRoot.activeSelf)
            {
                _bossSlide = Mathf.MoveTowards(_bossSlide, 1f, dt / 0.4f);
                float ease = Mathf.SmoothStep(0f, 1f, _bossSlide);
                _bossRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(48f, 0f, ease));
                _bossGroup.alpha = ease;
                _bossShown01 = Mathf.MoveTowards(_bossShown01, _bossTarget01, dt * 4f);
                _bossFill.fillAmount = _bossShown01;
                _bossFill.color = _bossTarget01 <= 0.5f ? UiTheme.Orange : UiTheme.DangerRed;
            }

            UpdateEffectIcons();
            UpdateDanger(dt);
            UpdateAnnouncement(dt);
            UpdateHints();
            UpdateTips(dt);
            UpdateFirstPersonOverlay();
        }

        private static Color HealthColor(float t)
        {
            if (t > 0.5f)
            {
                return UiTheme.HealthGreen;
            }
            return t >= 0.25f ? UiTheme.CautionYellow : UiTheme.DangerRed;
        }

        // ------------------------------------------------------------------ effect icons
        public void BindEffects(PlayerEffects effects)
        {
            if (_effects != null)
            {
                _effects.Changed -= RefreshEffectIcons;
            }
            _effects = effects;
            if (_effects != null)
            {
                _effects.Changed += RefreshEffectIcons;
            }
            RefreshEffectIcons();
        }

        private void OnDestroy()
        {
            if (_effects != null)
            {
                _effects.Changed -= RefreshEffectIcons;
            }
        }

        private void RefreshEffectIcons()
        {
            UpdateEffectIcons();
        }

        private void HideEffectIcons()
        {
            for (int i = 0; i < _effectIcons.Length; i++)
            {
                EffectIcon icon = _effectIcons[i];
                if (icon == null)
                {
                    continue;
                }
                icon.Shown = false;
                icon.Pop = 0f;
                if (icon.Root.activeSelf)
                {
                    icon.Root.SetActive(false);
                }
            }
            if (_grenadeKeycap != null && _grenadeKeycap.gameObject.activeSelf)
            {
                _grenadeKeycap.gameObject.SetActive(false);
            }
        }

        private void UpdateEffectIcons()
        {
            if (_effectIcons[0] == null)
            {
                return;
            }
            bool playing = _shownState == GameState.Playing || _shownState == GameState.Paused;
            PlayerEffects fx = playing ? _effects : null;

            bool shieldOn = fx != null && fx.Shield > 0.01f;
            RefreshEffectIcon(_effectIcons[0], shieldOn, fx != null ? fx.ShieldFraction : 0f,
                fx != null ? Mathf.CeilToInt(fx.Shield).ToString() : "", fx != null && fx.ShieldRemaining <= 3f,
                GameColors.ShieldBlue);

            bool bufferOn = fx != null && fx.BufferActive;
            RefreshEffectIcon(_effectIcons[1], bufferOn, fx != null ? fx.BufferFraction : 0f,
                fx != null ? fx.BufferRemaining.ToString("0.0") : "", fx != null && fx.BufferRemaining <= 3f,
                GameColors.BufferPurple);

            bool grenadeOn = fx != null && fx.Grenades > 0;
            float grenadeRing = fx != null && fx.Grenades >= PlayerEffects.MaxGrenades ? 1f : 0.55f;
            RefreshEffectIcon(_effectIcons[2], grenadeOn, grenadeRing, fx != null ? "x" + fx.Grenades : "", false,
                GameColors.StunYellow);

            if (_grenadeKeycap != null && _grenadeKeycap.gameObject.activeSelf != grenadeOn)
            {
                _grenadeKeycap.gameObject.SetActive(grenadeOn);
            }
        }

        private void RefreshEffectIcon(EffectIcon icon, bool on, float ring01, string value, bool blink, Color tint)
        {
            if (icon.Shown != on)
            {
                icon.Shown = on;
                if (on)
                {
                    icon.Pop = 0f;
                    icon.Root.SetActive(true);
                }
                else
                {
                    icon.Root.SetActive(false);
                }
            }
            if (!on)
            {
                return;
            }
            icon.Pop = Mathf.MoveTowards(icon.Pop, 1f, Time.unscaledDeltaTime / 0.2f);
            float ease = Mathf.SmoothStep(0f, 1f, icon.Pop);
            float scale = Mathf.Lerp(0.65f, 1f, ease);
            icon.Rect.localScale = new Vector3(scale, scale, 1f);
            float alpha = ease;
            if (blink)
            {
                alpha *= 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 16f));
            }
            icon.Group.alpha = alpha;
            icon.Ring.fillAmount = Mathf.Clamp01(ring01);
            icon.Ring.color = tint;
            if (icon.Value.text != value)
            {
                icon.Value.text = value;
            }
        }

        // ------------------------------------------------------------------ danger + hints
        private void UpdateDanger(float dt)
        {
            if (_dangerTimer <= 0f)
            {
                return;
            }
            _dangerTimer -= dt;
            if (_dangerTimer <= 0f)
            {
                _dangerTimer = 0f;
                _dangerGroup.alpha = 0f;
                _dangerText.text = "";
                if (_dangerRoot.activeSelf)
                {
                    _dangerRoot.SetActive(false);
                }
                return;
            }
            _dangerGroup.alpha = Mathf.Clamp01(_dangerTimer / 0.15f);
            float blink = 0.78f + 0.22f * (0.5f + 0.5f * Mathf.Sin(_uiTime * 9f));
            _dangerText.color = UiTheme.WithAlpha(_dangerColor, blink);
        }

        private void UpdateHints()
        {
            if (_hintsRow == null)
            {
                return;
            }
            bool show = _shownState == GameState.Playing && _firstPlayTime >= 0f && (_uiTime - _firstPlayTime) < 20f;
            if (_hintsRow.gameObject.activeSelf != show)
            {
                _hintsRow.gameObject.SetActive(show);
            }
        }

        // ------------------------------------------------------------------ wave banner
        private void UpdateAnnouncement(float dt)
        {
            if (_announceTimer <= 0f)
            {
                return;
            }
            // Hold the wave banner while a contextual tip is on screen so it never covers the tip.
            if (_tipCurrentId != null || _tipQueue.Count > 0)
            {
                _announceGroup.alpha = 0f;
                return;
            }
            _announceTimer -= dt;
            if (_announceTimer <= 0f)
            {
                _announceTimer = 0f;
                _announceGroup.alpha = 0f;
                _announceTitle.text = "";
                _announceSub.text = "";
                return;
            }
            float elapsed = _announceDuration - _announceTimer;
            float fadeIn = Mathf.Clamp01(elapsed / AnnounceFade);
            float fadeOut = Mathf.Clamp01(_announceTimer / AnnounceFade);
            _announceGroup.alpha = Mathf.Min(fadeIn, fadeOut);
        }

        // ------------------------------------------------------------------ first-person overlay
        private void UpdateFirstPersonOverlay()
        {
            if (_shownState == GameState.Paused)
            {
                return; // freeze reticle and arrows so they fade out with the HUD
            }
            bool fp = _shownState == GameState.Playing && _ctx.CameraRig != null && _ctx.CameraRig.IsFirstPerson;
            if (_crosshairRoot.activeSelf != fp)
            {
                _crosshairRoot.SetActive(fp);
            }
            if (!fp)
            {
                ReleaseAllArrows();
                if (_hitMarkerTimer > 0f || _hitMarkerRoot.activeSelf)
                {
                    _hitMarkerTimer = 0f;
                    _hitMarkerRoot.SetActive(false);
                }
                return;
            }

            float dt = Time.unscaledDeltaTime;

            // X hit marker for 0.1 s after a landed hit.
            if (_hitMarkerTimer > 0f)
            {
                _hitMarkerTimer = Mathf.Max(0f, _hitMarkerTimer - dt);
                _hitMarkerGroup.alpha = Mathf.Clamp01(_hitMarkerTimer / 0.1f);
                if (_hitMarkerTimer <= 0f)
                {
                    _hitMarkerRoot.SetActive(false);
                }
            }

            Camera cam = _ctx.MainCamera;
            if (cam == null)
            {
                ReleaseAllArrows();
                return;
            }
            Vector3 playerPosition = _ctx.Player != null ? _ctx.Player.transform.position : Vector3.zero;
            var active = EnemyBase.Active;

            // 1. Bound arrows follow their enemy; fade out over 1 s when it is visible, dead or far away.
            for (int i = 0; i < MaxEnemyArrows; i++)
            {
                EnemyBase bound = _arrowEnemies[i];
                if (bound == null)
                {
                    continue;
                }
                Image arrow = _enemyArrows[i];
                bool alive = !bound.IsDead && bound.gameObject.activeInHierarchy &&
                             (bound.Center - playerPosition).sqrMagnitude <= 30f * 30f;
                if (alive && TryArrowDirection(cam, bound, out Vector2 dir))
                {
                    _arrowLife[i] = 1f;
                    arrow.rectTransform.anchoredPosition = dir * ArrowRadius;
                    arrow.rectTransform.localRotation =
                        Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
                    arrow.color = bound.IsTelegraphing ? UiTheme.DangerRed : UiTheme.Orange;
                    if (!arrow.gameObject.activeSelf)
                    {
                        arrow.gameObject.SetActive(true);
                    }
                }
                else
                {
                    _arrowLife[i] -= dt;
                    if (_arrowLife[i] <= 0f)
                    {
                        _arrowLife[i] = 0f;
                        _arrowEnemies[i] = null;
                        if (arrow.gameObject.activeSelf)
                        {
                            arrow.gameObject.SetActive(false);
                        }
                    }
                    else
                    {
                        Color c = arrow.color;
                        c.a = Mathf.Clamp01(_arrowLife[i]);
                        arrow.color = c;
                    }
                }
            }

            // 2. Bind free slots to off-screen enemies that do not have an arrow yet.
            for (int i = 0; i < active.Count; i++)
            {
                EnemyBase enemy = active[i];
                if (enemy == null || enemy.IsDead || !enemy.gameObject.activeInHierarchy)
                {
                    continue;
                }
                if ((enemy.Center - playerPosition).sqrMagnitude > 30f * 30f || IsArrowBound(enemy))
                {
                    continue;
                }
                if (!TryArrowDirection(cam, enemy, out Vector2 dir))
                {
                    continue;
                }
                int slot = FindFreeArrow();
                if (slot < 0)
                {
                    break;
                }
                _arrowEnemies[slot] = enemy;
                _arrowLife[slot] = 1f;
                Image arrow = _enemyArrows[slot];
                arrow.gameObject.SetActive(true);
                arrow.rectTransform.anchoredPosition = dir * ArrowRadius;
                arrow.rectTransform.localRotation =
                    Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
                arrow.color = enemy.IsTelegraphing ? UiTheme.DangerRed : UiTheme.Orange;
            }
        }

        private static bool TryArrowDirection(Camera cam, EnemyBase enemy, out Vector2 dir)
        {
            dir = Vector2.zero;
            Vector3 vp = cam.WorldToViewportPoint(enemy.Center);
            if (vp.z > 0f && vp.x > 0.06f && vp.x < 0.94f && vp.y > 0.08f && vp.y < 0.92f)
            {
                return false;
            }
            dir = vp.z > 0f
                ? new Vector2(vp.x - 0.5f, vp.y - 0.5f)
                : new Vector2(0.5f - vp.x, 0.5f - vp.y);
            if (dir.sqrMagnitude < 0.0001f)
            {
                dir = Vector2.up;
            }
            dir.Normalize();
            return true;
        }

        private bool IsArrowBound(EnemyBase enemy)
        {
            for (int i = 0; i < _arrowEnemies.Length; i++)
            {
                if (_arrowEnemies[i] == enemy)
                {
                    return true;
                }
            }
            return false;
        }

        private int FindFreeArrow()
        {
            for (int i = 0; i < _arrowEnemies.Length; i++)
            {
                if (_arrowEnemies[i] == null)
                {
                    return i;
                }
            }
            return -1;
        }

        private void ReleaseAllArrows()
        {
            for (int i = 0; i < _arrowEnemies.Length; i++)
            {
                _arrowEnemies[i] = null;
                _arrowLife[i] = 0f;
                if (_enemyArrows[i] != null && _enemyArrows[i].gameObject.activeSelf)
                {
                    _enemyArrows[i].gameObject.SetActive(false);
                }
            }
        }

        /// <summary>Shows the crosshair X hit marker for 0.1 s (first person only).</summary>
        public void FlashHitMarker()
        {
            if (_shownState != GameState.Playing || _ctx.CameraRig == null || !_ctx.CameraRig.IsFirstPerson ||
                _hitMarkerRoot == null)
            {
                return;
            }
            _hitMarkerTimer = 0.1f;
            _hitMarkerGroup.alpha = 1f;
            if (!_hitMarkerRoot.activeSelf)
            {
                _hitMarkerRoot.SetActive(true);
            }
        }

        // ------------------------------------------------------------------ public HUD API
        public void ResetHud()
        {
            _hpTarget01 = 1f;
            _hpShown01 = 1f;
            _hpTrail01 = 1f;
            _hpTrailDelay = 0f;
            if (_hpFill != null)
            {
                _hpFill.fillAmount = 1f;
                _hpFill.color = UiTheme.HealthGreen;
                _hpTrail.fillAmount = 1f;
                _hpBorder.color = UiTheme.PanelBorder;
                _hpText.text = Mathf.RoundToInt(GameConfig.PlayerMaxHealth).ToString();
                _hpText.color = UiTheme.HealthGreen;
            }

            _chargeTarget01 = 0f;
            _chargeShown01 = 0f;
            for (int i = 0; i < _chargeSegments.Length; i++)
            {
                if (_chargeSegments[i] != null)
                {
                    _chargeSegments[i].fillAmount = 0f;
                }
            }
            if (_chargeReady != null)
            {
                _chargeReady.text = "";
                _chargeReady.color = new Color(1f, 0.6f, 0.6f, 0.5f);
            }
            if (_chargeGlow != null)
            {
                _chargeGlow.color = UiTheme.WithAlpha(UiTheme.Cyan, 0f);
            }

            ShowBoss(false);
            _bossTarget01 = 1f;
            _bossShown01 = 1f;
            _bossSlide = 0f;

            _announceTimer = 0f;
            if (_announceGroup != null)
            {
                _announceGroup.alpha = 0f;
                _announceTitle.text = "";
                _announceSub.text = "";
            }

            _dangerTimer = 0f;
            if (_dangerRoot != null)
            {
                _dangerGroup.alpha = 0f;
                _dangerText.text = "";
                _dangerText.color = UiTheme.Orange;
                _dangerBorder.color = UiTheme.PanelBorder;
                if (_dangerRoot.activeSelf)
                {
                    _dangerRoot.SetActive(false);
                }
            }

            if (_waveText != null)
            {
                _waveText.text = "WAVE 1 / " + GameContent.Waves.Length;
                _hostileText.text = "HOSTILES 0";
                _timerText.text = "00:00.0";
                _lastTimerValue = -1f;
            }

            HideEffectIcons();
            _hitMarkerTimer = 0f;
            if (_hitMarkerRoot != null && _hitMarkerRoot.activeSelf)
            {
                _hitMarkerRoot.SetActive(false);
            }
            ReleaseAllArrows();
        }

        public void SetHealth(float current, float max)
        {
            if (_hpFill == null)
            {
                return;
            }
            float target = max <= 0f ? 0f : Mathf.Clamp01(current / max);
            if (target < _hpTarget01 - 0.001f)
            {
                _hpTrailDelay = 0.6f;
            }
            _hpTarget01 = target;
            string text = Mathf.CeilToInt(Mathf.Max(0f, current)).ToString();
            if (_hpText.text != text)
            {
                _hpText.text = text;
            }
        }

        public void SetCharge(float current, float max)
        {
            if (_chargeReady == null)
            {
                return;
            }
            _chargeTarget01 = max <= 0f ? 0f : Mathf.Clamp01(current / max);
            _chargeReady.text = _chargeTarget01 >= 0.999f ? "READY" : "";
        }

        public void SetWave(int wave, int total)
        {
            if (_waveText != null)
            {
                _waveText.text = "WAVE " + wave + " / " + total;
            }
        }

        public void SetEnemyCount(int count)
        {
            if (_hostileText != null)
            {
                _hostileText.text = "HOSTILES " + Mathf.Max(0, count);
            }
        }

        public void SetTimer(float seconds)
        {
            if (_timerText == null || Mathf.Abs(seconds - _lastTimerValue) < 0.05f)
            {
                return;
            }
            _lastTimerValue = seconds;
            _timerText.text = FormatTime(seconds);
        }

        public void ShowBoss(bool show)
        {
            if (_bossRoot == null)
            {
                return;
            }
            if (show)
            {
                _bossTarget01 = 1f;
                _bossShown01 = 1f;
                _bossSlide = 0f;
                _bossFill.fillAmount = 1f;
                _bossFill.color = UiTheme.DangerRed;
                _bossRect.anchoredPosition = new Vector2(0f, 48f);
                _bossGroup.alpha = 0f;
                if (!_bossRoot.activeSelf)
                {
                    _bossRoot.SetActive(true);
                }
            }
            else
            {
                _bossSlide = 0f;
                if (_bossRoot.activeSelf)
                {
                    _bossRoot.SetActive(false);
                }
            }
        }

        public void SetBossHealth(float current, float max)
        {
            if (_bossFill == null)
            {
                return;
            }
            _bossTarget01 = max <= 0f ? 0f : Mathf.Clamp01(current / max);
        }

        public void Announce(string title, float duration, string subtitle = null)
        {
            if (_announceTitle == null)
            {
                return;
            }
            _announceTitle.text = title ?? "";
            _announceSub.text = subtitle ?? "";
            _announceDuration = Mathf.Max(0.05f, duration);
            _announceTimer = _announceDuration;
            _announceGroup.alpha = 0f;
        }

        public void Danger(string message, float duration, Color? color = null)
        {
            if (_dangerRoot == null)
            {
                return;
            }
            if (string.IsNullOrEmpty(message) || duration <= 0f)
            {
                _dangerTimer = 0f;
                _dangerGroup.alpha = 0f;
                _dangerText.text = "";
                if (_dangerRoot.activeSelf)
                {
                    _dangerRoot.SetActive(false);
                }
                return;
            }
            _dangerText.text = message;
            _dangerColor = color ?? UiTheme.Orange;
            _dangerBorder.color = UiTheme.WithAlpha(_dangerColor, 0.65f);
            _dangerText.color = _dangerColor;
            _dangerTimer = duration;
            _dangerGroup.alpha = 1f;
            if (!_dangerRoot.activeSelf)
            {
                _dangerRoot.SetActive(true);
            }
        }
    }
}
