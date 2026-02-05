using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using Beebyte.Obfuscator;

namespace SkyDuet.Audio
{
    // Central audio orchestrator: music + SFX routed via AudioMixer
    [DoNotObfuscate]
    public class AudioService : MonoBehaviour
    {
        public static AudioService Instance { get; private set; }

        [Header("Mixer")]
        public AudioMixer Mixer;
        public AudioMixerGroup MusicGroup;
        public AudioMixerGroup SfxGroup;
        public AudioMixerGroup EngineGroup;
        [Tooltip("Exposed mixer parameter for music volume (dB)")] public string MusicVolumeParam = "MusicVolume";
        [Tooltip("Exposed mixer parameter for sfx volume (dB)")] public string SfxVolumeParam = "SFXVolume";
        [Header("Engine")]
        [Tooltip("If true, engine follows the SFX toggle (muted when SFX is off).")]
        public bool EngineFollowsSfx = true;
        [Tooltip("Optional exposed mixer parameter for engine volume (dB). Leave empty to use SFXVolumeParam.")]
        public string EngineVolumeParam = "";

        [Header("Music")]
        public float MusicFadeSeconds = 0.6f;
        [Range(0f, 1f)] public float MusicLevel = 1f; // scalar applied to music sources

        [Header("SFX Pool")] public int InitialSfxSources = 8;

        private AudioSource _musicA;
        private AudioSource _musicB;
        private bool _musicAActive;
        private readonly List<AudioSource> _sfxPool = new();
        private Transform _sfxRoot;
        private bool _musicEnabled = true;
        private bool _sfxEnabled = true;
        private readonly List<AudioSource> _engineSources = new();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Music players
            _musicA = CreateSource("MusicA", MusicGroup, loop: true);
            _musicB = CreateSource("MusicB", MusicGroup, loop: true);
            _musicA.volume = 0f; _musicB.volume = 0f;

            // SFX pool root
            var go = new GameObject("SFXRoot"); go.transform.SetParent(transform);
            _sfxRoot = go.transform;
            for (int i = 0; i < Mathf.Max(1, InitialSfxSources); i++)
                _sfxPool.Add(CreateSource($"SFX_{i}", SfxGroup, loop: false, parent: _sfxRoot));

            // Load persisted toggles
            _musicEnabled = PlayerPrefs.GetInt("MusicEnabled", 1) != 0;
            _sfxEnabled = PlayerPrefs.GetInt("SFXEnabled", 1) != 0;
            ApplyMixerToggles();
        }

