using UnityEngine;

namespace SkyDuet.Obstacles
{
    public class MountainSpawner : MonoBehaviour
    {
        public enum Group { Hump, Cliffs, Sharp }

        [Header("Global Speed")]
        [Tooltip("Use global game speed provider for spawned mountains")] public bool UseGameSpeed = true;
        [Tooltip("Layer multiplier applied to global speed for mountains")] public float ParallaxMultiplier = 1f;

        [Header("Spawn (legacy)")]
        [Tooltip("Fallback list. Used only if selected group's list is empty.")]
        public GameObject[] MountainPrefabs;

        [Header("Groups (no mixing)")]
        [Tooltip("Горбасті гори")]
        public GameObject[] HumpPrefabs;
        [Tooltip("Скелі")]
        public GameObject[] CliffsPrefabs;
        [Tooltip("Гострі гори")]
        public GameObject[] SharpPrefabs;
        [Tooltip("Яку групу спавнити (без перемішування)")]
        public Group SelectedGroup = Group.Hump;
        [Header("Group Selection")]
        [Tooltip("Якщо увімкнено — тип гори обирається рандомно при кожному спавні")]
        public bool RandomizeGroupPerSpawn = true;
        [Tooltip("Вага вибору групи Горбасті (якщо список не порожній)")] public float HumpWeight = 1f;
        [Tooltip("Вага вибору групи Скелі (якщо список не порожній)")] public float CliffsWeight = 1f;
        [Tooltip("Вага вибору групи Гострі (якщо список не порожній)")] public float SharpWeight = 1f;
        public Transform SpawnRoot;
        [Header("Shared Context (optional)")]
        public SkyDuet.Core.SpawnContext2D Context;

        [Header("Background Align (optional)")]
        [Tooltip("If set, mountains will align their bottom to this background's bottom bounds")] public Transform BackgroundRoot;
        [Tooltip("Alternatively, assign a specific Renderer of the background to read bottom from")] public Renderer BackgroundRenderer;
        [Tooltip("If set, use this transform Y as the exact baseline for bottom alignment")] public Transform BackgroundBaselineY;
        [Tooltip("Snap bottom Y to pixel grid for perfect line-to-line fit")] public bool SnapToPixelGrid = false;
        [Min(1)] public int PixelsPerUnit = 100;
        [Tooltip("When enabled and a Baseline is assigned, mountains will align EXACTLY to that Y (ignores BottomYOffset & RandomYOffsetRange)")] public bool UseExactBaseline = true;
        [Tooltip("Fine-tune offset applied when aligning to the exact baseline (in world units)")] public float BaselineOffsetY = 0f;
        public UnityEngine.Camera Camera;
        public float Interval = 3.0f;
        public Vector2 IntervalJitter = new Vector2(-0.5f, 0.75f);
        public int MaxAlive = 3;

        [Header("Placement")]
        [Tooltip("Extra padding to the right of the camera's edge to spawn off-screen")] public float RightSpawnPadding = 1f;
        [Tooltip("Offset above the bottom edge to place base of mountains")] public float BottomYOffset = 0f;
        [Tooltip("Random vertical offset above bottom")] public Vector2 RandomYOffsetRange = new Vector2(0f, 0.5f);

        [Header("Scale")] public Vector2 UniformScaleRange = new Vector2(0.8f, 1.5f);
        [Tooltip("Якщо ввімкнено — s множиться на існуючий масштаб (orig * s). Якщо вимкнено — масштаб ЗАДАЄТЬСЯ рівним s (уніформно)")]
        public bool UseMultiplicativeScale = false;
        [Tooltip("Обмежити фінальний масштаб ПІСЛЯ множення (уніформно). Зберігає відношення осей префаба, підбираючи множник s так, щоб обидві осі потрапили в діапазон.")]
        public bool ClampFinalScale = false;
        [Min(0f)][Tooltip("Мін/Макс дозволений фінальний масштаб за осями X/Y (уніформно). Наприклад 0.8..2.0")] public Vector2 FinalScaleRange = new Vector2(0.8f, 2.0f);

        [Header("Movement")] public Vector2 SpeedXRange = new Vector2(-3f, -1.5f);

