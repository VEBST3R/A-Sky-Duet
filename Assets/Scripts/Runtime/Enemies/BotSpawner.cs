using UnityEngine;
using UnityEngine.Scripting;

namespace SkyDuet.Enemies
{
    [Beebyte.Obfuscator.DoNotObfuscate]
    [Preserve]
    public class BotSpawner : MonoBehaviour
    {
        // (Profile system removed) Bot smoke trail now configured per BotSmokeTrail component.
        [Header("Global Speed")]
        [Tooltip("Use global game speed provider for spawned bots")] public bool UseGameSpeed = true;
        [Tooltip("Layer multiplier applied to global speed for bots")] public float ParallaxMultiplier = 1f;
        [Header("Shared Context (optional)")]
        public SkyDuet.Core.SpawnContext2D Context;
        [Header("Spawn")]
        public GameObject BotPrefab;
        public float Interval = 2.5f;
        public Vector2 IntervalJitter = new Vector2(-0.5f, 0.75f);
        public int MaxAlive = 6;

        [Header("Placement")]
        public Transform SpawnRoot;
        public float SpawnX = 8f;
        public float MinY = -3f;
        public float MaxY = 3f;
        public float YOffset = 0f;
        [Tooltip("Extra padding to the right of the camera's edge to spawn off-screen")] public float RightSpawnPadding = 1f;

        [Header("Movement Defaults")]
        public float SpeedX = -2.5f; // base speed (used when RandomizeSpeedOnSpawn=false)
        [Tooltip("If enabled, picks a random X speed from this range per bot")] public bool RandomizeSpeedOnSpawn = true;
        public Vector2 SpeedXRange = new Vector2(-3.5f, -1.5f);
        public Vector2 YDriftAmplitudeRange = new Vector2(0f, 0.4f);
        public Vector2 YDriftFrequencyRange = new Vector2(0.3f, 1.0f);
        [Range(0, 1)][Tooltip("Probability to enable drift on a spawned bot")] public float DriftEnableChance = 0.6f;
        [Tooltip("Randomize initial drift phase so bots don't wobble in sync")] public bool RandomizeDriftPhase = true;
        [Tooltip("Force bots to move left and ensure non-zero magnitude speed")] public bool EnforceLeftMovement = true;
        [Min(0f)][Tooltip("Minimum absolute X speed when enforcing movement")] public float MinAbsSpeedX = 0.3f;

        [Header("Tilt Defaults")]
        [Tooltip("Rotate bot nose based on vertical motion like the player")] public bool EnableTilt = true;
        public float MaxUpAngle = 25f;
        public float MaxDownAngle = -45f;
        public float RotateUpDuration = 0.15f;
        public float RotateDownDuration = 0.2f;

        [Header("Time/Despawn Defaults")]
        [Tooltip("Use unscaled time for drift timing")] public bool UseUnscaledTime = false;
        [Tooltip("Padding past the left edge before despawn")] public float LeftDespawnPadding = 1f;
        [Tooltip("Fail-safe: Despawn bot after this many seconds (0 = disabled)")] public float MaxLifeSeconds = 0f;

        [Header("Vertical Bias (used when drift is disabled)")]
        [Tooltip("Random vertical speed range for non-drifting bots. Positive=up, Negative=down")] public Vector2 YBiasSpeedRange = new Vector2(-0.25f, 0.25f);

        [Header("Refs")]
        public UnityEngine.Camera Camera;

        private float _nextTime;
        private int _alive;
        [Header("Debug/Health")]
        [Tooltip("Print spawn/despawn and health logs to Console")] public bool DebugLogs = false;
        [Tooltip("Seconds between auto-recount of alive bots to self-heal counters")] public float AliveSyncPeriod = 2f;
        private float _lastAliveSync;

        private void Awake()
        {
            if (Camera == null) Camera = UnityEngine.Camera.main;
            if (SpawnRoot == null) SpawnRoot = transform;
            if (Context == null) Context = GetComponentInParent<SkyDuet.Core.SpawnContext2D>();
            ScheduleNext(Time.time);
        }

        private void OnEnable()
        {
            ScheduleNext(Time.time);
            _lastAliveSync = Time.time;
        }