        private AudioSource CreateSource(string name, AudioMixerGroup group, bool loop, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent == null) parent = transform;
            go.transform.SetParent(parent);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.outputAudioMixerGroup = group;
            return src;
        }

        private void ApplyMixerToggles()
        {
            if (Mixer != null)
            {
                if (!string.IsNullOrEmpty(MusicVolumeParam)) Mixer.SetFloat(MusicVolumeParam, _musicEnabled ? 0f : -80f);
                if (!string.IsNullOrEmpty(SfxVolumeParam)) Mixer.SetFloat(SfxVolumeParam, _sfxEnabled ? 0f : -80f);
                // Apply engine mixer param if provided; otherwise it will follow SFXVolumeParam via routing
                string engineParam = string.IsNullOrEmpty(EngineVolumeParam) ? null : EngineVolumeParam;
                if (!string.IsNullOrEmpty(engineParam))
                {
                    Mixer.SetFloat(engineParam, _sfxEnabled ? 0f : -80f);
                }
            }
            // Also mute sources as a fallback in case mixer params aren't set
            if (_musicA != null) _musicA.mute = !_musicEnabled;
            if (_musicB != null) _musicB.mute = !_musicEnabled;
            for (int i = 0; i < _sfxPool.Count; i++) if (_sfxPool[i] != null) _sfxPool[i].mute = !_sfxEnabled;
            if (EngineFollowsSfx)
            {
                // Clean nulls and apply mute flag to engine sources
                for (int i = _engineSources.Count - 1; i >= 0; i--)
                {
                    var e = _engineSources[i];
                    if (e == null) { _engineSources.RemoveAt(i); continue; }
                    e.mute = !_sfxEnabled;
                }
            }
        }

        public void SetMusicEnabled(bool enabled)
        {
            _musicEnabled = enabled;
            PlayerPrefs.SetInt("MusicEnabled", _musicEnabled ? 1 : 0);
            ApplyMixerToggles();
        }
        public void ToggleMusicEnabled() => SetMusicEnabled(!_musicEnabled);
        public bool IsMusicEnabled() => _musicEnabled;

        public void SetSfxEnabled(bool enabled)
        {
            _sfxEnabled = enabled;
            PlayerPrefs.SetInt("SFXEnabled", _sfxEnabled ? 1 : 0);
            ApplyMixerToggles();
        }
        public bool IsSfxEnabled() => _sfxEnabled;

        public void PlayMusic(AudioClip clip, bool loop = true, float? fade = null)
        {
            if (clip == null) return;
            var from = _musicAActive ? _musicA : _musicB;
            var to = _musicAActive ? _musicB : _musicA;
            _musicAActive = !_musicAActive;
            to.clip = clip;
            to.loop = loop;
            to.Play();
            StartCoroutine(Crossfade(from, to, Mathf.Max(0f, fade ?? MusicFadeSeconds)));
        }

        public void StopMusic(float? fade = null)
        {
            var a = _musicA; var b = _musicB;
            float dur = Mathf.Max(0f, fade ?? MusicFadeSeconds);
            StartCoroutine(FadeOutAndStop(a, dur));
            StartCoroutine(FadeOutAndStop(b, dur));
        }

        private IEnumerator Crossfade(AudioSource from, AudioSource to, float seconds)
        {
            if (seconds <= 0f)
            {
                if (from != null) { from.volume = 0f; from.Stop(); }
                if (to != null) to.volume = Mathf.Clamp01(MusicLevel);
                yield break;
            }
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / seconds);
                if (from != null) from.volume = (1f - k) * Mathf.Clamp01(MusicLevel);
                if (to != null) to.volume = k * Mathf.Clamp01(MusicLevel);
                yield return null;
            }
            if (from != null) { from.volume = 0f; from.Stop(); }
            if (to != null) to.volume = Mathf.Clamp01(MusicLevel);
        }

        private IEnumerator FadeOutAndStop(AudioSource src, float seconds)
        {
            if (src == null) yield break;
            float start = src.volume;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / seconds);
                src.volume = Mathf.Lerp(start, 0f, k);
                yield return null;
            }
            src.volume = 0f; src.Stop();
        }

        public void PlaySfx(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null) return;
            var src = GetFreeSfxSource();
            src.outputAudioMixerGroup = SfxGroup != null ? SfxGroup : src.outputAudioMixerGroup;
            src.pitch = Mathf.Clamp(pitch, 0.1f, 3f);
            src.volume = Mathf.Clamp01(volume);
            src.clip = clip;
            src.loop = false;
            src.Play();
        }

        public AudioSource CreateEngineSource(Transform parent)
        {
            var src = parent.gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            if (EngineGroup != null) src.outputAudioMixerGroup = EngineGroup;
            // Respect current SFX toggle if configured to follow
            if (EngineFollowsSfx) src.mute = !_sfxEnabled;
            _engineSources.Add(src);
            return src;
        }

        public void SetMusicLevel(float level01)
        {
            MusicLevel = Mathf.Clamp01(level01);
            // Apply immediately to current music sources, preserving their relative crossfade positions
            if (_musicA != null && _musicA.isPlaying)
            {
                // Normalize current fade factor roughly and rescale
                float kA = Mathf.Clamp01(_musicA.volume);
                _musicA.volume = kA * MusicLevel;
            }
            if (_musicB != null && _musicB.isPlaying)
            {
                float kB = Mathf.Clamp01(_musicB.volume);
                _musicB.volume = kB * MusicLevel;
            }
        }

        private AudioSource GetFreeSfxSource()
        {
            for (int i = 0; i < _sfxPool.Count; i++)
            {
                var s = _sfxPool[i];
                if (s != null && !s.isPlaying) return s;
            }
            var extra = CreateSource($"SFX_{_sfxPool.Count}", SfxGroup, loop: false, parent: _sfxRoot);
            _sfxPool.Add(extra);
            return extra;
        }
    }
}
