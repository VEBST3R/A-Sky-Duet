using UnityEngine;

namespace SkyDuet.Core.Game
{
    // Ensures the game isn't locked to 60 FPS at runtime.
    public static class FrameRateBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void UncapFramerate()
        {
            // Disable VSync to avoid being capped by display refresh (often 60 Hz)
            // If you prefer syncing to monitor refresh (e.g., 144 Hz), set vSyncCount = 1 instead.
            QualitySettings.vSyncCount = 0;

            // Remove any explicit frame cap; let engine run as fast as possible.
            // Use a positive value (e.g., 120/144) if you want a soft cap without VSync.
            Application.targetFrameRate = 180;
        }
    }
}
