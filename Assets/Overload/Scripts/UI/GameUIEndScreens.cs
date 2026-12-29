using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Overload
{
    /// <summary>Pause (with confirm dialog), Game Over, Victory and screen switching.</summary>
    public partial class GameUI
    {
        private readonly List<UiButton> _pauseButtons = new List<UiButton>(6);
        private RectTransform _pauseRoot;
        private CanvasGroup _pauseGroup;
        private Text _pauseInfoText;

        private RectTransform _dialogRoot;
        private bool _dialogOpen;
        private int _dialogReturnIndex;
        private Text _dialogMessage;
        private UiButton _dialogCancelButton;
        private UiButton _dialogConfirmButton;
        private readonly List<UiButton> _dialogButtons = new List<UiButton>(2);
        private System.Action _dialogConfirm;

        private RectTransform _gameOverRoot;
        private CanvasGroup _gameOverGroup;
        private Text _goWaveValue;
        private Text _goTimeValue;
        private Text _goKillsValue;
        private readonly List<UiButton> _gameOverButtons = new List<UiButton>(2);

        private RectTransform _victoryRoot;
        private CanvasGroup _victoryGroup;
        private Text _vicClearValue;
        private Text _vicBestValue;
        private RectTransform _vicNewBestBadge;
        private readonly List<UiButton> _victoryButtons = new List<UiButton>(2);

        public bool HasDialogOpen => _dialogOpen;

        // ------------------------------------------------------------------ Pause screen
        private void BuildPause()
        {
            _pauseRoot = CreateScreenRoot("Pause Screen", out _pauseGroup);
            CreateDim(_pauseRoot, 0.65f);

            const float panelW = 560f;
            const float panelH = 740f;
            Image border;
            RectTransform panel = CreatePanel(_pauseRoot, "Pause Panel", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(panelW, panelH), 0.82f, out border);

            Text title = CreateText(panel, "Title", "PAUSED", UiTheme.TitleSize, UiTheme.TextPrimary,
                TextAnchor.MiddleCenter, UiFonts.Title);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -14f),
                new Vector2(panelW, 124f));

            _pauseInfoText = CreateText(panel, "Run Info", "", UiTheme.BodySize, UiTheme.TextSecondary,
                TextAnchor.MiddleCenter, UiFonts.Hud);
            Place(_pauseInfoText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -142f),
                new Vector2(panelW, 30f));

            float btnX = (panelW - 420f) * 0.5f;
            _pauseButtons.Clear();
            _pauseButtons.Add(CreateButton(panel, "RESUME", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(btnX, -188f), _game.ResumeGame, UiButtonKind.Primary));
            _pauseButtons.Add(CreateButton(panel, "RESTART RUN", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(btnX, -268f), () => OpenConfirm(true), UiButtonKind.Secondary));
            _pauseButtons.Add(CreateButton(panel, "SETTINGS", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(btnX, -348f), _game.ShowSettings, UiButtonKind.Secondary));
            _pauseButtons.Add(CreateButton(panel, "CONTROLS", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(btnX, -428f), _game.ShowControls, UiButtonKind.Secondary));
            _pauseTipsRow = BuildCompactToggleRow(panel, "Gameplay Tips", "GAMEPLAY TIPS",
                new Vector2(btnX, -508f), 420f, 64f, _tipsEnabled, SetTipsEnabled);
            _pauseButtons.Add(_pauseTipsRow);
            // 24 px extra space on top of the standard 16 px gap before the destructive action.
            _pauseButtons.Add(CreateButton(panel, "ABANDON RUN", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(btnX, -596f), () => OpenConfirm(false), UiButtonKind.Danger));

            // Panel foot hint: ESC keycap + "Resume".
            float escW = KeycapWidth("ESC", 40f, 20);
            const string resumeHint = "Resume";
            float hintW = 68f;
            float left = (panelW - (escW + 10f + hintW)) * 0.5f;
            CreateKeycap(panel, "ESC", new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(left, -694f), 20, 40f);
            Text hint = CreateText(panel, "Foot Hint", resumeHint, 20, UiTheme.TextSecondary, TextAnchor.MiddleLeft,
                UiFonts.Body);
            Place(hint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(left + escW + 10f, -694f), new Vector2(hintW + 30f, 26f));

            // Confirmation dialog (560 x 240, safe choice CANCEL selected by default).
            _dialogRoot = CreateRect("Confirm Dialog", _pauseRoot);
            Stretch(_dialogRoot);
            Image dim = CreateImage(_dialogRoot, "Dialog Dim", new Color(0f, 0f, 0f, 0.55f));
            Stretch(dim.rectTransform);
            Image dialogBorder;
            RectTransform dialogPanel = CreatePanel(_dialogRoot, "Dialog Panel", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 240f), 0.98f, out dialogBorder);

            _dialogMessage = CreateText(dialogPanel, "Message", "", UiTheme.BodySize, UiTheme.TextPrimary,
                TextAnchor.MiddleCenter, UiFonts.Body, true);
            Place(_dialogMessage.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -30f), new Vector2(500f, 80f));

            _dialogCancelButton = CreateButton(dialogPanel, "CANCEL", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -150f), CancelDialogButtonClick, UiButtonKind.Secondary, 244f, 56f);
            _dialogConfirmButton = CreateButton(dialogPanel, "ABANDON", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(288f, -150f), ConfirmDialogButtonClick, UiButtonKind.Danger, 244f, 56f);
            _dialogButtons.Clear();
            _dialogButtons.Add(_dialogCancelButton);
            _dialogButtons.Add(_dialogConfirmButton);
            _dialogRoot.gameObject.SetActive(false);
        }

        private void PreparePauseScreen()
        {
            _dialogOpen = false;
            if (_dialogRoot != null && _dialogRoot.gameObject.activeSelf)
            {
                _dialogRoot.gameObject.SetActive(false);
            }
            if (_pauseInfoText != null)
            {
                _pauseInfoText.text = "Wave " + _game.CurrentWave + " / " + GameContent.Waves.Length + " · " +
                                      FormatTime(_game.RunTime);
            }
            RefreshTipsControls();
            SetNav(_pauseButtons, 0);
        }

        private void OpenConfirm(bool restart)
        {
            if (_dialogOpen)
            {
                return;
            }
            _dialogReturnIndex = Mathf.Clamp(_selected, 0, Mathf.Max(0, _pauseButtons.Count - 1));
            _dialogOpen = true;
            _dialogMessage.text = restart ? "Restart this run? Progress is lost." : "Abandon this run? Progress is lost.";
            _dialogConfirmButton.Label.text = restart ? "RESTART" : "ABANDON";
            _dialogConfirmButton.BaseLabel = restart ? "RESTART" : "ABANDON";
            _dialogConfirmButton.Kind = UiButtonKind.Danger;
            _dialogConfirm = restart ? (System.Action)_game.RestartRun : _game.BackToTitle;
            _dialogRoot.gameObject.SetActive(true);
            SetNav(_dialogButtons, 0);
        }

        private void CancelDialogButtonClick()
        {
            CancelDialog();
        }

        private void ConfirmDialogButtonClick()
        {
            if (!_dialogOpen)
            {
                return;
            }
            System.Action action = _dialogConfirm;
            _dialogOpen = false;
            _dialogRoot.gameObject.SetActive(false);
            _dialogConfirm = null;
            SetNav(null);
            action?.Invoke();
        }

        /// <summary>Closes the confirm dialog if one is open; returns true when it consumed the Esc key.</summary>
        public bool CancelDialog()
        {
            if (!_dialogOpen)
            {
                return false;
            }
            _dialogOpen = false;
            _dialogConfirm = null;
            if (_dialogRoot != null && _dialogRoot.gameObject.activeSelf)
            {
                _dialogRoot.gameObject.SetActive(false);
            }
            if (_shownState == GameState.Paused)
            {
                SetNav(_pauseButtons, Mathf.Clamp(_dialogReturnIndex, 0, _pauseButtons.Count - 1));
            }
            else
            {
                SetNav(null);
            }
            return true;
        }

        // ------------------------------------------------------------------ Game Over screen
        private void BuildGameOver()
        {
            _gameOverRoot = CreateScreenRoot("Game Over Screen", out _gameOverGroup);
            CreateDim(_gameOverRoot, 0.70f);

            const float panelW = 780f;
            const float panelH = 470f;
            Image border;
            RectTransform panel = CreatePanel(_gameOverRoot, "Game Over Panel", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(panelW, panelH), 0.82f, out border);

            Text title = CreateText(panel, "Title", "RUN FAILED", UiTheme.TitleSize, UiTheme.DangerRed,
                TextAnchor.MiddleCenter, UiFonts.Title);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -14f),
                new Vector2(panelW, 124f));

            _goWaveValue = BuildStatRow(panel, panelW, 64f, -150f, "WAVE REACHED");
            _goTimeValue = BuildStatRow(panel, panelW, 64f, -194f, "TIME");
            _goKillsValue = BuildStatRow(panel, panelW, 64f, -238f, "ENEMIES DEFEATED");

            float btnX = (panelW - 420f) * 0.5f;
            _gameOverButtons.Clear();
            UiButton retry = CreateButton(panel, "RETRY", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(btnX, -302f), _game.RestartRun, UiButtonKind.Primary);
            CreateKeycap(retry.Rect, "R", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f),
                20, 40f);
            _gameOverButtons.Add(retry);
            _gameOverButtons.Add(CreateButton(panel, "MAIN MENU", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(btnX, -382f), _game.BackToTitle, UiButtonKind.Secondary));
        }

        public void SetGameOver(int wave, float runTime, int enemiesDefeated)
        {
            if (_goWaveValue != null)
            {
                _goWaveValue.text = wave + " / " + GameContent.Waves.Length;
            }
            if (_goTimeValue != null)
            {
                _goTimeValue.text = FormatTime(runTime);
            }
            if (_goKillsValue != null)
            {
                _goKillsValue.text = Mathf.Max(0, enemiesDefeated).ToString();
            }
        }

        // ------------------------------------------------------------------ Victory screen
        private void BuildVictory()
        {
            _victoryRoot = CreateScreenRoot("Victory Screen", out _victoryGroup);
            CreateDim(_victoryRoot, 0.60f);

            const float panelW = 1200f;
            const float panelH = 468f;
            Image border;
            RectTransform panel = CreatePanel(_victoryRoot, "Victory Panel", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(panelW, panelH), 0.82f, out border);

            Text title = CreateText(panel, "Title", "REACTOR SECURED", UiTheme.TitleSize, UiTheme.Cyan,
                TextAnchor.MiddleCenter, UiFonts.Title);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -14f),
                new Vector2(panelW, 124f));

            _vicClearValue = BuildStatRow(panel, panelW, 300f, -150f, "CLEAR TIME");
            _vicBestValue = BuildStatRow(panel, panelW, 300f, -194f, "BEST TIME");

            // "New best" badge shown only when the clear time beat the saved record.
            const float badgeW = 150f;
            const float badgeH = 34f;
            _vicNewBestBadge = CreateRect("New Best Badge", panel);
            Place(_vicNewBestBadge, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2((panelW - badgeW) * 0.5f, -250f), new Vector2(badgeW, badgeH));
            var badgeBack = _vicNewBestBadge.gameObject.AddComponent<Image>();
            badgeBack.sprite = UiSprites.Panel;
            badgeBack.type = Image.Type.Sliced;
            badgeBack.color = UiTheme.OverPanel(UiTheme.Cyan, 0.32f, 0.95f);
            badgeBack.raycastTarget = false;
            Image badgeBorder = CreateImage(_vicNewBestBadge, "Border", UiTheme.Cyan, UiSprites.Frame,
                Image.Type.Sliced);
            Stretch(badgeBorder.rectTransform);
            Text badgeText = CreateText(_vicNewBestBadge, "Label", "NEW BEST", UiTheme.LabelSize, Color.white,
                TextAnchor.MiddleCenter, UiFonts.Hud);
            Stretch(badgeText.rectTransform);
            _vicNewBestBadge.gameObject.SetActive(false);

            float btnX = (panelW - 420f) * 0.5f;
            _victoryButtons.Clear();
            _victoryButtons.Add(CreateButton(panel, "PLAY AGAIN", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(btnX, -300f), _game.RestartRun, UiButtonKind.Primary));
            _victoryButtons.Add(CreateButton(panel, "MAIN MENU", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(btnX, -380f), _game.BackToTitle, UiButtonKind.Secondary));
        }

        public void SetVictory(float clearTime, float bestTime, bool newBest)
        {
            if (_vicClearValue != null)
            {
                _vicClearValue.text = FormatTime(clearTime);
            }
            if (_vicBestValue != null)
            {
                _vicBestValue.text = FormatTime(bestTime);
            }
            if (_vicNewBestBadge != null && _vicNewBestBadge.gameObject.activeSelf != newBest)
            {
                _vicNewBestBadge.gameObject.SetActive(newBest);
            }
        }

        private Text BuildStatRow(RectTransform panel, float panelW, float marginX, float rowTop, string label)
        {
            float width = panelW - marginX * 2f;
            Text labelText = CreateText(panel, "Label " + label, label, UiTheme.LabelSize, UiTheme.TextSecondary,
                TextAnchor.MiddleLeft, UiFonts.Hud);
            Place(labelText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(marginX, rowTop),
                new Vector2(width * 0.55f, 44f));

            Text value = CreateText(panel, "Value " + label, "", 32, UiTheme.TextPrimary, TextAnchor.MiddleRight,
                UiFonts.Hud);
            Place(value.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(marginX + width * 0.40f, rowTop), new Vector2(width * 0.60f, 44f));

            Image separator = CreateImage(panel, "Separator " + label, new Color(1f, 1f, 1f, 0.18f));
            Place(separator.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(marginX, rowTop - 44f), new Vector2(width, 1f));
            return value;
        }

        // ------------------------------------------------------------------ formatting
        public static string FormatTime(float seconds)
        {
            int tenths = Mathf.FloorToInt(Mathf.Max(0f, seconds) * 10f);
            int minutes = tenths / 600;
            int secs = (tenths / 10) % 60;
            int frac = tenths % 10;
            return minutes.ToString("00") + ":" + secs.ToString("00") + "." + frac;
        }

        // ------------------------------------------------------------------ screen switching
        private static void SetRootActive(RectTransform root, bool active)
        {
            if (root != null && root.gameObject.activeSelf != active)
            {
                root.gameObject.SetActive(active);
            }
        }

        public void ShowScreen(GameState state)
        {
            _shownState = state;
            _hudTargetAlpha = state == GameState.Playing ? 1f : 0f;
            if (state == GameState.Title || state == GameState.GameOver || state == GameState.Victory)
            {
                ResetTips();
            }
            if (state == GameState.Playing && _firstPlayTime < 0f)
            {
                _firstPlayTime = _uiTime;
            }
            _dialogOpen = false;
            _dialogConfirm = null;
            if (_dialogRoot != null && _dialogRoot.gameObject.activeSelf)
            {
                _dialogRoot.gameObject.SetActive(false);
            }

            SetRootActive(_titleRoot, state == GameState.Title);
            SetRootActive(_controlsRoot, state == GameState.Controls);
            SetRootActive(_settingsRoot, state == GameState.Settings);
            SetRootActive(_pauseRoot, state == GameState.Paused);
            SetRootActive(_gameOverRoot, state == GameState.GameOver);
            SetRootActive(_victoryRoot, state == GameState.Victory);

            switch (state)
            {
                case GameState.Title:
                    if (_titleGroup != null)
                    {
                        _titleGroup.alpha = 1f;
                    }
                    PrepareTitleScreen();
                    break;
                case GameState.Controls:
                    if (_controlsGroup != null)
                    {
                        _controlsGroup.alpha = 0f;
                    }
                    if (_controlsContent != null)
                    {
                        ApplyFitScale(_controlsContent, ControlsStackHeight, _safeRoot.rect.height);
                    }
                    SetNav(_controlsButtons, 0);
                    break;
                case GameState.Settings:
                    if (_settingsGroup != null)
                    {
                        _settingsGroup.alpha = 0f;
                    }
                    RefreshSettingsValues();
                    if (_settingsContent != null)
                    {
                        ApplyFitScale(_settingsContent, SettingsStackHeight, _safeRoot.rect.height);
                    }
                    SetNav(_settingsButtons, 0);
                    break;
                case GameState.Paused:
                    if (_pauseGroup != null)
                    {
                        _pauseGroup.alpha = 0f;
                    }
                    PreparePauseScreen();
                    break;
                case GameState.GameOver:
                    if (_gameOverGroup != null)
                    {
                        _gameOverGroup.alpha = 0f;
                    }
                    SetNav(_gameOverButtons, 0);
                    break;
                case GameState.Victory:
                    if (_victoryGroup != null)
                    {
                        _victoryGroup.alpha = 0f;
                    }
                    SetNav(_victoryButtons, 0);
                    break;
                default:
                    SetNav(null);
                    break;
            }
        }

        private CanvasGroup ActiveScreenGroup()
        {
            switch (_shownState)
            {
                case GameState.Controls:
                    return _controlsGroup;
                case GameState.Settings:
                    return _settingsGroup;
                case GameState.Paused:
                    return _pauseGroup;
                case GameState.GameOver:
                    return _gameOverGroup;
                case GameState.Victory:
                    return _victoryGroup;
                default:
                    return null;
            }
        }

        private void UpdateScreens(float dt)
        {
            if (_shownState == GameState.Title)
            {
                UpdateTitleAnimation(dt);
                return;
            }

            CanvasGroup group = ActiveScreenGroup();
            if (group != null && group.alpha < 1f)
            {
                group.alpha = Mathf.MoveTowards(group.alpha, 1f, dt / UiTheme.PanelFade);
            }

            if (_shownState == GameState.Controls && _safeRoot != null)
            {
                ApplyFitScale(_controlsContent, ControlsStackHeight, _safeRoot.rect.height);
            }
            else if (_shownState == GameState.Settings && _safeRoot != null)
            {
                ApplyFitScale(_settingsContent, SettingsStackHeight, _safeRoot.rect.height);
            }
        }
    }
}
