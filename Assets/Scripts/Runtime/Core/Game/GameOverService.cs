using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Beebyte.Obfuscator;

namespace SkyDuet.Core.Game
{
    [DoNotObfuscate]
    public class GameOverService
    {
        public event Action OnGameOver;
        public bool IsGameOver { get; private set; }
        public string MenuSceneName { get; set; } = string.Empty;
        // Global static mirror so non-DI scripts (parallax/movers) can cheaply observe game over without reflection
        public static bool GlobalGameOver { get; private set; }
        public static event Action OnGlobalGameOver;

        public void Reset()
        {
            IsGameOver = false;
            GlobalGameOver = false;
        }

        public void TriggerGameOver()
        {
            if (IsGameOver) return;
            IsGameOver = true;
            // Removed global pause: selective freezing handled by listeners (background, mountains).
            OnGameOver?.Invoke();
            GlobalGameOver = true;
            OnGlobalGameOver?.Invoke();
        }

        public void Restart()
        {
            // Ensure normal timescale
            if (Time.timeScale != 1f) Time.timeScale = 1f;
            Reset(); // Reset state before loading
            var scene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(scene.buildIndex);
        }

        public void GoToMenu()
        {
            if (Time.timeScale != 1f) Time.timeScale = 1f;
            Reset(); // Reset state before loading
            if (!string.IsNullOrEmpty(MenuSceneName))
                SceneManager.LoadScene(MenuSceneName);
            else
                Restart();
        }
    }
}
