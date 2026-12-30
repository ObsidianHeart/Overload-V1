using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Overload
{
    /// <summary>
    /// Entire HUD and menu stack, built procedurally with uGUI and navigable with the mouse or
    /// the keyboard without an EventSystem. Core canvas, helpers and input handling live here;
    /// the HUD is in GameUIHud.cs and the menus are in GameUIMenus.cs.
    /// </summary>
    public partial class GameUI : MonoBehaviour
    {
        private GameContext _ctx;
        private GameManager _game;

        private Canvas _canvas;
        private RectTransform _canvasRect;
        private RectTransform _safeRoot;

        private readonly List<UiButton> _nav = new List<UiButton>(8);
        private readonly List<float> _navHighlight = new List<float>(8);
        private int _selected = -1;
        private int _hoveredIndex = -1;
        private Vector2 _lastMousePos;
        private UiButton _activeSlider;
        private float _repeatTimer;
        private int _repeatDir;
        private float _uiTime;
        private GameState _shownState = GameState.Title;

        public Canvas Canvas => _canvas;
        public RectTransform CanvasRect => _canvasRect;

        public void Initialize(GameContext ctx, GameManager game)
        {
            _ctx = ctx;
            _game = game;
            _uiTime = Time.unscaledTime;
            BuildCanvas();
            BuildHud();
            BuildTitle();
            BuildControls();
            BuildSettings();
            BuildPause();
            BuildGameOver();
            BuildVictory();
            ShowScreen(GameState.Title);
        }

        private void BuildCanvas()
        {
            var canvasObject = new GameObject("Game UI");
            canvasObject.transform.SetParent(transform, false);
            _canvas = canvasObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(UiTheme.RefWidth, UiTheme.RefHeight);
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            _canvasRect = canvasObject.GetComponent<RectTransform>();

            // 5% safe area shared by every HUD group.
            _safeRoot = CreateRect("Safe Area", _canvas.transform);
            _safeRoot.anchorMin = new Vector2(UiTheme.SafeInset, UiTheme.SafeInset);
            _safeRoot.anchorMax = new Vector2(1f - UiTheme.SafeInset, 1f - UiTheme.SafeInset);
            _safeRoot.offsetMin = Vector2.zero;
            _safeRoot.offsetMax = Vector2.zero;
        }

        // ------------------------------------------------------------------ layout helpers
        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Image CreateImage(Transform parent, string name, Color color, Sprite sprite = null,
            Image.Type type = Image.Type.Simple)
        {
            var rect = CreateRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = type;
            }
            return image;
        }

        private static Image CreateFilledImage(Transform parent, string name, Color color, Sprite sprite,
            Image.FillMethod method, bool clockwise = true, int origin = 0)
        {
            Image image = CreateImage(parent, name, color, sprite, Image.Type.Filled);
            image.fillMethod = method;
            image.fillOrigin = origin;
            image.fillClockwise = clockwise;
            image.fillAmount = 0f;
            return image;
        }

        private static Text CreateText(Transform parent, string name, string content, int size, Color color,
            TextAnchor anchor, Font font, bool wrap = false)
        {
            var rect = CreateRect(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.raycastTarget = false;
            text.supportRichText = true;
            text.lineSpacing = 1.0f;
            if (wrap)
            {
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.verticalOverflow = VerticalWrapMode.Overflow;
            }
            else
            {
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                text.verticalOverflow = VerticalWrapMode.Overflow;
            }
            return text;
        }

        /// <summary>Chamfered panel (#0B0F16 at fillAlpha) with a 2 px cyan border at 35%.</summary>
        private RectTransform CreatePanel(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos,
            Vector2 size, float fillAlpha, out Image border)
        {
            RectTransform root = CreateRect(name, parent);
            Place(root, anchor, pivot, pos, size);
            var background = root.gameObject.AddComponent<Image>();
            background.sprite = UiSprites.Panel;
            background.type = Image.Type.Sliced;
            background.color = UiTheme.WithAlpha(UiTheme.PanelHex, fillAlpha);
            background.raycastTarget = false;
            Image frame = CreateImage(root, "Border", UiTheme.PanelBorder, UiSprites.Frame, Image.Type.Sliced);
            Stretch(frame.rectTransform);
            border = frame;
            return root;
        }

        private static float KeycapWidth(string label, float height, int fontSize)
        {
            int count = string.IsNullOrEmpty(label) ? 1 : label.Length;
            return Mathf.Max(height, 32f + count * fontSize * 0.60f);
        }

        /// <summary>Rounded keycap: at least 40 px high, 2 px border, 20 px semibold text.
        /// When icon is set the icon is drawn instead of text.</summary>
        private RectTransform CreateKeycap(Transform parent, string label, Vector2 anchor, Vector2 pivot, Vector2 pos,
            int fontSize = 20, float height = 40f, Sprite icon = null)
        {
            float width = icon != null ? height : KeycapWidth(label, height, fontSize);
            RectTransform root = CreateRect("Keycap " + (label ?? "icon"), parent);
            Place(root, anchor, pivot, pos, new Vector2(width, height));
            Image fill = CreateImage(root, "Fill", UiTheme.KeycapFill, UiSprites.Keycap, Image.Type.Sliced);
            Stretch(fill.rectTransform);
            Image frame = CreateImage(root, "Frame", UiTheme.KeycapBorder, UiSprites.KeycapFrame, Image.Type.Sliced);
            Stretch(frame.rectTransform);
            if (icon != null)
            {
                Image iconImage = CreateImage(root, "Icon", Color.white, icon);
                float iconH = height * 0.72f;
                float iconW = iconH * (icon.rect.width / icon.rect.height);
                Place(iconImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(iconW, iconH));
            }
            else
            {
                string caps = label.ToUpperInvariant();
                Text text = CreateText(root, "Label", caps, fontSize, UiTheme.TextPrimary, TextAnchor.MiddleCenter,
                    UiFonts.Hud);
                Stretch(text.rectTransform);
            }
            return root;
        }

        /// <summary>Standard 420 x 64 menu button with a 4 px left accent bar and a 2 px frame.</summary>
        private UiButton CreateButton(Transform parent, string label, Vector2 anchor, Vector2 pivot, Vector2 pos,
            Action action, UiButtonKind kind = UiButtonKind.Secondary, float width = 420f, float height = 64f,
            int fontSize = UiTheme.ButtonSize)
        {
            RectTransform rect = CreateRect("Button " + label, parent);
            Place(rect, anchor, pivot, pos, new Vector2(width, height));

            var background = rect.gameObject.AddComponent<Image>();
            background.sprite = UiSprites.Panel;
            background.type = Image.Type.Sliced;
            background.color = UiTheme.WithAlpha(UiTheme.PanelHex, 0.88f);
            background.raycastTarget = false;

            Image border = CreateImage(rect, "Border", UiTheme.PanelBorder, UiSprites.Frame, Image.Type.Sliced);
            Stretch(border.rectTransform);

            Image accent = CreateImage(rect, "Accent", UiTheme.Cyan);
            Place(accent.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f),
                new Vector2(4f, height - 24f));

            Text text = CreateText(rect, "Label", label.ToUpperInvariant(), fontSize, UiTheme.TextPrimary,
                TextAnchor.MiddleCenter, UiFonts.Hud);
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(24f, 0f);
            text.rectTransform.offsetMax = new Vector2(-16f, 0f);

            var button = new UiButton
            {
                Rect = rect,
                Background = background,
                Border = border,
                Accent = accent,
                Label = text,
                Action = action,
                BaseLabel = label,
                Kind = kind
            };
            ApplyButtonVisual(button, 0f, false);
            return button;
        }

        // ------------------------------------------------------------------ navigation visuals
        private void SetNav(List<UiButton> items, int selected = 0)
        {
            _nav.Clear();
            _navHighlight.Clear();
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    _nav.Add(items[i]);
                    _navHighlight.Add(0f);
                }
            }
            _selected = _nav.Count > 0 ? Mathf.Clamp(selected, 0, _nav.Count - 1) : -1;
            if (_selected >= 0)
            {
                _navHighlight[_selected] = 1f;
            }
            _hoveredIndex = -1;
            _repeatDir = 0;
            _repeatTimer = 0f;
            for (int i = 0; i < _nav.Count; i++)
            {
                ApplyButtonVisual(_nav[i], _navHighlight[i], false);
            }
        }

        private static void ApplyButtonVisual(UiButton b, float h, bool pressed)
        {
            if (b == null)
            {
                return;
            }
            if (b.Kind == UiButtonKind.Slider || b.Kind == UiButtonKind.Toggle)
            {
                ApplyRowVisual(b, h);
                return;
            }

            if (b.Disabled)
            {
                b.Background.color = new Color(0.08f, 0.10f, 0.12f, 0.78f);
                b.Border.color = new Color(0.35f, 0.40f, 0.44f, 0.5f);
                if (b.Accent != null)
                {
                    b.Accent.enabled = false;
                }
                b.Label.color = UiTheme.Disabled;
                return;
            }

            if (b.Accent != null)
            {
                b.Accent.enabled = true;
            }

            Color fill;
            Color border;
            Color accent;
            Color text;
            h = Mathf.Clamp01(h);
            switch (b.Kind)
            {
                case UiButtonKind.Primary:
                {
                    Color normal = UiTheme.OverPanel(UiTheme.Cyan, 0.35f, 0.95f);
                    Color hot = UiTheme.OverPanel(UiTheme.Cyan, 0.52f, 0.97f);
                    Color down = UiTheme.OverPanel(UiTheme.Cyan, 0.24f, 0.95f);
                    fill = pressed ? down : Color.Lerp(normal, hot, h);
                    border = Color.Lerp(UiTheme.PanelBorder, UiTheme.Cyan, h);
                    accent = Color.Lerp(UiTheme.Cyan, Color.white, h * 0.85f);
                    text = Color.Lerp(UiTheme.TextPrimary, Color.white, h);
                    break;
                }
                case UiButtonKind.Danger:
                {
                    Color normal = UiTheme.WithAlpha(UiTheme.PanelHex, 0.88f);
                    Color hot = UiTheme.OverPanel(UiTheme.Orange, 0.22f, 0.95f);
                    Color down = UiTheme.OverPanel(UiTheme.Orange, 0.12f, 0.95f);
                    fill = pressed ? down : Color.Lerp(normal, hot, h);
                    border = Color.Lerp(UiTheme.WithAlpha(UiTheme.Orange, 0.80f), UiTheme.Orange, h);
                    accent = Color.Lerp(UiTheme.WithAlpha(UiTheme.Orange, 0.85f), UiTheme.Orange, h);
                    text = Color.Lerp(UiTheme.Orange, Color.Lerp(UiTheme.Orange, Color.white, 0.42f), h);
                    break;
                }
                default:
                {
                    Color normal = UiTheme.WithAlpha(UiTheme.PanelHex, 0.88f);
                    Color hot = UiTheme.OverPanel(UiTheme.Cyan, 0.25f, 0.95f);
                    Color down = UiTheme.OverPanel(UiTheme.Cyan, 0.12f, 0.95f);
                    fill = pressed ? down : Color.Lerp(normal, hot, h);
                    border = Color.Lerp(UiTheme.PanelBorder, Color.Lerp(UiTheme.PanelBorder, UiTheme.Cyan, 0.95f), h);
                    accent = Color.Lerp(UiTheme.WithAlpha(UiTheme.Cyan, 0.55f), UiTheme.Cyan, h);
                    text = Color.Lerp(UiTheme.TextPrimary, Color.white, h);
                    break;
                }
            }

            b.Background.color = fill;
            b.Border.color = border;
            if (b.Accent != null)
            {
                b.Accent.color = accent;
            }
            b.Label.color = text;
        }

        private static void ApplyRowVisual(UiButton b, float h)
        {
            h = Mathf.Clamp01(h);
            if (b.Background != null)
            {
                b.Background.color = UiTheme.WithAlpha(UiTheme.PanelHex, 0.72f * h);
            }
            if (b.Border != null)
            {
                b.Border.color = UiTheme.WithAlpha(UiTheme.Cyan, 0.65f * h);
            }
            if (b.Label != null)
            {
                b.Label.color = Color.Lerp(UiTheme.TextSecondary, UiTheme.TextPrimary, h);
            }
            if (b.Accent != null)
            {
                b.Accent.color = Color.Lerp(UiTheme.WithAlpha(UiTheme.Cyan, 0.55f), UiTheme.Cyan, h);
            }
            if (b.Kind == UiButtonKind.Slider && b.Slider != null && b.Slider.Value != null)
            {
                b.Slider.Value.color = Color.Lerp(UiTheme.TextSecondary, UiTheme.Cyan, h);
            }
            else if (b.Kind == UiButtonKind.Toggle && b.Toggle != null && b.Toggle.Value != null)
            {
                UiToggle toggle = b.Toggle;
                toggle.Value.color = toggle.ValueOn
                    ? Color.Lerp(UiTheme.Cyan, Color.white, h * 0.4f)
                    : Color.Lerp(UiTheme.TextSecondary, UiTheme.TextPrimary, h);
            }
        }

        private void UpdateNavVisuals(float dt)
        {
            float step = dt / UiTheme.ButtonFocusFade;
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            UiButton selected = _selected >= 0 && _selected < _nav.Count ? _nav[_selected] : null;
            bool pressed = false;
            if (selected != null && selected.Kind != UiButtonKind.Slider && selected.Kind != UiButtonKind.Toggle)
            {
                bool keyDown = keyboard != null && (keyboard.enterKey.isPressed ||
                                                    keyboard.numpadEnterKey.isPressed || keyboard.spaceKey.isPressed);
                bool mouseDown = mouse != null && mouse.leftButton.isPressed && _hoveredIndex == _selected &&
                                 _activeSlider == null;
                pressed = !selected.Disabled && (keyDown || mouseDown);
            }

            for (int i = 0; i < _nav.Count; i++)
            {
                float target = i == _selected ? 1f : 0f;
                _navHighlight[i] = Mathf.MoveTowards(_navHighlight[i], target, step);
                ApplyButtonVisual(_nav[i], _navHighlight[i], pressed && i == _selected);
            }
        }

        // ------------------------------------------------------------------ input
        private void Activate(int index)
        {
            if (index < 0 || index >= _nav.Count)
            {
                return;
            }
            UiButton item = _nav[index];
            if (item.Disabled || item.Kind == UiButtonKind.Slider)
            {
                return;
            }
            _ctx.Audio.PlayUiClick();
            item.Action?.Invoke();
        }

        private void HandleMenuInput(float dt)
        {
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;

            // Slider drag continues even when the pointer leaves the row; release persists prefs.
            if (mouse != null && _activeSlider != null)
            {
                if (mouse.leftButton.isPressed)
                {
                    SetSliderFromPointer(_activeSlider, mouse.position.ReadValue());
                }
                else
                {
                    _activeSlider = null;
                    PlayerPrefs.Save();
                }
            }

            if (mouse != null)
            {
                Vector2 position = mouse.position.ReadValue();
                bool moved = (position - _lastMousePos).sqrMagnitude > 0.25f;
                _lastMousePos = position;

                int hovered = -1;
                for (int i = 0; i < _nav.Count; i++)
                {
                    UiButton item = _nav[i];
                    if (!item.Disabled && RectTransformUtility.RectangleContainsScreenPoint(item.Rect, position, null))
                    {
                        hovered = i;
                        break;
                    }
                }
                _hoveredIndex = hovered;

                // Hover only takes over when the pointer actually moves, so keyboard focus is never fought.
                if (moved && hovered >= 0 && hovered != _selected)
                {
                    _selected = hovered;
                    _repeatDir = 0;
                    _repeatTimer = 0f;
                }

                if (mouse.leftButton.wasPressedThisFrame && hovered >= 0 && _activeSlider == null)
                {
                    UiButton item = _nav[hovered];
                    if (item.Kind == UiButtonKind.Slider)
                    {
                        _selected = hovered;
                        _activeSlider = item;
                        _repeatDir = 0;
                        _repeatTimer = 0f;
                        SetSliderFromPointer(item, position);
                        _ctx.Audio.PlayUiClick();
                        return;
                    }
                    // Clicking focuses the button first so mouse and keyboard share one highlight.
                    _selected = hovered;
                    _repeatDir = 0;
                    _repeatTimer = 0f;
                    Activate(hovered);
                    return;
                }
            }

            if (keyboard == null)
            {
                return;
            }

            UiButton current = _selected >= 0 && _selected < _nav.Count ? _nav[_selected] : null;
            bool down = keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame;
            bool up = keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame;
            bool right = keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame;
            bool left = keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame;
            bool rightHeld = keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed;
            bool leftHeld = keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed;

            if (current != null && current.Kind == UiButtonKind.Slider)
            {
                int dir = 0;
                if (right || rightHeld)
                {
                    dir = 1;
                }
                if (left || leftHeld)
                {
                    dir = (right || rightHeld) ? 0 : -1;
                }
                if (dir != 0)
                {
                    if (dir != _repeatDir || _repeatTimer <= 0f)
                    {
                        StepSlider(current, dir);
                        _repeatDir = dir;
                        _repeatTimer = 0.34f;
                    }
                    else
                    {
                        _repeatTimer -= dt;
                        if (_repeatTimer <= 0f)
                        {
                            StepSlider(current, dir);
                            _repeatTimer = 0.06f;
                        }
                    }
                }
                else
                {
                    _repeatDir = 0;
                    _repeatTimer = 0f;
                }
            }
            else
            {
                _repeatDir = 0;
                _repeatTimer = 0f;
                if (current != null && current.Kind == UiButtonKind.Toggle && (left || right))
                {
                    Activate(_selected);
                    return;
                }
            }

            bool sliderRow = current != null && current.Kind == UiButtonKind.Slider;
            int step = 0;
            if (down)
            {
                step = 1;
            }
            else if (up)
            {
                step = -1;
            }
            else if (!sliderRow && right)
            {
                step = 1;
            }
            else if (!sliderRow && left)
            {
                step = -1;
            }

            if (step != 0)
            {
                _selected = (_selected + step + _nav.Count) % _nav.Count;
                _repeatDir = 0;
                _repeatTimer = 0f;
                _ctx.Audio.PlayUiClick();
            }

            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame ||
                keyboard.spaceKey.wasPressedThisFrame)
            {
                Activate(_selected);
            }
        }

        // ------------------------------------------------------------------ slider helpers
        private void SetSliderFromPointer(UiButton item, Vector2 screenPosition)
        {
            if (item == null || item.Slider == null || item.Slider.Track == null)
            {
                return;
            }
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(item.Slider.Track, screenPosition, null,
                    out Vector2 local))
            {
                return;
            }
            float width = item.Slider.Track.rect.width;
            if (width <= 0.01f)
            {
                return;
            }
            SetSliderValue(item, Mathf.Clamp01(local.x / width));
        }

        private void StepSlider(UiButton item, int direction)
        {
            if (item == null || item.Slider == null)
            {
                return;
            }
            float next = Mathf.Clamp01(item.Slider.Value01 + direction * 0.05f);
            if (Mathf.Abs(next - item.Slider.Value01) < 0.0005f)
            {
                return;
            }
            SetSliderValue(item, next);
            PlayerPrefs.Save();
            _ctx.Audio.Play(SfxId.UIClick, 0.45f, 1.08f);
        }

        private void SetSliderValue(UiButton item, float value01)
        {
            UiSlider slider = item.Slider;
            value01 = Mathf.Clamp01(value01);
            slider.Value01 = value01;
            if (slider.Value != null)
            {
                slider.Value.text = Mathf.RoundToInt(value01 * 100f).ToString();
            }
            if (slider.Track != null)
            {
                if (slider.Knob != null)
                {
                    slider.Knob.rectTransform.anchoredPosition = new Vector2(value01 * slider.Track.rect.width, 0f);
                }
                if (slider.Fill != null)
                {
                    slider.Fill.fillAmount = value01;
                }
            }
            slider.OnChanged?.Invoke(value01);
        }

        // ------------------------------------------------------------------ frame
        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _uiTime = Time.unscaledTime;

            if (_nav.Count > 0)
            {
                HandleMenuInput(dt);
                UpdateNavVisuals(dt);
            }
            else
            {
                _hoveredIndex = -1;
            }

            UpdateHud(dt);
            UpdateScreens(dt);
        }
    }
}
