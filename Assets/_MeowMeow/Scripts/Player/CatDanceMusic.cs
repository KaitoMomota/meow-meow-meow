using UnityEngine;

namespace MeowMeow
{
    [RequireComponent(typeof(CatController), typeof(CatChaosTracker))]
    public class CatDanceMusic : MonoBehaviour
    {
        [SerializeField] DanceMusic music;

        public int ChaosSinceLastCaught => chaos != null ? chaos.ChaosSinceLastCaught : 0;
        public bool AttractsOwner => chaos != null && chaos.IsGuilty;

        CatController cat;
        CatChaosTracker chaos;
        AudioSource source;
        int nextTrack;
        float targetVolume;
        float fadeVolume;
        float nextNoiseTime;

        void Awake()
        {
            cat = GetComponent<CatController>();
            chaos = GetComponent<CatChaosTracker>();

            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.volume = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 2f;
            source.maxDistance = 25f;
        }

        void OnEnable()
        {
            cat.DancingChanged += OnDancingChanged;
            ChaosEvents.CatCaught += OnCatCaught;
        }

        void OnDisable()
        {
            cat.DancingChanged -= OnDancingChanged;
            ChaosEvents.CatCaught -= OnCatCaught;
            if (source != null) source.Stop();
        }

        void OnCatCaught(CatCaughtInfo info) => cat.StopDancing();

        void OnDancingChanged(bool dancing)
        {
            if (dancing) StartMusic();
            else targetVolume = 0f;
        }

        void StartMusic()
        {
            nextNoiseTime = Time.time;

            if (music == null || music.TrackCount == 0) return;

            int index = nextTrack % music.TrackCount;
            nextTrack = (index + 1) % music.TrackCount;

            AudioClip clip = music.GetTrack(index);
            if (clip == null) return;

            source.clip = clip;
            source.spatialBlend = music.SpatialBlend;
            source.volume = 0f;
            fadeVolume = 0f;
            source.Play();
            targetVolume = music.Volume;
        }

        void Update()
        {
            float fade = music != null && music.FadeTime > 0f ? music.Volume / music.FadeTime : float.MaxValue;
            fadeVolume = Mathf.MoveTowards(fadeVolume, targetVolume, fade * Time.unscaledDeltaTime);
            source.volume = fadeVolume * MeowAudio.MusicDuck;
            if (targetVolume <= 0f && source.isPlaying && fadeVolume <= 0f)
                source.Stop();

            if (!cat.IsDancing || music == null || !AttractsOwner || Time.time < nextNoiseTime) return;

            nextNoiseTime = Time.time + music.NoiseInterval;
            NoiseBus.Emit(transform.position, music.NoiseRadius, gameObject);
        }
    }
}
