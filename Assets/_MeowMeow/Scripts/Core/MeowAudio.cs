using System.Collections.Generic;
using UnityEngine;

namespace MeowMeow
{
    public class MeowAudio : MonoBehaviour
    {
        const string BankPath = "MeowSounds";
        const int PoolSize = 24;

        static MeowAudio instance;
        static bool quitting;

        public static float MusicDuck { get; private set; } = 1f;

        SoundBank bank;
        AudioSource[] pool;
        int next;
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        readonly Dictionary<string, int> lastVariant = new Dictionary<string, int>();
        float duckHold;

        static MeowAudio Instance
        {
            get
            {
                if (instance == null && !quitting)
                {
                    var go = new GameObject("MeowAudio");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<MeowAudio>();
                }
                return instance;
            }
        }

        public static AudioSource Play(string id) => Instance != null ? Instance.PlayInternal(id, null, 1f, 1f) : null;
        public static AudioSource PlayAt(string id, Vector3 position, float volumeScale = 1f, float pitchScale = 1f) =>
            Instance != null ? Instance.PlayInternal(id, position, volumeScale, pitchScale) : null;
        public static AudioSource Play(string id, float volumeScale, float pitchScale) =>
            Instance != null ? Instance.PlayInternal(id, null, volumeScale, pitchScale) : null;

        void Awake()
        {
            bank = Resources.Load<SoundBank>(BankPath);

            pool = new AudioSource[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var child = new GameObject("Voice_" + i);
                child.transform.SetParent(transform, false);
                AudioSource source = child.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.rolloffMode = AudioRolloffMode.Logarithmic;
                pool[i] = source;
            }
        }

        AudioSource PlayInternal(string id, Vector3? position, float volumeScale, float pitchScale)
        {
            if (bank == null) return null;
            SoundBank.Entry entry = bank.Find(id);
            if (entry == null || entry.clips == null || entry.clips.Length == 0) return null;

            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(id, out float last) && now - last < entry.minInterval) return null;
            lastPlayed[id] = now;

            AudioClip clip = PickVariant(id, entry.clips);
            if (clip == null) return null;

            AudioSource source = NextSource();
            bool spatial = entry.spatial && position.HasValue;

            source.transform.position = position ?? Vector3.zero;
            source.clip = clip;
            source.volume = entry.volume * bank.CategoryVolume(entry.category) * volumeScale;
            source.pitch = Random.Range(entry.pitch.x, entry.pitch.y) * pitchScale;
            source.spatialBlend = spatial ? 1f : 0f;
            source.minDistance = bank.MinDistance;
            source.maxDistance = bank.MaxDistance;
            source.dopplerLevel = 0f;
            source.ignoreListenerPause = entry.category == SoundCategory.Ui;
            source.Play();

            if (entry.duckMusic)
            {
                MusicDuck = bank.DuckLevel;
                duckHold = clip.length * 0.6f;
            }
            return source;
        }

        AudioClip PickVariant(string id, AudioClip[] clips)
        {
            if (clips.Length == 1) return clips[0];
            int previous = lastVariant.TryGetValue(id, out int p) ? p : -1;
            int index = Random.Range(0, clips.Length - 1);
            if (index >= previous && previous >= 0) index++;
            lastVariant[id] = index;
            return clips[index];
        }

        AudioSource NextSource()
        {
            for (int i = 0; i < pool.Length; i++)
            {
                AudioSource candidate = pool[(next + i) % pool.Length];
                if (!candidate.isPlaying)
                {
                    next = (next + i + 1) % pool.Length;
                    return candidate;
                }
            }
            AudioSource stolen = pool[next];
            next = (next + 1) % pool.Length;
            stolen.Stop();
            return stolen;
        }

        void Update()
        {
            if (duckHold > 0f)
            {
                duckHold -= Time.unscaledDeltaTime;
                return;
            }
            if (bank != null && MusicDuck < 1f)
                MusicDuck = Mathf.MoveTowards(MusicDuck, 1f, Time.unscaledDeltaTime / bank.DuckRelease);
        }

        void OnApplicationQuit() => quitting = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            quitting = false;
            MusicDuck = 1f;
        }
    }
}
