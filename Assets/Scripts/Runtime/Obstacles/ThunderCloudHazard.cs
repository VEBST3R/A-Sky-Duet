using UnityEngine;
using Zenject;
using Beebyte.Obfuscator;

namespace SkyDuet.Obstacles
{
    // Радіус ураження грозової хмари: при вході/перебуванні є ймовірність удару блискавки -> Game Over
    [RequireComponent(typeof(Collider2D))]
    [DoNotObfuscate]
    public class ThunderCloudHazard : MonoBehaviour
    {
        [Header("Player")]
        public string PlayerTag = "Player";
        public bool IgnoreNonPlayer = true;
        [Tooltip("Не реагувати на літак, якщо він уже падає (керування відключено)")] public bool IgnoreFallingPlayer = true;

        [Header("Radius")]
        [Min(0f)] public float Radius = 2.0f;
        [Tooltip("Оновлює розмір CircleCollider2D під радіус")] public bool AutoSizeCollider = true;

        [Header("Lightning Chance")]
        [Range(0f, 1f)] public float OnEnterHitChance = 0.7f; // висока ймовірність при вході
        [Range(0f, 1f)] public float PerSecondHitChance = 0.25f; // шанс за секунду під час перебування всередині
        [Min(0f)] public float CooldownBetweenStrikes = 1.5f; // щоб не спамило

        [Header("VFX/SFX")]
        [Tooltip("Опціонально: префаб блискавки (спрайт/ефект), що спавниться при влучанні")] public GameObject LightningPrefab;
        [Tooltip("Зсув місця спавну блискавки відносно центру хмари")] public Vector3 LightningSpawnOffset = Vector3.zero;
        [Tooltip("Як трактувати LightningSpawnOffset: World — додається до світових координат; Local — у локальних координатах хмари (враховує поворот/масштаб)")] public OffsetSpace LightningOffsetSpace = OffsetSpace.Local;
        [Tooltip("Чи робити блискавку дочірньою до хмари. Якщо false — не буде наслідувати масштаб/поворот хмари")] public bool ParentLightningToCloud = true;

        [Header("Camera Shake")]
        [Tooltip("Тривалість одноразового шейку камери при першому влучанні блискавки")] public float FirstHitShakeDuration = 0.12f;
        [Tooltip("Сила одноразового шейку камери при першому влучанні блискавки")] public float FirstHitShakeAmplitude = 0.35f;

        [Header("Haptics")] public bool HapticOnStrike = true;
        [Tooltip("Android vibration length (ms) при ударі блискавки")] public int AndroidStrikeMs = 32;
        [Tooltip("Android vibration amplitude 1..255 при ударі блискавки")] public int AndroidStrikeAmplitude = 224;

        public enum OffsetSpace { World, Local }

        private SkyDuet.Core.Game.GameOverService _gameOver;
        private SkyDuet.Plane.PlaneController _plane;
        // Camera flash overlay is handled locally to avoid cross-assembly deps
        private float _cooldown;

        [Inject]
        public void Construct(SkyDuet.Core.Game.GameOverService gameOver)
        {
            _gameOver = gameOver;
        }

        private void Awake()
        {
            // Піднімаємо GameOverService/PlaneController, якщо DI не спрацював
            if (_gameOver == null)
            {
                try
                {
                    var sceneCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                    if (sceneCtx != null) _gameOver = sceneCtx.Container.Resolve<SkyDuet.Core.Game.GameOverService>();
                    else
                    {
                        var projectCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.ProjectContext>();
                        if (projectCtx != null) _gameOver = projectCtx.Container.Resolve<SkyDuet.Core.Game.GameOverService>();
                    }
                }
                catch { /* ignore */ }
            }

            if (_plane == null)
            {
                try
                {
                    var sceneCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                    if (sceneCtx != null) _plane = sceneCtx.Container.Resolve<SkyDuet.Plane.PlaneController>();
                    else
                    {
                        var projectCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.ProjectContext>();
                        if (projectCtx != null) _plane = projectCtx.Container.Resolve<SkyDuet.Plane.PlaneController>();
                    }
                }
                catch { /* ignore */ }
            }

            // Flash overlay created on demand in FlashCamera()

            var circle = GetComponent<CircleCollider2D>();
            if (circle == null) circle = gameObject.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            if (AutoSizeCollider) circle.radius = Radius;
        }

