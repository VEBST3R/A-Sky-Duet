using System;
using System.Collections.Generic;
using UnityEngine;
using System.Reflection;

namespace SkyDuet.Core.Parallax
{
    public class CloudSpawner : MonoBehaviour
    {
        [Header("Global Speed")]
        [Tooltip("Use global game speed provider for spawned clouds")] public bool UseGameSpeed = true;
        [Tooltip("Layer multiplier applied to global speed for normal clouds")] public float ParallaxMultiplier = 1f;

        [Header("Camera & Timing")]
        public UnityEngine.Camera Cam;
        public bool UseUnscaledTime = false;
        public Vector2 SpawnIntervalRange = new Vector2(1.8f, 3.2f);
        [Min(0.01f)] public float SpawnIntervalScale = 1f; // <1 => частіше, >1 => рідше
        [Min(0)] public int MaxConcurrent = 16;

        [Header("Prefabs")]
        public List<GameObject> CloudPrefabs = new();

        [Header("Thunder Clouds (Top Band)")]
        [Tooltip("Увімкнути окремий верхній пояс лише для грозових хмар")] public bool EnableThunderBand = false;
        [Tooltip("Префаби грозових хмар (спавняться тільки у верхньому поясі)")] public List<GameObject> ThunderCloudPrefabs = new();
        [Tooltip("Y-нижня межа верхнього поясу (world Y)")] public float ThunderBandMinY = 6.5f;
        [Tooltip("Y-верхня межа верхнього поясу (world Y)")] public float ThunderBandMaxY = 9.0f;
        [Tooltip("Відступ праворуч для грозових хмар")] public float ThunderRightPadding = 1.0f;
        [Tooltip("Інтервал спавну грозових хмар (рандом у діапазоні)")] public Vector2 ThunderSpawnIntervalRange = new Vector2(2.8f, 4.2f);
        [Min(0.01f)] public float ThunderSpawnIntervalScale = 1f;
        [Min(0)] public int ThunderMaxConcurrent = 4;

        [Header("Thunder Motion (Global)")]
        [Tooltip("Use global game speed provider for thunder clouds")] public bool ThunderUseGameSpeed = true;
        [Tooltip("Layer multiplier applied to global speed for thunder clouds")] public float ThunderParallaxMultiplier = 1f;

        [Header("Thunder Move")]
        [Tooltip("Швидкість по X для грозових хмар (негативна — вліво)")] public Vector2 ThunderSpeedXRange = new Vector2(-3f, -1.5f);

        [Header("Thunder Appearance")]
        public Vector2 ThunderScaleRange = new Vector2(0.9f, 1.3f);
        public bool ThunderUniformScale = true;
        [Range(0f, 1f)] public float ThunderFlipXChance = 0f;

        [Header("Thunder Hazard Defaults")]
        [Tooltip("Базовий радіус ураження")] public float ThunderRadius = 2.0f;
        [Tooltip("Випадковий радіус у діапазоні для кожної хмари")] public bool ThunderRandomizeRadius = true;
        public Vector2 ThunderRadiusRange = new Vector2(1.5f, 3.5f);
        [Range(0f, 1f)] public float ThunderOnEnterHitChance = 0.7f;
        [Range(0f, 1f)] public float ThunderPerSecondHitChance = 0.25f;
        [Min(0f)] public float ThunderCooldownBetweenStrikes = 1.5f;
        [Tooltip("Заборонена зона ЛИШЕ ЗНИЗУ від грозового поясу для звичайних хмар (щоб дрейф не заніс їх у пояс)")]
        [Min(0f)] public float ThunderKeepOutPaddingY = 0.5f;
        [Tooltip("Опціонально: префаб блискавки для всіх грозових хмар")] public GameObject ThunderLightningPrefab;
        [Tooltip("Зсув спавну блискавки від центру грозової хмари")] public Vector3 ThunderLightningOffset = Vector3.zero;
        [Tooltip("Автоматично обчислювати радіус ураження за розміром хмарки (bounds renderers)")] public bool ThunderAutoRadiusFromBounds = false;
        [Tooltip("Множник до половини максимальної сторони bounds для радіусу (1 = півширини/піввисоти)")] public float ThunderRadiusBoundsFactor = 0.5f;

        [Header("Shared Context (optional)")]
        public MonoBehaviour Context; // expects a component implementing ISpawnContext2D (optional)

        [Header("Placement (World)")]
        public float RightPadding = 1.0f;
        public float LeftPadding = 0.5f;
        public Vector2 YRange = new Vector2(4f, 8f);
        public float ZOffset = 0f;

