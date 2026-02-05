using UnityEngine;
// Profile system removed: direct per-component configuration now.
using Zenject;

namespace SkyDuet.Plane
{
    // Emits NORMAL flight smoke puffs behind the plane (hit/falling handled by PlaneFireTrail)
    public class PlaneSmokeTrail : MonoBehaviour
    {
        // Profile removed — all fields below are authoritative per-instance.
        [Header("Sprites")]
        [Tooltip("Набір спрайтів диму. Випадково вибирається при кожному спавні.")]
        public Sprite[] SmokeSprites;

        [Header("Prefabs (optional)")]
        [Tooltip("Префаб для пухів у НОРМАЛЬНОМУ стані. Якщо заданий — використовуватиметься замість створення GO на льоту.")]
        public GameObject PuffPrefabOk;
        [Tooltip("Якщо true — замінимо спрайт у префабі випадковим зі SmokeSprites")] public bool UseRandomSpriteOnPrefabOk = false;
        [Tooltip("Якщо true — примусово виставимо шар/порядок сортування навіть на префабі")]
        public bool OverrideSortingOnPrefabOk = false;
        [Tooltip("Використовувати префаб у нормальному стані (інакше — спавнити простий спрайт)")] public bool UsePrefabForNormal = false;

        [Header("Normal state sprite")]
        [Tooltip("Окремий спрайт для нормального пихтіння (коли літак не підбитий). Якщо не заданий — використаємо випадковий зі SmokeSprites.")]
        public Sprite NormalSmokeSprite;

        [Header("Normal flight detection")]
        [Tooltip("Емісія у нормальному стані, коли літак летить швидше за поріг")] public bool EmitWhenFlying = true;
        [Tooltip("Поріг швидкості (модуль вектора) для вважання, що літак летить")] public float FlightSpeedThreshold = 0.2f;

        [Header("Physics (optional)")]
        [Tooltip("Використовувати Rigidbody2D для пухів, щоб на них діяла гравітація/фізика")]
        public bool UsePhysicsForPuffs = false;
        [Tooltip("Gravity Scale для пухів при фізичному режимі")] public float PhysicsGravityScale = 0.2f;
        [Tooltip("Linear Drag для пухів при фізичному режимі")] public float PhysicsLinearDrag = 0.1f;
        [Tooltip("Angular Drag для пухів при фізичному режимі")] public float PhysicsAngularDrag = 0.05f;
        [Tooltip("Скільки швидкості літака успадковувати (0..1) при старті пуху")][Range(0f, 1f)] public float InheritVelocityFactor = 0.35f;

        [Header("Emission")]
        [Tooltip("Локальний офсет точки спавну відносно літака (хвіст) для НОРМАЛЬНИХ пихів")] public Vector3 SpawnOffsetLocalNormal = new Vector3(-0.7f, 0f, 0f);
        [Tooltip("Пухів/сек у нормальному стані, якщо дозволено")] public float PuffsPerSecondOk = 2f;
        [Tooltip("Постійно пускати нормальні пухи, коли літак не підбитий (ігнорує швидкість)")] public bool AlwaysEmitNormal = true;
        [Tooltip("Емісія в нормальному стані одразу після старту (ігнорує поріг швидкості протягом grace-вікна)")] public bool EmitOkImmediatelyOnStart = true;
        [Tooltip("Тривалість grace-вікна після старту, сек")] public float EmitOkStartGraceSeconds = 0.8f;

        [Header("Puff Look & Life (Shared)")]
        [Min(0.05f)] public float PuffLifetime = 1.0f;
        [Tooltip("Початковий масштаб діапазон (НОРМАЛЬНИЙ стан)")] public Vector2 StartScaleRange = new Vector2(0.35f, 0.6f);
        [Tooltip("Множник до фінального масштабу відносно стартового (НОРМАЛЬНИЙ стан)")] public float EndScaleMultiplier = 2.2f;
        [Range(0f, 1f)] public float StartAlpha = 0.9f;
        [Range(0f, 1f)] public float EndAlpha = 0.0f;
        [Tooltip("Початкова швидкість у світових координатах")] public Vector2 InitialVelocity = new Vector2(-0.5f, 0.6f);
        [Tooltip("Випадковий джиттер швидкості (радіус)")] public float VelocityJitter = 0.4f;
        [Tooltip("Випадковий стартовий кут (deg)")] public float RandomStartRotation = 25f;
        [Tooltip("Швидкість обертання (deg/s) діапазон")] public Vector2 RotationSpeedRange = new Vector2(-45f, 45f);
        [Tooltip("Шар сортування")] public string SortingLayerName = "Default";
        [Tooltip("Порядок сортування")] public int SortingOrder = 10;
        [Tooltip("Не робити дочірнім літаку (рекомендовано), щоб дим залишався у світі")] public bool ParentToPlane = false;

