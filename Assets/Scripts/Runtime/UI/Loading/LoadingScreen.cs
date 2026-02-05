using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

namespace SkyDuet.UI.Loading
{
    public class LoadingScreen : MonoBehaviour
    {
        [Header("Target Scene")]
        [Tooltip("Build index of the scene to load after the progress reaches 100%.")]
        [SerializeField] private int _targetSceneBuildIndex = 0;

        [Header("Progress Animation")]
        [Tooltip("Time in seconds to animate 0→100%.")]
        [SerializeField] private float _fillDuration = 1f;
        [Tooltip("Use unscaled time (ignores timescale)")]
        [SerializeField] private bool _useUnscaledTime = true;

        [Header("UI TextMeshPro")]
        [SerializeField] private TextMeshProUGUI _tmpText;

        private void Start()
        {
            StartCoroutine(LoadRoutine());
        }

        private IEnumerator LoadRoutine()
        {
            // Kick off scene load in background
            AsyncOperation op = SceneManager.LoadSceneAsync(_targetSceneBuildIndex, LoadSceneMode.Single);
            if (op != null) op.allowSceneActivation = false;

            // Animate 0 → 100 over _fillDuration seconds
            float elapsed = 0f;
            while (elapsed < _fillDuration)
            {
                elapsed += _useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.0001f, _fillDuration));
                int percent = Mathf.Clamp(Mathf.RoundToInt(t * 100f), 0, 100);
                SetPercent(percent);
                yield return null;
            }

            // Ensure UI shows 100%
            SetPercent(100);

            // If loading is still in progress, wait until it's ready to activate
            if (op != null)
            {
                while (op.progress < 0.9f) // 0.9f == done, waiting for activation
                    yield return null;
                op.allowSceneActivation = true;
            }
        }

        private void SetPercent(int percent)
        {
            string text = percent.ToString() + "%";
            if (_tmpText != null) _tmpText.text = text;
        }
    }
}
