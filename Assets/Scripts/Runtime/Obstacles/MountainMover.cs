using UnityEngine;
using SkyDuet.Core.Game;
using SkyDuet.Core.Parallax;
using Beebyte.Obfuscator;

namespace SkyDuet.Obstacles
{
    [RequireComponent(typeof(Collider2D))]
    [DoNotObfuscate]
    public class MountainMover : MonoBehaviour
    {
        [Header("Speed")]
        [Tooltip("Negative X speed (units/sec) - legacy local speed")] public float SpeedX = -2.0f;
        [Tooltip("Use global game speed provider instead of local SpeedX")] public bool UseGameSpeed = true;
        [Tooltip("Layer multiplier applied to global speed (parallax strength)")] public float ParallaxMultiplier = 1f;
        [Tooltip("Padding past the left edge before despawn")] public float LeftDespawnPadding = 1f;
        public UnityEngine.Camera Camera;
        [Tooltip("Fail-safe lifetime. 0 = без ліміту")] public float MaxLifeSeconds = 0f;

        private Rigidbody2D _rb;
        private Renderer _renderer;
        private Renderer[] _renderers;
        private float _life;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _renderer = GetComponentInChildren<Renderer>();
            _renderers = GetComponentsInChildren<Renderer>(includeInactive: false);
        }

        private void OnEnable()
        {
            if (_renderer == null) _renderer = GetComponentInChildren<Renderer>();
            if (_renderers == null || _renderers.Length == 0)
                _renderers = GetComponentsInChildren<Renderer>(includeInactive: false);
            _life = 0f;
            TrySubscribeGameOver();
            // If game over already happened before this mountain spawned, freeze it immediately
            if (SkyDuet.Core.Game.GameOverService.GlobalGameOver)
            {
                SpeedX = 0f;
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
            }
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            float vx;
            if (UseGameSpeed)
            {
                // Global speed is positive to the right; mountains move left with negative X
                float world = TryGetSpeedProvider()?.CurrentSpeed ?? 0f;
                vx = -(world * ParallaxMultiplier);
                if (SkyDuet.Core.Game.GameOverService.GlobalGameOver) vx = 0f;
            }
            else
            {
                if (SkyDuet.Core.Game.GameOverService.GlobalGameOver && SpeedX != 0f)
                {
                    SpeedX = 0f; // enforce freeze
                    if (_rb != null) _rb.linearVelocity = Vector2.zero;
                }
                vx = SpeedX;
            }
            Vector3 pos = transform.position;
            pos.x += vx * dt;
            if (_rb != null) _rb.MovePosition(pos); else transform.position = pos;

            // Despawn when fully past left edge
            if (ShouldDespawn())
            {
                Despawn();
                return;
            }

            // Lifetime fail-safe
            if (MaxLifeSeconds > 0f)
            {
                _life += dt;
                if (_life >= MaxLifeSeconds)
                {
                    Despawn();
                }
            }
        }

        private bool ShouldDespawn()
        {
            float leftX;
            if (Camera != null)
            {
                float zPlane = Camera.orthographic ? (transform.position.z - Camera.transform.position.z) : Mathf.Abs(transform.position.z - Camera.transform.position.z);
                leftX = Camera.ViewportToWorldPoint(new Vector3(0f, 0.5f, zPlane)).x - LeftDespawnPadding;
            }
            else
            {
                leftX = -100f; // fallback
            }

            float myRight = transform.position.x;
            var bounds = GetCombinedBounds();
            if (bounds.HasValue)
            {
                myRight = bounds.Value.max.x;
            }
            // Despawn only when whole object passed the left edge
            return myRight < leftX;
        }

        private void Despawn()
        {
            var go = gameObject;
            if (go != null)
            {
                PoolUtility.Despawn(go);
            }
        }

        private bool _frozen;
        private void TrySubscribeGameOver()
        {
            SkyDuet.Core.Game.GameOverService.OnGlobalGameOver += HandleGameOver;
        }
        private void HandleGameOver()
        {
            if (_frozen) return;
            SpeedX = 0f;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
            _frozen = true;
        }
        private void OnDisable()
        {
            SkyDuet.Core.Game.GameOverService.OnGlobalGameOver -= HandleGameOver;
        }

        private System.Nullable<Bounds> GetCombinedBounds()
        {
            if (_renderers == null || _renderers.Length == 0) return null;
            var b = _renderers[0].bounds;
            for (int i = 1; i < _renderers.Length; i++)
            {
                b.Encapsulate(_renderers[i].bounds);
            }
            return b;
        }

        private IGameSpeedProvider _cachedProvider;
        private IGameSpeedProvider TryGetSpeedProvider()
        {
            if (!UseGameSpeed) return null;
            if (_cachedProvider != null) return _cachedProvider;
            try
            {
                var sceneCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                if (sceneCtx != null) _cachedProvider = sceneCtx.Container.Resolve<IGameSpeedProvider>();
                else
                {
                    var projectCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.ProjectContext>();
                    if (projectCtx != null) _cachedProvider = projectCtx.Container.Resolve<IGameSpeedProvider>();
                }
            }
            catch { /* ignore */ }
            return _cachedProvider;
        }
    }
}