        private float _next;
        private int _alive;
        [Header("Debug/Health")] public bool DebugLogs = false;
        [Tooltip("Раз на стільки секунд перераховувати кількість живих гір у SpawnRoot, щоб синхронізуватись")] public float AliveSyncPeriod = 3f;
        private float _lastAliveSync;

        private void Awake()
        {
            if (Camera == null) Camera = UnityEngine.Camera.main;
            if (SpawnRoot == null) SpawnRoot = transform;
            ScheduleNext(Time.time);
        }

        private void OnEnable()
        {
            ScheduleNext(Time.time);
            _lastAliveSync = Time.time;
        }

        private void Update()
        {
            if (SkyDuet.Core.Game.GameOverService.GlobalGameOver) return; // stop spawning after game over
            if (!SkyDuet.Core.Game.GameStartService.Started) return;
            if (!HasAnyPrefabs())
            {
                if (DebugLogs) Debug.Log("[MountainSpawner] No prefabs in selected group and legacy list is empty.", this);
                return;
            }
            if (_alive >= MaxAlive)
            {
                if (DebugLogs) Debug.Log($"[MountainSpawner] MaxAlive reached {_alive}/{MaxAlive}.", this);
                return;
            }
            if (Time.time < _next)
            {
                // if (DebugLogs) Debug.Log($"[MountainSpawner] Waiting: now={Time.time:F2} next={_next:F2}", this);
                return;
            }

            SpawnOne();
            ScheduleNext(Time.time);

            // Періодична синхронізація alive-лічильника
            if (AliveSyncPeriod > 0f && Time.time - _lastAliveSync >= AliveSyncPeriod)
            {
                RecountAliveFromHierarchy();
                _lastAliveSync = Time.time;
            }
        }