        [Header("Appearance")]
        public Vector2 ScaleRange = new Vector2(0.7f, 1.3f);
        public bool UniformScale = true;
        [Range(0f, 1f)] public float FlipXChance = 0.5f;
        public Vector2 AlphaRange = new Vector2(0.7f, 0.95f);

        [Header("Motion")]
        public Vector2 SpeedRange = new Vector2(0.8f, 1.6f);
        public Vector2 DriftAmpRange = new Vector2(0.05f, 0.2f);
        public Vector2 DriftFreqRange = new Vector2(0.08f, 0.2f);

        private float _timer;
        private int _alive;
        // Thunder timers/counters
        private float _thunderTimer;
        private int _thunderAlive;
        [Header("Debug/Health")]
        [Tooltip("Print spawn/despawn info and alive sync events")] public bool DebugLogs = false;
        [Tooltip("Seconds between auto-recount of alive clouds to self-heal counters")] public float AliveSyncPeriod = 3f;
        private float _lastAliveSync;

        private void Awake()
        {
            if (Cam == null) Cam = UnityEngine.Camera.main;
            if (Context == null)
            {
                // Find a parent that either is SpawnContext2D or implements ISpawnContext2D
                var parents = GetComponentsInParent<MonoBehaviour>(true);
                foreach (var mb in parents)
                {
                    var t = mb != null ? mb.GetType() : null;
                    if (t == null) continue;
                    if (t.Name == "SpawnContext2D" || t.GetInterface("ISpawnContext2D") != null)
                    {
                        Context = mb;
                        break;
                    }
                }
            }
            ClampRanges();
            _timer = NextInterval();
            _thunderTimer = NextThunderInterval();
            _lastAliveSync = Time.time;
        }

        private void Update()
        {
            float dt = UseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (dt <= 0f) return;

            // Clouds should appear even before the game officially starts (background ambience),
            // so we no longer gate them on GameStartService.Started.
            _timer -= dt;
            if (_timer <= 0f)
            {
                TrySpawn();
                _timer = NextInterval();
            }

            if (EnableThunderBand)
            {
                _thunderTimer -= dt;
                if (_thunderTimer <= 0f)
                {
                    TrySpawnThunder();
                    _thunderTimer = NextThunderInterval();
                }
            }

            // Periodic alive reconciliation to prevent spawn stalls
            if (AliveSyncPeriod > 0f && Time.time - _lastAliveSync >= AliveSyncPeriod)
            {
                RecountAliveFromHierarchy();
                if (EnableThunderBand) RecountThunderAliveFromHierarchy();
                _lastAliveSync = Time.time;
            }
        }

        private void TrySpawn()
        {
            if (CloudPrefabs == null || CloudPrefabs.Count == 0) return;
            if (_alive >= MaxConcurrent) return;

            var prefab = CloudPrefabs[UnityEngine.Random.Range(0, CloudPrefabs.Count)];
            if (prefab == null) return;

            float left = Context != null ? ContextLeftEdgeX() : GetLeftEdgeX();
            float right = Context != null ? ContextRightEdgeX() : GetRightEdgeX();

            float x = right + RightPadding;
            float y = (Context != null ? ContextSampleY() : UnityEngine.Random.Range(YRange.x, YRange.y));
            // Заборона спавну звичайних хмар у грозовому поясі + нижній паддінг
            if (EnableThunderBand)
            {
                float tMin = Mathf.Min(ThunderBandMinY, ThunderBandMaxY);
                float tMax = Mathf.Max(ThunderBandMinY, ThunderBandMaxY);
                // Враховуємо дрейф: заборонений лише нижній «буфер» під поясом
                float padBottom = Mathf.Max(ThunderKeepOutPaddingY, DriftAmpRange.y * 1.1f);
                float exMin = tMin - padBottom;
                bool inBand = (y >= tMin && y <= tMax);
                bool inBottomPad = (y >= exMin && y < tMin);
                if (inBand || inBottomPad)
                {
                    // якщо є власний YRange — виберемо випадково нижче або вище поясу у доступних межах
                    float lowMin = YRange.x;
                    float lowMax = Mathf.Min(YRange.y, exMin - 0.001f);
                    float highMin = Mathf.Max(YRange.x, tMax + 0.001f); // зверху без паддінгу
                    float highMax = YRange.y;
                    bool hasLow = lowMax > lowMin;
                    bool hasHigh = highMax > highMin;
                    if (Context == null && (hasLow || hasHigh))
                    {
                        if (hasLow && hasHigh)
                        {
                            if (UnityEngine.Random.value < 0.5f) y = UnityEngine.Random.Range(lowMin, lowMax);
                            else y = UnityEngine.Random.Range(highMin, highMax);
                        }
                        else if (hasLow) y = UnityEngine.Random.Range(lowMin, lowMax);
                        else y = UnityEngine.Random.Range(highMin, highMax);
                    }
                    else
                    {
                        // Якщо контекст задає Y, посунемо за межі: пріоритет нижче, інакше вище
                        if (y < tMin) y = exMin - 0.01f; // знизу
                        else y = tMax + 0.01f;           // зверху
                    }
                }
            }
            float z = transform.position.z + ZOffset;

            var go = PoolUtility.Spawn(prefab, new Vector3(x, y, z), Quaternion.identity, transform);
            _alive++;
            if (DebugLogs) Debug.Log($"[CloudSpawner] Spawned '{go.name}'. Alive={_alive}/{MaxConcurrent}", this);

            // configure visuals
            var s = go.transform.localScale;
            float scale = UnityEngine.Random.Range(ScaleRange.x, ScaleRange.y);
            if (UniformScale) s = new Vector3(scale, scale, s.z); else s = new Vector3(s.x, scale, s.z);
            if (UnityEngine.Random.value < FlipXChance) s.x = -Mathf.Abs(s.x); else s.x = Mathf.Abs(s.x);
            go.transform.localScale = s;

            var sr = go.GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                var c = sr.color; c.a = UnityEngine.Random.Range(AlphaRange.x, AlphaRange.y); sr.color = c;
            }

