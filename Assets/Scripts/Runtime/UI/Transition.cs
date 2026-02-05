using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyDuet.UI
{
    // Minimal scene transition: trigger exit animation, wait for tagged state to finish, then load scene by build index.
    public class Transition : MonoBehaviour
    {
        [Header("Animator")] public Animator Animator;
        [Tooltip("Trigger name to start exit animation")] public string ExitTrigger = "Exit";
        [Tooltip("Animator State Tag used by the exit animation state")] public string ExitStateTag = "Exit";
        [Tooltip("Build index of scene to load after exit animation completes")] public int TargetSceneBuildIndex = -1;
        [Tooltip("If true use Async load; otherwise immediate LoadScene")] public bool Async = true;

        private bool _exiting;
        private Coroutine _wait;

        private void Reset()
        {
            Animator = GetComponent<Animator>();
        }

        private void Awake()
        {
            if (Animator == null) Animator = GetComponent<Animator>();
        }

        // Call from UI/Button to start exit + load
        public void Exit()
        {
            if (_exiting) return;
            if (Animator == null)
            {
                Debug.LogError("[Transition] Animator missing", this);
                return;
            }
            if (TargetSceneBuildIndex < 0)
            {
                Debug.LogWarning("[Transition] TargetSceneBuildIndex < 0 (nothing to load)");
            }
            _exiting = true;
            if (!string.IsNullOrEmpty(ExitTrigger)) Animator.SetTrigger(ExitTrigger);
            _wait = StartCoroutine(WaitAndLoad());
        }

        private IEnumerator WaitAndLoad()
        {
            // Wait until animator reaches tagged exit state and finishes
            bool entered = false;
            while (true)
            {
                if (Animator == null) yield break;
                var info = Animator.GetCurrentAnimatorStateInfo(0);
                if (info.IsTag(ExitStateTag)) entered = true;
                if (entered && info.IsTag(ExitStateTag) && info.normalizedTime >= 1f && !Animator.IsInTransition(0)) break;
                yield return null;
            }

            if (TargetSceneBuildIndex >= 0)
            {
                if (Async)
                {
                    var op = SceneManager.LoadSceneAsync(TargetSceneBuildIndex, LoadSceneMode.Single);
                    if (op != null) op.allowSceneActivation = true;
                }
                else
                {
                    SceneManager.LoadScene(TargetSceneBuildIndex, LoadSceneMode.Single);
                }
            }
        }

        private void OnDisable()
        {
            if (_wait != null) StopCoroutine(_wait);
        }
    }
}