        private void SpawnOne()
        {
            Group usedGroup = SelectedGroup;
            GameObject[] list;
            if (RandomizeGroupPerSpawn)
            {
                usedGroup = ChooseRandomGroup();
                list = GetPrefabsForGroup(usedGroup);
            }
            else
            {
                list = GetPrefabsForGroup(SelectedGroup);
            }
            if (list == null || list.Length == 0)
            {
                // fallback to legacy
                list = MountainPrefabs;
            }
            if (list == null || list.Length == 0) return;
            var prefab = list[Random.Range(0, list.Length)];

            // Compute right edge and bottom edge in world coords at our Z plane
            float zPlane = Camera != null ? (Camera.orthographic ? (transform.position.z - Camera.transform.position.z) : Mathf.Abs(transform.position.z - Camera.transform.position.z)) : 0f;
            float right = Camera != null ? Camera.ViewportToWorldPoint(new Vector3(1f, 0.5f, zPlane)).x : transform.position.x + 8f;
            // Bottom alignment: prefer background, then SpawnArea, then camera bottom
            var bottom = GetBottomY(zPlane, out BottomSource bottomSource);

            float x = right + RightSpawnPadding;
            float yBase;
            if (UseExactBaseline && BackgroundBaselineY != null)
            {
                yBase = bottom + BaselineOffsetY;
            }
            else
            {
                yBase = bottom + BottomYOffset + Random.Range(RandomYOffsetRange.x, RandomYOffsetRange.y);
            }
            if (SnapToPixelGrid)
            {
                yBase = RoundToPixelGrid(yBase, PixelsPerUnit);
            }
            Vector3 pos = new Vector3(x, yBase, 0f);

            var go = SkyDuet.Core.Parallax.PoolUtility.Spawn(prefab, pos, Quaternion.identity, SpawnRoot);
            if (go == null)
            {
                if (DebugLogs) Debug.LogError($"[MountainSpawner] Pool spawn returned null for prefab '{prefab?.name ?? "<null>"}'.", this);
                return;
            }

            // Safety: ensure it's active and parented as expected
            if (go.transform.parent != SpawnRoot)
            {
                go.transform.SetParent(SpawnRoot, true);
            }
            if (!go.activeSelf) go.SetActive(true);

            // Ensure collider & trigger for game over
            var col = go.GetComponent<Collider2D>();
            if (col == null) col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;

            // RB for smooth interpolation
            var rb = go.GetComponent<Rigidbody2D>();
            if (rb == null) rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            // Bottom-align using renderer bounds: set position so bounds.min.y == yBase
            var rends = go.GetComponentsInChildren<Renderer>();
            if (rends != null && rends.Length > 0)
            {
                // Pick random s and apply either overwrite or multiplicative scaling
                float s = Random.Range(UniformScaleRange.x, UniformScaleRange.y);
                var ls = go.transform.localScale;
                if (UseMultiplicativeScale)
                {
                    if (ClampFinalScale)
                    {
                        const float Eps = 1e-6f;
                        float sMin = float.NegativeInfinity;
                        float sMax = float.PositiveInfinity;
                        if (Mathf.Abs(ls.x) > Eps)
                        {
                            float minX = FinalScaleRange.x / Mathf.Abs(ls.x);
                            float maxX = FinalScaleRange.y / Mathf.Abs(ls.x);
                            sMin = Mathf.Max(sMin, Mathf.Min(minX, maxX));
                            sMax = Mathf.Min(sMax, Mathf.Max(minX, maxX));
                        }
                        if (Mathf.Abs(ls.y) > Eps)
                        {
                            float minY = FinalScaleRange.x / Mathf.Abs(ls.y);
                            float maxY = FinalScaleRange.y / Mathf.Abs(ls.y);
                            sMin = Mathf.Max(sMin, Mathf.Min(minY, maxY));
                            sMax = Mathf.Min(sMax, Mathf.Max(minY, maxY));
                        }
                        if (sMin <= sMax)
                        {
                            s = Mathf.Clamp(s, sMin, sMax);
                        }
                        else if (DebugLogs)
                        {
                            Debug.LogWarning($"[MountainSpawner] ClampFinalScale: неможливо підібрати єдиний множник s для '{go.name}' (ls={ls}) в межах {FinalScaleRange}. Використовую сирий s={s:F3}.", this);
                        }
                    }
                    go.transform.localScale = new Vector3(ls.x * s, ls.y * s, ls.z);
                }
                else
                {
                    if (ClampFinalScale)
                    {
                        s = Mathf.Clamp(s, FinalScaleRange.x, FinalScaleRange.y);
                    }
                    go.transform.localScale = new Vector3(s, s, ls.z);
                }

                // Now align bottom using combined bounds (accounts for nested renderers)
                var b = GetCombinedBounds(rends);
                float dy = yBase - b.min.y;
                go.transform.position += new Vector3(0f, dy, 0f);

                // Recompute bounds and align left edge to be off-screen right so huge mountains don't instantly despawn
                var b2 = GetCombinedBounds(rends);
                float targetMinX = right + RightSpawnPadding;
                float dx = targetMinX - b2.min.x;
                if (Mathf.Abs(dx) > 0.0001f)
                {
                    go.transform.position += new Vector3(dx, 0f, 0f);
                }
            }
            else
            {
                // Still apply scale: overwrite or multiply depending on flag
                float s = Random.Range(UniformScaleRange.x, UniformScaleRange.y);
                var ls = go.transform.localScale;
                if (UseMultiplicativeScale)
                {
                    if (ClampFinalScale)
                    {
                        const float Eps = 1e-6f;
                        float sMin = float.NegativeInfinity;
                        float sMax = float.PositiveInfinity;
                        if (Mathf.Abs(ls.x) > Eps)
                        {
                            float minX = FinalScaleRange.x / Mathf.Abs(ls.x);
                            float maxX = FinalScaleRange.y / Mathf.Abs(ls.x);
                            sMin = Mathf.Max(sMin, Mathf.Min(minX, maxX));
                            sMax = Mathf.Min(sMax, Mathf.Max(minX, maxX));
                        }
                        if (Mathf.Abs(ls.y) > Eps)
                        {
                            float minY = FinalScaleRange.x / Mathf.Abs(ls.y);
                            float maxY = FinalScaleRange.y / Mathf.Abs(ls.y);
                            sMin = Mathf.Max(sMin, Mathf.Min(minY, maxY));
                            sMax = Mathf.Min(sMax, Mathf.Max(minY, maxY));
                        }
                        if (sMin <= sMax)
                        {
                            s = Mathf.Clamp(s, sMin, sMax);
                        }
                        else if (DebugLogs)
                        {
                            Debug.LogWarning($"[MountainSpawner] ClampFinalScale: неможливо підібрати єдиний множник s для '{go.name}' (ls={ls}) в межах {FinalScaleRange}. Використовую сирий s={s:F3}.", this);
                        }
                    }
                    go.transform.localScale = new Vector3(ls.x * s, ls.y * s, ls.z);
                }
                else
                {
                    if (ClampFinalScale)
                    {
                        s = Mathf.Clamp(s, FinalScaleRange.x, FinalScaleRange.y);
                    }
                    go.transform.localScale = new Vector3(s, s, ls.z);
                }
            }

            // Movement setup
            var mover = go.GetComponent<MountainMover>();
            if (mover == null) mover = go.AddComponent<MountainMover>();
            mover.Camera = Camera;
            mover.UseGameSpeed = UseGameSpeed;
            mover.ParallaxMultiplier = ParallaxMultiplier;
            mover.SpeedX = Random.Range(SpeedXRange.x, SpeedXRange.y);
            if (mover.SpeedX > -0.1f) mover.SpeedX = -0.1f;
            // Мінімальна швидкість вліво, щоб гори гарантовано зникали і не блокували спавн
            if (Mathf.Abs(mover.SpeedX) < 0.1f) mover.SpeedX = -0.3f;
            // Fail-safe час життя (опційно вимкнено якщо =0)
            mover.MaxLifeSeconds = 0f;

            // Add game-over collision handler if your project uses it
            if (go.GetComponent<SkyDuet.Enemies.BotCollisionGameOver>() == null)
                go.AddComponent<SkyDuet.Enemies.BotCollisionGameOver>();

            // Track lifetime
            var hook = go.GetComponent<SkyDuet.Enemies.PooledLifeHook>();
            if (hook == null) hook = go.AddComponent<SkyDuet.Enemies.PooledLifeHook>();
            hook.OnDespawned = () => { _alive = Mathf.Max(0, _alive - 1); };
            _alive++;
            if (DebugLogs)
            {
                string path = GetPath(go.transform);
                Debug.Log($"[MountainSpawner] Spawned '{go.name}' (Group={usedGroup}). Alive={_alive}/{MaxAlive}. ActiveInHierarchy={go.activeInHierarchy}. ParentPath={path}. Scene={go.scene.name}. BottomSource={bottomSource} yBase={yBase:F3}", this);
            }
        }

