using UnityEngine;
using Beebyte.Obfuscator;
using UnityEngine.Scripting;
using SkyDuet.VFX;

namespace SkyDuet.Enemies
{
    // Emits smoke puffs for bots. Designed to be independent of the player's PlaneController state.
    [DoNotObfuscate]
    [Preserve]
    public class BotSmokeTrail : MonoBehaviour
    {
        [Header("Sprites/Prefabs")]
        public Sprite[] SmokeSprites;
        public GameObject PuffPrefabOk;
        public bool UseRandomSpriteOnPrefabOk = false;
        public bool OverrideSortingOnPrefabOk = false;
        public bool UsePrefabForNormal = false;
        public Sprite NormalSmokeSprite;

        [Header("Emission")]
        public Vector3 SpawnOffsetLocal = new Vector3(-0.6f, 0f, 0f);
        public float PuffsPerSecondOk = 1.6f;
        [Tooltip("Emit regardless of speed/motion")] public bool AlwaysEmitNormal = true;
        [Tooltip("If enabled, emit only when moving faster than threshold (uses transform delta if no RB2D)")] public bool EmitWhenMoving = false;
        public float MoveSpeedThreshold = 0.05f;

        [Header("Physics (optional)")]
        public bool UsePhysicsForPuffs = false;
        public float PhysicsGravityScale = 0.2f;
        public float PhysicsLinearDrag = 0.1f;
        public float PhysicsAngularDrag = 0.05f;
        [Range(0f, 1f)] public float InheritVelocityFactor = 0.35f;

        [Header("Puff Look & Life")]
        [Min(0.05f)] public float PuffLifetime = 1.0f;
        public Vector2 StartScaleRangeNormal = new Vector2(0.28f, 0.5f);
        public float EndScaleMultiplierNormal = 1.8f;
        [Header("Scale Multiplier (Manual)")]
        [Tooltip("Додатковий випадковий множник розміру пиха (мін..макс)")]
        public Vector2 ScaleMultiplierRange = new Vector2(1f, 1f); // ignored when Profile is set
        [Header("Dynamic climb scaling")]
        [Tooltip("Динамічна зміна масштабу в залежності від вертикальної швидкості бота: при наборі висоти збільшуємо, при рівному/спаді зменшуємо")]
        public bool DynamicClimbScaling = true;
        [Tooltip("Множник, коли бот не піднімається (рівний/спадає)")]
        public float NotClimbingScaleMultiplier = 0.9f;
        [Tooltip("Множник, коли бот інтенсивно піднімається")]
        public float ClimbingScaleMultiplier = 1.1f;
        [Tooltip("Вертикальна швидкість (Y) для досягнення максимального 'climb' множника")]
        public float ClimbVelocityForMax = 2.0f;
        [Range(0f, 1f)] public float StartAlphaNormal = 0.8f;
        [Range(0f, 1f)] public float EndAlphaNormal = 0.0f;
        public Vector2 InitialVelocity = new Vector2(-0.45f, 0.55f);
        public float VelocityJitter = 0.35f;
        public float RandomStartRotation = 20f;
        public Vector2 RotationSpeedRange = new Vector2(-40f, 40f);
        public string SortingLayerName = "Default";
        public int SortingOrder = 10;
        [Tooltip("Робити пухи дочірніми боту (навіть із фізикою)")]
        public bool ParentToBot = true;
        [Header("Direction Handling")]
        [Tooltip("Напрямок диму задається лише за SpriteRenderer.flipX: flipX=false → рух ліворуч; flipX=true → рух праворуч")]
        public bool UseFacingForBackDirection = true; // для сумісності, фактично завжди за flipX

        [Header("Heat tinting (optional)")]
        [Tooltip("Darken smoke as engine heat rises (uses global OverheatService if present)")]
        public bool TintByHeat = false; // ignored when Profile is set
        [Range(0f, 0.9f)] public float MaxDarken = 0.4f; // ignored when Profile is set

        // Direction enum більше не потрібен — використовуємо просту логіку по швидкості

