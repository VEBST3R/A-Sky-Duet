using UnityEngine;
using SkyDuet.Core.Game;

namespace SkyDuet.Core.Parallax
{
    public class CloudMover : MonoBehaviour
    {
        [Header("Speed")]
        public float Speed = 1f; // world units per second (leftwards) - legacy local speed
        [Tooltip("Use global game speed provider instead of local Speed")] public bool UseGameSpeed = true;
        [Tooltip("Layer multiplier applied to global speed (parallax strength)")] public float ParallaxMultiplier = 1f;
        [Tooltip("Random per-instance multiplier range for speed (applied on top of ParallaxMultiplier).")]
        public Vector2 VarianceRange = new Vector2(0.8f, 1.3f);
        [Tooltip("If >0, use this seed to get deterministic variance per cloud instance name/hash.")]
        public int DeterministicSeed = 0;
        public float DriftAmp = 0.1f;
        public float DriftFreq = 0.2f; // Hz
        public float LeftDespawnX = -100f; // fallback if Cam is null
        public bool UseUnscaledTime = false;
        public UnityEngine.Camera Cam;

        [Header("Game Over Behavior")] public bool AdjustSpeedOnGameOver = true; // legacy: only used when UseGameSpeed=false
        [Tooltip("Speed to force after global game over (e.g. slow drift) - legacy path only")] public float GameOverSpeed = 0.5f;
        [Tooltip("If using global speed, stop movement on Game Over")] public bool StopOnGameOver = true;
        private bool _appliedGameOver;

        private float _t;
        private float _baseY;
        private Renderer _r;
        private float _camZDepth;
        private IGameSpeedProvider _speedProvider;
        private float _variance = 1f;

        private void OnEnable()
        {
            _baseY = transform.position.y;
            _t = Random.value * 10f;
            if (_r == null) _r = GetComponentInChildren<Renderer>();
            if (Cam != null)
            {
                _camZDepth = Mathf.Abs(transform.position.z - Cam.transform.position.z);
            }

            // Compute per-instance variance once
            _variance = 1f;
            float a = Mathf.Min(VarianceRange.x, VarianceRange.y);
            float b = Mathf.Max(VarianceRange.x, VarianceRange.y);
            if (b > 0f && (b - a) > 0.001f)
            {
                if (DeterministicSeed != 0)
                {
                    int seed = DeterministicSeed ^ (gameObject.name.GetHashCode());
                    var state = Random.state;
                    Random.InitState(seed);
                    _variance = Mathf.Lerp(a, b, Random.value);
                    Random.state = state;
                }
                else
                {
                    _variance = Mathf.Lerp(a, b, Random.value);
                }
            }
        }

        private void Update()
        {
            TryResolveSpeedProvider();
            float dt = UseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (dt <= 0f) return;

            _t += dt;
            float drift = DriftAmp > 0f && DriftFreq > 0f ? Mathf.Sin(_t * Mathf.PI * 2f * DriftFreq) * DriftAmp : 0f;

            // Apply game over adjustment once
            if (!UseGameSpeed && AdjustSpeedOnGameOver && !_appliedGameOver && SkyDuet.Core.Game.GameOverService.GlobalGameOver)
            {
                Speed = GameOverSpeed;
                _appliedGameOver = true;
            }

            var p = transform.position;
            float effectiveSpeed;
            if (UseGameSpeed)
            {
                effectiveSpeed = (_speedProvider != null ? _speedProvider.CurrentSpeed : 0f) * ParallaxMultiplier * _variance;
                if (StopOnGameOver && SkyDuet.Core.Game.GameOverService.GlobalGameOver) effectiveSpeed = 0f;
            }
            else
            {
                effectiveSpeed = Speed * _variance;
            }
            p.x -= effectiveSpeed * dt;
            p.y = _baseY + drift;
            transform.position = p;

            bool offScreen = false;
            if (Cam != null && _r != null)
            {
                // Despawn тільки коли права межа спрайта вийшла за лівий край камери
                var left = Cam.ViewportToWorldPoint(new Vector3(0f, 0.5f, _camZDepth));
                if (_r.bounds.max.x < left.x)
                    offScreen = true;
            }
            else if (p.x < LeftDespawnX)
            {
                offScreen = true;
            }

            if (offScreen)
            {
                PoolUtility.Despawn(gameObject);
            }
        }

        // Reflection-free; rely on GameOverService.GlobalGameOver directly

        private void TryResolveSpeedProvider()
        {
            if (!UseGameSpeed || _speedProvider != null) return;
            try
            {
                var sceneCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                if (sceneCtx != null) _speedProvider = sceneCtx.Container.Resolve<IGameSpeedProvider>();
                else
                {
                    var projectCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.ProjectContext>();
                    if (projectCtx != null) _speedProvider = projectCtx.Container.Resolve<IGameSpeedProvider>();
                }
            }
            catch { /* ignore */ }
        }
    }
}