        private void RecountAliveFromHierarchy()
        {
            if (SpawnRoot == null) return;
            int count = 0;
            var movers = SpawnRoot.GetComponentsInChildren<MountainMover>(includeInactive: false);
            if (movers != null) count = movers.Length;
            if (count != _alive)
            {
                if (DebugLogs) Debug.Log($"[MountainSpawner] Alive mismatch fixed: {_alive} -> {count}", this);
                _alive = count;
            }
        }

        private static Bounds GetCombinedBounds(Renderer[] renderers)
        {
            // Assumes array not null/empty
            var b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                b.Encapsulate(renderers[i].bounds);
            }
            return b;
        }

        private enum BottomSource { Baseline, BackgroundRenderer, BackgroundRoot, SpawnArea, Camera, Fallback }

        private float GetBottomY(float zPlane, out BottomSource source)
        {
            // 0) Explicit baseline transform has highest priority
            if (BackgroundBaselineY != null)
            {
                source = BottomSource.Baseline;
                return BackgroundBaselineY.position.y;
            }
            // 1) Background renderer has priority
            if (BackgroundRenderer != null)
            {
                source = BottomSource.BackgroundRenderer;
                return BackgroundRenderer.bounds.min.y;
            }
            // 2) Background root with multiple renderers
            if (BackgroundRoot != null)
            {
                var rends = BackgroundRoot.GetComponentsInChildren<Renderer>(includeInactive: false);
                if (rends != null && rends.Length > 0)
                {
                    source = BottomSource.BackgroundRoot;
                    return GetCombinedBounds(rends).min.y;
                }
            }
            // 3) SpawnArea (context)
            if (Context != null && Context.Area != null)
            {
                source = BottomSource.SpawnArea;
                return Mathf.Min(Context.Area.MinY, Context.Area.MaxY);
            }
            // 4) Camera bottom as a last resort
            if (Camera != null)
            {
                source = BottomSource.Camera;
                return Camera.ViewportToWorldPoint(new Vector3(0.5f, 0f, zPlane)).y;
            }
            source = BottomSource.Fallback;
            return -4f;
        }