        [Header("Scale multipliers")]
        [Tooltip("Додатковий випадковий множник до стартового масштабу (мін..макс)")]
        public Vector2 ScaleMultiplierRange = new Vector2(1f, 1f);
        [Tooltip("Динамічна зміна масштабу залежно від набору висоти (вертикальної швидкості): при наборі збільшуємо, при рівному/спаді зменшуємо")]
        public bool DynamicClimbScaling = true;
        [Tooltip("Множник, коли літак не піднімається (рівний/спадає)")]
        public float NotClimbingScaleMultiplier = 0.9f;
        [Tooltip("Множник, коли літак інтенсивно піднімається")] public float ClimbingScaleMultiplier = 1.15f;
        [Tooltip("Вертикальна швидкість (Y) для досягнення максимального 'climb' множника")] public float ClimbVelocityForMax = 2.0f;

        [Header("Heat tinting")]
        [Tooltip("Darken smoke as engine heats up (0..1 -> 0..MaxDarken)")] public bool TintByHeat = true;
        [Range(0f, 0.9f)] public float MaxDarken = 0.5f;

        [Header("Direction Handling")]
        [Tooltip("Напрямок диму за SpriteRenderer.flipX: flipX=false → ліворуч; flipX=true → праворуч. Якщо вимкнено, використовуємо напрямок за швидкістю X.")]
        public bool UseFlipForDirection = true;

        private PlaneController _plane;
        private Rigidbody2D _rb;
        private float _emitAccum;
        private float _sinceEnabled;
        private Vector3 _lastPos;
        private SkyDuet.Core.Game.OverheatService _overheat;
        private SpriteRenderer _sr;

        [Inject]
        public void Construct(PlaneController plane, SkyDuet.Core.Game.OverheatService overheat = null)
        {
            _plane = plane;
            _overheat = overheat;
        }

        private void Awake()
        {
            // Fallback resolve if DI didn't inject
            if (_plane == null || _overheat == null)
            {
                try
                {
                    var sceneCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                    if (_plane == null && sceneCtx != null) _plane = sceneCtx.Container.Resolve<PlaneController>();
                    if (_overheat == null && sceneCtx != null) _overheat = sceneCtx.Container.Resolve<SkyDuet.Core.Game.OverheatService>();
                }
                catch { /* ignore */ }
            }
            if (_overheat == null)
            {
                try
                {
                    var projectCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.ProjectContext>();
                    if (projectCtx != null) _overheat = projectCtx.Container.Resolve<SkyDuet.Core.Game.OverheatService>();
                }
                catch { /* ignore */ }
            }
            _rb = GetComponentInParent<Rigidbody2D>();

            // Find SpriteRenderer to read flipX if needed
            _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) _sr = GetComponentInChildren<SpriteRenderer>();
            if (_sr == null) _sr = GetComponentInParent<SpriteRenderer>();
            // (Profile system removed) — values are taken directly from serialized fields.
        }

        private void OnEnable()
        {
            _sinceEnabled = 0f;
            _lastPos = transform.position;
        }

        private void Update()
        {
            bool disabled = _plane != null && _plane.ControlsDisabled;
            _sinceEnabled += Time.deltaTime;
            // Detect normal flight by velocity if enabled (fallback to transform delta to be robust on first run)
            float speed = 0f;
            if (_rb != null)
            {
                speed = _rb.linearVelocity.magnitude;
            }
            else
            {
                var p = transform.position; speed = ((p - _lastPos).magnitude) / Mathf.Max(1e-6f, Time.deltaTime); _lastPos = p;
            }
            bool flying = EmitWhenFlying && speed > Mathf.Max(0f, FlightSpeedThreshold);
            bool startGrace = EmitOkImmediatelyOnStart && _sinceEnabled < Mathf.Max(0f, EmitOkStartGraceSeconds);

            float rate = 0f;
            if (!disabled)
            {
                bool allow = AlwaysEmitNormal || (EmitWhenFlying && flying) || startGrace;
                rate = allow ? Mathf.Max(0f, PuffsPerSecondOk) : 0f;
            }
            // When disabled (hit/falling), PlaneFireTrail handles visuals; no normal puffs
            // Якщо частота нульова — нічого не робимо. Перевірки ресурсів робимо в SpawnPuff() залежно від стану/режиму.
            if (rate <= 0f) return;

            _emitAccum += Time.deltaTime * rate;
            while (_emitAccum >= 1f)
            {
                _emitAccum -= 1f;
                SpawnPuff(disabled);
            }
        }

