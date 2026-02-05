using UnityEngine;
using TMPro;
using Beebyte.Obfuscator;
using UnityEngine.Scripting;
using SkyDuet.Core.Game;

namespace SkyDuet.UI
{
    // Shows a "Hold to play" (or custom) prompt until the first input starts the game.
    [RequireComponent(typeof(CanvasGroup))]
    [DoNotObfuscate]
    [Preserve]
    public class HoldToPlayPrompt : MonoBehaviour
    {
        [TextArea] public string LocalizedText = "Hold to play";
        public TMP_Text LegacyText;
        public bool FadeOut = true;
        public float FadeDuration = 0.35f;
        public float PulseAmplitude = 0.15f;
        public float PulseFrequency = 1.2f; // cycles per second
        [Tooltip("Pulse alpha together with scale")] public bool PulseAlpha = false;
        public Vector2 AlphaRange = new Vector2(0.65f, 1f);
        public Vector2 StartScale = Vector2.one;
        [Header("Behavior")]
        [Tooltip("If true, просто миттєво вимикає об'єкт при старті замість фейду")] public bool InstantDisableOnStart = true;

        private CanvasGroup _cg;
        private bool _started;
        private float _fadeT;
        private Vector3 _baseScale;
        private bool _subscribed;

        private void Awake()
        {
            _cg = GetComponent<CanvasGroup>();
            if (LegacyText != null) LegacyText.text = LocalizedText;
            _baseScale = transform.localScale;
            if (StartScale != Vector2.one)
                transform.localScale = new Vector3(StartScale.x, StartScale.y, 1f);
        }

        private void OnEnable()
        {
            _started = IsGameStarted();
            if (!_started)
            {
                // Ensure visible & pulse reset
                _fadeT = 0f;
                if (LegacyText != null) LegacyText.alpha = 1f;
                transform.localScale = _baseScale;
                _cg.alpha = 1f;
                TrySubscribeStartEvent();
            }
            else
            {
                // Already started; hide immediately
                _cg.alpha = 0f;
                if (InstantDisableOnStart || !FadeOut) gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            TryUnsubscribeStartEvent();
        }

        private void Update()
        {
            if (_started)
            {
                if (!FadeOut || InstantDisableOnStart) return; // already handled
                // Continue fade if we started during this frame and fade is active
                if (_cg.alpha <= 0f) return;
                _fadeT += Time.unscaledDeltaTime / Mathf.Max(0.01f, FadeDuration);
                _cg.alpha = 1f - Mathf.Clamp01(_fadeT);
                if (_fadeT >= 1f) gameObject.SetActive(false);
                return;
            }

            // Idle pulse while waiting
            float s = 1f + Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f * PulseFrequency) * PulseAmplitude;
            transform.localScale = _baseScale * s;
            if (LegacyText != null && PulseAlpha)
            {
                float t = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f * PulseFrequency);
                float a = Mathf.Lerp(AlphaRange.x, AlphaRange.y, t);
                var c = LegacyText.color; c.a = a; LegacyText.color = c;
            }
        }

        private void OnGameStarted()
        {
            if (_started) return;
            _started = true;
            TryUnsubscribeStartEvent();
            if (InstantDisableOnStart || !FadeOut)
            {
                gameObject.SetActive(false);
            }
            else
            {
                // begin fade out
                _fadeT = 0f;
            }
        }

        private void TrySubscribeStartEvent()
        {
            if (_subscribed) return;
            GameStartService.OnStarted += OnGameStarted;
            _subscribed = true;
        }

        private void TryUnsubscribeStartEvent()
        {
            if (!_subscribed) return;
            try { GameStartService.OnStarted -= OnGameStarted; } catch { }
            _subscribed = false;
        }

        private static bool IsGameStarted()
        {
            return GameStartService.Started;
        }
    }
}
