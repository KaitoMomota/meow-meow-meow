using UnityEngine;

namespace MeowMeow
{
    public enum OwnerState
    {
        Patrol,
        Investigate,
        Chase,
        Search,
        Caught,
    }

    [RequireComponent(typeof(OwnerPerception), typeof(OwnerNavigation))]
    public class OwnerController : MonoBehaviour
    {
        enum Phase { Moving, Waiting }

        [SerializeField] OwnerWaypoints waypoints;

        [SerializeField] float patrolSpeed = 1.8f;
        [SerializeField] float investigateSpeed = 2.8f;
        [SerializeField] float searchSpeed = 3f;
        [SerializeField] float chaseSpeed = 4.8f;

        [SerializeField] Vector2 patrolPause = new Vector2(1.5f, 3f);

        [Min(0f)]
        [SerializeField] float investigateLookDuration = 4f;
        [Min(0f)]
        [SerializeField] float noiseRetargetDelay = 1.5f;

        [SerializeField] float lookAngle = 70f;
        [Min(0.5f)]
        [SerializeField] float lookPeriod = 2.5f;

        [Min(0f)]
        [SerializeField] float loseSightDelay = 0.6f;
        [Min(0.02f)]
        [SerializeField] float repathInterval = 0.2f;

        [Min(0.1f)]
        [SerializeField] float captureDistance = 1.3f;
        [Min(0f)]
        [SerializeField] float captureHeightDifference = 2.2f;
        [Min(0f)]
        [SerializeField] float caughtPause = 2.5f;

        [Min(0f)]
        [SerializeField] float searchLookDuration = 3f;
        [Min(0)]
        [SerializeField] int searchExtraPoints = 2;
        [Min(0.5f)]
        [SerializeField] float searchRadius = 3f;
        [Min(0f)]
        [SerializeField] float searchPointLookDuration = 1.5f;

        [Min(1f)]
        [SerializeField] float moveTimeout = 12f;

        public OwnerState State => state;

        public event System.Action<OwnerState, OwnerState> StateChanged;

        OwnerPerception perception;
        OwnerNavigation navigation;

        OwnerState state = OwnerState.Patrol;
        float stateTime;
        Phase phase;
        float phaseTime;
        float phaseDuration;

        int patrolIndex;
        Vector3 investigateTarget;
        float investigateNoiseTime;
        Vector3 searchOrigin;
        int searchPointsLeft;
        float pendingLookDuration;
        float repathTimer;

        void Awake()
        {
            perception = GetComponent<OwnerPerception>();
            navigation = GetComponent<OwnerNavigation>();
        }

        void OnEnable() => perception.NoiseHeard += OnNoiseHeard;
        void OnDisable() => perception.NoiseHeard -= OnNoiseHeard;

        void Start()
        {
            if (waypoints == null) waypoints = FindFirstObjectByType<OwnerWaypoints>();
            EnterPatrol();
        }

        void Update()
        {
            stateTime += Time.deltaTime;
            phaseTime += Time.deltaTime;

            switch (state)
            {
                case OwnerState.Patrol:      UpdatePatrol();      break;
                case OwnerState.Investigate: UpdateInvestigate(); break;
                case OwnerState.Chase:       UpdateChase();       break;
                case OwnerState.Search:      UpdateSearch();      break;
                case OwnerState.Caught:      UpdateCaught();      break;
            }
        }

        void ChangeState(OwnerState next)
        {
            OwnerState previous = state;
            state = next;
            stateTime = 0f;
            StateChanged?.Invoke(previous, next);

            switch (next)
            {
                case OwnerState.Patrol:      EnterPatrol();      break;
                case OwnerState.Investigate: EnterInvestigate(); break;
                case OwnerState.Chase:       EnterChase();       break;
                case OwnerState.Search:      EnterSearch();      break;
                case OwnerState.Caught:      EnterCaught();      break;
            }
        }

        bool CheckCatSpotted()
        {
            if (!perception.IsCatSpotted) return false;

            ChangeState(OwnerState.Chase);
            return true;
        }

        void EnterPatrol()
        {
            if (waypoints == null || waypoints.Count == 0)
            {
                navigation.Stop();
                return;
            }

            patrolIndex = waypoints.GetNearestIndex(transform.position);
            MoveToPatrolPoint();
        }

        void UpdatePatrol()
        {
            if (CheckCatSpotted()) return;
            if (waypoints == null || waypoints.Count == 0) return;

            if (phase == Phase.Moving)
            {
                if (MoveFinished()) StartWaiting(Random.Range(patrolPause.x, patrolPause.y), false);
            }
            else if (WaitFinished())
            {
                patrolIndex = waypoints.GetNextIndex(patrolIndex);
                MoveToPatrolPoint();
            }
        }

        void MoveToPatrolPoint()
        {
            StartMoving();
            if (!navigation.TryMoveTo(waypoints.GetPoint(patrolIndex), patrolSpeed))
                StartWaiting(0.5f, false);
        }

        void EnterInvestigate()
        {
            StartMoving();
            if (!navigation.TryMoveTo(investigateTarget, investigateSpeed))
                StartWaiting(investigateLookDuration, true);
        }

        void UpdateInvestigate()
        {
            if (CheckCatSpotted()) return;

            if (phase == Phase.Moving)
            {
                if (MoveFinished()) StartWaiting(investigateLookDuration, true);
            }
            else
            {
                navigation.LookAround(Time.deltaTime, lookAngle, lookPeriod);
                if (WaitFinished()) ChangeState(OwnerState.Patrol);
            }
        }

