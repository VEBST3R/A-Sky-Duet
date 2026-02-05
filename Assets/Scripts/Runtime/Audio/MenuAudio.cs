using UnityEngine;
using Beebyte.Obfuscator;

namespace SkyDuet.Audio
{
    [DoNotObfuscate]
    public class MenuAudio : MonoBehaviour
    {
        [Header("Clips")]
        public AudioClip MenuMusic;
        public float MusicFadeIn = 0.6f;
        [Header("Levels")][Range(0f, 1f)] public float MusicLevel = 1f;

        private void Start()
        {
            if (AudioService.Instance != null && MenuMusic != null)
            {
                AudioService.Instance.SetMusicLevel(Mathf.Clamp01(MusicLevel));
                AudioService.Instance.PlayMusic(MenuMusic, loop: true, fade: MusicFadeIn);
            }
        }
    }
}