            // configure motion
            var mover = go.GetComponent<CloudMover>();
            if (mover == null) mover = go.AddComponent<CloudMover>();
            mover.UseUnscaledTime = UseUnscaledTime;
            var ctxCam = ContextCameraOrNull();
            mover.Cam = ctxCam != null ? ctxCam : Cam;
            mover.UseGameSpeed = UseGameSpeed;
            mover.ParallaxMultiplier = ParallaxMultiplier;
            mover.Speed = UnityEngine.Random.Range(SpeedRange.x, SpeedRange.y);
            mover.DriftAmp = UnityEngine.Random.Range(DriftAmpRange.x, DriftAmpRange.y);
            mover.DriftFreq = UnityEngine.Random.Range(DriftFreqRange.x, DriftFreqRange.y);
            mover.LeftDespawnX = left - LeftPadding;

            // hook despawn to decrement alive
            var hook = go.GetComponent<PooledLifeHook>();
            if (hook == null) hook = go.AddComponent<PooledLifeHook>();
            hook.OnDespawned = () => { _alive = Mathf.Max(0, _alive - 1); };
            hook.Cam = Cam;
        }

        private float NextInterval() => UnityEngine.Random.Range(SpawnIntervalRange.x, SpawnIntervalRange.y) * SpawnIntervalScale;

