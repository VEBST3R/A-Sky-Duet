using UnityEngine;
using SkyDuet.Core.Game;

namespace SkyDuet.Enemies
{
    // Simple left-moving bot with optional sine Y drift and camera-bounds despawn
    [RequireComponent(typeof(Collider2D))]
    public class BotMover : MonoBehaviour
    {
        [Header("Movement")]
        public float SpeedX = -3f; // negative -> moves left (legacy local speed)
        [Tooltip("Use global game speed provider instead of local SpeedX")] public bool UseGameSpeed = true;
        [Tooltip("Layer multiplier applied to global speed (parallax strength)")] public float ParallaxMultiplier = 1f;
        [Tooltip("Additional speed added (signed) at runtime; controlled globally by spawner or difficulty")] public float ExtraSpeed = 0f;
        public float YDriftAmplitude = 0f;
        public float YDriftFrequency = 1f;
        [Tooltip("Constant vertical speed (units/sec). Positive=up, Negative=down. Added to drift.")]
        public float YBiasSpeed = 0f;
        public bool UseUnscaledTime = false;
        [Tooltip("Initial phase offset for vertical drift in cycles (0..1)")] public float DriftPhaseOffset = 0f;

        [Header("Visuals")]
        [Tooltip("Flip sprite horizontally when moving fast to the left")] public bool FlipOnFastLeft = true;
        [Tooltip("If SpeedX is less than this (more negative), flip on X")]
        public float FlipLeftThreshold = -3f;

        [Header("Tilt")]
        [Tooltip("Rotate bot nose based on vertical motion like the player")] public bool EnableTilt = true;
        public float MaxUpAngle = 25f;
        public float MaxDownAngle = -45f;
        [Tooltip("Time to rotate upwards (smoothing)")] public float RotateUpDuration = 0.15f;
        [Tooltip("Time to rotate downwards (smoothing)")] public float RotateDownDuration = 0.2f;
        private float _tiltVel; // deg/s
        private float _desiredAngle; // deg

        [Header("Despawn")]
        public UnityEngine.Camera Camera;
        public float LeftDespawnPadding = 1f; // extra past left edge before despawn
        [Tooltip("Fail-safe lifetime. 0 disables auto-despawn by time")] public float MaxLifeSeconds = 0f;
        [Tooltip("If > 0, also despawn when the bot leaves vertical camera bounds with this padding")]
        public float VerticalOutPadding = 0.25f;

        [Header("Collision Death")]
        [Tooltip("If true, despawn on ANY contact (except Player if ignored)")] public bool KillOnAnyCollision = true;
        [Tooltip("If true, despawn when touching mountains (by tag 'Mountain' or MountainMover component)")] public bool KillOnMountain = true;
        [Tooltip("Additional tags that will kill this bot on contact")] public string[] KillOnTags = System.Array.Empty<string>();
        [Tooltip("If set (non-zero), any collider on these layers will kill the bot")] public LayerMask KillOnLayers = 0;
        [Tooltip("Ignore Player tag so GameOver handler can process it")] public bool IgnorePlayerTag = true;
        public string PlayerTag = "Player";

        [Header("Hit / Fall Behavior")]
        [Tooltip("If true, when 'killed' the bot is disabled and falls with gravity instead of despawning immediately")] public bool DisableOnKill = true;
        [Tooltip("Gravity when falling (requires Rigidbody2D)")] public float FallGravityScale = 1.2f;
        [Tooltip("Random horizontal impulse added on fall")] public Vector2 FallRandomImpulseX = new Vector2(-1.2f, 1.2f);
        [Tooltip("Random vertical impulse added on fall")] public Vector2 FallRandomImpulseY = new Vector2(0.2f, 1.0f);
        [Tooltip("Angular velocity (deg/s) when falling")] public float FallAngularVelocity = 180f;
        [Tooltip("Despawn after this many seconds of falling if still on-screen (0 = disable)")] public float DespawnAfterFallSeconds = 3.5f;

        private Rigidbody2D _rb;
        private Renderer _renderer;
        private SpriteRenderer[] _spriteRenderers;
        private float _startY;
        private float _time;
        private float _life;
        private float _lastDriftY;
        private float _initialScaleX;
        private bool _disabled;
        private float _fallT;
        public bool IsDisabled => _disabled;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _renderer = GetComponentInChildren<Renderer>();
            _spriteRenderers = GetComponentsInChildren<SpriteRenderer>(includeInactive: true);
            _startY = transform.position.y;
            _initialScaleX = transform.localScale.x;
        }