        private static float RoundToPixelGrid(float worldY, int ppu)
        {
            if (ppu <= 0) return worldY;
            return Mathf.Round(worldY * ppu) / ppu;
        }

        private void ScheduleNext(float now)
        {
            float jitter = Random.Range(IntervalJitter.x, IntervalJitter.y);
            _next = now + Mathf.Max(0.1f, Interval + jitter);
            if (DebugLogs) Debug.Log($"[MountainSpawner] Next spawn at t={_next:F2} (now={now:F2})", this);
        }

        private static string GetPath(Transform t)
        {
            if (t == null) return "<null>";
            System.Text.StringBuilder sb = new System.Text.StringBuilder(t.name);
            var p = t.parent;
            while (p != null)
            {
                sb.Insert(0, p.name + "/");
                p = p.parent;
            }
            return sb.ToString();
        }

        private void OnValidate()
        {
            if (UseExactBaseline && BackgroundBaselineY == null)
            {
                // Not using Debug.LogWarning to avoid noise in play mode; only editor-time validation
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (BackgroundBaselineY != null)
            {
                float y = BackgroundBaselineY.position.y + (UseExactBaseline ? BaselineOffsetY : BottomYOffset);
                if (SnapToPixelGrid) y = RoundToPixelGrid(y, PixelsPerUnit);
                Gizmos.color = Color.cyan;
                float left = -10f;
                float right = 10f;
                if (Camera != null)
                {
                    float zPlane = Camera.orthographic ? (transform.position.z - Camera.transform.position.z) : Mathf.Abs(transform.position.z - Camera.transform.position.z);
                    left = Camera.ViewportToWorldPoint(new Vector3(0f, 0.5f, zPlane)).x;
                    right = Camera.ViewportToWorldPoint(new Vector3(1f, 0.5f, zPlane)).x;
                }
                Gizmos.DrawLine(new Vector3(left, y, 0f), new Vector3(right, y, 0f));
            }
        }

        private GameObject[] GetPrefabsForGroup(Group group)
        {
            switch (group)
            {
                case Group.Hump: return HumpPrefabs;
                case Group.Cliffs: return CliffsPrefabs;
                case Group.Sharp: return SharpPrefabs;
            }
            return null;
        }

        private bool HasAnyPrefabs()
        {
            bool anyGroup = (HumpPrefabs != null && HumpPrefabs.Length > 0)
                            || (CliffsPrefabs != null && CliffsPrefabs.Length > 0)
                            || (SharpPrefabs != null && SharpPrefabs.Length > 0);
            if (RandomizeGroupPerSpawn)
            {
                // any group or legacy fallback
                return anyGroup || (MountainPrefabs != null && MountainPrefabs.Length > 0);
            }
            else
            {
                var list = GetPrefabsForGroup(SelectedGroup);
                if (list != null && list.Length > 0) return true;
                return MountainPrefabs != null && MountainPrefabs.Length > 0;
            }
        }

        private Group ChooseRandomGroup()
        {
            // Build list of available groups with weights
            float wH = (HumpPrefabs != null && HumpPrefabs.Length > 0) ? Mathf.Max(0f, HumpWeight) : 0f;
            float wC = (CliffsPrefabs != null && CliffsPrefabs.Length > 0) ? Mathf.Max(0f, CliffsWeight) : 0f;
            float wS = (SharpPrefabs != null && SharpPrefabs.Length > 0) ? Mathf.Max(0f, SharpWeight) : 0f;
            float sum = wH + wC + wS;
            if (sum <= 0f)
            {
                // No groups available -> keep SelectedGroup (fallback handled later)
                return SelectedGroup;
            }
            float r = Random.Range(0f, sum);
            if (r < wH) return Group.Hump;
            r -= wH;
            if (r < wC) return Group.Cliffs;
            return Group.Sharp;
        }

        // Uses GameStartService.Started directly (reflection-free)
    }
}
