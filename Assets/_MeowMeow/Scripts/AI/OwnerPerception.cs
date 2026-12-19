using System;
using UnityEngine;
using UnityEngine.AI;

namespace MeowMeow
{
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(NavMeshAgent))]
    public class OwnerPerception : MonoBehaviour
    {
        const float NeverSeen = 999f;

        [SerializeField] Transform cat;
        [SerializeField] Transform eye;

        [Min(0f)]
        [SerializeField] float hearingSensitivity = 1.6f;
        [SerializeField] bool useNavMeshDistance = true;
        [Min(0.1f)]
        [SerializeField] float noiseSnapDistance = 2.5f;

        [Range(10f, 360f)]
        [SerializeField] float viewAngle = 100f;
        [Min(0.5f)]
        [SerializeField] float viewDistance = 8f;
        [SerializeField] float catAimHeight = 0.25f;
        [SerializeField] LayerMask obstructionMask = ~0;

        [SerializeField] bool ignoreInnocentCat = true;

        [Min(0.05f)]
        [SerializeField] float timeToSpotNear = 0.35f;
        [Min(0.05f)]
        [SerializeField] float timeToSpotFar = 1.5f;
        [Min(0.1f)]
        [SerializeField] float decayTime = 3f;

        public event Action<NoiseInfo> NoiseHeard;

        public Transform Cat => cat;

        public float Vigilance { get; private set; }
        public bool IsCatSpotted => Vigilance >= 1f;

        public bool CanSeeCat { get; private set; }
        public float TimeSinceCatSeen { get; private set; } = NeverSeen;

        public Vector3 LastKnownCatPosition { get; private set; }
        public bool HasLastKnownCatPosition { get; private set; }

        public bool CatIsInnocent => ignoreInnocentCat && catChaos != null && !catChaos.IsGuilty;

        public Vector3 EyePosition => eye != null ? eye.position : transform.position + Vector3.up * 1.6f;

        NavMeshAgent agent;
        NavMeshPath path;
        readonly Vector3[] corners = new Vector3[32];
        readonly RaycastHit[] hits = new RaycastHit[16];
        float nextCatSearchTime;
        float suppressUntil;
        CatChaosTracker catChaos;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            path = new NavMeshPath();
        }

        void Start()
        {
            if (cat == null) FindCat();
            else catChaos = cat.GetComponentInParent<CatChaosTracker>();
        }

        void OnEnable() => NoiseBus.NoiseEmitted += OnNoiseEmitted;
        void OnDisable() => NoiseBus.NoiseEmitted -= OnNoiseEmitted;

        void Update()
        {
            if (cat == null && Time.time >= nextCatSearchTime)
            {
                nextCatSearchTime = Time.time + 1f;
                FindCat();
            }

            UpdateVision(Time.deltaTime);
        }

        void FindCat()
        {
            CatController controller = FindFirstObjectByType<CatController>();
            if (controller == null) return;
            cat = controller.transform;
            catChaos = controller.GetComponent<CatChaosTracker>();
        }

        public void SuppressCatDetection(float seconds)
        {
            suppressUntil = Mathf.Max(suppressUntil, Time.time + seconds);
        }

        public void ResetAwareness()
        {
            Vigilance = 0f;
            CanSeeCat = false;
            TimeSinceCatSeen = NeverSeen;
            HasLastKnownCatPosition = false;
        }

        void OnNoiseEmitted(NoiseInfo info)
        {
            if (CatIsInnocent && info.Source != null && cat != null && info.Source.transform == cat) return;

            float range = info.Radius * hearingSensitivity;

            if (OwnerNavigation.FlatDistance(transform.position, info.Position) > range) return;

            if (useNavMeshDistance && TryGetPathDistance(info.Position, out float pathDistance) && pathDistance > range)
                return;

            NoiseHeard?.Invoke(info);
        }

        bool TryGetPathDistance(Vector3 noisePosition, out float length)
        {
            length = 0f;
            if (!agent.isOnNavMesh) return false;

            if (!NavMesh.SamplePosition(noisePosition, out NavMeshHit hit, noiseSnapDistance, NavMesh.AllAreas))
                return false;

            if (!agent.CalculatePath(hit.position, path)) return false;
            if (path.status != NavMeshPathStatus.PathComplete) return false;

            int count = path.GetCornersNonAlloc(corners);
            for (int i = 0; i < count - 1; i++)
                length += Vector3.Distance(corners[i], corners[i + 1]);

            length += hit.distance;
            return true;
        }

        void UpdateVision(float dt)
        {
            bool seen = false;
            float distance = 0f;

            if (cat != null && Time.time >= suppressUntil && !CatIsInnocent)
            {
                Vector3 catPoint = cat.position + Vector3.up * catAimHeight;
                distance = Vector3.Distance(EyePosition, catPoint);

                seen = distance <= viewDistance
                       && IsInViewCone(catPoint)
                       && HasLineOfSight(EyePosition, catPoint);
            }

            CanSeeCat = seen;

            if (seen)
            {
                TimeSinceCatSeen = 0f;
                LastKnownCatPosition = cat.position;
                HasLastKnownCatPosition = true;

                float farness = Mathf.Clamp01(distance / viewDistance);
                float secondsToFill = Mathf.Lerp(timeToSpotNear, timeToSpotFar, farness);
                Vigilance = Mathf.Min(1f, Vigilance + dt / secondsToFill);
            }
            else
            {
                TimeSinceCatSeen += dt;
                Vigilance = Mathf.Max(0f, Vigilance - dt / decayTime);
            }
        }

        bool IsInViewCone(Vector3 point)
        {
            Vector3 toTarget = point - EyePosition;
            toTarget.y = 0f;

            if (toTarget.sqrMagnitude < 0.01f) return true;

            Vector3 forward = transform.forward;
            forward.y = 0f;
            return Vector3.Angle(forward, toTarget) <= viewAngle * 0.5f;
        }

        bool HasLineOfSight(Vector3 from, Vector3 to)
        {
            Vector3 toTarget = to - from;
            float distance = toTarget.magnitude;
            if (distance < 0.01f) return true;

            int count = Physics.RaycastNonAlloc(from, toTarget / distance, hits, distance - 0.1f,
                obstructionMask, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                if (hits[i].collider.attachedRigidbody != null) continue;

                return false;
            }
            return true;
        }

        void OnDrawGizmos()
        {
            Vector3 origin = EyePosition;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) return;
            forward.Normalize();

            Gizmos.color = Color.Lerp(new Color(0.45f, 0.90f, 0.45f), new Color(1f, 0.25f, 0.20f), Vigilance);

            float half = viewAngle * 0.5f;
            Vector3 left = Quaternion.AngleAxis(-half, Vector3.up) * forward * viewDistance;
            Vector3 right = Quaternion.AngleAxis(half, Vector3.up) * forward * viewDistance;
            Gizmos.DrawLine(origin, origin + left);
            Gizmos.DrawLine(origin, origin + right);

            const int steps = 20;
            Vector3 previous = origin + left;
            for (int i = 1; i <= steps; i++)
            {
                float angle = Mathf.Lerp(-half, half, i / (float)steps);
                Vector3 next = origin + Quaternion.AngleAxis(angle, Vector3.up) * forward * viewDistance;
                Gizmos.DrawLine(previous, next);
                previous = next;
            }

            if (Application.isPlaying && CanSeeCat && cat != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawLine(origin, cat.position + Vector3.up * catAimHeight);
            }
        }
    }
}
