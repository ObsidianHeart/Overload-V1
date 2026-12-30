using UnityEngine;
using UnityEngine.UI;

namespace Overload
{
    /// <summary>
    /// Central game-feel service: hit pause, camera shake, damage vignette, directional damage
    /// wedge and screen flashes.
    /// </summary>
    public class GameFeel : MonoBehaviour
    {
        private ArenaCamera _camera;
        private Image _hurtOverlay;
        private Image _flashOverlay;
        private Image _wedge;
        private RectTransform _overlayRect;
        private float _hurtAlpha;
        private float _flashAlpha;
        private float _flashFade;
        private float _wedgeTimer;
        private float _wedgeDuration = 0.5f;
        private float _pauseTimer;
        private float _pauseLength;
        private Color _flashColor = Color.white;
        private Canvas _canvas;

        public void Initialize(ArenaCamera rig)
        {
            _camera = rig;
            BuildOverlay();
        }

        private void BuildOverlay()
        {
            var canvasObject = new GameObject("Feel Overlay");
            canvasObject.transform.SetParent(transform, false);
            _canvas = canvasObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 40;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            _overlayRect = canvasObject.GetComponent<RectTransform>();

            var hurt = new GameObject("Damage Vignette");
            hurt.transform.SetParent(canvasObject.transform, false);
            _hurtOverlay = hurt.AddComponent<Image>();
            _hurtOverlay.sprite = UiSprites.Vignette;
            _hurtOverlay.color = new Color(1f, 0.1f, 0.15f, 0f);
            _hurtOverlay.raycastTarget = false;
            Stretch(_hurtOverlay.rectTransform);

            var flash = new GameObject("Screen Flash");
            flash.transform.SetParent(canvasObject.transform, false);
            _flashOverlay = flash.AddComponent<Image>();
            _flashOverlay.color = new Color(1f, 1f, 1f, 0f);
            _flashOverlay.raycastTarget = false;
            Stretch(_flashOverlay.rectTransform);

            // Directional damage wedge: a red pointer near the screen edge aimed at the attacker.
            var wedgeObject = new GameObject("Damage Direction");
            wedgeObject.transform.SetParent(canvasObject.transform, false);
            _wedge = wedgeObject.AddComponent<Image>();
            _wedge.sprite = UiSprites.Wedge;
            _wedge.color = new Color(GameColors.Red.r, GameColors.Red.g, GameColors.Red.b, 0f);
            _wedge.raycastTarget = false;
            var wedgeRect = _wedge.rectTransform;
            wedgeRect.anchorMin = new Vector2(0.5f, 0.5f);
            wedgeRect.anchorMax = new Vector2(0.5f, 0.5f);
            wedgeRect.pivot = new Vector2(0.5f, 0.5f);
            wedgeRect.sizeDelta = new Vector2(185f, 62f);
            wedgeRect.anchoredPosition = Vector2.zero;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public void SetCamera(ArenaCamera rig)
        {
            _camera = rig;
        }

        public void Shake(float amount)
        {
            _camera?.AddShake(amount);
        }

        public void HitPause(float duration)
        {
            // Never unfreeze a paused or tip-frozen game.
            if (duration <= 0f || Time.timeScale <= 0f)
            {
                return;
            }
            if (_pauseTimer <= 0f)
            {
                _pauseLength = duration;
            }
            _pauseTimer = Mathf.Max(_pauseTimer, duration);
            Time.timeScale = 0.035f;
        }

        /// <summary>Red edge vignette fading over 0.3 s.</summary>
        public void HurtFlash(float damage)
        {
            float amount = Mathf.Clamp(damage / 35f, 0.25f, 1f);
            _hurtAlpha = Mathf.Max(_hurtAlpha, amount);
            Shake(0.22f + amount * 0.25f);
        }

        /// <summary>Vignette plus a 0.5 s wedge pointing from the victim toward the attacker.</summary>
        public void HurtFlash(float damage, Vector3 sourcePosition, Vector3 victimPosition)
        {
            HurtFlash(damage);
            ShowDamageWedge(sourcePosition, victimPosition);
        }

        public void ShowDamageWedge(Vector3 sourcePosition, Vector3 victimPosition)
        {
            if (_wedge == null)
            {
                return;
            }

            Transform view = _camera != null ? _camera.transform : (Camera.main != null ? Camera.main.transform : null);
            Vector3 toSource = sourcePosition - victimPosition;
            toSource.y = 0f;
            float screenX;
            float screenY;
            if (view != null)
            {
                Vector3 right = Vector3.ProjectOnPlane(view.right, Vector3.up);
                Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up);
                if (right.sqrMagnitude < 0.0001f || forward.sqrMagnitude < 0.0001f)
                {
                    right = Vector3.right;
                    forward = Vector3.forward;
                }
                right.Normalize();
                forward.Normalize();
                screenX = Vector3.Dot(toSource, right);
                screenY = Vector3.Dot(toSource, forward);
            }
            else
            {
                screenX = toSource.x;
                screenY = toSource.z;
            }
            // Canvas +y matches the camera forward direction on screen, +x matches camera right.
            Vector2 plane = new Vector2(screenX, screenY);
            if (plane.sqrMagnitude < 0.0001f)
            {
                return;
            }
            plane.Normalize();
            float angle = Mathf.Atan2(plane.x, plane.y) * Mathf.Rad2Deg;
            float width = _overlayRect != null && _overlayRect.rect.width > 1f ? _overlayRect.rect.width : 1920f;
            float height = _overlayRect != null && _overlayRect.rect.height > 1f ? _overlayRect.rect.height : 1080f;
            float radius = Mathf.Min(width, height) * 0.39f;
            _wedge.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(angle * Mathf.Deg2Rad), Mathf.Cos(angle * Mathf.Deg2Rad)) * radius;
            _wedge.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -angle);
            _wedgeTimer = _wedgeDuration;
            _wedge.color = new Color(GameColors.Red.r, GameColors.Red.g, GameColors.Red.b, 1f);
        }

        public void FlashScreen(Color color, float duration)
        {
            _flashColor = color;
            _flashAlpha = 0.55f;
            _flashFade = 0.55f / Mathf.Max(0.05f, duration);
            _flashOverlay.color = new Color(color.r, color.g, color.b, _flashAlpha);
        }

        public void ResetEffects()
        {
            _hurtAlpha = 0f;
            _flashAlpha = 0f;
            _wedgeTimer = 0f;
            _hurtOverlay.color = new Color(1f, 0.1f, 0.15f, 0f);
            _flashOverlay.color = new Color(1f, 1f, 1f, 0f);
            if (_wedge != null)
            {
                _wedge.color = new Color(GameColors.Red.r, GameColors.Red.g, GameColors.Red.b, 0f);
            }
            _pauseTimer = 0f;
            Time.timeScale = 1f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_pauseTimer > 0f)
            {
                _pauseTimer -= dt;
                if (_pauseTimer <= 0f && Time.timeScale < 0.5f && Time.timeScale > 0f)
                {
                    Time.timeScale = 1f;
                }
            }

            if (_hurtAlpha > 0f)
            {
                _hurtAlpha = Mathf.MoveTowards(_hurtAlpha, 0f, dt / 0.3f);
                if (_hurtOverlay != null)
                {
                    _hurtOverlay.color = new Color(1f, 0.09f, 0.14f, _hurtAlpha * 0.65f);
                }
            }

            if (_wedgeTimer > 0f)
            {
                _wedgeTimer = Mathf.Max(0f, _wedgeTimer - dt);
                float alpha = _wedgeTimer / _wedgeDuration;
                alpha = Mathf.Clamp01(alpha * 1.6f);
                _wedge.color = new Color(GameColors.Red.r, GameColors.Red.g, GameColors.Red.b, alpha);
            }

            if (_flashAlpha > 0f)
            {
                _flashAlpha = Mathf.Max(0f, _flashAlpha - _flashFade * dt);
                if (_flashOverlay != null)
                {
                    _flashOverlay.color = new Color(_flashColor.r, _flashColor.g, _flashColor.b, _flashAlpha);
                }
            }
        }
    }

    /// <summary>
    /// Runtime-generated UI sprites so the prototype needs no imported art. Panels, frames,
    /// keycaps and bars use 9-slice borders so they stretch cleanly at any resolution.
    /// </summary>
    public static class UiSprites
    {
        private static Sprite _white;
        private static Sprite _panel;
        private static Sprite _frame;
        private static Sprite _keycap;
        private static Sprite _keycapFrame;
        private static Sprite _bar;
        private static Sprite _vignette;
        private static Sprite _gradient;
        private static Sprite _leftGradient;
        private static Sprite _ring;
        private static Sprite _arrow;
        private static Sprite _mouse;
        private static Sprite _wedge;
        private static Sprite _hexagon;
        private static Sprite _bolt;
        private static Sprite _canister;
        private static Sprite _diamond;

        /// <summary>Drops the cached sprites so they are rebuilt from fresh textures next session.</summary>
        public static void ResetCache()
        {
            _white = null;
            _panel = null;
            _frame = null;
            _keycap = null;
            _keycapFrame = null;
            _bar = null;
            _vignette = null;
            _gradient = null;
            _leftGradient = null;
            _ring = null;
            _mouse = null;
            _arrow = null;
            _wedge = null;
            _hexagon = null;
            _bolt = null;
            _canister = null;
            _diamond = null;
        }

        public static Sprite White
        {
            get
            {
                if (_white == null)
                {
                    var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                    var pixels = new Color32[16];
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        pixels[i] = new Color32(255, 255, 255, 255);
                    }
                    texture.SetPixels32(pixels);
                    texture.Apply(false, true);
                    _white = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 100f,
                        0, SpriteMeshType.FullRect);
                    _white.name = "UI White";
                }
                return _white;
            }
        }

        /// <summary>Solid panel fill: 12 px cut corners at reference scale (baked at 2x for crisp edges).</summary>
        public static Sprite Panel
        {
            get
            {
                if (_panel == null)
                {
                    _panel = BuildChamfer("UI Panel", 128, 24, 0, false);
                }
                return _panel;
            }
        }

        /// <summary>2 px cyan-tintable panel border with the same 12 px cut corners.</summary>
        public static Sprite Frame
        {
            get
            {
                if (_frame == null)
                {
                    _frame = BuildChamfer("UI Panel Frame", 128, 24, 4, true);
                }
                return _frame;
            }
        }

        /// <summary>Rounded keycap fill (6 px radius at reference scale, baked at 2x).</summary>
        public static Sprite Keycap
        {
            get
            {
                if (_keycap == null)
                {
                    _keycap = BuildRounded("UI Keycap", 64, 12, 0, false);
                }
                return _keycap;
            }
        }

        /// <summary>2 px keycap border.</summary>
        public static Sprite KeycapFrame
        {
            get
            {
                if (_keycapFrame == null)
                {
                    _keycapFrame = BuildRounded("UI Keycap Frame", 64, 12, 4, true);
                }
                return _keycapFrame;
            }
        }

        /// <summary>Bar fill/track with 4 px cut corners.</summary>
        public static Sprite Bar
        {
            get
            {
                if (_bar == null)
                {
                    _bar = BuildChamfer("UI Bar", 32, 8, 0, false, 8);
                }
                return _bar;
            }
        }

        public static Sprite Vignette
        {
            get
            {
                if (_vignette == null)
                {
                    const int size = 256;
                    var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                    {
                        name = "Damage Vignette",
                        wrapMode = TextureWrapMode.Clamp,
                        filterMode = FilterMode.Bilinear
                    };
                    var pixels = new Color32[size * size];
                    Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
                    for (int y = 0; y < size; y++)
                    {
                        for (int x = 0; x < size; x++)
                        {
                            float dx = (x - center.x) / center.x;
                            float dy = (y - center.y) / center.y;
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            float a = Mathf.Clamp01((d - 0.38f) / 0.78f);
                            a = a * a * 0.9f;
                            pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                        }
                    }
                    texture.SetPixels32(pixels);
                    texture.Apply(false, true);
                    _vignette = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
                    _vignette.name = "UI Vignette";
                }
                return _vignette;
            }
        }

        /// <summary>Hollow ring used for HUD countdown rings, crosshair ring and hit outline.</summary>
        public static Sprite Ring
        {
            get
            {
                if (_ring == null)
                {
                    _ring = BuildRing("UI Ring", 128, 0.96f, 0.78f);
                }
                return _ring;
            }
        }

        public static Sprite RingThin
        {
            get
            {
                return Ring;
            }
        }

        /// <summary>Dart shaped pointer pointing up, used for off-screen enemy arrows.</summary>
        public static Sprite Arrow
        {
            get
            {
                if (_arrow == null)
                {
                    const int size = 64;
                    _arrow = BuildPolygon("UI Arrow", size, p =>
                    {
                        Vector2 a = new Vector2(0.5f, 0.96f);
                        Vector2 b = new Vector2(0.06f, 0.08f);
                        Vector2 c = new Vector2(0.94f, 0.08f);
                        Vector2 notch = new Vector2(0.5f, 0.36f);
                        return InTriangle(p, a, b, notch) || InTriangle(p, a, notch, c);
                    });
                }
                return _arrow;
            }
        }

        /// <summary>Mouse button icon (two top buttons, scroll wheel, rounded body) used for right-click actions.</summary>
        public static Sprite Mouse
        {
            get
            {
                if (_mouse == null)
                {
                    _mouse = BuildMouse("UI Mouse", 96, 128);
                }
                return _mouse;
            }
        }

        /// <summary>Wedge pointing up (rotated toward the attacker), used for damage direction.</summary>
        public static Sprite Wedge
        {
            get
            {
                if (_wedge == null)
                {
                    const int w = 128;
                    const int h = 64;
                    _wedge = BuildPolygon("UI Damage Wedge", w, h, p =>
                    {
                        Vector2 a = new Vector2(0.5f, 0.98f);
                        Vector2 b = new Vector2(0.02f, 0.10f);
                        Vector2 c = new Vector2(0.98f, 0.10f);
                        Vector2 notch = new Vector2(0.5f, 0.30f);
                        return InTriangle(p, a, b, notch) || InTriangle(p, a, notch, c);
                    });
                }
                return _wedge;
            }
        }

        public static Sprite Hexagon
        {
            get
            {
                if (_hexagon == null)
                {
                    _hexagon = BuildPolygon("UI Shield Hexagon", 64, p =>
                    {
                        float dx = Mathf.Abs(p.x - 0.5f);
                        float dy = Mathf.Abs(p.y - 0.5f);
                        return dx <= 0.42f && dy <= 0.36f && dx * 0.5f + dy <= 0.44f;
                    });
                }
                return _hexagon;
            }
        }

        public static Sprite Bolt
        {
            get
            {
                if (_bolt == null)
                {
                    _bolt = BuildPolygon("UI Buffer Bolt", 64, p =>
                    {
                        // Lightning bolt polygon, in 0..1 texture space.
                        Vector2[] poly =
                        {
                            new Vector2(0.60f, 0.96f), new Vector2(0.20f, 0.52f), new Vector2(0.44f, 0.52f),
                            new Vector2(0.34f, 0.04f), new Vector2(0.82f, 0.56f), new Vector2(0.54f, 0.56f),
                            new Vector2(0.70f, 0.96f)
                        };
                        return InPolygon(p, poly);
                    });
                }
                return _bolt;
            }
        }

        public static Sprite Canister
        {
            get
            {
                if (_canister == null)
                {
                    _canister = BuildPolygon("UI Stun Canister", 64, p =>
                    {
                        float dx = Mathf.Abs(p.x - 0.5f);
                        float dy = p.y - 0.5f;
                        // Vertical canister body with rounded ends and a small cap.
                        bool body = dx <= 0.24f && dy >= -0.42f && dy <= 0.30f &&
                                    (Mathf.Abs(dy) < 0.30f || dx * dx + (Mathf.Abs(dy) - 0.30f) * (Mathf.Abs(dy) - 0.30f) <= 0.24f * 0.24f);
                        bool cap = dx <= 0.13f && dy > 0.30f && dy <= 0.44f;
                        return body || cap;
                    });
                }
                return _canister;
            }
        }

        public static Sprite Diamond
        {
            get
            {
                if (_diamond == null)
                {
                    _diamond = BuildPolygon("UI Hostile Diamond", 48, p =>
                    {
                        float dx = Mathf.Abs(p.x - 0.5f);
                        float dy = Mathf.Abs(p.y - 0.5f);
                        return dx + dy <= 0.42f;
                    });
                }
                return _diamond;
            }
        }

        /// <summary>Horizontal gradient: opaque-ish at the left edge fading to clear at 65% width.</summary>
        public static Sprite LeftGradient
        {
            get
            {
                if (_leftGradient == null)
                {
                    const int width = 128;
                    const int height = 4;
                    var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                    {
                        name = "UI Left Gradient",
                        wrapMode = TextureWrapMode.Clamp,
                        filterMode = FilterMode.Bilinear
                    };
                    var pixels = new Color32[width * height];
                    for (int y = 0; y < height; y++)
                    {
                        for (int x = 0; x < width; x++)
                        {
                            float t = x / (float)(width - 1);
                            float fade = Mathf.Clamp01(1f - t / 0.65f);
                            fade = fade * fade * (3f - 2f * fade);
                            pixels[y * width + x] = new Color32(255, 255, 255, (byte)(fade * 255f));
                        }
                    }
                    texture.SetPixels32(pixels);
                    texture.Apply(false, true);
                    _leftGradient = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
                    _leftGradient.name = "UI Left Gradient";
                }
                return _leftGradient;
            }
        }

        public static Sprite Gradient
        {
            get
            {
                if (_gradient == null)
                {
                    const int height = 128;
                    var texture = new Texture2D(4, height, TextureFormat.RGBA32, false)
                    {
                        name = "Screen Gradient",
                        wrapMode = TextureWrapMode.Clamp,
                        filterMode = FilterMode.Bilinear
                    };
                    var pixels = new Color32[4 * height];
                    for (int y = 0; y < height; y++)
                    {
                        float t = y / (float)(height - 1);
                        float a = Mathf.Lerp(0.12f, 0.85f, t * t);
                        var c = new Color32(255, 255, 255, (byte)(a * 255f));
                        for (int x = 0; x < 4; x++)
                        {
                            pixels[y * 4 + x] = c;
                        }
                    }
                    texture.SetPixels32(pixels);
                    texture.Apply(false, true);
                    _gradient = Sprite.Create(texture, new Rect(0f, 0f, 4f, height), new Vector2(0.5f, 0.5f), 100f);
                    _gradient.name = "UI Gradient";
                }
                return _gradient;
            }
        }

        // ------------------------------------------------------------------ sprite builders
        private static Sprite BuildChamfer(string name, int size, int corner, int border, bool ringOnly, int slice = -1)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool inside = InChamfer(x, y, size, corner);
                    bool alpha = ringOnly ? inside && !InChamferInset(x, y, size, corner, border) : inside;
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha ? (byte)255 : (byte)0);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            float b = slice > 0 ? slice : corner * 2 + 4;
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 200f, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        private static bool InChamfer(int x, int y, int size, int corner)
        {
            int dx = x < size / 2 ? x : size - 1 - x;
            int dy = y < size / 2 ? y : size - 1 - y;
            return dx + dy >= corner;
        }

        private static bool InChamferInset(int x, int y, int size, int corner, int inset)
        {
            int dx = x < size / 2 ? x : size - 1 - x;
            int dy = y < size / 2 ? y : size - 1 - y;
            // Inset the straight edges and the diagonal corner cut.
            return dx >= inset && dy >= inset && dx + dy >= corner + Mathf.CeilToInt(inset * 1.42f);
        }

        private static Sprite BuildRounded(string name, int size, int radius, int border, bool ringOnly)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool inside = InRound(x, y, size, radius, 0);
                    bool alpha = ringOnly ? inside && !InRound(x, y, size, radius, border) : inside;
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha ? (byte)255 : (byte)0);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            float slice = Mathf.Min(size * 0.5f - 1, radius + border + 1);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 200f, 0,
                SpriteMeshType.FullRect, new Vector4(slice, slice, slice, slice));
        }

        private static bool InRound(int x, int y, int size, int radius, int inset)
        {
            int px = x + 0.5f > size * 0.5f ? 0 : 1;
            int py = y + 0.5f > size * 0.5f ? 0 : 1;
            // Measure from the nearest corner; the 2x2 centre is always inside.
            float cx = px == 1 ? x : size - 1 - x;
            float cy = py == 1 ? y : size - 1 - y;
            float r = radius - inset;
            if (r <= 0f)
            {
                return x >= inset && y >= inset && x < size - inset && y < size - inset;
            }
            if (cx < r && cy < r)
            {
                float ddx = r - cx - 0.5f;
                float ddy = r - cy - 0.5f;
                return ddx * ddx + ddy * ddy <= r * r;
            }
            return x >= inset && y >= inset && x < size - inset && y < size - inset;
        }

        private static Sprite BuildRing(string name, int size, float outer, float inner)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((outer - d) / 0.03f) * Mathf.Clamp01((d - inner) / 0.03f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildPolygon(string name, int size, System.Func<Vector2, bool> inside)
        {
            return BuildPolygon(name, size, size, inside);
        }

        private static Sprite BuildPolygon(string name, int width, int height, System.Func<Vector2, bool> inside)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float coverage = 0f;
                    for (int sy = 0; sy < 2; sy++)
                    {
                        for (int sx = 0; sx < 2; sx++)
                        {
                            var p = new Vector2((x + 0.25f + sx * 0.5f) / width, (y + 0.25f + sy * 0.5f) / height);
                            if (inside(p))
                            {
                                coverage += 0.25f;
                            }
                        }
                    }
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)(coverage * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildMouse(string name, int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[width * height];
            Color light = new Color(0.91f, 0.965f, 1f, 1f);
            Color shaded = new Color(0.36f, 0.43f, 0.50f, 1f);
            Color stroke = new Color(0.63f, 0.72f, 0.78f, 1f);
            const int samples = 4;
            const float inv = 1f / samples;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int covered = 0;
                    float r = 0f;
                    float g = 0f;
                    float b = 0f;
                    for (int sy = 0; sy < samples; sy++)
                    {
                        for (int sx = 0; sx < samples; sx++)
                        {
                            var p = new Vector2((x + (sx + 0.5f) * inv) / width,
                                (y + (sy + 0.5f) * inv) / height);
                            if (SampleMouse(p, light, shaded, stroke, out Color c))
                            {
                                covered++;
                                r += c.r;
                                g += c.g;
                                b += c.b;
                            }
                        }
                    }
                    if (covered > 0)
                    {
                        float k = 1f / covered;
                        byte alpha = (byte)Mathf.RoundToInt(covered * 255f / (samples * samples));
                        pixels[y * width + x] = new Color32((byte)Mathf.RoundToInt(r * k * 255f),
                            (byte)Mathf.RoundToInt(g * k * 255f), (byte)Mathf.RoundToInt(b * k * 255f), alpha);
                    }
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static bool SampleMouse(Vector2 p, Color light, Color shaded, Color stroke, out Color color)
        {
            color = stroke;
            if (!InMouseTop(p, 0f) && !InMouseBottom(p, 0f))
            {
                return false;
            }

            // Scroll wheel sits on top of the button split.
            if (InMousePill(p, 0.405f, 0.595f, 0.60f, 0.885f))
            {
                color = InMousePill(p, 0.439f, 0.561f, 0.634f, 0.851f) ? light : stroke;
                return true;
            }

            bool leftOfCenter = p.x < 0.476f;
            bool rightOfCenter = p.x > 0.524f;
            if (InMouseTop(p, 0.042f) && p.y > 0.525f && (leftOfCenter || rightOfCenter))
            {
                color = rightOfCenter ? shaded : light;
                return true;
            }
            if (InMouseBottom(p, 0.042f) && p.y < 0.477f)
            {
                color = light;
                return true;
            }
            color = stroke;
            return true;
        }

        private static bool InMouseTop(Vector2 p, float inset)
        {
            float left = 0.09f + inset;
            float right = 0.91f - inset;
            float top = 0.97f - inset;
            const float bottom = 0.50f;
            if (p.x < left || p.x > right || p.y < bottom || p.y > top)
            {
                return false;
            }
            float r = Mathf.Max(0.01f, 0.30f - inset);
            if (p.y > top - r)
            {
                if (p.x < left + r)
                {
                    float dx = p.x - (left + r);
                    float dy = p.y - (top - r);
                    return dx * dx + dy * dy <= r * r;
                }
                if (p.x > right - r)
                {
                    float dx = p.x - (right - r);
                    float dy = p.y - (top - r);
                    return dx * dx + dy * dy <= r * r;
                }
            }
            return true;
        }

        private static bool InMouseBottom(Vector2 p, float inset)
        {
            float left = 0.09f + inset;
            float right = 0.91f - inset;
            float bottom = 0.03f + inset;
            const float top = 0.55f;
            if (p.x < left || p.x > right || p.y < bottom || p.y > top)
            {
                return false;
            }
            float r = Mathf.Max(0.01f, 0.34f - inset);
            if (p.y < bottom + r)
            {
                if (p.x < left + r)
                {
                    float dx = p.x - (left + r);
                    float dy = p.y - (bottom + r);
                    return dx * dx + dy * dy <= r * r;
                }
                if (p.x > right - r)
                {
                    float dx = p.x - (right - r);
                    float dy = p.y - (bottom + r);
                    return dx * dx + dy * dy <= r * r;
                }
            }
            return true;
        }

        private static bool InMousePill(Vector2 p, float x0, float x1, float y0, float y1)
        {
            if (p.x < x0 || p.x > x1 || p.y < y0 || p.y > y1)
            {
                return false;
            }
            float radius = (x1 - x0) * 0.5f;
            float cy = Mathf.Clamp(p.y, y0 + radius, y1 - radius);
            float dx = p.x - (x0 + x1) * 0.5f;
            float dy = p.y - cy;
            return dx * dx + dy * dy <= radius * radius;
        }

        private static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(p - a, b - a);
            float d2 = Cross(p - b, c - b);
            float d3 = Cross(p - c, a - c);
            bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
            bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(hasNeg && hasPos);
        }

        private static bool InPolygon(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            int n = poly.Length;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        private static float Cross(Vector2 u, Vector2 v)
        {
            return u.x * v.y - u.y * v.x;
        }
    }
}
