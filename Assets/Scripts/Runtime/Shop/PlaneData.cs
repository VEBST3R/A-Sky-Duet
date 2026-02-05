using UnityEngine;
using SkyDuet.Config;

namespace SkyDuet.Shop
{
    [CreateAssetMenu(fileName = "PlaneData", menuName = "SkyDuet/Shop/Plane Data", order = 10)]
    public class PlaneData : ScriptableObject
    {
        [Header("Identity")] public string PlaneID = "plane_id"; // unique stable key (no spaces recommended)
        public string DisplayName = "Plane";
        [TextArea] public string Description;

        [Header("Presentation")] public Sprite ShopSprite;
        public GameObject PlanePrefab; // optional override prefab for game scene (if null use generic w/ config)

        [Header("Economy")] public int Price = 0; // 0 => free
        public bool IsDefault = false; // unlocked at start

        [Header("Stats (for UI only)")]
        [Range(0, 100)] public int SpeedStat = 50;
        [Range(0, 100)] public int OverheatStat = 50;
        [Range(0, 100)] public int DurabilityStat = 50;

        [Header("Gameplay Config")]
        public PlaneConfig PlaneConfig; // physics + tuning used by game
    }
}
