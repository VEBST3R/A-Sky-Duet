using UnityEngine;
using UnityEngine.Scripting;
using Beebyte.Obfuscator;

namespace SkyDuet.VFX
{
    [CreateAssetMenu(fileName = "SmokeTrailProfile", menuName = "SkyDuet/VFX/Smoke Trail Profile")]
    [DoNotObfuscate]
    [Preserve]
    public class SmokeTrailProfile : ScriptableObject
    {
        [Header("Sprites & Prefab")]
        public Sprite[] SmokeSprites;
        public GameObject PuffPrefab;
        public bool UseRandomSpriteOnPrefab = false;
        public bool OverrideSortingOnPrefab = false;
        public bool UsePrefab = false;
        public Sprite SpriteNormal;

        [Header("Emission Base")]
        public Vector3 SpawnOffsetLocal = new Vector3(-0.7f, 0f, 0f);
        public float PuffsPerSecond = 2f;
        public bool AlwaysEmit = true;
        public bool MotionGateEnabled = false; // Plane: EmitWhenFlying; Bot: EmitWhenMoving
        public float MotionSpeedThreshold = 0.2f;

        [Header("Physics (optional)")]
        public bool UsePhysicsForPuffs = false;
        public float PhysicsGravityScale = 0.2f;
        public float PhysicsLinearDrag = 0.1f;
        public float PhysicsAngularDrag = 0.05f;
        [Range(0f, 1f)] public float InheritVelocityFactor = 0.35f;

        [Header("Puff Look & Life")]
        [Min(0.05f)] public float PuffLifetime = 1.0f;
        public Vector2 StartScaleRange = new Vector2(0.35f, 0.6f);
        public float EndScaleMultiplier = 2.0f;
        [Tooltip("Additional random multiplier for start scale (min..max)")]
        public Vector2 ScaleMultiplierRange = new Vector2(1f, 1f);
        [Range(0f, 1f)] public float StartAlpha = 0.9f;
        [Range(0f, 1f)] public float EndAlpha = 0.0f;
        public Vector2 InitialVelocity = new Vector2(-0.5f, 0.6f);
        public float VelocityJitter = 0.4f;
        public float RandomStartRotation = 25f;
        public Vector2 RotationSpeedRange = new Vector2(-45f, 45f);
        public string SortingLayerName = "Default";
        public int SortingOrder = 10;

        [Header("Parenting")]
        [Tooltip("Make puffs children of the emitter (plane/bot). Recommended: off, so smoke stays in world space.")]
        public bool ParentToEmitter = false;

        public enum BackDirectionMode
        {
            AutoMotionPreferred, // Use opposite to motion when velocity is significant, otherwise facing
            FacingOnly,          // Always use facing when deciding 'back'
            MotionOnly           // Always use motion (even if near-zero); use last known sign
        }

        [Header("Back Direction")]
        [Tooltip("How to decide where 'back' is for offset and initial velocity")]
        public BackDirectionMode DirectionModeSetting = BackDirectionMode.AutoMotionPreferred;

        [Header("Dynamic scaling by climb")]
        public bool DynamicClimbScaling = true;
        public float NotClimbingScaleMultiplier = 0.9f;
        public float ClimbingScaleMultiplier = 1.1f;
        public float ClimbVelocityForMax = 2.0f;

        [Header("Heat tinting")]
        public bool TintByHeat = false;
        [Range(0f, 0.9f)] public float MaxDarken = 0.4f;
    }
}
