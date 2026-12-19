using UnityEngine;

namespace MeowMeow
{
    [CreateAssetMenu(menuName = "Meow/Chaos Settings", fileName = "ChaosSettings")]
    public class ChaosSettings : ScriptableObject
    {
        [SerializeField] AudioClip breakSound;
        [Range(0f, 1f)]
        [SerializeField] float volume = 1f;
        [SerializeField] Vector2 pitchRange = new Vector2(0.9f, 1.1f);
        [Min(1)]
        [SerializeField] int audioVoices = 8;
        [SerializeField] float soundMinDistance = 3f;
        [SerializeField] float soundMaxDistance = 30f;

        [SerializeField] ParticleSystem breakFxPrefab;
        [Min(0.5f)]
        [SerializeField] float fxLifetime = 3f;

        public AudioClip BreakSound => breakSound;
        public float Volume => volume;
        public Vector2 PitchRange => pitchRange;
        public int AudioVoices => audioVoices;
        public float SoundMinDistance => soundMinDistance;
        public float SoundMaxDistance => soundMaxDistance;
        public ParticleSystem BreakFxPrefab => breakFxPrefab;
        public float FxLifetime => fxLifetime;

#if UNITY_EDITOR

        public void EditorSetBreakFx(ParticleSystem fx) => breakFxPrefab = fx;
#endif
    }
}
