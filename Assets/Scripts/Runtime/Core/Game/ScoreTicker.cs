using UnityEngine;
using Zenject;
using SkyDuet.Core.Game;
using Beebyte.Obfuscator;
using SkyDuet.Config;

namespace SkyDuet.Core.Game
{
    // Adds score over time while the game runs. Resets score on enable.
    [DoNotObfuscate]
    public class ScoreTicker : MonoBehaviour
    {
        [Tooltip("Points awarded per second of survival (scaled by Time.timeScale)")]
        public float PointsPerSecond = 5f;

        [Tooltip("Use unscaled time (ignores Time.timeScale)")]
        public bool UseUnscaledTime = false;

        [Header("Speed Scaling")]
        [Tooltip("Multiply score rate by game speed ratio (CurrentSpeed / initial) or plane multiplier")] public bool ScaleByGameSpeed = true;
        [Tooltip("Extra global factor for tuning score speed")] public float ScoreSpeedMultiplier = 1f;

        private ScoreService _score;
        private GameOverService _gameOver;
        private float _acc;
        private float _initialSpeed;

        // Optional deps (injected if available)
        [Inject(Optional = true)] private IGameSpeedProvider _speedProvider;
        [Inject(Optional = true)] private PlaneConfig _planeConfig;

        [Inject]
        public void Construct(ScoreService score, GameOverService gameOver)
        {
            _score = score;
            _gameOver = gameOver;
        }

        private void OnEnable()
        {
            _acc = 0f;
            _score?.Reset();
            // Capture baseline speed once per run
            _initialSpeed = _speedProvider != null ? _speedProvider.CurrentSpeed : 0f;
        }

        private void Update()
        {
            if (_score == null) return;
            // When using scaled time, Time.timeScale=0 on game over naturally pauses accumulation
            float dt = UseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (dt <= 0f || PointsPerSecond <= 0f) return;

            float factor = 1f;
            if (ScaleByGameSpeed)
            {
                if (_speedProvider != null)
                {
                    float baseSpeed = _initialSpeed > 0.0001f ? _initialSpeed : _speedProvider.CurrentSpeed;
                    if (baseSpeed <= 0.0001f) baseSpeed = 1f;
                    factor = Mathf.Max(0f, _speedProvider.CurrentSpeed) / baseSpeed;
                }
                factor *= Mathf.Max(0f, ScoreSpeedMultiplier);
            }

            // Prefer plane config multiplier so faster planes earn faster by design
            if (ScaleByGameSpeed && _planeConfig != null)
            {
                factor = Mathf.Max(0f, _planeConfig.SpeedMultiplier) * Mathf.Max(0f, ScoreSpeedMultiplier);
            }

            _acc += (PointsPerSecond * Mathf.Max(0f, factor)) * dt;
            if (_acc >= 1f)
            {
                int whole = Mathf.FloorToInt(_acc);
                if (whole > 0)
                {
                    _score.Add(whole);
                    _acc -= whole;
                }
            }
        }
    }
}