        bool ShouldRetarget(NoiseInfo noise)
        {
            bool isCloser = OwnerNavigation.FlatDistance(transform.position, noise.Position)
                            < OwnerNavigation.FlatDistance(transform.position, investigateTarget);
            bool currentIsOld = Time.time - investigateNoiseTime > noiseRetargetDelay;
            return isCloser || currentIsOld;
        }

        void EnterChase()
        {
            StartMoving();
            repathTimer = 0f;
        }

        void UpdateChase()
        {
            if (perception.CanSeeCat && IsCatInReach())
            {
                ChangeState(OwnerState.Caught);
                return;
            }

            if (perception.TimeSinceCatSeen > loseSightDelay)
            {
                ChangeState(OwnerState.Search);
                return;
            }

            repathTimer -= Time.deltaTime;
            if (repathTimer <= 0f)
            {
                repathTimer = repathInterval;
                navigation.TryMoveTo(perception.LastKnownCatPosition, chaseSpeed);
            }
        }

        bool IsCatInReach()
        {
            Transform cat = perception.Cat;
            if (cat == null) return false;

            float flatDistance = OwnerNavigation.FlatDistance(transform.position, cat.position);
            float heightDifference = Mathf.Abs(cat.position.y - transform.position.y);
            return flatDistance <= captureDistance && heightDifference <= captureHeightDifference;
        }

        void EnterSearch() => SearchAround(perception.LastKnownCatPosition);

        void SearchAround(Vector3 origin)
        {
            searchOrigin = origin;
            searchPointsLeft = searchExtraPoints;
            MoveToSearchPoint(origin, searchLookDuration);
        }

        void UpdateSearch()
        {
            if (CheckCatSpotted()) return;

            if (phase == Phase.Moving)
            {
                if (MoveFinished()) StartWaiting(pendingLookDuration, true);
            }
            else
            {
                navigation.LookAround(Time.deltaTime, lookAngle, lookPeriod);
                if (WaitFinished()) NextSearchStep();
            }
        }

        void MoveToSearchPoint(Vector3 point, float lookDuration)
        {
            StartMoving();
            pendingLookDuration = lookDuration;
            if (!navigation.TryMoveTo(point, searchSpeed))
                StartWaiting(lookDuration, true);
        }

        void NextSearchStep()
        {
            while (searchPointsLeft > 0)
            {
                searchPointsLeft--;
                if (navigation.TryGetRandomPointAround(searchOrigin, searchRadius, out Vector3 point))
                {
                    MoveToSearchPoint(point, searchPointLookDuration);
                    return;
                }
            }

            ChangeState(OwnerState.Patrol);
        }

        void EnterCaught()
        {
            navigation.Stop();

            Transform cat = perception.Cat;
            Vector3 position = cat != null ? cat.position : transform.position;

            ChaosEvents.RaiseCatCaught(new CatCaughtInfo(gameObject, cat != null ? cat.gameObject : null, position));
        }

        void UpdateCaught()
        {
            Transform cat = perception.Cat;
            if (cat != null && OwnerNavigation.FlatDistance(transform.position, cat.position) < captureDistance * 3f)
                navigation.FaceTowards(cat.position, Time.deltaTime);

            if (stateTime >= caughtPause)
            {
                perception.ResetAwareness();
                ChangeState(OwnerState.Patrol);
            }
        }

        void OnNoiseHeard(NoiseInfo noise)
        {
            switch (state)
            {
                case OwnerState.Patrol:
                    investigateTarget = noise.Position;
                    investigateNoiseTime = Time.time;
                    ChangeState(OwnerState.Investigate);
                    break;

                case OwnerState.Investigate:
                    if (ShouldRetarget(noise))
                    {
                        investigateTarget = noise.Position;
                        investigateNoiseTime = Time.time;
                        EnterInvestigate();
                    }
                    break;

                case OwnerState.Search:
                    SearchAround(noise.Position);
                    break;

                case OwnerState.Chase:
                case OwnerState.Caught:
                    break;
            }
        }

        void StartMoving()
        {
            phase = Phase.Moving;
            phaseTime = 0f;
        }

        void StartWaiting(float duration, bool lookAround)
        {
            phase = Phase.Waiting;
            phaseTime = 0f;
            phaseDuration = duration;

            navigation.Stop();
            if (lookAround) navigation.BeginLookAround();
        }

        bool MoveFinished() => navigation.HasArrived || phaseTime > moveTimeout;

        bool WaitFinished() => phaseTime >= phaseDuration;

        static Color StateColor(OwnerState s)
        {
            switch (s)
            {
                case OwnerState.Investigate: return new Color(1.00f, 0.85f, 0.20f);
                case OwnerState.Chase:       return new Color(1.00f, 0.25f, 0.20f);
                case OwnerState.Search:      return new Color(1.00f, 0.55f, 0.15f);
                case OwnerState.Caught:      return new Color(0.95f, 0.30f, 0.80f);
                default:                     return new Color(0.45f, 0.90f, 0.45f);
            }
        }

        void OnDrawGizmos()
        {
            Color color = StateColor(state);

            Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.8f);
            const int segments = 32;
            Vector3 center = transform.position + Vector3.up * 0.05f;
            Vector3 previous = center + new Vector3(captureDistance, 0f, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                Vector3 next = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * captureDistance;
                Gizmos.DrawLine(previous, next);
                previous = next;
            }

            if (Application.isPlaying && navigation != null && navigation.HasDestination)
            {
                Gizmos.color = color;
                Gizmos.DrawLine(transform.position + Vector3.up * 0.3f, navigation.Destination + Vector3.up * 0.3f);
                Gizmos.DrawWireSphere(navigation.Destination, 0.2f);
            }
        }
    }
}
