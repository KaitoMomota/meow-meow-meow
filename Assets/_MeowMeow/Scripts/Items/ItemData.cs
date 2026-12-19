using UnityEngine;

namespace MeowMeow
{
    [CreateAssetMenu(menuName = "Meow/Item Data", fileName = "NewItem")]
    public class ItemData : ScriptableObject
    {
        public const float MaxBreakSpeed = 6f;

        public const float MinBreakSpeed = 1f;

        [SerializeField] string displayName = "Objet";
        [SerializeField] Color tint = Color.white;

        [Min(0)]
        [SerializeField] int value = 50;
        [Min(0f)]
        [SerializeField] float noiseRadius = 8f;
        [Range(0f, 1f)]
        [SerializeField] float fragility = 0.8f;
        [SerializeField] bool destroyOnBreak = true;

        [SerializeField] AudioClip breakSoundOverride;
        [SerializeField] AudioClip[] breakVariants = new AudioClip[0];
        [Range(0f, 1f)]
        [SerializeField] float soundVolume = 1f;
        [Min(0.1f)]
        [SerializeField] float fxScale = 1f;

        public string DisplayName => displayName;
        public Color Tint => tint;
        public int Value => value;
        public float NoiseRadius => noiseRadius;
        public float Fragility => fragility;
        public bool DestroyOnBreak => destroyOnBreak;
        public AudioClip BreakSoundOverride => breakSoundOverride;

        public AudioClip PickBreakSound()
        {
            if (breakVariants != null && breakVariants.Length > 0)
                return breakVariants[Random.Range(0, breakVariants.Length)];
            return breakSoundOverride;
        }
        public float SoundVolume => soundVolume;
        public float FxScale => fxScale;

        public float BreakSpeed => Mathf.Lerp(MaxBreakSpeed, MinBreakSpeed, fragility);
    }
}
