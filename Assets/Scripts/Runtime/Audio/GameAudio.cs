using UnityEngine;
using Zenject;
using Beebyte.Obfuscator; // prevent renaming during obfuscation

namespace SkyDuet.Audio
{
    [DoNotObfuscate]
    public class GameAudio : MonoBehaviour
    {
        [Header("Clips")]
        public AudioClip EngineLoop;
        public AudioClip PlaneHit;
        public AudioClip GameOverClip;

        [Header("Engine Response")] public float MinPitch = 0.9f; public float MaxPitch = 1.4f;
        public float MinVol = 0.2f; public float MaxVol = 0.9f;
        public float LerpSpeed = 8f;

        private SkyDuet.Plane.PlaneController _plane;
        private SkyDuet.Core.Game.GameOverService _gameOver;
        private SkyDuet.Core.Input.IInputService _input;
        private SkyDuet.Plane.PlaneView _planeView;
        private AudioSource _engineSrc;
        private bool _subscribed;

        [Header("Climb Influence")]
        public bool UseClimbInfluence = true;
        [Tooltip("Vertical speed (units/s) that gives maximum audio boost when ascending.")]
        public float ClimbSpeedForMaxBoost = 6f;
        [Tooltip("Max extra pitch added when climbing at or above set speed.")]
        public float ClimbPitchBoostMax = 0.25f;
        [Tooltip("Max extra volume added when climbing at or above set speed.")]
        public float ClimbVolBoostMax = 0.15f;

        [Inject]
        public void Construct(SkyDuet.Plane.PlaneController plane, SkyDuet.Core.Game.GameOverService gameOver, SkyDuet.Core.Input.IInputService input)
        {
            _plane = plane;
            _gameOver = gameOver;
            _input = input;
        }

        private void Start()
        {
            if (AudioService.Instance != null)
            {
                _engineSrc = AudioService.Instance.CreateEngineSource(this.transform);
                if (EngineLoop != null)
                {
                    _engineSrc.clip = EngineLoop;
                    _engineSrc.volume = MinVol; _engineSrc.pitch = MinPitch; _engineSrc.Play();
                }
            }
            TrySubscribe();
            if (_plane != null)
            {
                // Subscribe to hit (first disable)
                _plane.OnPermanentlyDisabled += HandlePlaneHit;
            }

            // Try resolve input service if available
            if (_input == null)
            {
                Debug.LogError("IInputService is NULL in GameAudio. Engine sound will not respond to input.");
            }

            // Try resolve PlaneView for vertical velocity info
            if (_planeView == null)
            {
                try
                {
                    var sceneCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                    if (sceneCtx != null)
                        _planeView = sceneCtx.Container.Resolve<SkyDuet.Plane.PlaneView>();
                    else
                    {
                        var projectCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.ProjectContext>();
                        if (projectCtx != null)
                            _planeView = projectCtx.Container.Resolve<SkyDuet.Plane.PlaneView>();
                    }
                }
                catch { /* optional */ }
            }
        }

        private void OnDestroy()
        {
            if (_subscribed && _gameOver != null)
                _gameOver.OnGameOver -= HandleGameOver;
            if (_plane != null)
                _plane.OnPermanentlyDisabled -= HandlePlaneHit;
        }

        private void TrySubscribe()
        {
            if (_gameOver != null && !_subscribed)
            {
                _gameOver.OnGameOver += HandleGameOver;
                _subscribed = true;
            }
        }

        private void Update()
        {
            // Engine responds to input/disable state: when disabled falls -> lower pitch/vol
            if (_engineSrc != null)
            {
                bool active = _plane != null && !_plane.PermanentlyDisabled;
                float throttle = (_input != null && _input.IsHeld) ? 1f : 0f;
                float targetPitch;
                float targetVol;

                if (active)
                {
                    // Base from throttle
                    float basePitch = Mathf.Lerp(MinPitch, MaxPitch, throttle);
                    float baseVol = Mathf.Lerp(MinVol, MaxVol, throttle);

                    // Climb boost from vertical velocity
                    float ascend = 0f;
                    if (UseClimbInfluence)
                    {
                        float vy = 0f;
                        bool vyOk = false;
                        if (_planeView != null && _planeView.Body != null)
                        {
                            vy = _planeView.Body.linearVelocity.y; vyOk = true;
                        }
                        else
                        {
                            var rb = GetComponentInParent<Rigidbody2D>();
                            if (rb != null) { vy = rb.linearVelocity.y; vyOk = true; }
                        }
                        if (vyOk && vy > 0f)
                        {
                            float denom = Mathf.Max(0.001f, ClimbSpeedForMaxBoost);
                            ascend = Mathf.Clamp01(vy / denom);
                        }
                    }

                    targetPitch = Mathf.Clamp(basePitch + ascend * ClimbPitchBoostMax, 0.1f, MaxPitch + Mathf.Max(0f, ClimbPitchBoostMax));
                    targetVol = Mathf.Clamp01(baseVol + ascend * ClimbVolBoostMax);
                }
                else
                {
                    targetPitch = MinPitch * 0.5f;
                    targetVol = 0f;
                }
                _engineSrc.pitch = Mathf.Lerp(_engineSrc.pitch, targetPitch, Time.deltaTime * LerpSpeed);
                _engineSrc.volume = Mathf.Lerp(_engineSrc.volume, targetVol, Time.deltaTime * LerpSpeed);
            }
        }

        public void PlayHit()
        {
            if (AudioService.Instance != null && PlaneHit != null)
                AudioService.Instance.PlaySfx(PlaneHit, 1f, 1f);
        }

        private void HandlePlaneHit()
        {
            Debug.Log("GameAudio: Plane hit detected!");
            PlayHit();
        }

        private void HandleGameOver()
        {
            Debug.Log("GameAudio: Game over detected!");
            if (AudioService.Instance != null && GameOverClip != null)
                AudioService.Instance.PlaySfx(GameOverClip, 1f, 1f);
        }
    }
}
