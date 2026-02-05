using System;

namespace SkyDuet.Core.Game
{
    public interface IGameSpeedProvider
    {
        /// <summary>
        /// Current effective game speed (units/sec), already including pause and all multipliers.
        /// Guaranteed to be >= 0.
        /// </summary>
        float CurrentSpeed { get; }

        /// <summary>
        /// Fired when CurrentSpeed changes materially.
        /// </summary>
        event Action<float> OnSpeedChanged;

        /// <summary>
        /// Set the base (unmodified) speed, e.g., from PlaneConfig.
        /// </summary>
        void SetBaseSpeed(float baseSpeed);

        /// <summary>
        /// Add or update a named multiplier (1.0 is neutral). Example keys: "Boost", "Slowmo".
        /// </summary>
        void AddOrUpdateMultiplier(string key, float multiplier);

        /// <summary>
        /// Remove a named multiplier if present.
        /// </summary>
        void RemoveMultiplier(string key);

        /// <summary>
        /// Pause/unpause speed (paused => CurrentSpeed is 0).
        /// </summary>
        void SetPaused(bool paused);
    }
}
