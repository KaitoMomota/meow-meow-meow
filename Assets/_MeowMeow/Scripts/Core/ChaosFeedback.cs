using UnityEngine;

namespace MeowMeow
{
    public class ChaosFeedback : MonoBehaviour
    {
        [SerializeField] ChaosSettings settings;

        AudioSource[] voices;
        int nextVoice;

        void Awake()
        {
            if (settings == null) return;

            int count = Mathf.Max(1, settings.AudioVoices);
            voices = new AudioSource[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject($"Voice_{i}");
                go.transform.SetParent(transform, false);

                AudioSource source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = settings.SoundMinDistance;
                source.maxDistance = Mathf.Max(settings.SoundMinDistance + 0.1f, settings.SoundMaxDistance);
                voices[i] = source;
            }
        }

        void OnEnable() => ChaosEvents.ItemBroken += OnItemBroken;
        void OnDisable() => ChaosEvents.ItemBroken -= OnItemBroken;

        void OnItemBroken(ItemBrokenInfo info)
        {
            if (settings == null) return;
            PlaySound(info);
            SpawnFx(info);
        }

        void PlaySound(ItemBrokenInfo info)
        {
            if (voices == null) return;

            AudioClip clip = info.Data != null ? info.Data.PickBreakSound() : null;
            if (clip == null) clip = settings.BreakSound;
            if (clip == null) return;

            AudioSource source = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;

            source.transform.position = info.Position;
            source.clip = clip;
            source.pitch = Random.Range(settings.PitchRange.x, settings.PitchRange.y);
            float impact = Mathf.Clamp(info.ImpactSpeed / 5f, 0.6f, 1.15f);
            source.volume = settings.Volume * impact * (info.Data != null ? info.Data.SoundVolume : 1f);
            source.Play();
        }

        void SpawnFx(ItemBrokenInfo info)
        {
            if (settings.BreakFxPrefab == null) return;

            ParticleSystem fx = Instantiate(settings.BreakFxPrefab, info.Position + Vector3.up * 0.02f, Quaternion.identity);

            float scale = info.Data != null ? info.Data.FxScale : 1f;
            fx.transform.localScale = Vector3.one * scale;

            Color tint = info.Data != null ? info.Data.Tint : Color.white;
            foreach (ParticleSystem ps in fx.GetComponentsInChildren<ParticleSystem>(true))
            {
                bool isDust = ps.gameObject.name.StartsWith("Dust");
                ParticleSystem.MainModule main = ps.main;
                main.startColor = isDust ? Color.Lerp(tint, Color.white, 0.7f) : tint;
            }

            fx.Play(true);
            Destroy(fx.gameObject, settings.FxLifetime);
        }
    }
}
