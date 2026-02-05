using UnityEngine;
using UnityEngine.UI;

namespace SkyDuet.Core.VFX
{
    // Creates a fullscreen UI overlay and fades it out for a quick camera flash
    public class CameraFlashService : MonoBehaviour
    {
        [Tooltip("Sorting order of the overlay Canvas so it appears on top of UI")] public int SortingOrder = 32760;

        private Canvas _canvas;
        private Image _image;
        private float _timer;
        private float _duration;
        private bool _active;
        private bool _useUnscaled;
        private Color _baseColor = Color.white;
        private float _maxAlpha = 1f;

        private void Awake()
        {
            gameObject.name = "[CameraFlashService]";
            DontDestroyOnLoad(gameObject);
            EnsureOverlay();
        }

        private void EnsureOverlay()
        {
            if (_canvas == null)
            {
                _canvas = gameObject.GetComponent<Canvas>();
                if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.sortingOrder = SortingOrder;
                _canvas.pixelPerfect = true;
            }

            var raycaster = gameObject.GetComponent<GraphicRaycaster>();
            if (raycaster == null) raycaster = gameObject.AddComponent<GraphicRaycaster>();
            raycaster.ignoreReversedGraphics = true;

            if (_image == null)
            {
                var go = new GameObject("FlashOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(_canvas.transform, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                _image = go.GetComponent<Image>();
                _image.color = Color.clear;
                _image.raycastTarget = false;
            }
        }

        // Triggers a flash: overlay fades from maxAlpha to 0 over duration
        public void Flash(float duration, Color color, float maxAlpha = 1f, bool useUnscaledTime = true)
        {
            EnsureOverlay();
            _duration = Mathf.Max(0.01f, duration);
            _baseColor = new Color(color.r, color.g, color.b, 1f);
            _maxAlpha = Mathf.Clamp01(maxAlpha);
            _useUnscaled = useUnscaledTime;
            _timer = 0f;
            _active = true;
            SetAlpha(_maxAlpha);
        }

        private void Update()
        {
            if (!_active || _image == null) return;
            float dt = _useUnscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            _timer += dt;
            float t = Mathf.Clamp01(_timer / _duration);
            float a = Mathf.Lerp(_maxAlpha, 0f, t);
            SetAlpha(a);
            if (t >= 1f)
            {
                _active = false;
            }
        }

        private void SetAlpha(float a)
        {
            if (_image == null) return;
            var c = _baseColor;
            c.a = a;
            _image.color = c;
        }
    }
}
