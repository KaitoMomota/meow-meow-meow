using UnityEngine;
using UnityEngine.AI;

namespace MeowMeow
{
    [RequireComponent(typeof(OwnerController), typeof(NavMeshAgent))]
    public class OwnerSounds : MonoBehaviour
    {
        [SerializeField] float walkStepDistance = 0.8f;
        [SerializeField] float runStepDistance = 1.5f;
        [SerializeField] float chaseStepVolume = 1.3f;

        OwnerController owner;
        NavMeshAgent agent;
        float walked;

        void Awake()
        {
            owner = GetComponent<OwnerController>();
            agent = GetComponent<NavMeshAgent>();
        }

        void Update()
        {
            Vector3 velocity = agent.velocity;
            velocity.y = 0f;
            float speed = velocity.magnitude;
            if (speed < 0.2f) return;

            walked += speed * Time.deltaTime;
            float stride = Mathf.Lerp(walkStepDistance, runStepDistance, Mathf.InverseLerp(1.8f, 4.8f, speed));
            if (walked < stride) return;

            walked -= stride;
            float volume = owner.State == OwnerState.Chase ? chaseStepVolume : 1f;
            MeowAudio.PlayAt("owner_step", transform.position, volume);
        }
    }
}
