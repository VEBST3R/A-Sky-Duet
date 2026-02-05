using System;
using UnityEngine;
using Beebyte.Obfuscator;

namespace SkyDuet.Core.Game
{
    // Tracks when the run actually starts (first player hold/tap).
    // Before Started==true:
    //  - Spawners (clouds, mountains) are gated via reflection checks
    //  - PlaneController keeps plane hovering
    //  - UI prompt "Hold to play" is visible
    [DoNotObfuscate]
    public class GameStartService : MonoBehaviour
    {
        public static bool Started { get; private set; }
        public static event Action OnStarted;

        [Tooltip("Optional minimum heat reset on start")][Range(0f, 1f)] public float HeatReset = 0f;
        [Tooltip("Reset Started=false automatically on every scene load")] public bool ResetOnSceneLoad = true;
        [Tooltip("Force reset Started=false in Awake each time this component initializes")] public bool ResetOnAwake = true;

        private SkyDuet.Core.Input.IInputService _input;
        private OverheatService _overheat;
        private bool _resolved;

        private void Awake()
        {
            if (ResetOnAwake)
            {
                Started = false; // ensure clean state before any UI reads it
            }
            TryResolve();
            if (ResetOnSceneLoad)
            {
                // Ensure static flag cleared when scene freshly loads
                UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
                UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            }
        }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            Started = false;
        }

        private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (ResetOnSceneLoad)
            {
                Started = false;
            }
        }

        private void TryResolve()
        {
            if (_resolved) return;
            try
            {
                var sc = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                if (sc != null)
                {
                    _input = sc.Container.Resolve<SkyDuet.Core.Input.IInputService>();
                    _overheat = sc.Container.Resolve<OverheatService>();
                    _resolved = true;
                    return;
                }
                var pc = UnityEngine.Object.FindFirstObjectByType<Zenject.ProjectContext>();
                if (pc != null)
                {
                    _input = pc.Container.Resolve<SkyDuet.Core.Input.IInputService>();
                    _overheat = pc.Container.Resolve<OverheatService>();
                    _resolved = true;
                }
            }
            catch { }
        }

        private void Update()
        {
            if (Started) return;
            if (_input == null) TryResolve();
            if (_input == null) return;
            // Use first hold as start trigger
            if (_input.IsHeld)
            {
                Started = true;
                if (_overheat != null && HeatReset > 0f)
                {
                    _overheat.SetHeat01(Mathf.Clamp01(HeatReset));
                }
                OnStarted?.Invoke();
            }
        }

        public static void ForceStart()
        {
            if (Started) return;
            Started = true;
            OnStarted?.Invoke();
        }

        private void OnDestroy()
        {
            if (ResetOnSceneLoad)
            {
                UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            }
        }
    }
}
