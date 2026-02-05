using UnityEngine;

namespace SkyDuet.Config
{
    [CreateAssetMenu(fileName = "PlaneConfig", menuName = "SkyDuet/Configs/Plane Config", order = 0)]
    public class PlaneConfig : ScriptableObject
    {
        [Header("Rigidbody2D")]
        [Min(0f)] public float Mass = 1f;
        public float GravityScale = 2.2f;
        public float LinearDrag = 0.1f;
        public float AngularDrag = 1.5f;

        [Tooltip("Local center of mass relative to the plane Transform. +X is to the right, +Y is up.")]
        public Vector2 CenterOfMass = new Vector2(0.25f, -0.05f);

        [Header("Collider2D")] public ColliderKind Collider = ColliderKind.Circle;
        [Min(0.01f)] public float CircleRadius = 0.28f;
        public Vector2 CircleOffset = new Vector2(0.0f, -0.02f);

        [Header("Gameplay")]
        [Tooltip("Speed multiplier for world scrolling relative to baseline (1.0 = baseline). Affects background, bots, clouds, mountains.")]
        [Min(0f)] public float SpeedMultiplier = 1f;
        [Tooltip("Upward impulse when player taps/clicks (unused in hold-to-rise mode)")]
        public float FlapImpulse = 4.2f;
        [Tooltip("Continuous upward acceleration while input is held (independent of mass). Tip: set > 9.81 * GravityScale for clear lift.")]
        public float HoldThrust = 24f;
        [Tooltip("Maximum rotation when rising (degrees)")]
        public float MaxUpAngle = 35f;
        [Tooltip("Maximum rotation when falling (degrees)")]
        public float MaxDownAngle = -80f;
        [Tooltip("How fast we rotate upwards after a flap (seconds)")]
        public float RotateUpDuration = 0.12f;
        [Tooltip("How fast we rotate downwards when falling (seconds)")]
        public float RotateDownDuration = 0.35f;
        [Tooltip("Clamp vertical speed magnitude. Set <=0 to disable.")]
        public float MaxVerticalSpeed = 0f;

        [Header("Constraints")] public bool FreezeXPosition = true;

        [Header("Flight Tuning")]
        [Tooltip("Extra vertical acceleration from pitch. Positive at max up-angle, negative at max down-angle (symmetric).")]
        public float PitchAccel = 8f;
        [Tooltip("Thrust multiplier when heat=1 (0..1). At heat=0 multiplier = 1.0; scales linearly with heat.")]
        [Range(0f, 1f)] public float HeatThrustMinMultiplier = 0.4f;

        [Header("Overheat")]
        [Tooltip("Heat added per second while holding thrust input")] public float HeatGainPerSecond = 0.7f;
        [Tooltip("Heat removed per second while not holding input (or during lockout)")] public float CoolPerSecond = 0.9f;
        [Tooltip("Duration of control/thrust lock when overheat triggers (seconds)")][Min(0f)] public float OverheatLockSeconds = 0.5f;
        [Tooltip("If player keeps pushing at max overheat for this duration, engine seizes permanently")][Min(0f)] public float OverheatSeizeHoldSeconds = 0.5f;

        public enum ColliderKind
        {
            Circle,
            Polygon
        }
    }
}
