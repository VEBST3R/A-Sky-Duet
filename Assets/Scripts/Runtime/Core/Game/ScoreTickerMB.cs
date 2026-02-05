using UnityEngine;
using Zenject;
using UnityEngine.SceneManagement;
using SkyDuet.Core.Game;
using Beebyte.Obfuscator;
using SkyDuet.Config;

namespace SkyDuet.Core.Game
{
    // Awards score over time. Defaults to 100 pts/sec.
    [DoNotObfuscate]
    public class ScoreTickerMB : MonoBehaviour
    {
        [Tooltip("Points awarded per second of survival")] public float PointsPerSecond = 100f;
        [Tooltip("Use unscaled time (ignores Time.timeScale)")] public bool UseUnscaledTime = false;
        [Header("Speed Scaling")]
        [Tooltip("Multiply score rate by game speed ratio (CurrentSpeed / initial)")] public bool ScaleByGameSpeed = true;
        [Tooltip("Extra global factor for tuning score speed")] public float ScoreSpeedMultiplier = 1f;

        private ScoreService _score;
        private GameOverService _gameOver;
        private float _acc;
        private bool _triedSelfInject;
        private bool _sceneHooked;
        private float _initialSpeed;

        [Inject(Optional = true)] private IGameSpeedProvider _speedProvider;
        [Inject(Optional = true)] private PlaneConfig _planeConfig;

        // --- Static bootstrap so we no longer rely on separate ScoreBootstrap.cs ---
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InstallSceneHook()
        {
            // Register once; Unity may call multiple times on domain reloads
            SceneManager.sceneLoaded -= HandleSceneLoaded; // ensure no dup
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // If a ticker already exists in this scene, do nothing
            if (FindFirstObjectByType<ScoreTickerMB>() != null) return;

            // Only spawn in scenes that include the game bindings (GameInstaller present)
            if (FindFirstObjectByType<SkyDuet.Installers.GameInstaller>() == null) return;

            var host = new GameObject("_Score");
            host.AddComponent<ScoreTickerMB>();
            // No DontDestroyOnLoad: per-scene lifetime now
        }

        [Inject]
        public void Construct(ScoreService score, GameOverService gameOver)
        {
            _score = score;
            _gameOver = gameOver;
        }

        private void OnEnable()
        {
            _acc = 0f;
            TrySelfInject();
            // Reset score on new scene instance / enable so scene restart is identical to first launch.
            _score?.Reset();
            _initialSpeed = _speedProvider != null ? _speedProvider.CurrentSpeed : 0f;
            HookScene();
        }

        private void OnDisable()
        {
            UnhookScene();
        }

        private void Update()
        {
            if (_score == null)
            {
                if (!_triedSelfInject) TrySelfInject();
                if (_score == null) return;
            }

            if (!SkyDuet.Core.Game.GameStartService.Started) return; // wait until first input
            if (SkyDuet.Core.Game.GameOverService.GlobalGameOver) return; // stop after game over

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

            // Prefer plane config multiplier for automatic scaling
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

        // Reflection-free: use GameStartService.Started directly

        private void TrySelfInject()
        {
            _triedSelfInject = true;
            // Try to inject via active Zenject contexts
            var sceneCtx = FindAnyObjectByType<Zenject.SceneContext>();
            if (sceneCtx != null)
            {
                sceneCtx.Container.InjectGameObject(this.gameObject);
                return;
            }
            if (Zenject.ProjectContext.HasInstance)
            {
                Zenject.ProjectContext.Instance.Container.InjectGameObject(this.gameObject);
            }
        }

        private void HookScene()
        {
            if (_sceneHooked) return;
            SceneManager.sceneLoaded += OnSceneLoaded;
            _sceneHooked = true;
        }

        private void UnhookScene()
        {
            if (!_sceneHooked) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            _sceneHooked = false;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Re-inject after scene loads in case contexts changed, and reset counters so scoring resumes
            _triedSelfInject = false;
            TrySelfInject();
            _acc = 0f;
            _score?.Reset();
            // Clear lingering score if previous scene ended in game over
            if (SkyDuet.Core.Game.GameOverService.GlobalGameOver)
            {
                // reset static mirror in case restart path didn't go through service Restart (e.g., direct scene load)
                // (safe no-op if already cleared)
            }
        }
    }
}
