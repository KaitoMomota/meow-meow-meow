using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeowMeow
{
    public enum SoundCategory { Sfx, Ui, Stinger }

    [CreateAssetMenu(menuName = "Meow/Sound Bank", fileName = "MeowSounds")]
    public class SoundBank : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string id;
            public AudioClip[] clips = new AudioClip[0];
            [Range(0f, 1f)] public float volume = 1f;
            public Vector2 pitch = new Vector2(0.95f, 1.05f);
            public SoundCategory category = SoundCategory.Sfx;
            public bool spatial;
            [Min(0f)] public float minInterval = 0.03f;
            public bool duckMusic;
        }

        [Range(0f, 1f)] [SerializeField] float sfxVolume = 1f;
        [Range(0f, 1f)] [SerializeField] float uiVolume = 0.7f;
        [Range(0f, 1f)] [SerializeField] float stingerVolume = 0.85f;

        [SerializeField] float minDistance = 1.5f;
        [SerializeField] float maxDistance = 22f;

        [Range(0f, 1f)] [SerializeField] float duckLevel = 0.3f;
        [Min(0.05f)] [SerializeField] float duckRelease = 1.4f;

        [SerializeField] List<Entry> entries = new List<Entry>();

        Dictionary<string, Entry> lookup;

        public float MinDistance => minDistance;
        public float MaxDistance => maxDistance;
        public float DuckLevel => duckLevel;
        public float DuckRelease => duckRelease;
        public List<Entry> Entries => entries;

        public float CategoryVolume(SoundCategory category)
        {
            switch (category)
            {
                case SoundCategory.Ui: return uiVolume;
                case SoundCategory.Stinger: return stingerVolume;
                default: return sfxVolume;
            }
        }

        public Entry Find(string id)
        {
            if (lookup == null || lookup.Count != entries.Count)
            {
                lookup = new Dictionary<string, Entry>();
                foreach (Entry e in entries)
                    if (!string.IsNullOrEmpty(e.id)) lookup[e.id] = e;
            }
            return lookup.TryGetValue(id, out Entry entry) ? entry : null;
        }

        void OnValidate() => lookup = null;
    }
}