        // ApplyProfile removed (legacy profile system eliminated).

        private void SpawnPuff(bool disabled)
        {
            // Як у PlaneFireTrail: "назад" по X протилежно до поточної X-швидкості літака
            float vx = (_rb != null) ? _rb.linearVelocity.x : 0f;
            float backDirX = vx >= 0f ? -1f : 1f;
            var localOffset = SpawnOffsetLocalNormal; localOffset.x = Mathf.Abs(SpawnOffsetLocalNormal.x) * backDirX;
            Vector3 worldPos = transform.TransformPoint(localOffset);
            var parent = ParentToPlane ? transform : null;

            GameObject go;
            SpriteRenderer sr = null;
            SmokePuff puff = null;
            Rigidbody2D puffRb = null;

            // Якщо це нормальний стан і задано PuffPrefabOk — використовуємо його
            if (!disabled && UsePrefabForNormal && PuffPrefabOk != null)
            {
                go = SkyDuet.Core.Parallax.PoolUtility.Spawn(PuffPrefabOk, worldPos, Quaternion.identity, parent);
                // Ensure parenting in case pool ignored it
                if (ParentToPlane && parent != null && go.transform.parent != parent)
                {
                    go.transform.SetParent(parent, worldPositionStays: true);
                }
                // Знайдемо рендерер і компонент поведінки (якщо є)
                sr = go.GetComponentInChildren<SpriteRenderer>(true);
                puff = go.GetComponentInChildren<SmokePuff>(true);
                if (sr != null)
                {
                    if (OverrideSortingOnPrefabOk)
                    {
                        sr.sortingLayerName = SortingLayerName;
                        sr.sortingOrder = SortingOrder;
                    }
                    if (UseRandomSpriteOnPrefabOk && SmokeSprites != null && SmokeSprites.Length > 0)
                    {
                        var sp = SmokeSprites[Random.Range(0, SmokeSprites.Length)];
                        if (sp != null) sr.sprite = sp;
                    }
                }
                if (puff == null) puff = go.AddComponent<SmokePuff>();
            }
            else
            {
                if (disabled) return; // no normal puffs when disabled
                // Базовий шлях: створюємо GO і налаштовуємо спрайт
                Sprite sprite = null;
                if (!disabled && NormalSmokeSprite != null)
                {
                    sprite = NormalSmokeSprite;
                }
                else if (SmokeSprites != null && SmokeSprites.Length > 0)
                {
                    sprite = SmokeSprites[Random.Range(0, SmokeSprites.Length)];
                }
                if (sprite == null) return;

                go = new GameObject("SmokePuff");
                go.transform.SetPositionAndRotation(worldPos, Quaternion.identity);
                if (parent != null) go.transform.SetParent(parent, worldPositionStays: true);
                sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingLayerName = SortingLayerName;
                sr.sortingOrder = SortingOrder;
                puff = go.AddComponent<SmokePuff>();
            }

            // Обираємо діапазон скейлу для НОРМАЛЬНОГО стану
            Vector2 sRange = StartScaleRange;
            float endMul = EndScaleMultiplier;
            float s0 = Random.Range(Mathf.Min(sRange.x, sRange.y), Mathf.Max(sRange.x, sRange.y));
            // Base random scale multiplier
            float mulMin = Mathf.Min(ScaleMultiplierRange.x, ScaleMultiplierRange.y);
            float mulMax = Mathf.Max(ScaleMultiplierRange.x, ScaleMultiplierRange.y);
            if (mulMax < 0f) { mulMin = 0f; mulMax = 0f; }
            float mulRand = Random.Range(mulMin, mulMax);
            s0 *= mulRand;
            // Dynamic climb scaling based on vertical velocity
            if (DynamicClimbScaling)
            {
                float vy;
                if (_rb != null)
                {
                    vy = _rb.linearVelocity.y;
                }
                else
                {
                    var p = transform.position; vy = (p.y - _lastPos.y) / Mathf.Max(1e-6f, Time.deltaTime);
                }
                float t = Mathf.InverseLerp(0f, Mathf.Max(0.01f, ClimbVelocityForMax), vy);
                float mulClimb = Mathf.Lerp(NotClimbingScaleMultiplier, ClimbingScaleMultiplier, t);
                s0 *= mulClimb;
            }
            float s1 = s0 * Mathf.Max(1f, endMul);
            float rot0 = Random.Range(-RandomStartRotation, RandomStartRotation);
            float rotSpeed = Random.Range(RotationSpeedRange.x, RotationSpeedRange.y);
            // Як у PlaneFireTrail: швидкість у світових координатах із дзеркаленням по X
            // Початкова швидкість з фіксацією напряму по X
            Vector2 vel = InitialVelocity + Random.insideUnitCircle * VelocityJitter;
            vel.x = Mathf.Abs(vel.x) * backDirX;
            var parentVel = (_rb != null) ? _rb.linearVelocity : Vector2.zero;
            bool isParented = parent != null;
            if (isParented)
            {
                // Компенсуємо рух літака, якщо дим дочірній — щоб у світі він не їхав уперед
                vel -= parentVel;
            }
            else if (_rb != null && InheritVelocityFactor > 0f)
            {
                // Природне успадкування швидкості, коли не дочірній
                vel += parentVel * InheritVelocityFactor;
            }
            vel.x = Mathf.Abs(vel.x) * backDirX;

            // Альфа для НОРМАЛЬНОГО стану
            float alpha0 = StartAlpha;
            float alpha1 = EndAlpha;

            // Якщо увімкнено фізику — підвішуємо Rigidbody2D і налаштовуємо його
            if (UsePhysicsForPuffs)
            {
                puffRb = go.AddComponent<Rigidbody2D>();
                puffRb.bodyType = RigidbodyType2D.Dynamic;
                puffRb.gravityScale = PhysicsGravityScale;
                puffRb.linearDamping = PhysicsLinearDrag;
                puffRb.angularDamping = PhysicsAngularDrag;
                puffRb.interpolation = RigidbodyInterpolation2D.Interpolate;
                puffRb.collisionDetectionMode = CollisionDetectionMode2D.Discrete;
                puffRb.linearVelocity = vel;
                // Керуємо обертанням через фізику
                puffRb.angularVelocity = rotSpeed;
            }

            // Optional heat-based tinting
            if (sr != null && TintByHeat && _overheat != null)
            {
                float h = Mathf.Clamp01(_overheat.Heat01);
                float dark = MaxDarken * h;
                var c = sr.color; c.r *= (1f - dark); c.g *= (1f - dark); c.b *= (1f - dark); sr.color = c;
            }

            puff.Configure(
                lifetime: Mathf.Max(0.05f, PuffLifetime),
                startScale: s0,
                endScale: s1,
                startAlpha: Mathf.Clamp01(alpha0),
                endAlpha: Mathf.Clamp01(alpha1),
                velocity: vel,
                startRotationZ: rot0,
                rotationSpeedZ: rotSpeed,
                usePhysics: UsePhysicsForPuffs
            );
        }
    }

    // Handles fading, moving and despawning a single smoke puff
    public class SmokePuff : MonoBehaviour
    {
        private float _life;
        private float _t;
        private float _s0, _s1;
        private float _a0, _a1;
        private Vector2 _vel;
        private float _rot0, _rotSpeed;
        private SpriteRenderer _sr;
        private bool _usePhysics;
        private Rigidbody2D _rb2d;

        public void Configure(float lifetime, float startScale, float endScale, float startAlpha, float endAlpha, Vector2 velocity, float startRotationZ, float rotationSpeedZ, bool usePhysics)
        {
            _life = lifetime;
            _t = 0f;
            _s0 = startScale; _s1 = endScale;
            _a0 = startAlpha; _a1 = endAlpha;
            _vel = velocity;
            _rot0 = startRotationZ; _rotSpeed = rotationSpeedZ;
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            transform.localScale = Vector3.one * _s0;
            transform.rotation = Quaternion.Euler(0f, 0f, _rot0);
            _usePhysics = usePhysics;
            if (_usePhysics)
            {
                _rb2d = GetComponent<Rigidbody2D>();
            }
            ApplyAlpha(_a0);
            enabled = true;
        }

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            _t += Time.deltaTime;
            float k = Mathf.Clamp01(_t / Mathf.Max(0.01f, _life));
            // Move (лише якщо не фізика)
            if (!_usePhysics)
            {
                transform.position += (Vector3)(_vel * Time.deltaTime);
            }
            // Scale
            float s = Mathf.Lerp(_s0, _s1, k);
            transform.localScale = Vector3.one * s;
            // Rotate (для фізики кутом керуємо через angularVelocity, тут лише не фізика)
            if (!_usePhysics)
            {
                transform.rotation = Quaternion.Euler(0f, 0f, _rot0 + _rotSpeed * _t);
            }
            // Fade
            float a = Mathf.Lerp(_a0, _a1, k);
            ApplyAlpha(a);
            // End
            if (k >= 1f)
            {
                SkyDuet.Core.Parallax.PoolUtility.Despawn(gameObject);
            }
        }

        private void ApplyAlpha(float a)
        {
            if (_sr == null) return;
            var c = _sr.color; c.a = a; _sr.color = c;
        }
    }
}
