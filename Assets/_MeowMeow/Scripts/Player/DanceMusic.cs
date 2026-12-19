using UnityEngine;

namespace MeowMeow
{
    [CreateAssetMenu(menuName = "Meow/Dance Music", fileName = "DanceMusic")]
    public class DanceMusic : ScriptableObject
    {
        [SerializeField] AudioClip[] tracks = new AudioClip[0];

        [Range(0f, 1f)]
        [SerializeField] float volume = 0.8f;
        [Range(0f, 1f)]
        [SerializeField] float spatialBlend = 0.6f;
        [Min(0f)]
        [SerializeField] float fadeTime = 0.3f;

        [Min(0f)]
        [SerializeField] float noiseRadius = 12f;
        [Min(0.1f)]
        [SerializeField] float noiseInterval = 1f;

        public int TrackCount => tracks != null ? tracks.Length : 0;
        public AudioClip GetTrack(int index) => TrackCount > 0 ? tracks[Mathf.Clamp(index, 0, TrackCount - 1)] : null;
        public float Volume => volume;
        public float SpatialBlend => spatialBlend;
        public float FadeTime => fadeTime;
        public float NoiseRadius => noiseRadius;
        public float NoiseInterval => noiseInterval;
    }
}
