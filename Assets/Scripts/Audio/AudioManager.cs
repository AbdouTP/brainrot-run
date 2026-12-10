using System.Collections.Generic;
using UnityEngine;

namespace BrainrotRun
{
    /// <summary>
    /// Music with cross-fade, pooled sound effects, global volume and mute
    /// (saved in SaveData). Sounds are referenced by id from the AudioLibrary.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private const int SfxVoices = 10;
        private AudioSource[] _music = new AudioSource[2];
        private int _activeMusic;
        private readonly List<AudioSource> _sfx = new List<AudioSource>();
        private int _nextSfx;
        private readonly Dictionary<string, float> _lastPlayed = new Dictionary<string, float>();
        private AudioClip _currentMusic;
        private float _musicFade = 1f;
        private float _fadeSpeed = 1f;
        private float _duck = 1f;

        private AudioLibrary Library => GameDatabase.Instance != null ? GameDatabase.Instance.audio : null;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            for (int i = 0; i < 2; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.loop = true;
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                s.priority = 0;
                _music[i] = s;
            }
            for (int i = 0; i < SfxVoices; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                _sfx.Add(s);
            }
        }

        // ------------------------------------------------------------ settings
        public float MusicVolume
        {
            get => SaveManager.Data.musicVolume;
            set { SaveManager.Data.musicVolume = Mathf.Clamp01(value); SaveManager.Save(); }
        }

        public float SfxVolume
        {
            get => SaveManager.Data.sfxVolume;
            set { SaveManager.Data.sfxVolume = Mathf.Clamp01(value); SaveManager.Save(); }
        }

        public bool Muted
        {
            get => SaveManager.Data.muted;
            set { SaveManager.Data.muted = value; SaveManager.Save(); }
        }

        /// <summary>Temporarily lowers the music (e.g. on the pause menu).</summary>
        public void SetDuck(bool ducked) => _duck = ducked ? 0.45f : 1f;

        // ------------------------------------------------------------ music
        public void PlayMenuMusic() { var l = Library; if (l != null) PlayMusic(l.menuMusic); }
        public void PlayGameMusic() { var l = Library; if (l != null) PlayMusic(l.gameMusic); }

        public void PlayMusic(AudioClip clip, float fadeTime = 0.8f)
        {
            if (clip == null || clip == _currentMusic) return;
            _currentMusic = clip;
            _activeMusic = 1 - _activeMusic;
            var src = _music[_activeMusic];
            src.clip = clip;
            src.volume = 0f;
            src.Play();
            _musicFade = 0f;
            _fadeSpeed = 1f / Mathf.Max(0.05f, fadeTime);
        }

        public void StopMusic()
        {
            _currentMusic = null;
            foreach (var m in _music) m.Stop();
        }

        private void Update()
        {
            var lib = Library;
            float baseVol = (Muted ? 0f : MusicVolume) * (lib != null ? lib.musicVolume : 0.55f) * _duck;
            _musicFade = Mathf.MoveTowards(_musicFade, 1f, _fadeSpeed * Time.unscaledDeltaTime);
            var active = _music[_activeMusic];
            var other = _music[1 - _activeMusic];
            active.volume = baseVol * _musicFade;
            other.volume = baseVol * (1f - _musicFade);
            if (_musicFade >= 1f && other.isPlaying) other.Stop();
        }

        // ------------------------------------------------------------ sfx
        public static void Play(string id, float volumeScale = 1f, float pitchOverride = -1f)
        {
            if (Instance != null) Instance.PlaySfx(id, volumeScale, pitchOverride);
        }

        public void PlaySfx(string id, float volumeScale = 1f, float pitchOverride = -1f)
        {
            if (Muted || SfxVolume <= 0f) return;
            var lib = Library;
            var e = lib != null ? lib.Get(id) : null;
            if (e == null || e.clips == null || e.clips.Length == 0) return;
            float now = Time.unscaledTime;
            float last;
            if (_lastPlayed.TryGetValue(id, out last) && now - last < e.cooldown) return;
            _lastPlayed[id] = now;
            var clip = e.clips[Random.Range(0, e.clips.Length)];
            float pitch = pitchOverride > 0f ? pitchOverride : Random.Range(e.pitchMin, e.pitchMax);
            PlayClip(clip, e.volume * volumeScale, pitch);
        }

        public void PlayClip(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null || Muted) return;
            var src = _sfx[_nextSfx];
            _nextSfx = (_nextSfx + 1) % _sfx.Count;
            src.pitch = pitch;
            src.PlayOneShot(clip, Mathf.Clamp01(volume) * SfxVolume);
        }

        public static void PlayVoice(CharacterData c)
        {
            if (Instance != null && c != null && c.voice != null) Instance.PlayClip(c.voice, 0.9f, 1f);
        }
    }
}
