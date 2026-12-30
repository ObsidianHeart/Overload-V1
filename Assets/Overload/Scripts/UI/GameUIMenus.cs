using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Overload
{
    /// <summary>Title, Controls and Settings screens (built at runtime, inside the safe area).</summary>
    public partial class GameUI
    {
        private RectTransform _titleRoot;
        private CanvasGroup _titleGroup;
        private RectTransform _titleBlock;
        private RectTransform _titleButtonsRect;
        private CanvasGroup _titleHeadGroup;
        private CanvasGroup _titleButtonsGroup;
        private RectTransform _titleBestPanel;
        private Text _titleBestValue;
        private float _titleAnim;
        private readonly List<UiButton> _titleButtons = new List<UiButton>(3);

        private RectTransform _controlsRoot;
        private CanvasGroup _controlsGroup;
        private RectTransform _controlsContent;
        private readonly List<UiButton> _controlsButtons = new List<UiButton>(2);

        private RectTransform _settingsRoot;
        private CanvasGroup _settingsGroup;
        private RectTransform _settingsContent;
        private readonly List<UiButton> _settingsButtons = new List<UiButton>(6);
        private UiButton _ambienceRow;
        private UiButton _effectsRow;
        private UiButton _sensitivityRow;
        private UiButton _shakeRow;

        // First-run view-mode choice panel.
        private RectTransform _viewChoiceRoot;
        private CanvasGroup _viewChoiceGroup;
        private readonly List<UiButton> _viewChoiceButtons = new List<UiButton>(2);

        private const float ControlsPanelHeight = 736f;
        private const float ControlsStackHeight = 928f;
        private const float SettingsPanelHeight = 320f;
        private const float SettingsStackHeight = 512f;
        private const float SettingsSensitivityMin = 0.2f;
        private const float SettingsSensitivityMax = 3f;

        // ------------------------------------------------------------------ shared builders
        private RectTransform CreateScreenRoot(string name, out CanvasGroup group)
        {
            RectTransform root = CreateRect(name, _canvas.transform);
            Stretch(root);
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            root.gameObject.SetActive(false);
            return root;
        }

        private static void CreateDim(Transform parent, float alpha)
        {
            Image dim = CreateImage(parent, "Dim", new Color(0f, 0f, 0f, alpha));
            Stretch(dim.rectTransform);
        }

        private static void AddDarkOutline(Text text, float distance)
        {
            Outline outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.78f);
            outline.effectDistance = new Vector2(distance, -distance);
            outline.useGraphicAlpha = true;
        }

        /// <summary>Letter-spaced caps approximation for legacy uGUI Text (e.g. 20% subtitle tracking).</summary>
        private static string TrackCaps(string text, string spacer)
        {
            string[] words = text.Split(' ');
            var builder = new System.Text.StringBuilder(text.Length * 2);
            for (int w = 0; w < words.Length; w++)
            {
                if (w > 0)
                {
                    builder.Append(spacer).Append(spacer);
                }
                string word = words[w];
                for (int i = 0; i < word.Length; i++)
                {
                    if (i > 0)
                    {
                        builder.Append(spacer);
                    }
                    builder.Append(word[i]);
                }
            }
            return builder.ToString();
        }

        private static void ApplyFitScale(RectTransform content, float naturalHeight, float availableHeight)
        {
            if (content == null)
            {
                return;
            }
            float scale = availableHeight > 1f ? Mathf.Min(1f, availableHeight / naturalHeight) : 1f;
            content.localScale = new Vector3(scale, scale, 1f);
        }

        // ------------------------------------------------------------------ Title / main menu
        private void BuildTitle()
        {
            _titleRoot = CreateScreenRoot("Title Screen", out _titleGroup);

            // Dark left-to-right gradient (#05070B at 85%) fading clear at 65% width; no teal wash.
            Image gradient = CreateImage(_titleRoot, "Left Gradient", UiTheme.WithAlpha(UiTheme.DimScreen, 0.85f),
                UiSprites.LeftGradient);
            Stretch(gradient.rectTransform);

            _titleBlock = CreateRect("Menu Block", _titleRoot);
            Place(_titleBlock, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(160f, 0f),
                new Vector2(420f, 450f));

            RectTransform head = CreateRect("Heading", _titleBlock);
            Place(head, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(900f, 184f));
            _titleHeadGroup = head.gameObject.AddComponent<CanvasGroup>();
            _titleHeadGroup.interactable = false;
            _titleHeadGroup.blocksRaycasts = false;

            Text title = CreateText(head, "Title", "OVERLOAD", 120, Color.white, TextAnchor.MiddleLeft, UiFonts.Title);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 4f),
                new Vector2(860f, 150f));
            Outline glow = title.gameObject.AddComponent<Outline>();
            glow.effectColor = new Color(0.15f, 0.88f, 1f, 0.40f);
            glow.effectDistance = new Vector2(2f, -2f);
            glow.useGraphicAlpha = true;

            Text subtitle = CreateText(head, "Subtitle", TrackCaps("REACTOR BREACH PROTOCOL", " "), 28, UiTheme.Cyan,
                TextAnchor.MiddleLeft, UiFonts.Hud);
            Place(subtitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(4f, -146f),
                new Vector2(660f, 36f));

            _titleButtonsRect = CreateRect("Buttons", _titleBlock);
            Place(_titleButtonsRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -226f),
                new Vector2(420f, 224f));
            _titleButtonsGroup = _titleButtonsRect.gameObject.AddComponent<CanvasGroup>();
            _titleButtonsGroup.interactable = false;
            _titleButtonsGroup.blocksRaycasts = false;

            _titleButtons.Clear();
            _titleButtons.Add(CreateButton(_titleButtonsRect, "PLAY", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), _game.StartRun, UiButtonKind.Primary));
            _titleButtons.Add(CreateButton(_titleButtonsRect, "CONTROLS", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, -80f), _game.ShowControls, UiButtonKind.Secondary));
            _titleButtons.Add(CreateButton(_titleButtonsRect, "SETTINGS", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, -160f), _game.ShowSettings, UiButtonKind.Secondary));

            Image bestBorder;
            _titleBestPanel = CreatePanel(_titleBlock, "Best Time", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, -466f), new Vector2(420f, 48f), 0.70f, out bestBorder);
            Text bestLabel = CreateText(_titleBestPanel, "Label", "BEST CLEAR", UiTheme.LabelSize,
                UiTheme.TextSecondary, TextAnchor.MiddleLeft, UiFonts.Hud);
            Place(bestLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f),
                new Vector2(200f, 26f));
            _titleBestValue = CreateText(_titleBestPanel, "Value", "", 24, UiTheme.Cyan, TextAnchor.MiddleRight,
                UiFonts.Hud);
            Place(_titleBestValue.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-16f, 0f), new Vector2(220f, 30f));
            _titleBestPanel.gameObject.SetActive(false);

            // Footer inside the 5% safe area.
            RectTransform footer = CreateRect("Footer", _titleRoot);
            footer.anchorMin = new Vector2(UiTheme.SafeInset, UiTheme.SafeInset);
            footer.anchorMax = new Vector2(1f - UiTheme.SafeInset, 1f - UiTheme.SafeInset);
            footer.offsetMin = Vector2.zero;
            footer.offsetMax = Vector2.zero;

            Text tagline = CreateText(footer, "Tagline", "HOLD THE REACTOR · FIVE WAVES · ONE WARDEN", 18,
                UiTheme.TextSecondary, TextAnchor.LowerLeft, UiFonts.Hud);
            Place(tagline.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero,
                new Vector2(900f, 24f));
            Text version = CreateText(footer, "Version", "Prototype 0.3", 16, UiTheme.TextSecondary,
                TextAnchor.LowerRight, UiFonts.Hud);
            Place(version.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero,
                new Vector2(240f, 22f));
        }

        private void ResetTitleAnimation()
        {
            _titleAnim = 0f;
            if (_titleHeadGroup != null)
            {
                _titleHeadGroup.alpha = 0f;
            }
            if (_titleButtonsGroup != null)
            {
                _titleButtonsGroup.alpha = 0f;
            }
            if (_titleButtonsRect != null)
            {
                _titleButtonsRect.anchoredPosition = new Vector2(-24f, -226f);
            }
        }

        private void UpdateTitleAnimation(float dt)
        {
            _titleAnim += dt;
            float head = Mathf.Clamp01(_titleAnim / UiTheme.TitleFade);
            if (_titleHeadGroup != null)
            {
                _titleHeadGroup.alpha = head;
            }
            float slide = Mathf.Clamp01((_titleAnim - UiTheme.TitleFade) / UiTheme.TitleSlide);
            slide = 1f - (1f - slide) * (1f - slide);
            if (_titleButtonsGroup != null)
            {
                _titleButtonsGroup.alpha = slide;
            }
            if (_titleButtonsRect != null)
            {
                _titleButtonsRect.anchoredPosition = new Vector2(Mathf.Lerp(-24f, 0f, slide), -226f);
            }
        }

        private void PrepareTitleScreen()
        {
            bool hasBest = _game != null && _game.BestTime >= 0f;
            if (_titleBestPanel != null)
            {
                if (_titleBestPanel.gameObject.activeSelf != hasBest)
                {
                    _titleBestPanel.gameObject.SetActive(hasBest);
                }
                if (hasBest && _titleBestValue != null)
                {
                    _titleBestValue.text = FormatTime(_game.BestTime);
                }
                if (_titleBlock != null)
                {
                    _titleBlock.sizeDelta = new Vector2(420f, hasBest ? 514f : 450f);
                }
            }
            ResetTitleAnimation();
            SetNav(_titleButtons, 0);
        }

        // ------------------------------------------------------------------ Controls screen
        private void BuildControls()
        {
            _controlsRoot = CreateScreenRoot("Controls Screen", out _controlsGroup);
            CreateDim(_controlsRoot, 0.45f);

            _controlsContent = CreateRect("Controls Content", _controlsRoot);
            Stretch(_controlsContent);

            const float titleH = 100f;
            const float gap1 = 16f;
            const float gap2 = 12f;
            const float backH = 64f;
            const float panelW = 1100f;
            const float panelH = ControlsPanelHeight;

            // Everything is laid out as one centred stack of natural height ControlsStackHeight.
            float top = ControlsStackHeight * 0.5f;

            Text title = CreateText(_controlsContent, "Title", "CONTROLS", UiTheme.TitleSize,
                UiTheme.TextPrimary, TextAnchor.MiddleCenter, UiFonts.Title);
            Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, top - titleH * 0.5f), new Vector2(panelW, titleH));
            AddDarkOutline(title, 2f);

            float panelTop = top - titleH - gap1;
            float panelCenterY = panelTop - panelH * 0.5f;
            Image border;
            RectTransform panel = CreatePanel(_controlsContent, "Controls Panel", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, panelCenterY), new Vector2(panelW, panelH), 0.85f,
                out border);

            BuildControlsTable(panel);

            float backTop = panelTop - panelH - gap2;
            float backCenterY = backTop - backH * 0.5f;
            _controlsButtons.Clear();
            _controlsButtons.Add(CreateButton(_controlsContent, "BACK", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(42f, backCenterY), _game.BackToTitle, UiButtonKind.Secondary));
            CreateKeycap(_controlsContent, "ESC", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-218f, backCenterY), 20, 40f);
        }

        private void BuildControlsTable(RectTransform panel)
        {
            const float padX = 24f;
            const float padTop = 20f;
            const float contentW = 1100f - padX * 2f;
            const float headH = 26f;
            const float rowH = 56f;
            const float keyCol = 260f;
            const float descX = padX + keyCol;

            string[] groupNames = { "MOVEMENT", "COMBAT", "GAME" };
            string[][][] groupKeys =
            {
                new[]
                {
                    new[] { "W", "A", "S", "D" }, new[] { "Mouse" }, new[] { "Space" }
                },
                new[]
                {
                    new[] { "Left click" }, new[] { "Right click" }, new[] { "G" }
                },
                new[]
                {
                    new[] { "V" }, new[] { "Esc" }
                }
            };
            string[][] groupDescriptions =
            {
                new[]
                {
                    "Move. Third person: relative to the screen. First person: relative to where you look.",
                    "Aim. Third person: the robot faces the cursor. First person: look around.",
                    "Dash. Brief invulnerability."
                },
                new[]
                {
                    "Strike. Three-hit combo.",
                    "Shockwave. Needs a full charge.",
                    "Throw a stun grenade at the cursor or crosshair. Hold G to preview the landing spot, release to throw."
                },
                new[]
                {
                    "Switch between third and first person.",
                    "Pause."
                }
            };

            float y = -padTop;
            for (int g = 0; g < groupNames.Length; g++)
            {
                if (g > 0)
                {
                    y -= 8f; // breathing room so the previous separator never touches the heading
                }
                Text heading = CreateText(panel, "Group " + groupNames[g], groupNames[g], UiTheme.LabelSize,
                    UiTheme.Cyan, TextAnchor.MiddleLeft, UiFonts.Hud);
                Place(heading.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(padX, y),
                    new Vector2(400f, headH));
                y -= headH;

                for (int r = 0; r < groupKeys[g].Length; r++)
                {
                    float rowTop = y;
                    string[] keys = groupKeys[g][r];
                    float kx = padX;
                    for (int k = 0; k < keys.Length; k++)
                    {
                        string key = keys[k];
                        bool mouseIcon = string.Equals(key, "Right click", System.StringComparison.OrdinalIgnoreCase);
                        float kw = mouseIcon ? 40f : KeycapWidth(key.ToUpperInvariant(), 40f, 20);
                        CreateKeycap(panel, key, new Vector2(0f, 1f), new Vector2(0f, 1f),
                            new Vector2(kx, rowTop - 8f), 20, 40f, mouseIcon ? UiSprites.Mouse : null);
                        kx += kw + 6f;
                    }

                    Text desc = CreateText(panel, "Row " + g + "-" + r, groupDescriptions[g][r], UiTheme.BodySize,
                        UiTheme.TextPrimary, TextAnchor.MiddleLeft, UiFonts.Body, true);
                    Place(desc.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                        new Vector2(descX, rowTop - 2f), new Vector2(contentW - keyCol, 52f));
                    desc.lineSpacing = 0.9f;

                    Image separator = CreateImage(panel, "Separator", new Color(1f, 1f, 1f, 0.20f));
                    Place(separator.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                        new Vector2(padX, rowTop - rowH), new Vector2(contentW, 1f));
                    y -= rowH;
                }
            }

            // Pickups (left) and tips (right) boxes under the table.
            const float boxGap = 16f;
            const float boxW = (contentW - boxGap) * 0.5f;
            const float boxesTop = -574f;
            const float boxesH = 142f;
            BuildPickupsBox(panel, padX, boxesTop, boxW, boxesH);
            BuildTipsBox(panel, padX + boxW + boxGap, boxesTop, boxW, boxesH);
        }

        private void BuildPickupsBox(Transform panel, float x, float y, float w, float h)
        {
            Image border;
            RectTransform box = CreatePanel(panel, "Pickups Box", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(x, y), new Vector2(w, h), 0.45f, out border);

            Text heading = CreateText(box, "Heading", "PICKUPS", UiTheme.LabelSize, UiTheme.Cyan,
                TextAnchor.MiddleLeft, UiFonts.Hud);
            Place(heading.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -10f),
                new Vector2(w - 32f, 24f));

            string[] lines =
            {
                "Shield absorbs 40 damage for 10 s.",
                "Stun grenade stuns enemies within 4 m for 2.5 s; press G. First person: hold G for landing preview, release to throw.",
                "Buffer gives +30% move and attack speed for 8 s."
            };
            Sprite[] icons = { UiSprites.Hexagon, UiSprites.Canister, UiSprites.Bolt };
            Color[] tints = { GameColors.ShieldBlue, GameColors.StunYellow, GameColors.BufferPurple };
            float[] tops = { -38f, -64f, -114f };
            float[] heights = { 24f, 48f, 24f };

            for (int i = 0; i < lines.Length; i++)
            {
                Image icon = CreateImage(box, "Icon " + i, tints[i], icons[i]);
                Place(icon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(16f, tops[i] - 1f), new Vector2(22f, 22f));

                Text line = CreateText(box, "Line " + i, lines[i], 20, UiTheme.TextPrimary,
                    TextAnchor.MiddleLeft, UiFonts.Body, true);
                Place(line.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(48f, tops[i]), new Vector2(w - 64f, heights[i]));
                line.lineSpacing = 0.88f;
            }
        }

        private void BuildTipsBox(Transform panel, float x, float y, float w, float h)
        {
            Image border;
            RectTransform box = CreatePanel(panel, "Tips Box", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(x, y), new Vector2(w, h), 0.45f, out border);

            Text heading = CreateText(box, "Heading", "TIPS", UiTheme.LabelSize, UiTheme.Cyan,
                TextAnchor.MiddleLeft, UiFonts.Hud);
            Place(heading.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -10f),
                new Vector2(w - 32f, 24f));

            string[] tips =
            {
                "-  Dashing and landed hits build charge.",
                "-  Flank shield bots.",
                "-  Dodge orange warnings.",
                "-  Collect drops."
            };
            for (int i = 0; i < tips.Length; i++)
            {
                Text line = CreateText(box, "Tip " + i, tips[i], 20, UiTheme.TextPrimary, TextAnchor.MiddleLeft,
                    UiFonts.Body);
                Place(line.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(16f, -40f - i * 25f), new Vector2(w - 32f, 24f));
            }
        }

        // ------------------------------------------------------------------ first-run view mode choice
        public void ShowViewModeChoice(System.Action onChosen)
        {
            if (_viewChoiceRoot == null)
            {
                _viewChoiceRoot = CreateRect("View Choice", _canvas.transform);
                Stretch(_viewChoiceRoot);
                _viewChoiceGroup = _viewChoiceRoot.gameObject.AddComponent<CanvasGroup>();
                _viewChoiceGroup.interactable = true;
                _viewChoiceGroup.blocksRaycasts = true;

                Image dim = CreateImage(_viewChoiceRoot, "Dim", new Color(0f, 0f, 0f, 0.62f));
                Stretch(dim.rectTransform);

                RectTransform panel = CreatePanel(_viewChoiceRoot, "View Choice Panel",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(620f, 280f), 0.94f, out _);

                Text title = CreateText(panel, "Title", "CHOOSE YOUR VIEW", 46,
                    UiTheme.TextPrimary, TextAnchor.MiddleCenter, UiFonts.Title);
                Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -18f), new Vector2(560f, 52f));
                AddDarkOutline(title, 2f);

                Text body = CreateText(panel, "Body",
                    "First person: aim from the robot's own eyes.\n" +
                    "Third person: wider view from behind the robot.\n" +
                    "Press V at any time to swap views.",
                    20, UiTheme.TextPrimary, TextAnchor.MiddleCenter, UiFonts.Body, true);
                body.lineSpacing = 1.05f;
                Place(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 28f), new Vector2(560f, 84f));

                _viewChoiceButtons.Clear();
                _viewChoiceButtons.Add(CreateButton(panel, "FIRST PERSON",
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-140f, 24f), () =>
                    {
                        _viewChoiceRoot.gameObject.SetActive(false);
                        _ctx.CameraRig.SetView(ViewMode.FirstPerson, true);
                        onChosen?.Invoke();
                    }, UiButtonKind.Primary, 260f, 48f, 22));
                _viewChoiceButtons.Add(CreateButton(panel, "THIRD PERSON",
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(140f, 24f), () =>
                    {
                        _viewChoiceRoot.gameObject.SetActive(false);
                        _ctx.CameraRig.SetView(ViewMode.ThirdPerson, true);
                        onChosen?.Invoke();
                    }, UiButtonKind.Secondary, 260f, 48f, 22));

                _viewChoiceRoot.gameObject.SetActive(false);
            }

            _viewChoiceRoot.gameObject.SetActive(true);
            _viewChoiceGroup.alpha = 1f;
            // Route input to the two choice buttons only, so the title buttons behind the dim
            // are fully blocked until the player picks a view.
            SetNav(_viewChoiceButtons, 0);
        }

        // ------------------------------------------------------------------ Settings screen
        private void BuildSettings()
        {
            _settingsRoot = CreateScreenRoot("Settings Screen", out _settingsGroup);
            CreateDim(_settingsRoot, 0.45f);

            _settingsContent = CreateRect("Settings Content", _settingsRoot);
            Stretch(_settingsContent);

            const float titleH = 100f;
            const float gap1 = 16f;
            const float gap2 = 12f;
            const float backH = 64f;
            const float panelW = 900f;
            const float panelH = SettingsPanelHeight;
            float top = SettingsStackHeight * 0.5f;

            Text title = CreateText(_settingsContent, "Title", "SETTINGS", UiTheme.TitleSize,
                UiTheme.TextPrimary, TextAnchor.MiddleCenter, UiFonts.Title);
            Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, top - titleH * 0.5f), new Vector2(panelW, titleH));
            AddDarkOutline(title, 2f);

            float panelTop = top - titleH - gap1;
            float panelCenterY = panelTop - panelH * 0.5f;
            Image border;
            RectTransform panel = CreatePanel(_settingsContent, "Settings Panel", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, panelCenterY), new Vector2(panelW, panelH), 0.85f,
                out border);

            _settingsButtons.Clear();
            float rowW = panelW - 48f;
            _ambienceRow = BuildSliderRow(panel, "Ambience", "AMBIENCE", -16f, rowW, 0.55f,
                v => _ctx.Audio.SetAmbientVolume(v));
            _effectsRow = BuildSliderRow(panel, "Effects", "EFFECTS", -88f, rowW, 0.85f,
                v => _ctx.Audio.SetSfxVolume(v));
            _sensitivityRow = BuildSliderRow(panel, "Mouse Sensitivity", "MOUSE SENSITIVITY", -160f, rowW, 0.5f,
                v => _ctx.CameraRig.SetSensitivity(Mathf.Lerp(SettingsSensitivityMin, SettingsSensitivityMax, v)));
            _shakeRow = BuildToggleRow(panel, "Camera Shake", "CAMERA SHAKE", -232f, rowW, true,
                on =>
                {
                    _ctx.CameraRig.SetShakeEnabled(on);
                    PlayerPrefs.SetInt("OverloadCameraShake", on ? 1 : 0);
                    PlayerPrefs.Save();
                });
            _settingsButtons.Add(_ambienceRow);
            _settingsButtons.Add(_effectsRow);
            _settingsButtons.Add(_sensitivityRow);
            _settingsButtons.Add(_shakeRow);

            for (int i = 0; i < 3; i++)
            {
                Image separator = CreateImage(panel, "Separator " + i, new Color(1f, 1f, 1f, 0.18f));
                Place(separator.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(24f, -16f - (i + 1) * 72f), new Vector2(rowW, 1f));
            }

            float backTop = panelTop - panelH - gap2;
            float backCenterY = backTop - backH * 0.5f;
            _settingsButtons.Add(CreateButton(_settingsContent, "BACK", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(42f, backCenterY), _game.BackToTitle, UiButtonKind.Secondary));
            CreateKeycap(_settingsContent, "ESC", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-218f, backCenterY), 20, 40f);
        }

        private UiButton BuildSliderRow(RectTransform panel, string name, string label, float y, float rowW,
            float initial01, System.Action<float> onChanged)
        {
            RectTransform row = CreateRect(name + " Row", panel);
            Place(row, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, y), new Vector2(rowW, 72f));

            var background = row.gameObject.AddComponent<Image>();
            background.sprite = UiSprites.Panel;
            background.type = Image.Type.Sliced;
            background.color = UiTheme.WithAlpha(UiTheme.Cyan, 0f);
            background.raycastTarget = false;
            Image border = CreateImage(row, "Border", UiTheme.WithAlpha(UiTheme.Cyan, 0f), UiSprites.Frame,
                Image.Type.Sliced);
            Stretch(border.rectTransform);

            Text labelText = CreateText(row, "Label", label, UiTheme.BodySize, UiTheme.TextSecondary,
                TextAnchor.MiddleLeft, UiFonts.Body);
            Place(labelText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f),
                new Vector2(390f, 34f));

            RectTransform track = CreateRect("Track", row);
            Place(track, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(440f, 0f), new Vector2(320f, 34f));
            var trackBack = track.gameObject.AddComponent<Image>();
            trackBack.sprite = UiSprites.Bar;
            trackBack.type = Image.Type.Sliced;
            trackBack.color = UiTheme.TrackFill;
            trackBack.raycastTarget = false;

            Image fill = CreateFilledImage(track, "Fill", UiTheme.Cyan, UiSprites.White,
                Image.FillMethod.Horizontal, true, 0);
            Stretch(fill.rectTransform);
            fill.fillAmount = Mathf.Clamp01(initial01);

            Image knob = CreateImage(track, "Knob", UiTheme.Cyan, UiSprites.Keycap, Image.Type.Sliced);
            Place(knob.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(Mathf.Clamp01(initial01) * 320f, 0f), new Vector2(38f, 38f));

            Text value = CreateText(row, "Value", Mathf.RoundToInt(initial01 * 100f).ToString(), UiTheme.BodySize,
                UiTheme.TextSecondary, TextAnchor.MiddleRight, UiFonts.Hud);
            Place(value.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f),
                new Vector2(80f, 34f));

            var slider = new UiSlider
            {
                Track = track,
                Fill = fill,
                Knob = knob,
                Value = value,
                Label = labelText,
                Value01 = Mathf.Clamp01(initial01),
                OnChanged = onChanged
            };
            return new UiButton
            {
                Rect = row,
                Background = background,
                Border = border,
                Label = labelText,
                Kind = UiButtonKind.Slider,
                Slider = slider
            };
        }

        private UiButton BuildToggleRow(RectTransform panel, string name, string label, float y, float rowW,
            bool initialOn, System.Action<bool> onChanged)
        {
            RectTransform row = CreateRect(name + " Row", panel);
            Place(row, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, y), new Vector2(rowW, 72f));

            var background = row.gameObject.AddComponent<Image>();
            background.sprite = UiSprites.Panel;
            background.type = Image.Type.Sliced;
            background.color = UiTheme.WithAlpha(UiTheme.Cyan, 0f);
            background.raycastTarget = false;
            Image border = CreateImage(row, "Border", UiTheme.WithAlpha(UiTheme.Cyan, 0f), UiSprites.Frame,
                Image.Type.Sliced);
            Stretch(border.rectTransform);

            Text labelText = CreateText(row, "Label", label, UiTheme.BodySize, UiTheme.TextSecondary,
                TextAnchor.MiddleLeft, UiFonts.Body);
            Place(labelText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f),
                new Vector2(390f, 34f));

            RectTransform track = CreateRect("Toggle", row);
            Place(track, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(440f, 0f), new Vector2(64f, 30f));
            var trackBack = track.gameObject.AddComponent<Image>();
            trackBack.sprite = UiSprites.Keycap;
            trackBack.type = Image.Type.Sliced;
            trackBack.color = UiTheme.WithAlpha(UiTheme.PanelHex, 0.9f);
            trackBack.raycastTarget = false;
            Image frame = CreateImage(track, "Frame", UiTheme.KeycapBorder, UiSprites.KeycapFrame, Image.Type.Sliced);
            Stretch(frame.rectTransform);

            Image knob = CreateImage(track, "Knob", initialOn ? UiTheme.Cyan : UiTheme.Disabled, UiSprites.Keycap,
                Image.Type.Sliced);
            Place(knob.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(initialOn ? 46f : 18f, 0f), new Vector2(22f, 22f));

            Text value = CreateText(row, "Value", initialOn ? "ON" : "OFF", UiTheme.BodySize,
                initialOn ? UiTheme.Cyan : UiTheme.TextSecondary, TextAnchor.MiddleRight, UiFonts.Hud);
            Place(value.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f),
                new Vector2(80f, 34f));

            var toggle = new UiToggle
            {
                TrackBack = trackBack,
                TrackFrame = frame,
                Knob = knob,
                Value = value,
                Label = labelText,
                ValueOn = initialOn,
                OnChanged = onChanged
            };
            var button = new UiButton
            {
                Rect = row,
                Background = background,
                Border = border,
                Label = labelText,
                Kind = UiButtonKind.Toggle,
                Toggle = toggle
            };
            button.Action = () => SetToggleValue(button, !toggle.ValueOn, true);
            return button;
        }

        private void SetToggleValue(UiButton button, bool on, bool notify)
        {
            if (button == null || button.Toggle == null)
            {
                return;
            }
            UiToggle toggle = button.Toggle;
            toggle.ValueOn = on;
            toggle.Value.text = on ? "ON" : "OFF";
            toggle.Knob.rectTransform.anchoredPosition = new Vector2(on ? 46f : 18f, 0f);
            toggle.Knob.color = on ? UiTheme.Cyan : UiTheme.Disabled;
            toggle.TrackBack.color = on
                ? UiTheme.OverPanel(UiTheme.Cyan, 0.28f, 0.95f)
                : UiTheme.WithAlpha(UiTheme.PanelHex, 0.90f);
            if (notify)
            {
                toggle.OnChanged?.Invoke(on);
            }
        }

        private void RefreshSettingsValues()
        {
            if (_ctx == null || _ambienceRow == null)
            {
                return;
            }
            SetSliderValue(_ambienceRow, _ctx.Audio.AmbientVolume);
            SetSliderValue(_effectsRow, _ctx.Audio.SfxVolume);
            float sensitivity01 = Mathf.InverseLerp(SettingsSensitivityMin, SettingsSensitivityMax,
                _ctx.CameraRig.Sensitivity);
            SetSliderValue(_sensitivityRow, sensitivity01);
            SetToggleValue(_shakeRow, _ctx.CameraRig.ShakeEnabled, false);
        }

        /// <summary>Compact toggle row for the pause panel (label left, ON/OFF value and switch right).</summary>
        private UiButton BuildCompactToggleRow(RectTransform panel, string name, string label, Vector2 pos,
            float width, float height, bool initialOn, System.Action<bool> onChanged)
        {
            RectTransform row = CreateRect(name + " Row", panel);
            Place(row, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, new Vector2(width, height));

            var background = row.gameObject.AddComponent<Image>();
            background.sprite = UiSprites.Panel;
            background.type = Image.Type.Sliced;
            background.color = UiTheme.WithAlpha(UiTheme.PanelHex, 0f);
            background.raycastTarget = false;
            Image border = CreateImage(row, "Border", UiTheme.WithAlpha(UiTheme.Cyan, 0f), UiSprites.Frame,
                Image.Type.Sliced);
            Stretch(border.rectTransform);

            Image accent = CreateImage(row, "Accent", UiTheme.WithAlpha(UiTheme.Cyan, 0.55f));
            Place(accent.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f),
                new Vector2(4f, height - 24f));

            Text labelText = CreateText(row, "Label", label, UiTheme.ButtonSize, UiTheme.TextPrimary,
                TextAnchor.MiddleLeft, UiFonts.Hud);
            Place(labelText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f),
                new Vector2(width - 200f, 34f));

            RectTransform track = CreateRect("Toggle", row);
            Place(track, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-96f, 0f), new Vector2(64f, 30f));
            var trackBack = track.gameObject.AddComponent<Image>();
            trackBack.sprite = UiSprites.Keycap;
            trackBack.type = Image.Type.Sliced;
            trackBack.color = UiTheme.WithAlpha(UiTheme.PanelHex, 0.9f);
            trackBack.raycastTarget = false;
            Image frame = CreateImage(track, "Frame", UiTheme.KeycapBorder, UiSprites.KeycapFrame, Image.Type.Sliced);
            Stretch(frame.rectTransform);

            Image knob = CreateImage(track, "Knob", initialOn ? UiTheme.Cyan : UiTheme.Disabled, UiSprites.Keycap,
                Image.Type.Sliced);
            Place(knob.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(initialOn ? 46f : 18f, 0f), new Vector2(22f, 22f));

            Text value = CreateText(row, "Value", initialOn ? "ON" : "OFF", 20,
                initialOn ? UiTheme.Cyan : UiTheme.TextSecondary, TextAnchor.MiddleRight, UiFonts.Hud);
            Place(value.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f),
                new Vector2(68f, 30f));

            var toggle = new UiToggle
            {
                TrackBack = trackBack,
                TrackFrame = frame,
                Knob = knob,
                Value = value,
                Label = labelText,
                ValueOn = initialOn,
                OnChanged = onChanged
            };
            var button = new UiButton
            {
                Rect = row,
                Background = background,
                Border = border,
                Accent = accent,
                Label = labelText,
                Kind = UiButtonKind.Toggle,
                Toggle = toggle
            };
            button.Action = () => SetToggleValue(button, !toggle.ValueOn, true);
            return button;
        }
    }
}
