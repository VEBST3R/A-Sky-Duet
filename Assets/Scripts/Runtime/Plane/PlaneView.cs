using SkyDuet.Config;
using UnityEngine;
using Beebyte.Obfuscator;

namespace SkyDuet.Plane
{
    [RequireComponent(typeof(SpriteRenderer))]
    [DoNotObfuscate]
    public class PlaneView : MonoBehaviour
    {
        [SerializeField] private PlaneConfig _config;
        public Rigidbody2D Body { get; private set; }
        public Collider2D Hitbox { get; private set; }
        private SkyDuet.Core.Game.OverheatService _overheat;

        // For smooth tilt
        private float _tiltVel; // used in FixedUpdate smoothing (deg/s)
        private float _desiredAngle; // target Z angle (deg)
        private float _desiredTiltSmoothTime = 0.15f;
        private const float MaxTiltSpeed = 540f; // deg/s cap
        // No tap mechanics: only hold-based thrust

        public void Construct(PlaneConfig config)
        {
            _config = config;
        }

        private void Awake()
        {
            EnsurePhysics();
            ApplyConfig();
            // Resolve OverheatService once (cached)
            try
            {
                var sc = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                if (sc != null)
                {
                    _overheat = sc.Container.Resolve<SkyDuet.Core.Game.OverheatService>();
                }
                else
                {
                    var pc = UnityEngine.Object.FindFirstObjectByType<Zenject.ProjectContext>();
                    if (pc != null)
                        _overheat = pc.Container.Resolve<SkyDuet.Core.Game.OverheatService>();
                }
            }
            catch { }
        }

        private void OnDestroy() { }

        private void EnsurePhysics()
        {
            Body = GetComponent<Rigidbody2D>();
            if (Body == null)
                Body = gameObject.AddComponent<Rigidbody2D>();

            Hitbox = GetComponent<Collider2D>();
            if (Hitbox == null)
            {
                switch (_config != null ? _config.Collider : PlaneConfig.ColliderKind.Circle)
                {
                    case PlaneConfig.ColliderKind.Circle:
                        var c = gameObject.AddComponent<CircleCollider2D>();
                        c.isTrigger = false;
                        Hitbox = c;
                        break;
                    case PlaneConfig.ColliderKind.Polygon:
                        var p = gameObject.AddComponent<PolygonCollider2D>();
                        p.isTrigger = false;
                        Hitbox = p;
                        break;
                }
            }
        }

        public void ApplyConfig()
        {
            if (_config == null) return;

            Body.mass = Mathf.Max(0.01f, _config.Mass);
            Body.gravityScale = _config.GravityScale;
            Body.linearDamping = _config.LinearDrag;
            Body.angularDamping = _config.AngularDrag;
            Body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            Body.constraints = _config.FreezeXPosition ? RigidbodyConstraints2D.FreezePositionX : RigidbodyConstraints2D.None;

            Body.centerOfMass = _config.CenterOfMass;

            if (Hitbox is CircleCollider2D cc)
            {
                cc.radius = _config.CircleRadius;
                cc.offset = _config.CircleOffset;
            }
        }

        public void Flap(float impulse) { /* tap disabled */ }

        public void ApplyHoldThrust(float forcePerSecond)
        {
            if (forcePerSecond <= 0f) return;
            // Use Acceleration so config is independent of mass. To overcome gravity,
            // set HoldThrust > |Physics2D.gravity.y| * gravityScale (≈ 9.81 * gravityScale)
            // ForceMode2D has no Acceleration mode; emulate acceleration 'a' by applying Force = a * mass
            // Note: call from FixedUpdate for consistent results
            float accel = Mathf.Max(0f, forcePerSecond);

            // Heat-based thrust multiplier (1..HeatThrustMinMultiplier)
            float heat = _overheat != null ? Mathf.Clamp01(_overheat.Heat01) : 0f;
            float heatMul = 1f;
            if (_config != null)
            {
                float minMul = Mathf.Clamp01(_config.HeatThrustMinMultiplier);
                heatMul = Mathf.Lerp(1f, minMul, heat);
            }

            // Pitch-based extra vertical acceleration
            float pitchAccel = 0f;
            if (_config != null && Mathf.Abs(_config.PitchAccel) > 0f)
            {
                // Map current Z rotation to -1..+1 based on config angles
                float z = NormalizeAngle(Body.rotation);
                float t = Mathf.InverseLerp(_config.MaxDownAngle, _config.MaxUpAngle, z);
                float signed = Mathf.Lerp(-1f, 1f, t); // -1 at MaxDownAngle, +1 at MaxUpAngle
                pitchAccel = signed * _config.PitchAccel;
            }

            float totalAccel = accel * heatMul + pitchAccel;
            if (totalAccel > 0f)
                Body.AddForce(Vector2.up * totalAccel * Body.mass, ForceMode2D.Force);
        }

        public void UpdateTiltByVelocity()
        {
            var vy = Body.linearVelocity.y;
            // Bias ranges to feel a bit heavier when going down
            float baseRange = _config.MaxVerticalSpeed > 0f ? _config.MaxVerticalSpeed : 10f;
            float upRange = baseRange * 0.75f;
            float downRange = baseRange * 1.25f;
            float t = Mathf.InverseLerp(-downRange, upRange, vy);
            float angle = Mathf.Lerp(_config.MaxDownAngle, _config.MaxUpAngle, t);
            _desiredAngle = angle;
            _desiredTiltSmoothTime = vy >= 0f ? _config.RotateUpDuration : _config.RotateDownDuration;
        }

        // Call from FixedUpdate to avoid jitter: clamp only ascent speed
        public void ClampVerticalSpeed()
        {
            if (_config == null || _config.MaxVerticalSpeed <= 0f) return;
            var v = Body.linearVelocity;
            // Ascent clamp scales with up-tilt; descent magnitude scales with down-tilt
            float z = NormalizeAngle(Body.rotation);
            float upT = Mathf.Clamp01(Mathf.InverseLerp(0f, _config.MaxUpAngle, z));
            float downT = Mathf.Clamp01(Mathf.InverseLerp(0f, _config.MaxDownAngle, z)); // z more negative -> closer to 1

            if (v.y > 0f)
            {
                float upCap = Mathf.Lerp(_config.MaxVerticalSpeed * 0.25f, _config.MaxVerticalSpeed, upT);
                v.y = Mathf.Min(v.y, upCap);
            }
            else if (v.y < 0f)
            {
                // Allow faster fall when pitched down, slower when pitched up
                float baseFall = _config.MaxVerticalSpeed > 0f ? _config.MaxVerticalSpeed : 10f;
                float fallCap = Mathf.Lerp(baseFall * 0.6f, baseFall * 1.6f, downT);
                v.y = Mathf.Max(v.y, -fallCap);
            }
            Body.linearVelocity = v;
        }

        // Apply tilt in physics step to avoid jitter from transform vs physics
        public void ApplyTiltFixedStep()
        {
            float st = Mathf.Max(0.01f, _desiredTiltSmoothTime);
            float maxSpeed = Mathf.Max(90f, MaxTiltSpeed);
            float currentZ = Body.rotation;
            float newZ = Mathf.SmoothDampAngle(currentZ, _desiredAngle, ref _tiltVel, st, maxSpeed, Time.fixedDeltaTime);
            Body.MoveRotation(newZ);
        }

        private static float NormalizeAngle(float z)
        {
            // Normalize to [-180,180]
            z = Mathf.Repeat(z + 180f, 360f) - 180f;
            return z;
        }
    }
}