        private void OnEnable()
        {
            _time = 0f;
            _life = 0f;
            _startY = transform.position.y;
            _lastDriftY = _startY;
            _disabled = false; _fallT = 0f;
            if (_renderer == null) _renderer = GetComponentInChildren<Renderer>();
            if (_spriteRenderers == null || _spriteRenderers.Length == 0)
                _spriteRenderers = GetComponentsInChildren<SpriteRenderer>(includeInactive: true);
            if (Camera == null) Camera = UnityEngine.Camera.main;
            ApplyFlipIfNeeded();
        }

        private void Update()
        {
            float dt = UseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            _time += dt;
            _life += dt;

            // Update visual flip each frame in case SpeedX is changed by spawner or gameplay
            if (!_disabled) ApplyFlipIfNeeded();

            // Despawn checks
            if (Camera != null)
            {
                float z = Mathf.Abs(transform.position.z - Camera.transform.position.z);
                var bottom = Camera.ViewportToWorldPoint(new Vector3(0.5f, 0f, z)).y - VerticalOutPadding;
                var left = Camera.ViewportToWorldPoint(new Vector3(0, 0.5f, z)).x - LeftDespawnPadding;

                if (!_disabled)
                {
                    // Normal off-left despawn when active
                    bool offLeft = false;
                    if (_renderer != null)
                    {
                        var bounds = _renderer.bounds;
                        offLeft = bounds.max.x < left;
                    }
                    else
                    {
                        offLeft = transform.position.x < left;
                    }
                    if (offLeft)
                    {
                        SkyDuet.Core.Parallax.PoolUtility.Despawn(gameObject);
                        return;
                    }

                    // Optional vertical out-of-bounds despawn while active
                    if (VerticalOutPadding > 0f)
                    {
                        var top = Camera.ViewportToWorldPoint(new Vector3(0.5f, 1f, z)).y + VerticalOutPadding;
                        var y = transform.position.y;
                        if (y > top || y < bottom)
                        {
                            SkyDuet.Core.Parallax.PoolUtility.Despawn(gameObject);
                            return;
                        }
                    }
                }
                else
                {
                    // Falling: despawn when below camera bottom
                    if (transform.position.y < bottom)
                    {
                        SkyDuet.Core.Parallax.PoolUtility.Despawn(gameObject);
                        return;
                    }
                }
            }

            // Lifetime fail-safe despawn
            if (!_disabled && MaxLifeSeconds > 0f && _life >= MaxLifeSeconds)
            {
                SkyDuet.Core.Parallax.PoolUtility.Despawn(gameObject);
                return;
            }
            if (_disabled && DespawnAfterFallSeconds > 0f)
            {
                _fallT += dt;
                if (_fallT >= DespawnAfterFallSeconds)
                {
                    SkyDuet.Core.Parallax.PoolUtility.Despawn(gameObject);
                    return;
                }
            }
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (_disabled)
            {
                // When falling, physics drives movement
                return;
            }
            float effectiveSpeedX;
            if (UseGameSpeed)
            {
                float world = TryGetSpeedProvider()?.CurrentSpeed ?? 0f;
                effectiveSpeedX = -(world * ParallaxMultiplier);
            }
            else
            {
                effectiveSpeedX = SpeedX + (SpeedX < 0f ? -Mathf.Abs(ExtraSpeed) : Mathf.Abs(ExtraSpeed));
            }
            // Compute desired vertical drift position for this physics step
            float driftY = _startY + YBiasSpeed * _time;
            if (YDriftAmplitude > 0f && YDriftFrequency > 0f)
            {
                float phase = (_time * YDriftFrequency) + DriftPhaseOffset;
                driftY = _startY + Mathf.Sin(phase * Mathf.PI * 2f) * YDriftAmplitude;
                // add bias on top of drift
                driftY += YBiasSpeed * _time;
            }
            // Compute vertical velocity from drift
            float vy = (driftY - _lastDriftY) / Mathf.Max(1e-6f, dt);

            if (_rb != null)
            {
                // Move using RB to avoid transform/physics fights; set X incrementally and force Y to drift target
                var nextPos = new Vector2(_rb.position.x + effectiveSpeedX * dt, driftY);
                _rb.MovePosition(nextPos);
            }
            else
            {
                // No RB: translate X and set absolute Y to drift
                var p = transform.position;
                p.x += effectiveSpeedX * dt;
                p.y = driftY;
                transform.position = p;
            }

            // Apply tilt to face up/down based on vertical motion
            if (EnableTilt)
            {
                // Map vy to angle like the player does: heavier down tilt
                float baseRange = Mathf.Max(5f, Mathf.Abs(effectiveSpeedX) * 2f); // heuristic range
                float upRange = baseRange * 0.75f;
                float downRange = baseRange * 1.25f;
                float t = Mathf.InverseLerp(-downRange, upRange, vy);
                _desiredAngle = Mathf.Lerp(MaxDownAngle, MaxUpAngle, t);
                float smooth = vy >= 0f ? Mathf.Max(0.01f, RotateUpDuration) : Mathf.Max(0.01f, RotateDownDuration);
                float newZ = Mathf.SmoothDampAngle(GetCurrentZ(), _desiredAngle, ref _tiltVel, smooth, 540f, dt);
                ApplyRotation(newZ);
            }

            _lastDriftY = driftY;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (ShouldKill(other != null ? other.gameObject : null))
            {
                if (DisableOnKill) DisableAndLetFall(); else SkyDuet.Core.Parallax.PoolUtility.Despawn(gameObject);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            var other = collision != null && collision.collider != null ? collision.collider.gameObject : null;
            if (ShouldKill(other))
            {
                if (DisableOnKill) DisableAndLetFall(); else SkyDuet.Core.Parallax.PoolUtility.Despawn(gameObject);
            }
        }

        private bool ShouldKill(GameObject other)
        {
            if (other == null) return false;
            if (IgnorePlayerTag && other.CompareTag(PlayerTag)) return false;

            if (KillOnAnyCollision) return true;

            if (KillOnLayers.value != 0)
            {
                int mask = 1 << other.layer;
                if ((KillOnLayers.value & mask) != 0) return true;
            }

            if (KillOnMountain)
            {
                if (other.GetComponentInParent<SkyDuet.Obstacles.MountainMover>() != null) return true;
                if (other.CompareTag("Mountain")) return true;
            }

            if (KillOnTags != null)
            {
                for (int i = 0; i < KillOnTags.Length; i++)
                {
                    var tag = KillOnTags[i];
                    if (!string.IsNullOrEmpty(tag) && other.CompareTag(tag)) return true;
                }
            }

            return false;
        }

        private float GetCurrentZ()
        {
            if (_rb != null)
                return _rb.rotation;
            return transform.eulerAngles.z;
        }

        private void ApplyRotation(float z)
        {
            if (_rb != null)
                _rb.MoveRotation(z);
            else
                transform.rotation = Quaternion.Euler(0, 0, z);
        }

        private void ApplyFlipIfNeeded()
        {
            if (!FlipOnFastLeft) return;
            bool shouldFlip = SpeedX < FlipLeftThreshold;
            bool flipped = false;
            if (_spriteRenderers != null && _spriteRenderers.Length > 0)
            {
                for (int i = 0; i < _spriteRenderers.Length; i++)
                {
                    var sr = _spriteRenderers[i];
                    if (sr == null) continue;
                    sr.flipX = shouldFlip;
                    flipped = true;
                }
            }
            if (!flipped)
            {
                var s = transform.localScale;
                float abs = Mathf.Abs(_initialScaleX) > 1e-6f ? Mathf.Abs(_initialScaleX) : Mathf.Abs(s.x);
                s.x = shouldFlip ? -abs : abs;
                transform.localScale = s;
            }
        }

        public void DisableAndLetFall()
        {
            if (_disabled) return;
            _disabled = true;
            _fallT = 0f;
            // Ensure RB2D exists and switch to dynamic fall
            if (_rb == null) _rb = GetComponent<Rigidbody2D>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = Mathf.Max(0.01f, FallGravityScale);
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Discrete;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            // Add impulse and tumble
            Vector2 impulse = new Vector2(Random.Range(FallRandomImpulseX.x, FallRandomImpulseX.y), Random.Range(FallRandomImpulseY.x, FallRandomImpulseY.y));
            _rb.linearVelocity += impulse;
            _rb.angularVelocity = (Random.value < 0.5f ? -1f : 1f) * Mathf.Abs(FallAngularVelocity);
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
