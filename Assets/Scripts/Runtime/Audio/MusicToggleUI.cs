using UnityEngine;
using UnityEngine.UI;
using Beebyte.Obfuscator;

namespace SkyDuet.Audio
{
    [DoNotObfuscate]
    [RequireComponent(typeof(Image))]
    public class MusicToggleUI : MonoBehaviour
    {
        [Header("UI")]
        [Tooltip("Image to swap sprites on. If null, uses Image on the same GameObject.")]
        [SerializeField] private Image _image;
        [Tooltip("Sprite when sound is ON")] public Sprite OnSprite;
        [Tooltip("Sprite when sound is OFF")] public Sprite OffSprite;

        [Header("Behavior")]
        [Tooltip("If true, toggles SFX together with Music.")]
        public bool ToggleSfxToo = true;
        [Tooltip("Sync sprite from saved state on enable.")]
        public bool SyncOnEnable = true;
        [Tooltip("Automatically find and wire a Button.onClick listener to ToggleSound()")]
        public bool AutoWireButton = true;
        [SerializeField] private Button _button; // optional explicit button

        private void OnValidate()
        {
            if (_image == null) _image = GetComponent<Image>();
            if (AutoWireButton && _button == null) _button = GetComponent<Button>();
        }

        private void Awake()
        {
            if (_image == null) _image = GetComponent<Image>();
            if (AutoWireButton && _button == null) _button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            if (SyncOnEnable)
            {
                UpdateSprite(GetCurrentEnabled());
            }

            // Wire listener
            if (AutoWireButton && _button == null) _button = GetComponent<Button>();
            if (_button != null)
            {
                // Ensure no duplicates
                _button.onClick.RemoveListener(ToggleSound);
                _button.onClick.AddListener(ToggleSound);
            }
        }

        private void OnDisable()
        {
            if (_button != null)
            {
                _button.onClick.RemoveListener(ToggleSound);
            }
        }

        // Hook this to the Button.onClick
        public void ToggleSound()
        {
            bool current = GetCurrentEnabled();
            bool next = !current;
            ApplyEnabled(next);
            UpdateSprite(next);
        }

        // Backward-compatible API: toggles music only
        public void ToggleMusic()
        {
            bool musicOn = AudioService.Instance != null ? AudioService.Instance.IsMusicEnabled() : GetSaved("MusicEnabled", true);
            bool next = !musicOn;
            if (AudioService.Instance != null)
            {
                AudioService.Instance.SetMusicEnabled(next);
                if (ToggleSfxToo) AudioService.Instance.SetSfxEnabled(next);
            }
            else
            {
                Save("MusicEnabled", next);
                if (ToggleSfxToo) Save("SFXEnabled", next);
            }
            UpdateSprite(next && (!ToggleSfxToo || GetSfxEnabled()));
        }

        // Backward-compatible API: sets music only
        public void SetMusicOn(bool on)
        {
            if (AudioService.Instance != null)
            {
                AudioService.Instance.SetMusicEnabled(on);
                if (ToggleSfxToo) AudioService.Instance.SetSfxEnabled(on);
            }
            else
            {
                Save("MusicEnabled", on);
                if (ToggleSfxToo) Save("SFXEnabled", on);
            }
            UpdateSprite(on && (!ToggleSfxToo || GetSfxEnabled()));
        }

        private bool GetCurrentEnabled()
        {
            if (AudioService.Instance != null)
            {
                bool m = AudioService.Instance.IsMusicEnabled();
                bool s = ToggleSfxToo ? AudioService.Instance.IsSfxEnabled() : true;
                return m && s;
            }
            else
            {
                bool m = GetSaved("MusicEnabled", true);
                bool s = ToggleSfxToo ? GetSaved("SFXEnabled", true) : true;
                return m && s;
            }
        }

        private bool GetSfxEnabled()
        {
            return AudioService.Instance != null ? AudioService.Instance.IsSfxEnabled() : GetSaved("SFXEnabled", true);
        }

        private void ApplyEnabled(bool enabled)
        {
            if (AudioService.Instance != null)
            {
                AudioService.Instance.SetMusicEnabled(enabled);
                if (ToggleSfxToo) AudioService.Instance.SetSfxEnabled(enabled);
            }
            else
            {
                Save("MusicEnabled", enabled);
                if (ToggleSfxToo) Save("SFXEnabled", enabled);
            }
        }

        private void UpdateSprite(bool enabled)
        {
            if (_image == null) return;
            if (enabled)
            {
                if (OnSprite != null) _image.sprite = OnSprite;
            }
            else
            {
                if (OffSprite != null) _image.sprite = OffSprite;
            }
        }

        private static bool GetSaved(string key, bool def)
        {
            return PlayerPrefs.GetInt(key, def ? 1 : 0) != 0;
        }

        private static void Save(string key, bool on)
        {
            PlayerPrefs.SetInt(key, on ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