        private void TrySpawnThunder()
        {
            if (!EnableThunderBand) return;
            if (ThunderCloudPrefabs == null || ThunderCloudPrefabs.Count == 0) return;
            if (_thunderAlive >= ThunderMaxConcurrent) return;

            var prefab = ThunderCloudPrefabs[UnityEngine.Random.Range(0, ThunderCloudPrefabs.Count)];
            if (prefab == null) return;

            float left = Context != null ? ContextLeftEdgeX() : GetLeftEdgeX();
            float right = Context != null ? ContextRightEdgeX() : GetRightEdgeX();

            float x = right + ThunderRightPadding;
            float tMin = Mathf.Min(ThunderBandMinY, ThunderBandMaxY);
            float tMax = Mathf.Max(ThunderBandMinY, ThunderBandMaxY);
            float y = UnityEngine.Random.Range(tMin, tMax);
            float z = transform.position.z + ZOffset;

            var go = PoolUtility.Spawn(prefab, new Vector3(x, y, z), Quaternion.identity, transform);
            if (go == null) return;
            if (!go.activeSelf) go.SetActive(true);
            if (go.transform.parent != transform) go.transform.SetParent(transform, true);

            // Thunder visuals: scale + optional flip
            var ts = go.transform.localScale;
            float tscale = UnityEngine.Random.Range(ThunderScaleRange.x, ThunderScaleRange.y);
            if (ThunderUniformScale) ts = new Vector3(tscale, tscale, ts.z); else ts = new Vector3(ts.x, tscale, ts.z);
            if (UnityEngine.Random.value < ThunderFlipXChance) ts.x = -Mathf.Abs(ts.x); else ts.x = Mathf.Abs(ts.x);
            go.transform.localScale = ts;

            // Rigidbody (optional safety)
            var rb = go.GetComponent<Rigidbody2D>();
            if (rb == null) rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = go.GetComponent<Collider2D>();
            if (col == null) col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;

            // Mover
            var mover = go.GetComponent<SkyDuet.Obstacles.ThunderCloudMover>();
            if (mover == null) mover = go.AddComponent<SkyDuet.Obstacles.ThunderCloudMover>();
            mover.Camera = ContextCameraOrNull() != null ? ContextCameraOrNull() : Cam;
            mover.UseGameSpeed = ThunderUseGameSpeed;
            mover.ParallaxMultiplier = ThunderParallaxMultiplier;
            mover.SpeedX = UnityEngine.Random.Range(ThunderSpeedXRange.x, ThunderSpeedXRange.y);
            if (mover.SpeedX > -0.1f) mover.SpeedX = -0.1f;

            // Hazard
            var hazard = go.GetComponent<SkyDuet.Obstacles.ThunderCloudHazard>();
            if (hazard == null) hazard = go.AddComponent<SkyDuet.Obstacles.ThunderCloudHazard>();
            float radius;
            if (ThunderAutoRadiusFromBounds)
            {
                var rends = go.GetComponentsInChildren<Renderer>(includeInactive: false);
                if (rends != null && rends.Length > 0)
                {
                    var cb = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) cb.Encapsulate(rends[i].bounds);
                    float halfMax = 0.5f * Mathf.Max(cb.size.x, cb.size.y);
                    radius = Mathf.Max(0.01f, halfMax * Mathf.Max(0f, ThunderRadiusBoundsFactor));
                }
                else
                {
                    radius = ThunderRandomizeRadius ? UnityEngine.Random.Range(Mathf.Min(ThunderRadiusRange.x, ThunderRadiusRange.y), Mathf.Max(ThunderRadiusRange.x, ThunderRadiusRange.y)) : ThunderRadius;
                }
            }
            else
            {
                radius = ThunderRandomizeRadius ? UnityEngine.Random.Range(Mathf.Min(ThunderRadiusRange.x, ThunderRadiusRange.y), Mathf.Max(ThunderRadiusRange.x, ThunderRadiusRange.y)) : ThunderRadius;
            }
            hazard.Radius = radius;
            hazard.OnEnterHitChance = ThunderOnEnterHitChance;
            hazard.PerSecondHitChance = ThunderPerSecondHitChance;
            hazard.CooldownBetweenStrikes = ThunderCooldownBetweenStrikes;
            if (ThunderLightningPrefab != null) { hazard.LightningPrefab = ThunderLightningPrefab; hazard.LightningSpawnOffset = ThunderLightningOffset; }
            hazard.ApplyRadiusToCollider();

            // Alive hook
            var hook = go.GetComponent<PooledLifeHook>();
            if (hook == null) hook = go.AddComponent<PooledLifeHook>();
            hook.OnDespawned = () => { _thunderAlive = Mathf.Max(0, _thunderAlive - 1); };
            hook.Cam = Cam;

