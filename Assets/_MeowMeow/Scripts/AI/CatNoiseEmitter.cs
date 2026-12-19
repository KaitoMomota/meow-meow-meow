using UnityEngine;

namespace MeowMeow
{
    [RequireComponent(typeof(CatController))]
    public class CatNoiseEmitter : MonoBehaviour
    {
        [Min(0f)]
        [SerializeField] float sprintNoiseRadius = 4f;
        [Min(0.05f)]
        [SerializeField] float stepInterval = 0.35f;
        [Min(0f)]
        [SerializeField] float sprintMargin = 0.5f;

        CatController cat;
        float nextStepTime;

        void Awake() => cat = GetComponent<CatController>();

        void Update()
        {
            bool sprinting = cat.IsSprinting && cat.IsGrounded && cat.PlanarSpeed > cat.WalkSpeed + sprintMargin;
            if (!sprinting || Time.time < nextStepTime) return;

            nextStepTime = Time.time + stepInterval;
            NoiseBus.Emit(transform.position, sprintNoiseRadius, gameObject);
        }
    }
}
