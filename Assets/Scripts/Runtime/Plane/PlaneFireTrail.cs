using UnityEngine;

namespace SkyDuet.Plane
{
    // Emits fire puffs when plane is disabled (hit/falling). Separate offsets, fixed size, own sorting.
    public class PlaneFireTrail : MonoBehaviour
    {
        [Header("State/Refs")]
        public PlaneController Plane;
        public Rigidbody2D PlaneRb;
        private SkyDuet.Core.Game.OverheatService _overheat;

        [Header("Prefab/Sprites")]
        public GameObject FirePuffPrefab; // pooled
        public Sprite FireSprite; // used only if prefab has no sprite
        [Tooltip("Sprite for dark smoke when falling due to overheat (no fire)")] public Sprite OverheatDarkSmokeSprite;
        [Range(0f, 1f)] public float OverheatDarkStartAlpha = 0.95f;
        [Range(0f, 1f)] public float OverheatDarkEndAlpha = 0.1f;

        [Header("Emission")]
        public Vector3 SpawnOffsetLocal = new Vector3(-0.65f, 0f, 0f);
        public float PuffsPerSecond = 9f;
        public bool ParentToPlane = false;

        [Header("Look & Life (fixed)")]
        public float PuffLifetime = 0.9f;
        public float StartScale = 0.55f;
        public float EndScale = 1.1f;
        [Range(0f, 1f)] public float StartAlpha = 1f;
        [Range(0f, 1f)] public float EndAlpha = 0f;
        public Vector2 InitialVelocity = new Vector2(-0.4f, 0.5f);
        public float VelocityJitter = 0.25f;
        public float RandomStartRotation = 20f;
        public Vector2 RotationSpeedRange = new Vector2(-50f, 50f);
        public string SortingLayerName = "Default";
        public int SortingOrder = 20; // above smoke by default
        public bool UsePhysicsForPuffs = false;
        public float PhysicsGravityScale = 0.15f;
        public float PhysicsLinearDrag = 0.05f;
        public float PhysicsAngularDrag = 0.05f;

        private float _emitAccum;

        private void Awake()
        {
            TryResolveRefs();
        }

        private void TryResolveRefs()
        {
            if (PlaneRb == null) PlaneRb = GetComponentInParent<Rigidbody2D>();
            try
            {
                var sceneCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                if (sceneCtx != null)
                {
                    if (Plane == null) Plane = sceneCtx.Container.Resolve<PlaneController>();
                    if (_overheat == null) _overheat = sceneCtx.Container.Resolve<SkyDuet.Core.Game.OverheatService>();
                }
                else
                {
                    var projectCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.ProjectContext>();
                    if (projectCtx != null)
                    {
                        if (Plane == null) Plane = projectCtx.Container.Resolve<PlaneController>();
                        if (_overheat == null) _overheat = projectCtx.Container.Resolve<SkyDuet.Core.Game.OverheatService>();
                    }
                }
            }
            catch { /* ignore resolve errors and retry later */ }
        }

        private void OnEnable() { _emitAccum = 0f; }

        private void Update()
        {
            if (Plane == null || _overheat == null || PlaneRb == null)
            {
                // Lazy-resolve in case Awake ran before DI container was ready
                TryResolveRefs();
            }
            if (Plane == null || !Plane.ControlsDisabled) return;
            float rate = Mathf.Max(0f, PuffsPerSecond);
            _emitAccum += Time.deltaTime * rate;
            while (_emitAccum >= 1f)
            {
                _emitAccum -= 1f;
                SpawnPuff();
            }
        }

        private void SpawnPuff()
        {
            Vector3 worldPos = transform.TransformPoint(SpawnOffsetLocal);
            var parent = ParentToPlane ? transform : null;
            GameObject go = null;
            bool useOverheatDark = _overheat != null && (_overheat.FallingByOverheat || _overheat.IsSeized) && OverheatDarkSmokeSprite != null;
            var prefab = useOverheatDark ? null : FirePuffPrefab;
            if (prefab != null)
            {
                go = SkyDuet.Core.Parallax.PoolUtility.Spawn(prefab, worldPos, Quaternion.identity, parent);
                if (ParentToPlane && parent != null && go.transform.parent != parent)
                    go.transform.SetParent(parent, true);
            }
            if (go == null)
            {
                go = new GameObject(useOverheatDark ? "DarkSmokePuff" : "FirePuff");
                go.transform.SetPositionAndRotation(worldPos, Quaternion.identity);
                if (parent != null) go.transform.SetParent(parent, true);
                var srNew = go.AddComponent<SpriteRenderer>();
                srNew.sprite = useOverheatDark ? OverheatDarkSmokeSprite : FireSprite;
                srNew.sortingLayerName = SortingLayerName;
                srNew.sortingOrder = SortingOrder;
            }

            var sr = go.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null)
            {
                sr.sortingLayerName = SortingLayerName;
                sr.sortingOrder = SortingOrder;
                if (sr.sprite == null)
                {
                    sr.sprite = useOverheatDark ? OverheatDarkSmokeSprite : FireSprite;
                }
            }
            var puff = go.GetComponent<SmokePuff>();
            if (puff == null) puff = go.AddComponent<SmokePuff>();
            var rot0 = Random.Range(-RandomStartRotation, RandomStartRotation);
            var rotSpd = Random.Range(RotationSpeedRange.x, RotationSpeedRange.y);
            var vel = InitialVelocity + Random.insideUnitCircle * VelocityJitter;
            if (PlaneRb != null)
                vel += PlaneRb.linearVelocity * 0.25f; // slight inheritance for fire

            if (UsePhysicsForPuffs)
            {
                var rb = go.GetComponent<Rigidbody2D>();
                if (rb == null) rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = PhysicsGravityScale;
                rb.linearDamping = PhysicsLinearDrag;
                rb.angularDamping = PhysicsAngularDrag;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Discrete;
                rb.linearVelocity = vel;
                rb.angularVelocity = rotSpd;
            }

            float sAlpha0 = useOverheatDark ? OverheatDarkStartAlpha : StartAlpha;
            float sAlpha1 = useOverheatDark ? OverheatDarkEndAlpha : EndAlpha;
            puff.Configure(
                lifetime: Mathf.Max(0.05f, PuffLifetime),
                startScale: Mathf.Max(0.01f, StartScale),
                endScale: Mathf.Max(StartScale, EndScale),
                startAlpha: Mathf.Clamp01(sAlpha0),
                endAlpha: Mathf.Clamp01(sAlpha1),
                velocity: vel,
                startRotationZ: rot0,
                rotationSpeedZ: rotSpd,
                usePhysics: UsePhysicsForPuffs
            );
        }
    }
}
