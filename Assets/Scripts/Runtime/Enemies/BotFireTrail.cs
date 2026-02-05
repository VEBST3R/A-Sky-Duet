using UnityEngine;
using Beebyte.Obfuscator;
using UnityEngine.Scripting;

namespace SkyDuet.Enemies
{
    // Emits fire puffs for bots when they are disabled/falling. Separate offsets, fixed size, own sorting.
    [DoNotObfuscate]
    [Preserve]
    public class BotFireTrail : MonoBehaviour
    {
        [Header("State/Refs")]
        public BotMover Mover;
        public Rigidbody2D Rb;

        [Header("Prefab/Sprites")]
        public GameObject FirePuffPrefab; // pooled
        public Sprite FireSprite; // if prefab has no sprite

        [Header("Emission")]
        public Vector3 SpawnOffsetLocal = new Vector3(-0.55f, 0f, 0f);
        public float PuffsPerSecond = 8.5f;
        public bool ParentToBot = true;

        [Header("Look & Life (fixed)")]
        public float PuffLifetime = 0.9f;
        public float StartScale = 0.5f;
        public float EndScale = 1.0f;
        [Range(0f, 1f)] public float StartAlpha = 1f;
        [Range(0f, 1f)] public float EndAlpha = 0f;
        public Vector2 InitialVelocity = new Vector2(-0.4f, 0.5f);
        public float VelocityJitter = 0.25f;
        public float RandomStartRotation = 20f;
        public Vector2 RotationSpeedRange = new Vector2(-50f, 50f);
        public string SortingLayerName = "Default";
        public int SortingOrder = 20; // above smoke
        public bool UsePhysicsForPuffs = false;
        public float PhysicsGravityScale = 0.12f;
        public float PhysicsLinearDrag = 0.05f;
        public float PhysicsAngularDrag = 0.05f;

        private float _emitAccum;
        private float _lastVx;

        private void Awake()
        {
            if (Mover == null) Mover = GetComponentInParent<BotMover>();
            if (Rb == null) Rb = GetComponentInParent<Rigidbody2D>();
        }

        private void OnEnable() { _emitAccum = 0f; }

        private void Update()
        {
            if (Mover == null || !Mover.IsDisabled) return;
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
            // Spawn behind based on movement direction
            float vx = (Rb != null) ? Rb.linearVelocity.x : _lastVx;
            float backDirX = vx >= 0f ? -1f : 1f;
            var localOffset = SpawnOffsetLocal; localOffset.x = Mathf.Abs(localOffset.x) * backDirX;
            Vector3 worldPos = transform.TransformPoint(localOffset);
            Transform parent = null;
            if (ParentToBot && Mover != null) parent = Mover.transform;
            GameObject go = null;
            if (FirePuffPrefab != null)
            {
                go = SkyDuet.Core.Parallax.PoolUtility.Spawn(FirePuffPrefab, worldPos, Quaternion.identity, parent);
                if (parent != null && go.transform.parent != parent) go.transform.SetParent(parent, true);
            }
            if (go == null)
            {
                go = new GameObject("BotFirePuff");
                go.transform.SetPositionAndRotation(worldPos, Quaternion.identity);
                if (parent != null) go.transform.SetParent(parent, true);
                var srN = go.AddComponent<SpriteRenderer>();
                srN.sprite = FireSprite;
                srN.sortingLayerName = SortingLayerName;
                srN.sortingOrder = SortingOrder;
            }

            var sr = go.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null)
            {
                sr.sortingLayerName = SortingLayerName;
                sr.sortingOrder = SortingOrder;
                if (sr.sprite == null && FireSprite != null) sr.sprite = FireSprite;
            }
            var puff = go.GetComponent<SkyDuet.Plane.SmokePuff>();
            if (puff == null) puff = go.AddComponent<SkyDuet.Plane.SmokePuff>();
            var rot0 = Random.Range(-RandomStartRotation, RandomStartRotation);
            var rotSpd = Random.Range(RotationSpeedRange.x, RotationSpeedRange.y);
            var vel = InitialVelocity + Random.insideUnitCircle * VelocityJitter;
            vel.x = Mathf.Abs(vel.x) * backDirX;
            if (Rb != null)
            {
                vel += Rb.linearVelocity * 0.2f;
                _lastVx = Rb.linearVelocity.x;
            }
            vel.x = Mathf.Abs(vel.x) * backDirX;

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

            puff.Configure(
                lifetime: Mathf.Max(0.05f, PuffLifetime),
                startScale: Mathf.Max(0.01f, StartScale),
                endScale: Mathf.Max(StartScale, EndScale),
                startAlpha: Mathf.Clamp01(StartAlpha),
                endAlpha: Mathf.Clamp01(EndAlpha),
                velocity: vel,
                startRotationZ: rot0,
                rotationSpeedZ: rotSpd,
                usePhysics: UsePhysicsForPuffs
            );
        }
    }
}