        private void Update()
        {
            if (!SkyDuet.Core.Game.GameStartService.Started) return; // gate enemy spawning until first input/start
            if (BotPrefab == null) return;
            if (_alive >= MaxAlive) return;
            if (Time.time < _nextTime) return;

            SpawnOne();
            ScheduleNext(Time.time);

            // Periodically reconcile alive counter with actual hierarchy
            if (AliveSyncPeriod > 0f && Time.time - _lastAliveSync >= AliveSyncPeriod)
            {
                RecountAliveFromHierarchy();
                _lastAliveSync = Time.time;
            }
        }

        private void SpawnOne()
        {
            float baseY = Context != null ? Context.SampleY() : Random.Range(MinY, MaxY);
            float y = baseY + YOffset;
            float x;
            if (Context != null)
            {
                x = Context.RightEdgeX() + RightSpawnPadding;
            }
            else if (Camera != null)
            {
                // Compute camera right edge at this spawner's Z plane
                float zPlane = Camera.orthographic ? (transform.position.z - Camera.transform.position.z) : Mathf.Abs(transform.position.z - Camera.transform.position.z);
                var right = Camera.ViewportToWorldPoint(new Vector3(1f, 0.5f, zPlane)).x;
                x = right + RightSpawnPadding;
            }
            else
            {
                x = SpawnX;
            }
            var pos = new Vector3(x, y, 0f);
            var go = SkyDuet.Core.Parallax.PoolUtility.Spawn(BotPrefab, pos, Quaternion.identity, SpawnRoot);

            if (go == null)
            {
                Debug.LogError($"[BotSpawner] Spawn returned null. Prefab='{BotPrefab?.name ?? "<null>"}', parent='{SpawnRoot?.name ?? "<null>"}'", this);
                // Skip to avoid NRE; do not count towards alive
                return;
            }

            // Ensure there is a Collider2D set as trigger BEFORE adding BotMover, because BotMover requires a Collider2D
            var col = go.GetComponent<Collider2D>();
            if (col == null)
            {
                col = go.AddComponent<BoxCollider2D>();
            }
            col.isTrigger = true;

            // Ensure a Rigidbody2D exists and is configured for smooth rendering
            var rb = go.GetComponent<Rigidbody2D>();
            if (rb == null)
            {
                rb = go.AddComponent<Rigidbody2D>();
            }
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Discrete;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            var mover = go.GetComponent<BotMover>();
            if (mover == null)
            {
                mover = go.AddComponent<BotMover>();
            }
            if (mover == null)
            {
                Debug.LogError($"[BotSpawner] Failed to get/add BotMover on '{go.name}'. Check for script compile errors or missing assembly.", go);
                return;
            }
            mover.UseGameSpeed = UseGameSpeed;
            mover.ParallaxMultiplier = ParallaxMultiplier;
            // Always set movement params from spawner
            if (RandomizeSpeedOnSpawn)
            {
                float min = Mathf.Min(SpeedXRange.x, SpeedXRange.y);
                float max = Mathf.Max(SpeedXRange.x, SpeedXRange.y);
                mover.SpeedX = Random.Range(min, max);
            }
            else
            {
                mover.SpeedX = SpeedX;
            }
            // Global requested speed boost (+2 units magnitude preserving left direction handled later)
            mover.ExtraSpeed = 2f;
            // Enforce left movement and minimal speed if configured
            if (EnforceLeftMovement)
            {
                if (mover.SpeedX >= 0f) mover.SpeedX = -Mathf.Abs(mover.SpeedX);
                float abs = Mathf.Abs(mover.SpeedX);
                if (abs < Mathf.Max(0.0001f, MinAbsSpeedX)) mover.SpeedX = -Mathf.Max(MinAbsSpeedX, abs);
            }
            mover.Camera = Camera;
            // Drift: enable per chance, otherwise zero amplitude
            if (Random.value <= DriftEnableChance)
            {
                mover.YDriftAmplitude = Random.Range(YDriftAmplitudeRange.x, YDriftAmplitudeRange.y);
                mover.YDriftFrequency = Random.Range(YDriftFrequencyRange.x, YDriftFrequencyRange.y);
                if (RandomizeDriftPhase) mover.DriftPhaseOffset = Random.value;
                mover.YBiasSpeed = 0f;
            }
            else
            {
                mover.YDriftAmplitude = 0f;
                // assign smooth vertical bias movement when no drift
                float minBias = Mathf.Min(YBiasSpeedRange.x, YBiasSpeedRange.y);
                float maxBias = Mathf.Max(YBiasSpeedRange.x, YBiasSpeedRange.y);
                mover.YBiasSpeed = Random.Range(minBias, maxBias);
            }

            // Tilt and timing/despawn settings from spawner
            mover.EnableTilt = EnableTilt;
            mover.MaxUpAngle = MaxUpAngle;
            mover.MaxDownAngle = MaxDownAngle;
            mover.RotateUpDuration = RotateUpDuration;
            mover.RotateDownDuration = RotateDownDuration;
            mover.UseUnscaledTime = UseUnscaledTime;
            mover.LeftDespawnPadding = LeftDespawnPadding;
            mover.MaxLifeSeconds = MaxLifeSeconds;

            // Safety: if a Rigidbody2D exists and freezes X, unfreeze so BotMover can move horizontally
            if (rb != null && (rb.constraints & RigidbodyConstraints2D.FreezePositionX) != 0)
            {
                rb.constraints &= ~RigidbodyConstraints2D.FreezePositionX;
                Debug.LogWarning($"[BotSpawner] '{go.name}' had Rigidbody2D.FreezePositionX set. Unfreezing X to allow horizontal movement.", go);
            }

            // Ensure collision-to-gameover handler exists
            if (go.GetComponent<BotCollisionGameOver>() == null)
            {
                go.AddComponent<BotCollisionGameOver>();
            }

            // Add smoke trail for bots (strongly-typed; avoid reflection for IL2CPP/linker safety)
            var smokeTrail = go.GetComponent<BotSmokeTrail>();
            if (smokeTrail == null) smokeTrail = go.AddComponent<BotSmokeTrail>();
            // (Profile removed) No shared profile apply needed.

            // Add fire trail (for falling state). Optional — only if missing.
            if (go.GetComponent<BotFireTrail>() == null)
            {
                go.AddComponent<BotFireTrail>();
            }

            // Collision-death is handled inside BotMover now (KillOnAnyCollision/KillOnMountain toggles)

            // Track lifetime via hook
            var hook = go.GetComponent<PooledLifeHook>();
            if (hook == null) hook = go.AddComponent<PooledLifeHook>();
            hook.OnDespawned = () => { _alive = Mathf.Max(0, _alive - 1); };

            _alive++;
            if (DebugLogs) Debug.Log($"[BotSpawner] Spawned '{go.name}'. Alive={_alive}/{MaxAlive}", this);
        }

