using SkyDuet.Core.Game;
using UnityEngine;
using Zenject;
using Beebyte.Obfuscator;

namespace SkyDuet.Effects
{
    // Attach to main camera to shake on any Game Over
    [RequireComponent(typeof(UnityEngine.Camera))]
    [DoNotObfuscate]
    public class CameraShakeOnGameOver : MonoBehaviour
    {
        [Header("Shake On Game Over")]
        [Tooltip("Shake duration in seconds when Game Over occurs")] public float Duration = 0.18f;
        [Tooltip("Shake amplitude when Game Over occurs")] public float Amplitude = 0.35f;

        [Header("Haptics")] public bool HapticOnGameOver = true;
        [Tooltip("Android vibration length (ms)")] public int AndroidMs = 40;
        [Tooltip("Android vibration amplitude 1..255")] public int AndroidAmplitude = 255;

        private GameOverService _gameOver;
        private bool _subscribed;

        [Inject]
        public void Construct(GameOverService gameOver)
        {
            _gameOver = gameOver;
        }

        private void Awake()
        {
            // Fallback resolve if AddComponent path missed DI
            if (_gameOver == null)
            {
                try
                {
                    var sceneCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                    if (sceneCtx != null) _gameOver = sceneCtx.Container.Resolve<GameOverService>();
                    else
                    {
                        var projectCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.ProjectContext>();
                        if (projectCtx != null) _gameOver = projectCtx.Container.Resolve<GameOverService>();
                    }
                }
                catch { /* ignore */ }
            }
        }

        private void OnEnable()
        {
            if (_gameOver != null && !_subscribed)
            {
                _gameOver.OnGameOver += HandleGameOver;
                _subscribed = true;
            }
        }

        private void OnDisable()
        {
            if (_gameOver != null && _subscribed)
            {
                _gameOver.OnGameOver -= HandleGameOver;
                _subscribed = false;
            }
        }

        private void HandleGameOver()
        {
            TinyCameraShake(Mathf.Max(0.01f, Duration), Mathf.Max(0f, Amplitude));
            if (HapticOnGameOver) DoHaptic();
        }

        // Local lightweight shaker identical to other usage to avoid dependencies
        private void TinyCameraShake(float duration, float amplitude)
        {
            var cam = GetComponent<UnityEngine.Camera>();
            if (cam == null) cam = UnityEngine.Camera.main;
            if (cam == null) return;
            var shaker = cam.GetComponent<MiniCamShaker>();
            if (shaker == null) shaker = cam.gameObject.AddComponent<MiniCamShaker>();
            shaker.Shake(duration, amplitude);
        }

        private class MiniCamShaker : MonoBehaviour
        {
            private float _t;
            private float _dur;
            private float _amp;
            private Vector3 _origin;
            private void OnEnable()
            {
                _origin = transform.localPosition;
            }
            public void Shake(float duration, float amplitude)
            {
                if (_t <= 0f) _origin = transform.localPosition;
                _dur = Mathf.Max(0.01f, duration);
                _amp = Mathf.Max(0f, amplitude);
                _t = _dur;
                enabled = true;
            }
            private void LateUpdate()
            {
                if (_t <= 0f)
                {
                    transform.localPosition = _origin;
                    enabled = false;
                    return;
                }
                _t -= Time.unscaledDeltaTime;
                float k = _t / _dur;
                float ax = (Mathf.PerlinNoise(Time.time * 30f, 0.37f) - 0.5f) * 2f;
                float ay = (Mathf.PerlinNoise(0.13f, Time.time * 30f) - 0.5f) * 2f;
                Vector3 off = new Vector3(ax, ay, 0f) * _amp * k;
                transform.localPosition = _origin + off;
            }
            private void OnDisable()
            {
                transform.localPosition = _origin;
            }
        }

        private void DoHaptic()
        {
#if UNITY_IOS
        try { SkyDuet.Core.Game.IOSHaptics.NotificationError(); } catch { try { Handheld.Vibrate(); } catch { } }
#elif UNITY_ANDROID
            try { SkyDuet.Core.Game.AndroidHaptics.Vibrate(Mathf.Max(5, AndroidMs), Mathf.Clamp(AndroidAmplitude, 1, 255)); } catch { try { Handheld.Vibrate(); } catch { } }
#else
        try { Handheld.Vibrate(); } catch { }
#endif
        }
    }
}