        private Rigidbody2D _rb;
        private float _emitAccum;
        private Vector3 _lastPos;
        private float _lastVx;
        private float _lastVy;
        private SpriteRenderer _bodyRenderer;
        private BotMover _mover;
        private Transform _parentTransform; // for parenting/rotation compensation
        private Vector3 _lastParentPos;
        private float _lastParentAngleDeg;
        private Vector2 _parentLinearVel;
        private float _parentAngularVelDeg;
        private SkyDuet.Core.Game.OverheatService _overheat;
        [Header("Debug")]
        public bool DebugDrawGizmos = false;
        [Tooltip("Логувати рішення про батьківство в консоль (тимчасово)")]
        public bool DebugLogParenting = false;

        private void Awake()
        {
            // Брати Rigidbody2D з батьківського вузла (часто він на корені бота)
            _rb = GetComponentInParent<Rigidbody2D>();
            // Перевага SR на цьому ж об'єкті (щоб точно збігався фліп), далі вже діти/батьки як фолбек
            _bodyRenderer = GetComponent<SpriteRenderer>();
            if (_bodyRenderer == null) _bodyRenderer = GetComponentInChildren<SpriteRenderer>();
            if (_bodyRenderer == null) _bodyRenderer = GetComponentInParent<SpriteRenderer>();
            _lastPos = transform.position;
            // Parent transform for compensation (BotMover root якщо є)
            var mover = GetComponentInParent<BotMover>();
            _mover = mover;
            _parentTransform = mover != null ? mover.transform : transform;
            _lastParentPos = _parentTransform.position;
            _lastParentAngleDeg = _parentTransform.eulerAngles.z;
            // Optional: resolve OverheatService to tint by heat if desired
            try
            {
                var sceneCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                if (sceneCtx != null) _overheat = sceneCtx.Container.Resolve<SkyDuet.Core.Game.OverheatService>();
            }
            catch { }
            if (_overheat == null)
            {
                try
                {
                    var projectCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.ProjectContext>();
                    if (projectCtx != null) _overheat = projectCtx.Container.Resolve<SkyDuet.Core.Game.OverheatService>();
                }
                catch { }
            }

            // Apply shared profile, if any
            // Removed profile usage
        }

        private void Update()
        {
            // Оцінка руху: завжди рахуємо delta-позицію як резерв
            Vector3 p = transform.position;
            Vector3 dp = p - _lastPos;
            float dt = Mathf.Max(1e-6f, Time.deltaTime);
            float speedFromDelta = dp.magnitude / dt;
            float vxFromDelta = dp.x / dt;
            float vyFromDelta = dp.y / dt;
            _lastPos = p;

            // Оновити лінійну та кутову швидкість батька для компенсації
            if (_parentTransform != null)
            {
                var pp = _parentTransform.position; var dpParent = pp - _lastParentPos;
                _parentLinearVel = new Vector2(dpParent.x / dt, dpParent.y / dt);
                _lastParentPos = pp;
                float ang = _parentTransform.eulerAngles.z;
                float dAng = Mathf.DeltaAngle(_lastParentAngleDeg, ang);
                _parentAngularVelDeg = dAng / dt; // deg/s
                _lastParentAngleDeg = ang;
            }

            // Якщо бот збитий/впав — не емітуємо звичайні димки (вогняні/падіння обробляє BotFireTrail)
            if (_mover != null && _mover.IsDisabled)
            {
                return;
            }

            float speed = speedFromDelta;
            if (_rb != null)
            {
                var v = _rb.linearVelocity;
                // Якщо Rigidbody2D дає корисну швидкість — використовуємо її, інакше fallback на delta
                speed = (v.sqrMagnitude > 1e-6f) ? v.magnitude : speedFromDelta;
                _lastVx = (Mathf.Abs(v.x) > 1e-6f) ? v.x : vxFromDelta;
                _lastVy = (Mathf.Abs(v.y) > 1e-6f) ? v.y : vyFromDelta;
            }
            else
            {
                _lastVx = vxFromDelta;
                _lastVy = vyFromDelta;
            }
            bool moving = EmitWhenMoving && speed > Mathf.Max(0f, MoveSpeedThreshold);

            float rate = 0f;
            if (AlwaysEmitNormal || moving)
            {
                rate = Mathf.Max(0f, PuffsPerSecondOk);
            }
            if (rate <= 0f) return;

            _emitAccum += Time.deltaTime * rate;
            while (_emitAccum >= 1f)
            {
                _emitAccum -= 1f;
                SpawnPuff();
            }
        }