            _thunderAlive++;
            if (DebugLogs) Debug.Log($"[CloudSpawner] THUNDER Spawned '{go.name}'. Alive={_thunderAlive}/{ThunderMaxConcurrent}", this);
        }

        private float NextThunderInterval() => UnityEngine.Random.Range(ThunderSpawnIntervalRange.x, ThunderSpawnIntervalRange.y) * ThunderSpawnIntervalScale;

        private float GetLeftEdgeX()
        {
            if (Cam == null) return transform.position.x - 10f;
            var p = Cam.ViewportToWorldPoint(new Vector3(0f, 0.5f, Mathf.Abs(transform.position.z - Cam.transform.position.z)));
            return p.x;
        }

        private float GetRightEdgeX()
        {
            if (Cam == null) return transform.position.x + 10f;
            var p = Cam.ViewportToWorldPoint(new Vector3(1f, 0.5f, Mathf.Abs(transform.position.z - Cam.transform.position.z)));
            return p.x;
        }

        private void ClampRanges()
        {
            if (SpawnIntervalRange.x < 0.05f) SpawnIntervalRange.x = 0.05f;
            if (SpawnIntervalRange.y < SpawnIntervalRange.x) SpawnIntervalRange.y = SpawnIntervalRange.x + 0.01f;
            if (SpawnIntervalScale < 0.01f) SpawnIntervalScale = 0.01f;
            if (ScaleRange.x <= 0f) ScaleRange.x = 0.01f;
            if (ScaleRange.y < ScaleRange.x) ScaleRange.y = ScaleRange.x;
            if (SpeedRange.x < 0f) SpeedRange.x = 0f;
            if (SpeedRange.y < SpeedRange.x) SpeedRange.y = SpeedRange.x;
            if (AlphaRange.x < 0f) AlphaRange.x = 0f; if (AlphaRange.x > 1f) AlphaRange.x = 1f;
            if (AlphaRange.y < AlphaRange.x) AlphaRange.y = AlphaRange.x;

            // Thunder clamps
            if (ThunderSpawnIntervalRange.x < 0.05f) ThunderSpawnIntervalRange.x = 0.05f;
            if (ThunderSpawnIntervalRange.y < ThunderSpawnIntervalRange.x) ThunderSpawnIntervalRange.y = ThunderSpawnIntervalRange.x + 0.01f;
            if (ThunderSpawnIntervalScale < 0.01f) ThunderSpawnIntervalScale = 0.01f;
            if (ThunderSpeedXRange.y > ThunderSpeedXRange.x)
            {
                // expect negatives like [-3, -1.5]; ensure ordering x<=y
            }
            else
            {
                // swap if misconfigured
                var tmp = ThunderSpeedXRange.x; ThunderSpeedXRange.x = ThunderSpeedXRange.y; ThunderSpeedXRange.y = tmp;
            }
            if (ThunderRadiusRange.x < 0f) ThunderRadiusRange.x = 0f;
            if (ThunderRadiusRange.y < ThunderRadiusRange.x) ThunderRadiusRange.y = ThunderRadiusRange.x + 0.01f;
            if (ThunderKeepOutPaddingY < 0f) ThunderKeepOutPaddingY = 0f;
            if (ThunderScaleRange.x <= 0f) ThunderScaleRange.x = 0.01f;
            if (ThunderScaleRange.y < ThunderScaleRange.x) ThunderScaleRange.y = ThunderScaleRange.x;
            if (ThunderRadiusBoundsFactor < 0f) ThunderRadiusBoundsFactor = 0f;
        }

        // Public API: set max clouds at runtime; optionally trim extras
        public void SetMaxConcurrent(int max, bool trimExcess = true)
        {
            MaxConcurrent = Mathf.Max(0, max);
            if (trimExcess)
            {
                TrimToMax();
            }
        }

        public int GetAliveCount() => _alive;

        private void TrimToMax()
        {
            // If there are more active clouds than MaxConcurrent, despawn extras
            int toKeep = Mathf.Max(0, MaxConcurrent);
            var movers = GetComponentsInChildren<CloudMover>(includeInactive: false);
            int count = movers != null ? movers.Length : 0;
            if (count <= toKeep) return;
            int toTrim = count - toKeep;
            for (int i = 0; i < movers.Length && toTrim > 0; i++)
            {
                var m = movers[i];
                if (m == null) continue;
                PoolUtility.Despawn(m.gameObject);
                toTrim--;
            }
            // _alive will be corrected by OnDisable hooks and by periodic sync
        }

        private void RecountAliveFromHierarchy()
        {
            var movers = GetComponentsInChildren<CloudMover>(includeInactive: false);
            int count = (movers != null) ? movers.Length : 0;
            if (count != _alive)
            {
                if (DebugLogs) Debug.Log($"[CloudSpawner] Alive mismatch fixed: {_alive} -> {count}", this);
                _alive = count;
            }
        }

        private void RecountThunderAliveFromHierarchy()
        {
            var movers = GetComponentsInChildren<SkyDuet.Obstacles.ThunderCloudMover>(includeInactive: false);
            int count = (movers != null) ? movers.Length : 0;
            if (count != _thunderAlive)
            {
                if (DebugLogs) Debug.Log($"[CloudSpawner] THUNDER Alive mismatch fixed: {_thunderAlive} -> {count}", this);
                _thunderAlive = count;
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (Cam == null) return;
            float z = Mathf.Abs(transform.position.z - Cam.transform.position.z);
            float left = Cam.ViewportToWorldPoint(new Vector3(0f, 0.5f, z)).x;
            float right = Cam.ViewportToWorldPoint(new Vector3(1f, 0.5f, z)).x;

            // Normal cloud Y-range bands (excluding thunder band and BOTTOM padding if enabled)
            float nMin = Mathf.Min(YRange.x, YRange.y);
            float nMax = Mathf.Max(YRange.x, YRange.y);

            if (EnableThunderBand)
            {
                float tMin = Mathf.Min(ThunderBandMinY, ThunderBandMaxY);
                float tMax = Mathf.Max(ThunderBandMinY, ThunderBandMaxY);
                float pad = Mathf.Max(ThunderKeepOutPaddingY, DriftAmpRange.y * 1.1f);
                float exMin = tMin - pad; // тільки нижній буфер
                // Lower normal band
                if (nMin < exMin)
                {
                    float a = nMin;
                    float b = Mathf.Min(nMax, exMin);
                    if (b > a)
                    {
                        Gizmos.color = new Color(1f, 1f, 1f, 0.18f);
                        Gizmos.DrawCube(new Vector3((left + right) * 0.5f, (a + b) * 0.5f, 0f), new Vector3(Mathf.Abs(right - left), Mathf.Abs(b - a), 0.1f));
                    }
                }
                // Upper normal band
                if (nMax > tMax)
                {
                    float a = Mathf.Max(nMin, tMax);
                    float b = nMax;
                    if (b > a)
                    {
                        Gizmos.color = new Color(1f, 1f, 1f, 0.18f);
                        Gizmos.DrawCube(new Vector3((left + right) * 0.5f, (a + b) * 0.5f, 0f), new Vector3(Mathf.Abs(right - left), Mathf.Abs(b - a), 0.1f));
                    }
                }

                // Thunder band
                Gizmos.color = new Color(0.5f, 0.7f, 1f, 0.28f);
                float tA = Mathf.Min(ThunderBandMinY, ThunderBandMaxY);
                float tB = Mathf.Max(ThunderBandMinY, ThunderBandMaxY);
                Gizmos.DrawCube(new Vector3((left + right) * 0.5f, (tA + tB) * 0.5f, 0f), new Vector3(Mathf.Abs(right - left), Mathf.Abs(tB - tA), 0.1f));
                // Keep-out padding visualization (BOTTOM only)
                Gizmos.color = new Color(0.5f, 0.7f, 1f, 0.12f);
                Gizmos.DrawCube(new Vector3((left + right) * 0.5f, (exMin + tA) * 0.5f, 0f), new Vector3(Mathf.Abs(right - left), Mathf.Abs(tA - exMin), 0.05f));
            }
            else
            {
                // Single normal band
                Gizmos.color = new Color(1f, 1f, 1f, 0.18f);
                Gizmos.DrawCube(new Vector3((left + right) * 0.5f, (nMin + nMax) * 0.5f, 0f), new Vector3(Mathf.Abs(right - left), Mathf.Abs(nMax - nMin), 0.1f));
            }
        }

        // --- Context helpers via reflection (optional dependency) ---
        private float ContextLeftEdgeX()
        {
            return InvokeContextFloat("LeftEdgeX", GetLeftEdgeX());
        }

        private float ContextRightEdgeX()
        {
            return InvokeContextFloat("RightEdgeX", GetRightEdgeX());
        }

        private float ContextSampleY()
        {
            return InvokeContextFloat("SampleY", UnityEngine.Random.Range(YRange.x, YRange.y));
        }

        private UnityEngine.Camera ContextCameraOrNull()
        {
            if (Context == null) return null;
            var t = Context.GetType();
            var prop = t.GetProperty("Camera");
            if (prop != null && typeof(UnityEngine.Camera).IsAssignableFrom(prop.PropertyType))
            {
                try { return prop.GetValue(Context) as UnityEngine.Camera; } catch { return null; }
            }
            return null;
        }

        private float InvokeContextFloat(string methodName, float fallback)
        {
            if (Context == null) return fallback;
            var t = Context.GetType();
            var mi = t.GetMethod(methodName, Type.EmptyTypes);
            if (mi != null && mi.ReturnType == typeof(float))
            {
                try { return (float)mi.Invoke(Context, null); } catch { return fallback; }
            }
            return fallback;
        }

        // Clouds are not gated by game start; keep reflection-free codebase
    }

    // Helper to detect despawn and notify spawner (works with Lean Pool and fallback)
    public class PooledLifeHook : MonoBehaviour
    {
        public System.Action OnDespawned;
        public UnityEngine.Camera Cam;

        private void OnDisable()
        {
            // LeanPool will disable objects on despawn; fallback Destroy also triggers Disable before destroy end-frame
            OnDespawned?.Invoke();
        }
    }
}
