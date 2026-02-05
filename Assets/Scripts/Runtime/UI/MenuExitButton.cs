using UnityEngine;
using UnityEngine.UI;
using Beebyte.Obfuscator;

namespace SkyDuet.UI
{
    // Attach to a UI Button to trigger a Transition exit (and optional scene load) without UnityEvents.
    // Obfuscation-friendly: all wired in code. If SceneBuildIndex < 0 and QuitIfNoScene = true -> quits application.
    [RequireComponent(typeof(Button))]
    [DoNotObfuscate]
    public class MenuExitButton : MonoBehaviour
    {
        public Transition Transition; // optional; auto-find if null
        [Tooltip("Scene build index to load on exit (-1 = don't load scene)")] public int SceneBuildIndex = -1;
        [Tooltip("Use async loading when Transition present")] public bool Async = true;
        [Tooltip("If no scene index set, quit application")] public bool QuitIfNoScene = true;
        [Tooltip("Auto locate Transition in scene if not assigned")] public bool AutoFindTransition = true;

        private Button _button;

        private void Awake()
        {
            _button = GetComponent<Button>();
            if (AutoFindTransition && Transition == null)
            {
                Transition = FindFirstObjectByType<Transition>();
            }
            if (_button != null)
            {
                _button.onClick.AddListener(OnClick);
            }
        }

        private void OnDestroy()
        {
            if (_button != null)
            {
                _button.onClick.RemoveListener(OnClick);
            }
        }

        private void OnClick()
        {
            // Unpause before transition or scene load
            if (Time.timeScale == 0f) Time.timeScale = 1f;
            if (Transition != null)
            {
                Transition.Async = Async;
                if (SceneBuildIndex >= 0)
                {
                    Transition.TargetSceneBuildIndex = SceneBuildIndex;
                }
                else if (!QuitIfNoScene)
                {
                    // No scene load, no quit: just play exit animation
                    Transition.TargetSceneBuildIndex = -1;
                }
                Transition.Exit();

                if (SceneBuildIndex < 0 && QuitIfNoScene)
                {
                    Quit();
                }
                return;
            }

            // No transition component: fallback behavior
            if (SceneBuildIndex >= 0)
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(SceneBuildIndex, UnityEngine.SceneManagement.LoadSceneMode.Single);
            }
            else if (QuitIfNoScene)
            {
                Quit();
            }
        }

        private void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}