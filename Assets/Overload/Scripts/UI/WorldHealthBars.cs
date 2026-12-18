using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Overload
{
    /// <summary>
    /// Small screen-space enemy health bars: 96 x 8 at 10 m, scaled 0.6-1.2 by distance.
    /// Shown after the first hit and hidden again 3 s after the last damage (EnemyBase.ShowHealthBar).
    /// No names; the Core Warden only uses the top boss bar.
    /// </summary>
    public class WorldHealthBars : MonoBehaviour
    {
        private const int MaxBars = 16;
        private const float BaseWidth = 96f;
        private const float BaseHeight = 8f;
        private const float ReferenceDistance = 10f;

        private GameContext _ctx;
        private Camera _camera;
        private RectTransform _canvasRect;
        private readonly List<Bar> _bars = new List<Bar>(MaxBars);

        private class Bar
        {
            public GameObject Root;
            public RectTransform Rect;
            public Image Fill;
            public Image Background;
            public EnemyBase Enemy;
        }

        public void Initialize(GameContext ctx)
        {
            _ctx = ctx;
            _camera = ctx.MainCamera;

            var canvasObject = new GameObject("Enemy Health Bars");
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 8;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            _canvasRect = canvasObject.GetComponent<RectTransform>();

            for (int i = 0; i < MaxBars; i++)
            {
                _bars.Add(CreateBar(canvasObject.transform));
            }
        }

        private Bar CreateBar(Transform parent)
        {
            var bar = new Bar();
            bar.Root = new GameObject("Bar");
            bar.Root.transform.SetParent(parent, false);
            bar.Rect = bar.Root.AddComponent<RectTransform>();
            bar.Rect.sizeDelta = new Vector2(BaseWidth, BaseHeight);

            var backgroundObject = new GameObject("Back");
            backgroundObject.transform.SetParent(bar.Root.transform, false);
            bar.Background = backgroundObject.AddComponent<Image>();
            bar.Background.sprite = UiSprites.Bar;
            bar.Background.type = Image.Type.Sliced;
            bar.Background.color = new Color(0.043f, 0.059f, 0.086f, 0.82f);
            bar.Background.raycastTarget = false;
            Stretch(bar.Background.rectTransform);

            var fillObject = new GameObject("Fill");
            fillObject.transform.SetParent(bar.Root.transform, false);
            bar.Fill = fillObject.AddComponent<Image>();
            bar.Fill.sprite = UiSprites.White;
            bar.Fill.type = Image.Type.Filled;
            bar.Fill.fillMethod = Image.FillMethod.Horizontal;
            bar.Fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            bar.Fill.fillAmount = 1f;
            bar.Fill.color = GameColors.Orange;
            bar.Fill.raycastTarget = false;
            var fillRect = bar.Fill.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(1f, 1f);
            fillRect.offsetMax = new Vector2(-1f, -1f);

            bar.Root.SetActive(false);
            return bar;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void LateUpdate()
        {
            if (_camera == null || _canvasRect == null)
            {
                _camera = Camera.main;
                if (_camera == null)
                {
                    return;
                }
            }

            float canvasScale = Mathf.Max(0.0001f, _canvasRect.localScale.x);
            int used = 0;
            var active = EnemyBase.Active;
            for (int i = 0; i < active.Count && used < _bars.Count; i++)
            {
                EnemyBase enemy = active[i];
                if (enemy == null || !enemy.isActiveAndEnabled || enemy.IsDead || enemy.Stats == null)
                {
                    continue;
                }
                if (!enemy.ShowHealthBar || enemy.Health == null)
                {
                    continue;
                }
                if (enemy.Stats.kind == EnemyKind.CoreWarden)
                {
                    continue;
                }

                Vector3 screen = _camera.WorldToScreenPoint(enemy.HealthBarPosition);
                if (screen.z <= 0.1f || screen.x < 0f || screen.x > Screen.width || screen.y < 0f ||
                    screen.y > Screen.height)
                {
                    continue;
                }

                Bar bar = _bars[used];
                used++;
                if (!bar.Root.activeSelf)
                {
                    bar.Root.SetActive(true);
                }
                bar.Enemy = enemy;

                RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, null,
                    out Vector2 local);
                bar.Rect.anchoredPosition = local;

                float distance = Vector3.Distance(_camera.transform.position, enemy.Center);
                float scale = Mathf.Clamp(ReferenceDistance / Mathf.Max(0.1f, distance), 0.6f, 1.2f);
                bar.Rect.localScale = new Vector3(scale, scale, 1f);
                float normalized = enemy.Health.Normalized;
                bar.Fill.fillAmount = normalized;
                bar.Fill.color = Color.Lerp(GameColors.Red, GameColors.Orange, normalized);
            }

            for (int i = used; i < _bars.Count; i++)
            {
                if (_bars[i].Root.activeSelf)
                {
                    _bars[i].Root.SetActive(false);
                }
            }
        }
    }
}
