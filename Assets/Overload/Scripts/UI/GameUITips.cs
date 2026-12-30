using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Overload
{
    /// <summary>
    /// Contextual onboarding tips (intro, full charge and pickups). While a tip is on screen the
    /// game is frozen so it can be read; any key (except Esc) or a click dismisses it. The tip has a
    /// "Don't show tips again" check box, and the pause panel carries the Gameplay Tips toggle.
    /// </summary>
    public partial class GameUI
    {
        private const string TipsEnabledPref = "OverloadTipsEnabled";
        private const float TipFade = 0.18f;
        private const float TipGap = 0.25f;
        // Minimum seconds a tip must stay on screen before it can be dismissed, so players read it.
        private const float TipMinRead = 3f;
        private const float TipY = -210f; // Top-centre under the wave/boss panel.

        private struct TipEntry
        {
            public string Id;
            public string Title;
            public string Body;
            public float Duration;
            public int Priority;
            public bool OncePerRun;
        }

        private RectTransform _tipPanel;
        private CanvasGroup _tipGroup;
        private Text _tipTitle;
        private Text _tipBody;
        private Text _tipCountdown;
        private RectTransform _tipCheckRow;
        private Image _tipCheckBack;
        private Image _tipCheckFill;
        private Image _tipCheckFrame;
        private GameObject _tipCheckMark;
        private Text _tipCheckLabel;
        private bool _tipCheckHovered;
        private float _tipTimer;
        private float _tipDuration;
        private float _tipMinTimer;
        private float _tipGapTimer;
        private float _tipAlpha;
        private bool _tipsEnabled = true;
        private bool _tipDontShowAgain;
        private string _tipCurrentId;
        private readonly List<TipEntry> _tipQueue = new List<TipEntry>(4);
        private readonly HashSet<string> _tipsShownThisRun = new HashSet<string>();
        private float _lastShockwaveTipTime = -999f;
        private UiButton _pauseTipsRow;

        public bool TipsEnabled => _tipsEnabled;
        public bool TipDontShowAgain => _tipDontShowAgain;
        public bool TipVisible => _tipPanel != null && _tipPanel.gameObject.activeSelf && _tipAlpha > 0.05f;
        public string TipTitle => _tipTitle != null ? _tipTitle.text : "";
        public string TipBody => _tipBody != null ? _tipBody.text : "";

        private void BuildTips()
        {
            _tipsEnabled = PlayerPrefs.GetInt(TipsEnabledPref, 1) == 1;

            Image border;
            _tipPanel = CreatePanel(_hudSafe, "Tip Panel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, TipY), new Vector2(860f, 160f), 0.86f, out border);
            _tipGroup = _tipPanel.gameObject.AddComponent<CanvasGroup>();
            _tipGroup.alpha = 0f;
            _tipGroup.interactable = false;
            _tipGroup.blocksRaycasts = false;

            Image accent = CreateImage(_tipPanel, "Accent", UiTheme.Cyan);
            Place(accent.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f),
                new Vector2(4f, 110f));

            Text tag = CreateText(_tipPanel, "Tag", "TIP", UiTheme.LabelSize, UiTheme.Cyan,
                TextAnchor.MiddleLeft, UiFonts.Hud);
            tag.fontStyle = FontStyle.Bold;
            Place(tag.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -10f),
                new Vector2(120f, 22f));

            Text hint = CreateText(_tipPanel, "Continue Hint", "CLICK OR PRESS ANY KEY TO CONTINUE", 18,
                UiTheme.WithAlpha(UiTheme.TextSecondary, 0.85f), TextAnchor.MiddleLeft, UiFonts.Hud);
            Place(hint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(92f, -10f),
                new Vector2(360f, 22f));

            // Countdown shown while the tip cannot yet be dismissed.
            _tipCountdown = CreateText(_tipPanel, "Countdown", "", 22, UiTheme.Cyan, TextAnchor.MiddleRight,
                UiFonts.Hud);
            _tipCountdown.fontStyle = FontStyle.Bold;
            Place(_tipCountdown.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-28f, 28f), new Vector2(240f, 28f));

            _tipTitle = CreateText(_tipPanel, "Title", "", 28, UiTheme.TextPrimary, TextAnchor.MiddleLeft,
                UiFonts.Hud);
            _tipTitle.fontStyle = FontStyle.Bold;
            Place(_tipTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -30f),
                new Vector2(790f, 32f));

            _tipBody = CreateText(_tipPanel, "Body", "", 22, UiTheme.TextPrimary, TextAnchor.UpperLeft,
                UiFonts.Body, true);
            _tipBody.lineSpacing = 1f;
            Place(_tipBody.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -64f),
                new Vector2(790f, 80f));

            // "Don't show tips again" toggle: a clearly visible bordered button in the top-right
            // corner of the tip, large enough to read and click at 640×400.
            _tipCheckRow = CreateRect("Dont Show Again", _tipPanel);
            Place(_tipCheckRow, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -10f),
                new Vector2(330f, 44f));

            _tipCheckBack = CreateImage(_tipCheckRow, "Back", new Color(0f, 0f, 0f, 0.35f),
                UiSprites.Panel, Image.Type.Sliced);
            Stretch(_tipCheckBack.rectTransform);
            Image checkBorder = CreateImage(_tipCheckRow, "Border", UiTheme.PanelBorder, UiSprites.Frame,
                Image.Type.Sliced);
            Stretch(checkBorder.rectTransform);

            RectTransform box = CreateRect("Check Box", _tipCheckRow);
            Place(box, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(34f, 34f));
            _tipCheckFill = CreateImage(box, "Fill", UiTheme.KeycapFill, UiSprites.Keycap, Image.Type.Sliced);
            Stretch(_tipCheckFill.rectTransform);
            _tipCheckFrame = CreateImage(box, "Frame", UiTheme.KeycapBorder, UiSprites.KeycapFrame,
                Image.Type.Sliced);
            Stretch(_tipCheckFrame.rectTransform);

            RectTransform mark = CreateRect("Check Mark", box);
            Place(mark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 34f));
            Image shortStroke = CreateImage(mark, "Short Stroke", Color.white);
            Place(shortStroke.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-5f, -4f), new Vector2(10f, 4f));
            shortStroke.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -45f);
            Image longStroke = CreateImage(mark, "Long Stroke", Color.white);
            Place(longStroke.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(4f, 0f), new Vector2(20f, 4f));
            longStroke.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            _tipCheckMark = mark.gameObject;

            _tipCheckLabel = CreateText(_tipCheckRow, "Label", "DON'T SHOW TIPS AGAIN", 20,
                UiTheme.TextPrimary, TextAnchor.MiddleLeft, UiFonts.Hud);
            Place(_tipCheckLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(60f, 0f), new Vector2(254f, 30f));

            RefreshTipCheck();
            _tipPanel.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ public hooks
        public void BeginRunTips()
        {
            ResetTips();
            ShowTip("intro_mission", "THE MISSION",
                "Survive 5 waves and destroy the CORE WARDEN. WASD moves, mouse aims. SPACE dashes.",
                8f, 1, true);
            ShowTip("intro_combat", "STRIKE & SHOCKWAVE",
                "LMB strikes (3-hit combo, +8 charge). Full bar: Right Mouse Button releases a shockwave — 40 dmg, 2s stun in 6m.",
                8f, 1, true);
            ShowTip("intro_grenade", "STUN GRENADE",
                "Press G to throw. First person: hold G for landing preview, release to throw. Stuns 4m for 2.5s.",
                8f, 1, true);
        }

        public void NotifyShockwaveReady()
        {
            if (!_tipsEnabled || _shownState != GameState.Playing)
            {
                return;
            }
            if (Time.unscaledTime - _lastShockwaveTipTime < 4f)
            {
                return;
            }
            _lastShockwaveTipTime = Time.unscaledTime;
            ShowTip("shockwave_ready", "SHOCKWAVE READY",
                "Charge bar full! Press Right Mouse Button to release: 40 damage and 2s stun in 6m around you.",
                8f, 3, true);
        }

        public void NotifyPickupCollected(PickupType type)
        {
            if (!_tipsEnabled || _shownState != GameState.Playing)
            {
                return;
            }

            switch (type)
            {
                case PickupType.Shield:
                    ShowTip("pickup_shield", "SHIELD",
                        "Absorbs up to 40 damage for 10s. Blue bubble and HUD icon show remaining shield.",
                        8f, 2, true);
                    break;
                case PickupType.StunGrenade:
                    ShowTip("pickup_grenade", "STUN GRENADE",
                        "Press G to throw. First person: hold G for preview, release to throw. Stuns enemies in 4m for 2.5s.",
                        8f, 2, true);
                    break;
                case PickupType.Buffer:
                    ShowTip("pickup_buffer", "BUFFER",
                        "+30% move and attack speed for 8s. Purple aura shows the boost is active.",
                        8f, 2, true);
                    break;
            }
        }

        public void NotifyHealthCellCollected()
        {
            if (!_tipsEnabled || _shownState != GameState.Playing)
            {
                return;
            }
            ShowTip("pickup_health", "SALVAGE CELL",
                "Repairs 25 hull when collected. One drops after every cleared wave.",
                8f, 2, true);
        }

        public void SetTipsEnabled(bool on)
        {
            if (_tipsEnabled != on)
            {
                _tipsEnabled = on;
                PlayerPrefs.SetInt(TipsEnabledPref, on ? 1 : 0);
                PlayerPrefs.Save();
            }
            if (!on)
            {
                HideTipsImmediate();
            }
            RefreshTipsControls();
        }

        public void ToggleTips()
        {
            SetTipsEnabled(!_tipsEnabled);
        }

        /// <summary>Closes the visible tip and drops the rest of the queue immediately (resumes play).</summary>
        public void DismissTips()
        {
            HideTipsImmediate();
        }

        // ------------------------------------------------------------------ internals
        private void ShowTip(string id, string title, string body, float duration, int priority,
            bool oncePerRun = false)
        {
            if (!_tipsEnabled || _shownState != GameState.Playing || string.IsNullOrEmpty(id))
            {
                return;
            }
            if (oncePerRun && _tipsShownThisRun.Contains(id))
            {
                return;
            }

            if (_tipCurrentId == id)
            {
                _tipTitle.text = title;
                _tipBody.text = body;
                _tipDuration = Mathf.Max(0.5f, duration);
                _tipTimer = _tipDuration;
                _tipAlpha = 1f;
                _tipGroup.alpha = 1f;
                if (oncePerRun)
                {
                    _tipsShownThisRun.Add(id);
                }
                return;
            }
            for (int i = 0; i < _tipQueue.Count; i++)
            {
                if (_tipQueue[i].Id == id)
                {
                    return;
                }
            }

            var entry = new TipEntry
            {
                Id = id,
                Title = title,
                Body = body,
                Duration = Mathf.Max(0.5f, duration),
                Priority = priority,
                OncePerRun = oncePerRun
            };

            if (priority >= 3 && _tipCurrentId != null)
            {
                // High-priority tip (shockwave ready) replaces whatever is on screen.
                _tipCurrentId = null;
                _tipTimer = 0f;
                _tipAlpha = 0f;
                _tipGapTimer = 0f;
                _tipGroup.alpha = 0f;
                _tipPanel.gameObject.SetActive(false);
            }

            int index = 0;
            while (index < _tipQueue.Count && _tipQueue[index].Priority >= entry.Priority)
            {
                index++;
            }
            _tipQueue.Insert(index, entry);
        }

        private void StartNextTip()
        {
            if (_tipQueue.Count == 0)
            {
                return;
            }
            TipEntry entry = _tipQueue[0];
            _tipQueue.RemoveAt(0);
            _tipCurrentId = entry.Id;
            _tipTitle.text = entry.Title;
            _tipBody.text = entry.Body;
            _tipDuration = entry.Duration;
            _tipTimer = _tipDuration;
            _tipAlpha = 0f;
            _tipGapTimer = 0f;
            _tipDontShowAgain = false;
            RefreshTipCheck();
            _tipGroup.alpha = 0f;
            _tipPanel.anchoredPosition = new Vector2(-18f, TipY);
            _tipPanel.gameObject.SetActive(true);
            _tipMinTimer = TipMinRead;
            _tipCountdown.text = Mathf.CeilToInt(TipMinRead).ToString();
            if (entry.OncePerRun)
            {
                _tipsShownThisRun.Add(entry.Id);
            }
            _game?.SetTipPause(true);
        }

        private void UpdateTips(float dt)
        {
            if (_tipPanel == null)
            {
                return;
            }

            if (!_tipsEnabled && _tipCurrentId == null)
            {
                if (_tipPanel.gameObject.activeSelf)
                {
                    _tipPanel.gameObject.SetActive(false);
                }
                _tipAlpha = 0f;
                _game?.SetTipPause(false);
                return;
            }

            // Pause, menus and dialogs freeze the current tip; the HUD group fades it out.
            if (_shownState != GameState.Playing)
            {
                return;
            }

            if (_tipGapTimer > 0f)
            {
                _tipGapTimer -= dt;
            }

            if (_tipCurrentId == null && _tipGapTimer <= 0f && _tipQueue.Count > 0)
            {
                StartNextTip();
            }

            if (_tipCurrentId != null)
            {
                if (_tipTimer > 0f)
                {
                    // The game is frozen while the tip is on screen; fade in and wait for the player.
                    _tipAlpha = Mathf.MoveTowards(_tipAlpha, 1f, dt / TipFade);

                    // Enforce a minimum read time: the tip cannot be dismissed for ~3 seconds, and
                    // the remaining time is shown in the panel.
                    if (_tipMinTimer > 0f)
                    {
                        _tipMinTimer = Mathf.MoveTowards(_tipMinTimer, 0f, dt);
                        _tipCountdown.text = Mathf.CeilToInt(_tipMinTimer).ToString();
                    }
                    else
                    {
                        _tipCountdown.text = "";
                        if (_tipAlpha >= 1f)
                        {
                            UpdateTipCheckHover();
                            Mouse mouse = Mouse.current;
                            if (mouse != null && mouse.leftButton.wasPressedThisFrame && TipCheckHovered())
                            {
                                SetTipDontShowAgain(!_tipDontShowAgain);
                            }
                            else if (TipContinuePressed())
                            {
                                _tipTimer = 0f;
                            }
                        }
                    }
                }
                else
                {
                    _tipMinTimer = 0f;
                    _tipCountdown.text = "";
                    _tipAlpha = Mathf.MoveTowards(_tipAlpha, 0f, dt / TipFade);
                    if (_tipAlpha <= 0f)
                    {
                        _tipCurrentId = null;
                        _tipPanel.gameObject.SetActive(false);
                        _tipGapTimer = TipGap;
                        _tipDontShowAgain = false;
                        RefreshTipCheck();
                    }
                }

                float slide = (1f - _tipAlpha) * 18f;
                _tipPanel.anchoredPosition = new Vector2(-slide, TipY);
                _tipGroup.alpha = _tipAlpha;
            }

            // Gameplay stays frozen while a tip is visible or queued.
            bool hold = _tipCurrentId != null || (_tipsEnabled && _tipQueue.Count > 0);
            _game?.SetTipPause(hold);
        }

        private void SetTipDontShowAgain(bool on)
        {
            _tipDontShowAgain = on;
            _tipsEnabled = !on;
            PlayerPrefs.SetInt(TipsEnabledPref, _tipsEnabled ? 1 : 0);
            PlayerPrefs.Save();
            if (on)
            {
                // No further tips this run; the current one stays readable until dismissed.
                _tipQueue.Clear();
            }
            RefreshTipCheck();
            RefreshTipsControls();
        }

        private bool TipCheckHovered()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || _tipCheckRow == null || !_tipCheckRow.gameObject.activeInHierarchy)
            {
                return false;
            }
            return RectTransformUtility.RectangleContainsScreenPoint(_tipCheckRow, mouse.position.ReadValue(), null);
        }

        private static bool TipContinuePressed()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
            {
                return true;
            }
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                // Space or Enter always skip the remaining tip queue.
                if (keyboard.spaceKey.wasPressedThisFrame ||
                    keyboard.enterKey.wasPressedThisFrame ||
                    keyboard.numpadEnterKey.wasPressedThisFrame)
                {
                    return true;
                }
                return keyboard.anyKey.wasPressedThisFrame && !keyboard.escapeKey.wasPressedThisFrame;
            }
            return false;
        }

        private void UpdateTipCheckHover()
        {
            if (_tipCheckLabel == null)
            {
                return;
            }
            bool hovered = TipCheckHovered();
            _tipCheckHovered = hovered;
            if (_tipDontShowAgain)
            {
                _tipCheckLabel.color = UiTheme.Cyan;
                _tipCheckBack.color = new Color(0f, 0f, 0f, hovered ? 0.55f : 0.35f);
                return;
            }
            _tipCheckLabel.color = hovered ? UiTheme.TextPrimary : UiTheme.TextSecondary;
            _tipCheckBack.color = new Color(0f, 0f, 0f, hovered ? 0.55f : 0.35f);
        }

        private void RefreshTipCheck()
        {
            if (_tipCheckFill != null)
            {
                _tipCheckFill.color = _tipDontShowAgain
                    ? UiTheme.OverPanel(UiTheme.Cyan, 0.28f, 0.95f)
                    : UiTheme.KeycapFill;
            }
            if (_tipCheckFrame != null)
            {
                _tipCheckFrame.color = _tipDontShowAgain ? UiTheme.Cyan : UiTheme.KeycapBorder;
            }
            if (_tipCheckMark != null && _tipCheckMark.activeSelf != _tipDontShowAgain)
            {
                _tipCheckMark.SetActive(_tipDontShowAgain);
            }
            if (_tipCheckLabel != null)
            {
                _tipCheckLabel.color = _tipDontShowAgain ? UiTheme.Cyan : UiTheme.TextSecondary;
            }
        }

        private void HideTipsImmediate()
        {
            _tipQueue.Clear();
            _tipCurrentId = null;
            _tipTimer = 0f;
            _tipDuration = 0f;
            _tipGapTimer = 0f;
            _tipAlpha = 0f;
            _tipDontShowAgain = false;
            RefreshTipCheck();
            if (_tipPanel != null)
            {
                _tipGroup.alpha = 0f;
                if (_tipPanel.gameObject.activeSelf)
                {
                    _tipPanel.gameObject.SetActive(false);
                }
            }
            _game?.SetTipPause(false);
        }

        private void ResetTips()
        {
            HideTipsImmediate();
            _tipsShownThisRun.Clear();
            _lastShockwaveTipTime = -999f;
        }

        private void RefreshTipsControls()
        {
            if (_pauseTipsRow != null)
            {
                SetToggleValue(_pauseTipsRow, _tipsEnabled, false);
            }
        }
    }
}
