using UnityEngine;

namespace SkyDuet.Core.Game
{
    // Ensures a ScoreTickerMB exists at runtime without editing scenes.
    public static class ScoreBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureTicker()
        {
            // Only create in scenes that have GameInstaller (bindings for ScoreService)
            if (Object.FindFirstObjectByType<SkyDuet.Installers.GameInstaller>() == null)
            {
                return;
            }
            var host = GameObject.Find("_Score");
            if (host == null)
            {
                host = new GameObject("_Score");
                // Object.DontDestroyOnLoad(host); // Removed to allow per-scene score object
            }

            var ticker = host.GetComponent<ScoreTickerMB>();
            if (ticker == null) ticker = host.AddComponent<ScoreTickerMB>();
            ticker.PointsPerSecond = 100f;
            ticker.UseUnscaledTime = false;
        }
    }
}
