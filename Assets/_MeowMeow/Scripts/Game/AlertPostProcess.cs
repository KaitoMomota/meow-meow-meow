using UnityEngine;
using UnityEngine.Rendering;

namespace MeowMeow
{
    [RequireComponent(typeof(Volume))]
    public class AlertPostProcess : MonoBehaviour
    {
        [Range(0f, 1f)]
        [SerializeField] float suspicionLevel = 0.5f;
        [Range(0f, 1f)]
        [SerializeField] float investigateLevel = 0.3f;
        [Range(0f, 1f)]
        [SerializeField] float searchLevel = 0.55f;
        [Range(0f, 1f)]
        [SerializeField] float chaseLevel = 1f;

        [SerializeField] float riseSpeed = 3f;
        [SerializeField] float fallSpeed = 1.2f;

        [Range(0f, 0.5f)]
        [SerializeField] float chasePulse = 0.15f;
        [SerializeField] float pulseSpeed = 7f;

        Volume volume;
        OwnerController owner;
        OwnerPerception perception;
        float nextSearchTime;

        void Awake()
        {
            volume = GetComponent<Volume>();
            volume.weight = 0f;
        }

        void Update()
        {
            if (owner == null && Time.unscaledTime >= nextSearchTime)
            {
                nextSearchTime = Time.unscaledTime + 1f;
                owner = FindFirstObjectByType<OwnerController>();
                perception = owner != null ? owner.GetComponent<OwnerPerception>() : null;
            }

            float target = owner != null ? ComputeAlert() : 0f;

            float speed = target > volume.weight ? riseSpeed : fallSpeed;
            volume.weight = Mathf.MoveTowards(volume.weight, target, speed * Time.unscaledDeltaTime);
        }

        float ComputeAlert()
        {
            float suspicion = perception != null ? perception.Vigilance * suspicionLevel : 0f;

            switch (owner.State)
            {
                case OwnerState.Chase:

                    float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed);
                    return chaseLevel * (1f - chasePulse + chasePulse * beat);
                case OwnerState.Search:
                    return Mathf.Max(searchLevel, suspicion);
                case OwnerState.Investigate:
                    return Mathf.Max(investigateLevel, suspicion);
                case OwnerState.Caught:
                    return 0f;
                default:
                    return suspicion;
            }
        }
    }
}
