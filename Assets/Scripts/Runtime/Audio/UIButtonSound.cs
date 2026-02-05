using UnityEngine;
using UnityEngine.UI;
using Beebyte.Obfuscator;

namespace SkyDuet.Audio
{
    [RequireComponent(typeof(Button))]
    [DoNotObfuscate]
    public class UIButtonSound : MonoBehaviour
    {
        public AudioClip Click;
        public float Volume = 1f;
        public float Pitch = 1f;

        private void Reset()
        {
            var btn = GetComponent<Button>();
            btn.onClick.AddListener(PlayClick);
        }

        private void Awake()
        {
            var btn = GetComponent<Button>();
            btn.onClick.AddListener(PlayClick);
        }

        public void PlayClick()
        {
            if (AudioService.Instance != null && Click != null)
                AudioService.Instance.PlaySfx(Click, Volume, Pitch);
        }
    }
}
