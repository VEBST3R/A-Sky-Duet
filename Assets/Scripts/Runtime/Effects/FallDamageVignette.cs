using UnityEngine;
using UnityEngine.UI;
using Zenject;
using Beebyte.Obfuscator;

namespace SkyDuet.Effects
{
    // Shows a red vignette overlay when the plane gets disabled and starts falling
    [DoNotObfuscate]
    public class FallDamageVignette : MonoBehaviour
    {
        [Header("Vignette Sprite")]
        [Tooltip("Sprite with red-edges vignette (import as Sprite/UI). If null, a solid red panel will be used.")]
        public Sprite VignetteSprite;

        [Header("Appearance")] public Color TintColor = Color.white;
        [Range(0f, 1f)] public float TargetAlpha = 0.9f;
        [Min(0.01f)] public float FadeInSeconds = 0.3f;
        [Min(0.01f)] public float FadeOutSeconds = 0.25f;

        [Header("Haptics")] public bool HapticOnDisable = true;
        [Tooltip("Android vibration length (ms)")] public int AndroidMs = 28;
        [Tooltip("Android vibration amplitude 1..255")] public int AndroidAmplitude = 192;

        [Header("Sorting")] public int SortingOrder = 32750; // below ScreenFlashOverlay (32760)

        private SkyDuet.Plane.PlaneController _plane;
        private SkyDuet.Core.Game.GameOverService _gameOver;
        private bool _subscribed;
        private bool _goSubscribed;

        [Inject]
        public void Construct(SkyDuet.Plane.PlaneController plane, SkyDuet.Core.Game.GameOverService gameOver)
        {
            _plane = plane; _gameOver = gameOver;
        }

        private void Awake()
        {
            // Fallback resolve if DI missed
            if (_plane == null)
            {
                try
                {
                    var sceneCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                    if (sceneCtx != null) _plane = sceneCtx.Container.Resolve<SkyDuet.Plane.PlaneController>();
                }
                catch { }
            }
            if (_gameOver == null)
            {
                try
                {
                    var sceneCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                    if (sceneCtx != null) _gameOver = sceneCtx.Container.Resolve<SkyDuet.Core.Game.GameOverService>();
                }
                catch { }
            }
        }

        private void OnEnable()
        {
            if (_plane != null && !_subscribed)
            {
                _plane.OnPermanentlyDisabled += HandlePlaneDisabled;
                _subscribed = true;
            }
            if (_gameOver != null && !_goSubscribed)
            {
                _gameOver.OnGameOver += HandleGameOver;
                _goSubscribed = true;
            }
            // If already disabled by the time we enable, show immediately
            if (_plane != null && _plane.PermanentlyDisabled)
            {
                HandlePlaneDisabled();
            }
        }

        private void OnDisable()
        {
            if (_plane != null && _subscribed)
            {
                _plane.OnPermanentlyDisabled -= HandlePlaneDisabled;
                _subscribed = false;
            }
            if (_gameOver != null && _goSubscribed)
            {
                _gameOver.OnGameOver -= HandleGameOver;
                _goSubscribed = false;
            }
        }

        private static GameObject _root;
        private static Image _image;

        private void HandlePlaneDisabled()
        {
            EnsureOverlay();
            if (_image == null) return;
            var fader = _root.GetComponent<VignetteFader>();
            if (fader == null) fader = _root.AddComponent<VignetteFader>();
            fader.FadeTo(TargetAlpha, Mathf.Max(0.01f, FadeInSeconds));
            if (HapticOnDisable) DoHaptic();
        }

        private void HandleGameOver()
        {
            // When Game Over panel appears, fade the vignette out
            EnsureOverlay();
            if (_image == null) return;
            var fader = _root.GetComponent<VignetteFader>();
            if (fader == null) fader = _root.AddComponent<VignetteFader>();
            fader.FadeTo(0f, Mathf.Max(0.01f, FadeOutSeconds));
        }

        private void EnsureOverlay()
        {
            if (_root != null && _image != null) return;
            _root = GameObject.Find("[DamageVignetteOverlay]");
            if (_root == null)
            {
                _root = new GameObject("[DamageVignetteOverlay]");
                // Do NOT DontDestroyOnLoad to keep scene-local and auto-clear on restart
            }

            var canvas = _root.GetComponent<Canvas>();
            if (canvas == null) canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            canvas.pixelPerfect = true;
            var rc = _root.GetComponent<GraphicRaycaster>();
            if (rc == null) rc = _root.AddComponent<GraphicRaycaster>();
            rc.ignoreReversedGraphics = true; rc.blockingObjects = GraphicRaycaster.BlockingObjects.None;

            // Child image
            var img = (Image)_root.GetComponentInChildren(typeof(Image));
            if (img == null)
            {
                var go = new GameObject("Vignette", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(_root.transform, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                img = go.GetComponent<Image>();
                img.raycastTarget = false;
            }
            _image = img;

            // Apply sprite or fallback
            if (VignetteSprite != null)
            {
                _image.sprite = VignetteSprite;
                _image.type = Image.Type.Simple;
                _image.preserveAspect = false;
                _image.color = new Color(TintColor.r, TintColor.g, TintColor.b, 0f);
                _image.material = null;
            }
            else
            {
                // Fallback: solid dark red panel
                var fallback = new Color(0.6f, 0f, 0f, 0f);
                _image.sprite = null; _image.type = Image.Type.Simple; _image.preserveAspect = false; _image.color = fallback;
            }
        }

        private class VignetteFader : MonoBehaviour
        {
            private float _t;
            private float _dur;
            private float _start;
            private float _target;
            private Image _img;
            private void OnEnable()
            {
                if (_img == null) _img = GetComponentInChildren<Image>(includeInactive: true);
            }
            public void FadeTo(float targetAlpha, float duration)
            {
                if (_img == null) _img = GetComponentInChildren<Image>(includeInactive: true);
                if (_img == null) { enabled = false; return; }
                _start = _img.color.a;
                _target = Mathf.Clamp01(targetAlpha);
                _dur = Mathf.Max(0.01f, duration);
                _t = 0f;
                enabled = true;
            }
            private void Update()
            {
                if (_img == null) { enabled = false; return; }
                _t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(_t / _dur);
                float a = Mathf.Lerp(_start, _target, k);
                var c = _img.color; c.a = a; _img.color = c;
                if (k >= 1f) enabled = false;
            }
        }

        private void DoHaptic()
        {
#if UNITY_IOS
        try { SkyDuet.Core.Game.IOSHaptics.ImpactHeavy(); } catch { try { Handheld.Vibrate(); } catch { } }
#elif UNITY_ANDROID
            try { SkyDuet.Core.Game.AndroidHaptics.Vibrate(Mathf.Max(5, AndroidMs), Mathf.Clamp(AndroidAmplitude, 1, 255)); } catch { try { Handheld.Vibrate(); } catch { } }
#else
        try { Handheld.Vibrate(); } catch { }
#endif
        }
    }
}