        private void ScheduleNext(float now)
        {
            float jitter = Random.Range(IntervalJitter.x, IntervalJitter.y);
            _nextTime = now + Mathf.Max(0.1f, Interval + jitter);
            if (DebugLogs) Debug.Log($"[BotSpawner] Next spawn at t={_nextTime:F2} (now={now:F2})", this);
        }

        private void RecountAliveFromHierarchy()
        {
            if (SpawnRoot == null)
            {
                if (DebugLogs) Debug.LogWarning("[BotSpawner] SpawnRoot is null during alive recount", this);
                return;
            }
            int count = 0;
            var movers = SpawnRoot.GetComponentsInChildren<BotMover>(includeInactive: false);
            if (movers != null) count = movers.Length;
            if (count != _alive)
            {
                if (DebugLogs) Debug.Log($"[BotSpawner] Alive mismatch fixed: {_alive} -> {count}", this);
                _alive = count;
            }
        }

        // Uses GameStartService.Started directly to avoid IL2CPP reflection issues
    }

    // Small helper to notify spawner when an instance gets despawned/destroyed (works with both pool and Destroy)
    [Beebyte.Obfuscator.DoNotObfuscate]
    [Preserve]
    public class PooledLifeHook : MonoBehaviour
    {
        public System.Action OnDespawned;
        private bool _invoked;
        private void InvokeOnce()
        {
            if (_invoked) return; _invoked = true; OnDespawned?.Invoke();
        }
        private void OnEnable() { _invoked = false; }
        private void OnDisable() { InvokeOnce(); }
        private void OnDestroy() { InvokeOnce(); }
    }
}
