using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace SkyDuet.UI
{
    // Attach to a UI Button. Restarts current active scene.
    // If a Transition is present it will play exit animation first then reload.
    [RequireComponent(typeof(Button))]
    public class MenuRestartButton : MonoBehaviour
    {
        public Transition Transition; // optional; auto-find if null
        [Tooltip("Use async load when using Transition")] public bool Async = true;
        [Tooltip("Auto locate Transition in scene if not assigned")] public bool AutoFindTransition = true;
        [Tooltip("If true and no Transition assigned then async LoadSceneAsync is used")] public bool AsyncWithoutTransition = false;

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
            if (_button != null) _button.onClick.RemoveListener(OnClick);
        }

        private void OnClick()
        {
            // Ensure game not paused (GameOverService pauses via Time.timeScale=0)
            if (Time.timeScale == 0f) Time.timeScale = 1f;
            int buildIndex = SceneManager.GetActiveScene().buildIndex;

            if (Transition != null)
            {
                Transition.Async = Async;
                Transition.TargetSceneBuildIndex = buildIndex;
                Transition.Exit();
                return; // Transition coroutine handles reload
            }

            // No transition: direct reload
            if (AsyncWithoutTransition)
            {
                var op = SceneManager.LoadSceneAsync(buildIndex, LoadSceneMode.Single);
                if (op != null) op.allowSceneActivation = true;
            }
            else
            {
                SceneManager.LoadScene(buildIndex, LoadSceneMode.Single);
            }
        }
    }
}