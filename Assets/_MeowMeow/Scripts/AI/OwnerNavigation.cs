using UnityEngine;
using UnityEngine.AI;

namespace MeowMeow
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class OwnerNavigation : MonoBehaviour
    {
        [Min(0.05f)]
        [SerializeField] float arrivalTolerance = 0.3f;
        [Min(0.1f)]
        [SerializeField] float snapDistance = 2.5f;

        [SerializeField] float lookTurnSpeed = 150f;

        NavMeshAgent agent;
        float destinationSetTime;
        float lookBaseYaw;
        float lookTime;

        public bool IsOnNavMesh => agent.isOnNavMesh;

        public Vector3 Destination { get; private set; }
        public bool HasDestination { get; private set; }

        void Awake() => agent = GetComponent<NavMeshAgent>();

        public static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        public bool TryMoveTo(Vector3 target, float speed)
        {
            if (!agent.isOnNavMesh) return false;

            Vector3 flatTarget = new Vector3(target.x, transform.position.y, target.z);

            if (!NavMesh.SamplePosition(flatTarget, out NavMeshHit hit, snapDistance, NavMesh.AllAreas))
                return false;

            agent.speed = speed;
            agent.isStopped = false;
            if (!agent.SetDestination(hit.position)) return false;

            Destination = hit.position;
            HasDestination = true;
            destinationSetTime = Time.time;
            return true;
        }

        public bool HasArrived
        {
            get
            {
                if (!agent.isOnNavMesh) return true;

                if (Time.time - destinationSetTime < 0.1f) return false;
                if (agent.pathPending) return false;
                if (agent.pathStatus == NavMeshPathStatus.PathInvalid) return true;

                return agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, arrivalTolerance);
            }
        }

        public void Stop()
        {
            HasDestination = false;
            if (!agent.isOnNavMesh) return;

            agent.isStopped = true;
            agent.ResetPath();
        }

        public bool TryGetRandomPointAround(Vector3 center, float radius, out Vector3 point)
        {
            Vector2 offset = Random.insideUnitCircle * radius;
            Vector3 candidate = new Vector3(center.x + offset.x, transform.position.y, center.z + offset.y);

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, snapDistance, NavMesh.AllAreas))
            {
                point = hit.position;
                return true;
            }

            point = center;
            return false;
        }

        public void FaceTowards(Vector3 worldPoint, float dt)
        {
            Vector3 direction = worldPoint - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;

            Quaternion target = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, lookTurnSpeed * 2f * dt);
        }

        public void BeginLookAround()
        {
            lookBaseYaw = transform.eulerAngles.y;
            lookTime = 0f;
        }

        public void LookAround(float dt, float amplitude, float period)
        {
            lookTime += dt;
            float yaw = lookBaseYaw + Mathf.Sin(lookTime * Mathf.PI * 2f / period) * amplitude;

            Quaternion target = Quaternion.Euler(0f, yaw, 0f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, lookTurnSpeed * dt);
        }
    }
}
