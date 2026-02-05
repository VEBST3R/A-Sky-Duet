using UnityEngine;

namespace SkyDuet.Shop
{
    public static class PlaneStatsCalculator
    {
        public struct Stats
        {
            public int Speed;
            public int Overheat;
            public int Durability;
        }

        public static Stats GetStats(PlaneData target, PlaneStatsConfig statsConfig)
        {
            if (target == null || target.PlaneConfig == null || statsConfig == null)
            {
                return new Stats
                {
                    Speed = target != null ? target.SpeedStat : 50,
                    Overheat = target != null ? target.OverheatStat : 50,
                    Durability = target != null ? target.DurabilityStat : 50,
                };
            }

            var config = target.PlaneConfig;

            // Calculate raw values based on heuristics
            float speedRaw = ((config.HoldThrust * 0.7f) + (config.PitchAccel * 0.3f)) / Mathf.Max(0.1f, config.Mass);
            float overheatRaw = (config.CoolPerSecond * 0.6f)
                                + (1f / Mathf.Max(0.01f, config.HeatGainPerSecond)) * 0.6f
                                + (config.HeatThrustMinMultiplier * 0.5f)
                                + (config.OverheatSeizeHoldSeconds * 0.2f)
                                - (config.OverheatLockSeconds * 0.3f);
            float duraRaw = (config.Mass * 0.6f) + (config.AngularDrag * 0.3f) + (config.LinearDrag * 0.2f);

            // Normalize using AnimationCurves from statsConfig
            int speed = Mathf.Clamp(Mathf.RoundToInt(statsConfig.SpeedCurve.Evaluate(speedRaw / statsConfig.MaxSpeedValue) * 100f), 0, 100);
            int overheat = Mathf.Clamp(Mathf.RoundToInt(statsConfig.OverheatCurve.Evaluate(overheatRaw / statsConfig.MaxOverheatValue) * 100f), 0, 100);
            int durability = Mathf.Clamp(Mathf.RoundToInt(statsConfig.DurabilityCurve.Evaluate(duraRaw / statsConfig.MaxDurabilityValue) * 100f), 0, 100);

            return new Stats { Speed = speed, Overheat = overheat, Durability = durability };
        }
    }
}