        private void Update()
        {
            if (_cooldown > 0f) _cooldown -= Time.deltaTime;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsTarget(other)) return;
            TryStrike(OnEnterHitChance);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!IsTarget(other)) return;
            if (_cooldown > 0f) return;
            // Пер-секундний шанс: масштабуємо на deltaTime для кадру
            float frameChance = 1f - Mathf.Pow(1f - Mathf.Clamp01(PerSecondHitChance), Time.deltaTime);
            TryStrike(frameChance);
        }

        private bool IsTarget(Collider2D other)
        {
            if (other == null) return false;
            if (!IgnoreNonPlayer)
            {
                // Якщо реагуємо на всіх, але гравець вже падає — опціонально ігноруємо його
                if (IgnoreFallingPlayer && _plane != null && (_plane.PermanentlyDisabled || _plane.ControlsDisabled) && other.CompareTag(PlayerTag))
                    return false;
                return true;
            }

            // Реагуємо лише на гравця: якщо літак уже падає — не цілитись
            if (!other.CompareTag(PlayerTag)) return false;
            if (IgnoreFallingPlayer && _plane != null && (_plane.PermanentlyDisabled || _plane.ControlsDisabled)) return false;
            return true;
        }

        [Header("Flash Settings")]
        [Tooltip("Тривалість екранного спалаху при ударі блискавки")] public float FlashDuration = 0.18f;
        [Tooltip("Максимальна прозорість (яскравість) спалаху")][Range(0f, 1f)] public float FlashMaxAlpha = 0.95f;

        private void TryStrike(float chance)
        {
            // Додатковий запобіжник: якщо літак уже падає — взагалі не бити блискавкою
            if (IgnoreFallingPlayer && _plane != null && (_plane.PermanentlyDisabled || _plane.ControlsDisabled))
                return;
            if (Random.value <= Mathf.Clamp01(chance))
            {
                _cooldown = CooldownBetweenStrikes;
                // New rule: disable player controls and let the plane fall. GameOver is triggered by bounds.
                // We'll shake the camera only on the first successful hit (before the plane gets disabled).
                bool allowShake = _plane != null && !_plane.ControlsDisabled;
                _plane?.DisableControlsAndLetFall();
                // Тут можна підключити VFX/SFX блискавки
                if (LightningPrefab != null)
                {
                    Vector3 pos = LightningOffsetSpace == OffsetSpace.Local
                        ? transform.TransformPoint(LightningSpawnOffset)
                        : transform.position + LightningSpawnOffset;

                    var parent = ParentLightningToCloud ? transform : null;
                    var vfx = SkyDuet.Core.Parallax.PoolUtility.Spawn(LightningPrefab, pos, Quaternion.identity, parent);
                    if (vfx != null)
                    {
                        // Авто-деспавн через короткий час, якщо в префабі немає власного життєвого циклу
                        var auto = vfx.GetComponent<AutoDespawn>();
                        if (auto == null) auto = vfx.AddComponent<AutoDespawn>();
                        auto.LifeTime = 0.8f;
                    }
                }

                // Camera flash always (сильніший за замовчуванням); camera shake лише при першому хіті
                FlashCamera(Mathf.Max(0.01f, FlashDuration), Color.white, Mathf.Clamp01(FlashMaxAlpha));
                if (allowShake) TinyCameraShake(Mathf.Max(0.01f, FirstHitShakeDuration), Mathf.Max(0f, FirstHitShakeAmplitude));
                if (HapticOnStrike) DoHapticStrike();
            }
        }

        private static GameObject _flashRoot;
        private static UnityEngine.UI.Image _flashImage;
        private static UnityEngine.Camera _mainCam;

        private void FlashCamera(float duration, Color color, float maxAlpha)
        {
            EnsureFlashOverlay();
            if (_flashImage == null) return;
            var fader = _flashRoot.GetComponent<SimpleOverlayFader>();
            if (fader == null) fader = _flashRoot.AddComponent<SimpleOverlayFader>();
            fader.Trigger(duration, color, maxAlpha);
        }

        private void DoHapticStrike()
        {
#if UNITY_IOS
        // Відчутний удар — rigid/medium
        try { SkyDuet.Core.Game.IOSHaptics.ImpactRigid(); } catch { try { Handheld.Vibrate(); } catch { } }
#elif UNITY_ANDROID
            try { SkyDuet.Core.Game.AndroidHaptics.Vibrate(Mathf.Max(5, AndroidStrikeMs), Mathf.Clamp(AndroidStrikeAmplitude, 1, 255)); } catch { try { Handheld.Vibrate(); } catch { } }
#else
        try { Handheld.Vibrate(); } catch { }
#endif
        }

        private void EnsureFlashOverlay()
        {
            if (_flashRoot != null && _flashImage != null) return;
            _flashRoot = GameObject.Find("[ScreenFlashOverlay]");
            if (_flashRoot == null)
            {
                _flashRoot = new GameObject("[ScreenFlashOverlay]");
                DontDestroyOnLoad(_flashRoot);
            }
            var canvas = _flashRoot.GetComponent<Canvas>();
            if (canvas == null) canvas = _flashRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32760;
            canvas.pixelPerfect = true;
            var rc = _flashRoot.GetComponent<UnityEngine.UI.GraphicRaycaster>();
            if (rc == null) rc = _flashRoot.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            rc.ignoreReversedGraphics = true;

            // Child image
            var imgGo = (UnityEngine.UI.Image)_flashRoot.GetComponentInChildren(typeof(UnityEngine.UI.Image));
            if (imgGo == null)
            {
                var go = new GameObject("FlashOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
                go.transform.SetParent(_flashRoot.transform, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                _flashImage = go.GetComponent<UnityEngine.UI.Image>();
                _flashImage.raycastTarget = false;
                _flashImage.color = Color.clear;
            }
            else
            {
                _flashImage = imgGo;
            }
        }

        private class SimpleOverlayFader : MonoBehaviour
        {
            private UnityEngine.UI.Image _img;
            private float _t;
            private float _dur;
            private Color _base;
            private float _maxA;
            public void Trigger(float duration, Color color, float maxAlpha)
            {
                if (_img == null) _img = GetComponentInChildren<UnityEngine.UI.Image>(includeInactive: true);
                _dur = Mathf.Max(0.01f, duration);
                _base = new Color(color.r, color.g, color.b, 1f);
                _maxA = Mathf.Clamp01(maxAlpha);
                _t = 0f;
                SetAlpha(_maxA);
                enabled = true;
            }
            private void Update()
            {
                if (_img == null) { enabled = false; return; }
                _t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(_t / _dur);
                float a = Mathf.Lerp(_maxA, 0f, k);
                SetAlpha(a);
                if (k >= 1f) enabled = false;
            }
            private void SetAlpha(float a)
            {
                var c = _base; c.a = a; _img.color = c;
            }
        }

        private void TinyCameraShake(float duration, float amplitude)
        {
            if (_mainCam == null) _mainCam = UnityEngine.Camera.main;
            if (_mainCam == null) return;
            var shaker = _mainCam.GetComponent<MiniCamShaker>();
            if (shaker == null) shaker = _mainCam.gameObject.AddComponent<MiniCamShaker>();
            shaker.Shake(duration, amplitude);
        }

        private class MiniCamShaker : MonoBehaviour
        {
            private float _t;
            private float _dur;
            private float _amp;
            private Vector3 _origin;
            private void OnEnable()
            {
                _origin = transform.localPosition;
            }
            public void Shake(float duration, float amplitude)
            {
                if (_t <= 0f) _origin = transform.localPosition;
                _dur = Mathf.Max(0.01f, duration);
                _amp = Mathf.Max(0f, amplitude);
                _t = _dur;
                enabled = true;
            }
            private void LateUpdate()
            {
                if (_t <= 0f)
                {
                    transform.localPosition = _origin;
                    enabled = false;
                    return;
                }
                _t -= Time.unscaledDeltaTime;
                float k = _t / _dur;
                // Маленький 2D шум у площині екрану
                float ax = (Mathf.PerlinNoise(Time.time * 30f, 0.37f) - 0.5f) * 2f;
                float ay = (Mathf.PerlinNoise(0.13f, Time.time * 30f) - 0.5f) * 2f;
                Vector3 off = new Vector3(ax, ay, 0f) * _amp * k;
                transform.localPosition = _origin + off;
            }
            private void OnDisable()
            {
                transform.localPosition = _origin;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.92f, 0.016f, 0.6f); // жовтий
            Gizmos.DrawWireSphere(transform.position, Radius);

            // Preview lightning spawn point
            Vector3 previewPos = LightningOffsetSpace == OffsetSpace.Local
                ? transform.TransformPoint(LightningSpawnOffset)
                : transform.position + LightningSpawnOffset;
            Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.9f); // бірюзовий
            Gizmos.DrawSphere(previewPos, 0.1f * Mathf.Max(0.5f, transform.lossyScale.magnitude * 0.2f));
            Gizmos.DrawLine(transform.position, previewPos);
        }

        // Публічний виклик — синхронізувати CircleCollider2D з Radius
        public void ApplyRadiusToCollider()
        {
            var circle = GetComponent<CircleCollider2D>();
            if (circle != null && AutoSizeCollider)
            {
                circle.radius = Radius;
            }
        }
    }

    // Простий автодеспавн VFX, якщо пул використовується. Інакше — Destroy.
    public class AutoDespawn : MonoBehaviour
    {
        public float LifeTime = 1f;
        private float _t;
        private void OnEnable() { _t = 0f; }
        private void Update()
        {
            _t += Time.deltaTime;
            if (_t >= LifeTime)
            {
                var go = gameObject;
                // Use direct call to avoid reflection name-dependency under obfuscation
                SkyDuet.Core.Parallax.PoolUtility.Despawn(go);
            }
        }
    }
}
