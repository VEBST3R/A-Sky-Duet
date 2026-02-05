using UnityEngine;
using Beebyte.Obfuscator;

namespace SkyDuet.Core.Game
{
    // Triggers short haptic pulses with frequency based on engine heat.
    // Designed for iOS (iPhone). Android is optional and off by default.
    [DoNotObfuscate]
    public class OverheatHaptics : MonoBehaviour
    {
        [Header("Platform")]
        [Tooltip("Enable haptics on iOS devices (Handheld.Vibrate)")]
        public bool EnableIOS = true;
        [Tooltip("Enable haptics on Android devices. Uses Vibrator/VibrationEffect if available. Requires VIBRATE permission.")]
        public bool EnableAndroid = true;
        [Tooltip("Run in Editor")] public bool EnableInEditor = false;

        [Header("Timing")]
        [Tooltip("Interval when heat=0 (seconds)")] public float MaxInterval = 1.2f;
        [Tooltip("Interval when heat=1 (seconds)")] public float MinInterval = 0.12f;
        [Tooltip("Do not vibrate below this heat level")][Range(0f, 1f)] public float MinHeatToPulse = 0.2f;
        [Tooltip("Randomize interval by this fraction (0..1). 0.1 => ±10%")][Range(0f, 1f)] public float IntervalJitter = 0.1f;
        [Tooltip("Use unscaled time so pulses are not affected by timeScale")]
        public bool UseUnscaledTime = true;

        [Header("Behavior")]
        [Tooltip("Pulse only while heat is increasing (true) vs. always when above MinHeatToPulse (false)")]
        public bool OnlyWhenHeatIncreasing = false;
        [Tooltip("Multiply Android pulse duration (use >1 to make it stronger)")]
        [Min(0.25f)] public float AndroidDurationScale = 1.0f;
        [Tooltip("Multiply Android pulse amplitude (use >1 to make it stronger)")]
        [Min(0.25f)] public float AndroidAmplitudeScale = 1.0f;
        [Tooltip("Log pulses (useful on device debugging)")] public bool DebugLogs = false;

        private IOverheatProvider _overheat;
        private float _lastHeat;
        private float _timer;
        private float _nextInterval;

        private void Awake()
        {
            _nextInterval = Mathf.Max(0.05f, MaxInterval);
        }

        private void OnEnable()
        {
            TryResolve();
            _lastHeat = _overheat != null ? _overheat.Heat01 : 0f;
            _timer = 0f;
#if UNITY_IOS
            if (EnableIOS) IOSHaptics.Prepare();
#endif
        }

        private void Update()
        {
            if (!IsPlatformEnabled()) return;
            if (!Application.isFocused) return; // avoid buzzing in background
            if (_overheat == null) TryResolve();
            float heat = _overheat != null ? Mathf.Clamp01(_overheat.Heat01) : 0f;

            float dt = UseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (dt <= 0f) return;

            bool rising = heat > _lastHeat + 0.0001f;
            _timer += dt;

            if (heat >= MinHeatToPulse && (!OnlyWhenHeatIncreasing || rising))
            {
                float target = Mathf.Lerp(MaxInterval, MinInterval, heat);
                target = Mathf.Clamp(target, 0.05f, 5f);
                if (_timer >= _nextInterval || _nextInterval <= 0f)
                {
                    Pulse();
                    _timer = 0f;
                    // next interval with jitter
                    float jitter = 1f;
                    if (IntervalJitter > 0f)
                    {
                        float j = Random.Range(-IntervalJitter, IntervalJitter);
                        jitter = Mathf.Clamp01(1f + j);
                    }
                    _nextInterval = target * jitter;
                }
            }
            else
            {
                // When below threshold or not rising (if configured), slowly relax timer/interval
                _nextInterval = Mathf.Min(Mathf.Max(_nextInterval, 0.05f) + dt * 0.5f, MaxInterval);
            }

            _lastHeat = heat;
        }

        private bool IsPlatformEnabled()
        {
#if UNITY_EDITOR
            if (!EnableInEditor) return false;
#endif
#if UNITY_IOS
            if (EnableIOS) return true;
#endif
#if UNITY_ANDROID
            if (EnableAndroid) return true;
#endif
            return false;
        }

        private void Pulse()
        {
#if UNITY_IOS
            if (EnableIOS)
            {
                // Map heat -> impact style
                float h = Mathf.Clamp01(_overheat != null ? _overheat.Heat01 : 0f);
                if (h < 0.33f) IOSHaptics.ImpactLight();
                else if (h < 0.66f) IOSHaptics.ImpactMedium();
                else IOSHaptics.ImpactHeavy();
                if (DebugLogs) Debug.Log($"[OverheatHaptics] iOS pulse at heat={h:F2}");
                return;
            }
#endif
#if UNITY_ANDROID
            if (EnableAndroid)
            {
                float h = Mathf.Clamp01(_overheat != null ? _overheat.Heat01 : 0f);
                // Map heat -> duration/amplitude (slightly stronger defaults)
                float baseMs = h < 0.33f ? 20f : (h < 0.66f ? 32f : 50f);
                int ms = Mathf.Max(5, Mathf.RoundToInt(baseMs * AndroidDurationScale));
                int ampRaw = h < 0.33f ? 96 : (h < 0.66f ? 160 : 255);
                int amp = Mathf.Clamp(Mathf.RoundToInt(ampRaw * AndroidAmplitudeScale), 1, 255);
                if (DebugLogs) Debug.Log($"[OverheatHaptics] Android pulse {ms}ms amp={amp} at heat={h:F2}");
                try { global::SkyDuet.Core.Game.AndroidHaptics.Vibrate(ms, amp); } catch { try { Handheld.Vibrate(); } catch { } }
                return;
            }
#endif
#if UNITY_EDITOR
            if (EnableInEditor)
            {
                try { Handheld.Vibrate(); } catch { }
                if (DebugLogs) Debug.Log("[OverheatHaptics] Editor pulse");
            }
#endif
        }

        private void TryResolve()
        {
            if (_overheat != null) return;
            try
            {
                var sc = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                if (sc != null) _overheat = sc.Container.Resolve<IOverheatProvider>();
                else
                {
                    var pc = UnityEngine.Object.FindFirstObjectByType<Zenject.ProjectContext>();
                    if (pc != null) _overheat = pc.Container.Resolve<IOverheatProvider>();
                }
            }
            catch { /* ignore */ }
        }
    }
}
