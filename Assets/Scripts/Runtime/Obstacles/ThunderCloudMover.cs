using UnityEngine;
using SkyDuet.Core.Game;

namespace SkyDuet.Obstacles
{
    [RequireComponent(typeof(Collider2D))]
    public class ThunderCloudMover : MonoBehaviour
    {
        [Header("Speed")]
        public float SpeedX = -2.0f; // legacy local speed
        [Tooltip("Use global game speed provider instead of local SpeedX")] public bool UseGameSpeed = true;
        [Tooltip("Layer multiplier applied to global speed (parallax strength)")] public float ParallaxMultiplier = 1f;
        public float LeftDespawnPadding = 1f;
        public UnityEngine.Camera Camera;

        private Rigidbody2D _rb;
        private Renderer[] _renderers;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _renderers = GetComponentsInChildren<Renderer>(includeInactive: false);
        }

        private void OnEnable()
        {
            if (_renderers == null || _renderers.Length == 0)
                _renderers = GetComponentsInChildren<Renderer>(includeInactive: false);
            if (Camera == null) Camera = UnityEngine.Camera.main;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            float vx;
            if (UseGameSpeed)
            {
                float world = TryGetSpeedProvider()?.CurrentSpeed ?? 0f;
                vx = -(world * ParallaxMultiplier);
                if (SkyDuet.Core.Game.GameOverService.GlobalGameOver) vx = 0f;
            }
            else
            {
                vx = SpeedX;
            }
            Vector3 pos = transform.position;
            pos.x += vx * dt;

            if (_rb != null) _rb.MovePosition(pos);
            else transform.position = pos;

            if (ShouldDespawn())
            {
                SkyDuet.Core.Parallax.PoolUtility.Despawn(gameObject);
            }
        }

        private bool ShouldDespawn()
        {
            if (Camera == null) return transform.position.x < -100f;
            float z = Mathf.Abs(transform.position.z - Camera.transform.position.z);
            float left = Camera.ViewportToWorldPoint(new Vector3(0f, 0.5f, z)).x - LeftDespawnPadding;
            var b = GetCombinedBounds();
            float rightX = b.HasValue ? b.Value.max.x : transform.position.x;
            return rightX < left;
        }

        private System.Nullable<Bounds> GetCombinedBounds()
        {
            if (_renderers == null || _renderers.Length == 0) return null;
            var b = _renderers[0].bounds;
            for (int i = 1; i < _renderers.Length; i++) b.Encapsulate(_renderers[i].bounds);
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
