using UnityEngine;
using UnityEngine.UI;
using SkyDuet.UI; // The namespace where Transition.cs is located
using Beebyte.Obfuscator;

namespace SkyDuet.UI
{
    /// <summary>
    /// Handles the Play button click programmatically to avoid issues with code obfuscation.
    /// Attach this component to your Play button GameObject.
    /// It requires a Button component on the same object and a Transition component somewhere in the scene.
    /// </summary>
    [RequireComponent(typeof(Button))]
    [DoNotObfuscate]
    public class PlayButtonHandler : MonoBehaviour
    {
        private Button _button;
        [SerializeField] private Transition _transition;

        private void Awake()
        {
            _button = GetComponent<Button>();

            if (_transition == null)
            {
                Debug.LogError("PlayButtonHandler: Could not find the Transition component in the scene.", this);
                // Disable the button if the transition component is missing to prevent errors.
                _button.interactable = false;
                return;
            }

            // Add a listener programmatically. This creates a direct delegate reference
            // that is not affected by method name obfuscation.
            _button.onClick.AddListener(HandleClick);
        }

        private void HandleClick()
        {
            if (_transition != null)
            {
                // Set the target scene and trigger the transition
                _transition.TargetSceneBuildIndex = 2;
                _transition.Exit();
            }
        }

        private void OnDestroy()
        {
            // It's good practice to remove listeners when the object is destroyed.
            if (_button != null)
            {
                _button.onClick.RemoveListener(HandleClick);
            }
        }
    }
}
