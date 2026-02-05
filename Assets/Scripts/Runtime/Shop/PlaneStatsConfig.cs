using UnityEngine;

namespace SkyDuet.Shop
{
    [CreateAssetMenu(fileName = "PlaneStatsConfig", menuName = "SkyDuet/Shop/Plane Stats Config")]
    public class PlaneStatsConfig : ScriptableObject
    {
        [Header("Speed")]
        public AnimationCurve SpeedCurve = AnimationCurve.Linear(0, 0, 1, 1);
        [Tooltip("Value to evaluate the speed curve")]
        public float MaxSpeedValue = 200f;

        [Header("Overheat")]
        public AnimationCurve OverheatCurve = AnimationCurve.Linear(0, 0, 1, 1);
        [Tooltip("Value to evaluate the overheat curve")]
        public float MaxOverheatValue = 10f;

        [Header("Durability")]
        public AnimationCurve DurabilityCurve = AnimationCurve.Linear(0, 0, 1, 1);
        [Tooltip("Value to evaluate the durability curve")]
        public float MaxDurabilityValue = 150f;
    }
}