        private void SpawnPuff()
        {
            // Дзеркалення за спрайтом/scale: flipX має пріоритет; якщо SR немає — дивимось на знак lossyScale.x
            bool flipped = (_bodyRenderer != null) ? _bodyRenderer.flipX : (transform.lossyScale.x < 0f);
            float facingSign = flipped ? -1f : 1f; // +1 = дивиться праворуч, -1 = ліворуч
            float backDirX = -facingSign; // рух диму протилежно "носу"
            var localOffset = SpawnOffsetLocal; localOffset.x = Mathf.Abs(SpawnOffsetLocal.x) * backDirX;
            Vector3 worldPos = transform.TransformPoint(localOffset);
            // Prefer the BotMover root as parent so puffs attach to the bot object itself
            Transform desiredParent = null;
            bool parentToEmitter = ParentToBot;
            if (parentToEmitter)
            {
                var mover = GetComponentInParent<BotMover>();
                desiredParent = mover != null ? mover.transform : transform;
            }
            var parent = desiredParent;

            GameObject go;
            SpriteRenderer sr = null;
            SkyDuet.Plane.SmokePuff puff = null;
            Transform finalParent = parentToEmitter ? parent : null;

            if (UsePrefabForNormal && PuffPrefabOk != null)
            {
                go = SkyDuet.Core.Parallax.PoolUtility.Spawn(PuffPrefabOk, worldPos, Quaternion.identity, finalParent);
                if (go.transform.parent != finalParent)
                {
                    go.transform.SetParent(finalParent, worldPositionStays: true);
                }
                if (DebugLogParenting)
                {
                    Debug.Log($"[BotSmokeTrail] Spawn(prefab) wantParent={(finalParent ? finalParent.name : "null")} actual={(go.transform.parent ? go.transform.parent.name : "null")} physics={UsePhysicsForPuffs}");
                }
                sr = go.GetComponentInChildren<SpriteRenderer>(true);
                puff = go.GetComponentInChildren<SkyDuet.Plane.SmokePuff>(true);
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
                if (puff == null) puff = go.AddComponent<SkyDuet.Plane.SmokePuff>();
            }
            else
            {
                Sprite sprite = NormalSmokeSprite;
                if (sprite == null && SmokeSprites != null && SmokeSprites.Length > 0)
                {
                    sprite = SmokeSprites[Random.Range(0, SmokeSprites.Length)];
                }
                if (sprite == null) return;

                go = new GameObject("BotSmokePuff");
                go.transform.SetPositionAndRotation(worldPos, Quaternion.identity);
                if (finalParent != null) go.transform.SetParent(finalParent, worldPositionStays: true);
                sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingLayerName = SortingLayerName;
                sr.sortingOrder = SortingOrder;
                puff = go.AddComponent<SkyDuet.Plane.SmokePuff>();
                if (DebugLogParenting)
                {
                    Debug.Log($"[BotSmokeTrail] Spawn(raw) wantParent={(finalParent ? finalParent.name : "null")} actual={(go.transform.parent ? go.transform.parent.name : "null")} physics={UsePhysicsForPuffs}");
                }
            }

            // Look & motion
            float s0 = Random.Range(Mathf.Min(StartScaleRangeNormal.x, StartScaleRangeNormal.y), Mathf.Max(StartScaleRangeNormal.x, StartScaleRangeNormal.y));
            // Apply manual scale multiplier
            float mulMin = Mathf.Min(ScaleMultiplierRange.x, ScaleMultiplierRange.y);
            float mulMax = Mathf.Max(ScaleMultiplierRange.x, ScaleMultiplierRange.y);
            float mul = Random.Range(mulMin, mulMax);
            s0 *= mul;
            // Dynamic climb scaling based on vertical velocity (Rigidbody2D if present, else transform delta)
            if (DynamicClimbScaling)
            {
                // Використовуємо останню відому вертикальну швидкість (RB2D або з delta-позиції)
                float vy = _lastVy;
                float t = Mathf.InverseLerp(0f, Mathf.Max(0.01f, ClimbVelocityForMax), vy);
                float mulClimb = Mathf.Lerp(NotClimbingScaleMultiplier, ClimbingScaleMultiplier, t);
                s0 *= mulClimb;
            }
            float s1 = s0 * Mathf.Max(1f, EndScaleMultiplierNormal);
            float rot0 = Random.Range(-RandomStartRotation, RandomStartRotation);
            float rotSpeed = Random.Range(RotationSpeedRange.x, RotationSpeedRange.y);
            // Швидкість пуху: фіксуємо знак X відповідно до flipX
            Vector2 vel = InitialVelocity + Random.insideUnitCircle * VelocityJitter;
            vel.x = Mathf.Abs(vel.x) * backDirX;
            var parentVel = (_rb != null) ? _rb.linearVelocity : _parentLinearVel;
            bool isParented = finalParent != null;
            // Коли не дочірній — можна додати частку швидкості бота для природності
            if (!isParented && _rb != null && InheritVelocityFactor > 0f)
            {
                vel += parentVel * InheritVelocityFactor;
            }
            // Коли дочірній — компенсуємо рух батька, щоб у світі дим ішов назад
            if (isParented)
            {
                // Лінійна + обертальна складові батька
                Vector2 vLin = parentVel;
                float omegaRad = _parentAngularVelDeg * Mathf.Deg2Rad; // рад/с
                Vector2 r = (Vector2)(worldPos - (_parentTransform != null ? _parentTransform.position : transform.position));
                Vector2 vAng = new Vector2(-omegaRad * r.y, omegaRad * r.x);
                vel -= (vLin + vAng);
            }
            vel.x = Mathf.Abs(vel.x) * backDirX;

            if (UsePhysicsForPuffs)
            {
                var puffRb = go.AddComponent<Rigidbody2D>();
                puffRb.bodyType = RigidbodyType2D.Dynamic;
                puffRb.gravityScale = PhysicsGravityScale;
                puffRb.linearDamping = PhysicsLinearDrag;
                puffRb.angularDamping = PhysicsAngularDrag;
                puffRb.interpolation = RigidbodyInterpolation2D.Interpolate;
                puffRb.collisionDetectionMode = CollisionDetectionMode2D.Discrete;
                puffRb.linearVelocity = vel;
                puffRb.angularVelocity = rotSpeed;
                // Навіть із фізикою — лишаємо в ієрархії під ботом
                if (finalParent != null && go.transform.parent != finalParent)
                {
                    go.transform.SetParent(finalParent, true);
                }
            }

            // Якщо очікували батьківство але пул/скрипт відчепив — пробуємо дочепити в кінці кадру
            if (finalParent != null && go.transform.parent != finalParent)
            {
                StartCoroutine(EnsureParentNextFrame(go.transform, finalParent));
            }

            // Optional heat-based tinting pre-config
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
                startAlpha: Mathf.Clamp01(StartAlphaNormal),
                endAlpha: Mathf.Clamp01(EndAlphaNormal),
                velocity: vel,
                startRotationZ: rot0,
                rotationSpeedZ: rotSpeed,
                usePhysics: UsePhysicsForPuffs
            );
        }

        private void OnDrawGizmosSelected()
        {
            if (!DebugDrawGizmos) return;
            bool flipped = (_bodyRenderer != null && _bodyRenderer.flipX);
            float facingSign = flipped ? -1f : 1f;
            float backDirX = -facingSign;
            var localOffset = SpawnOffsetLocal; localOffset.x = Mathf.Abs(SpawnOffsetLocal.x) * backDirX;
            Vector3 worldPos = transform.TransformPoint(localOffset);
            Vector3 fwd = transform.right * facingSign;
            Gizmos.color = Color.green; Gizmos.DrawLine(transform.position, transform.position + fwd * 0.8f);
            Gizmos.color = Color.red; Gizmos.DrawLine(transform.position, transform.position - fwd * 0.8f);
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.9f); Gizmos.DrawSphere(worldPos, 0.05f);
        }

        private System.Collections.IEnumerator EnsureParentNextFrame(Transform child, Transform target)
        {
            yield return null; // wait 1 frame
            if (child != null && target != null && child.parent != target)
            {
                child.SetParent(target, true);
                if (DebugLogParenting)
                {
                    Debug.Log($"[BotSmokeTrail] Late re-parent applied => {child.name} -> {target.name}");
                }
            }
        }
    }
}
