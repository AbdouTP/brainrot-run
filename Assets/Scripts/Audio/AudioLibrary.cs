using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrainrotRun
{
    [Serializable]
    public class SoundEntry
    {
        public string id;
        public AudioClip[] clips;
        [Range(0f, 1.5f)] public float volume = 1f;
        public float pitchMin = 1f;
        public float pitchMax = 1f;
        [Tooltip("Minimum seconds between two plays of this sound.")]
        public float cooldown = 0.03f;
    }

    /// <summary>All music and sound effects, editable in the Inspector.</summary>
    [CreateAssetMenu(fileName = "AudioLibrary", menuName = "BRAINROT RUN/Audio Library")]
    public class AudioLibrary : ScriptableObject
    {
        public AudioClip menuMusic;
        public AudioClip gameMusic;
        [Range(0f, 1f)] public float musicVolume = 0.55f;
        public List<SoundEntry> sounds = new List<SoundEntry>();

        private Dictionary<string, SoundEntry> _map;

        public SoundEntry Get(string id)
        {
            if (_map == null)
            {
                _map = new Dictionary<string, SoundEntry>();
                foreach (var s in sounds)
                    if (s != null && !string.IsNullOrEmpty(s.id)) _map[s.id] = s;
            }
            SoundEntry e;
            return _map.TryGetValue(id, out e) ? e : null;
        }

        private void OnValidate()
        {
            _map = null;
        }
    }
}
