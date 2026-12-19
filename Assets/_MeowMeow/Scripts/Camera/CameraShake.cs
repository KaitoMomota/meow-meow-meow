using UnityEngine;

namespace MeowMeow
{
    [RequireComponent(typeof(ThirdPersonCamera))]
    public class CameraShake : MonoBehaviour
    {
        [SerializeField] float maxOffset = 0.18f;
        [SerializeField] float maxRoll = 3f;
        [SerializeField] float frequency = 22f;
        [Min(0.1f)]
        [SerializeField] float decayPerSecond = 1.6f;

        [Range(0f, 1f)]
        [SerializeField] float breakTrauma = 0.3f;
        [Min(1f)]
        [SerializeField] float breakRange = 14f;

        [Range(0f, 1f)]
        [SerializeField] float caughtTrauma = 0.9f;

        public float Intensity { get; set; } = 1f;

        ThirdPersonCamera followCamera;
        float trauma;
        float seed;

        void Awake()
        {
            followCamera = GetComponent<ThirdPersonCamera>();
            seed = Random.value * 100f;
        }

        void OnEnable()
        {
            ChaosEvents.ItemBroken += OnItemBroken;
            ChaosEvents.CatCaught += OnCatCaught;
        }

        void OnDisable()
        {
            ChaosEvents.ItemBroken -= OnItemBroken;
            ChaosEvents.CatCaught -= OnCatCaught;
            Clear();
        }

        public void AddTrauma(float amount) => trauma = Mathf.Clamp01(trauma + amount);

        void OnItemBroken(ItemBrokenInfo info)
        {
            float distance = Vector3.Distance(info.Position, transform.position);
            float falloff = 1f - Mathf.Clamp01(distance / breakRange);

            float value = info.Data != null ? info.Data.Value : 100f;
            float itemFactor = Mathf.Clamp(value / 100f, 0.5f, 1.5f);

            AddTrauma(breakTrauma * falloff * itemFactor);
        }

        void OnCatCaught(CatCaughtInfo info) => AddTrauma(caughtTrauma);

        void Update()
        {
            if (Time.timeScale == 0f)
            {
                Clear();
                return;
            }

            trauma = Mathf.Max(0f, trauma - decayPerSecond * Time.deltaTime);

            float shake = trauma * trauma * Intensity;
            float t = Time.time * frequency;

            followCamera.ShakeOffset = new Vector3(Noise(t, 0f), Noise(t, 1f), 0f) * (maxOffset * shake);
            followCamera.ShakeRoll = Noise(t, 2f) * maxRoll * shake;
        }

        float Noise(float t, float channel) => (Mathf.PerlinNoise(seed + t, channel * 17.3f) - 0.5f) * 2f;

        void Clear()
        {
            if (followCamera == null) return;
            followCamera.ShakeOffset = Vector3.zero;
            followCamera.ShakeRoll = 0f;
        }
    }
}
