using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace MeowMeow
{
    public enum GameState { Playing, Won, Lost }
    public enum LoseReason { None, Caught, TimeUp }

    public class GameLoop : MonoBehaviour
    {
        [Min(1)]
        [SerializeField] int startingLives = 3;
        [Min(10f)]
        [SerializeField] float timeLimit = 240f;

        [Min(0f)]
        [SerializeField] float respawnProtection = 3f;
        [SerializeField] Transform[] respawnPoints;

        [SerializeField] ScoreManager scoreManager;
        [SerializeField] string menuSceneName = "MainMenu";

        public GameState State { get; private set; } = GameState.Playing;
        public LoseReason Reason { get; private set; } = LoseReason.None;
        public int Lives { get; private set; }
        public int MaxLives => startingLives;
        public float TimeLeft { get; private set; }
        public int Score => scoreManager != null ? scoreManager.Score : 0;
        public int TargetScore => scoreManager != null ? scoreManager.TargetScore : 0;

        public event Action<int> LifeLost;

        public event Action<GameState, LoseReason> Ended;

        NavMeshPath path;
        readonly Vector3[] corners = new Vector3[32];

        void Awake()
        {
            Time.timeScale = 1f;

            Lives = startingLives;
            TimeLeft = timeLimit;
            path = new NavMeshPath();

            if (scoreManager == null) scoreManager = FindFirstObjectByType<ScoreManager>();
        }

        void OnEnable()
        {
            ChaosEvents.CatCaught += OnCatCaught;
            if (scoreManager != null) scoreManager.ScoreChanged += OnScoreChanged;
        }

        void OnDisable()
        {
            ChaosEvents.CatCaught -= OnCatCaught;
            if (scoreManager != null) scoreManager.ScoreChanged -= OnScoreChanged;
        }

        void Update()
        {
            if (State != GameState.Playing) return;

            TimeLeft -= Time.deltaTime;
            if (TimeLeft <= 0f)
            {
                TimeLeft = 0f;
                End(GameState.Lost, LoseReason.TimeUp);
            }
        }

        void OnScoreChanged(int total, int gain, ItemData item)
        {
            if (State == GameState.Playing && scoreManager.TargetReached)
                End(GameState.Won, LoseReason.None);
        }

        void OnCatCaught(CatCaughtInfo info)
        {
            if (State != GameState.Playing) return;

            Lives--;
            LifeLost?.Invoke(Lives);

            if (Lives <= 0) End(GameState.Lost, LoseReason.Caught);
            else Respawn();
        }

        void Respawn()
        {
            CatController cat = FindFirstObjectByType<CatController>();
            if (cat == null || respawnPoints == null || respawnPoints.Length == 0) return;

            Transform point = ChooseRespawnPoint();

            Rigidbody rb = cat.GetComponent<Rigidbody>();

            RigidbodyInterpolation interpolation = rb.interpolation;
            rb.interpolation = RigidbodyInterpolation.None;

            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = point.position;
            rb.rotation = point.rotation;
            cat.transform.SetPositionAndRotation(point.position, point.rotation);
            Physics.SyncTransforms();
            StartCoroutine(RestoreInterpolation(rb, interpolation));

            ThirdPersonCamera followCamera = FindFirstObjectByType<ThirdPersonCamera>();
            if (followCamera != null) followCamera.SnapToTarget();

            foreach (OwnerPerception perception in FindObjectsByType<OwnerPerception>(FindObjectsSortMode.None))
            {
                perception.ResetAwareness();
                perception.SuppressCatDetection(respawnProtection);
            }
        }

        IEnumerator RestoreInterpolation(Rigidbody rb, RigidbodyInterpolation mode)
        {
            yield return new WaitForFixedUpdate();
            if (rb != null) rb.interpolation = mode;
        }

        Transform ChooseRespawnPoint()
        {
            OwnerController owner = FindFirstObjectByType<OwnerController>();
            if (owner == null) return respawnPoints[UnityEngine.Random.Range(0, respawnPoints.Length)];

            Transform best = respawnPoints[0];
            float bestDistance = -1f;
            foreach (Transform point in respawnPoints)
            {
                if (point == null) continue;

                float distance = DistanceFromOwner(owner.transform.position, point.position);
                if (distance > bestDistance)
                {
                    bestDistance = distance;
                    best = point;
                }
            }
            return best;
        }

        float DistanceFromOwner(Vector3 ownerPosition, Vector3 point)
        {
            if (path == null) path = new NavMeshPath();
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas)
                && NavMesh.CalculatePath(ownerPosition, hit.position, NavMesh.AllAreas, path)
                && path.status == NavMeshPathStatus.PathComplete)
            {
                int count = path.GetCornersNonAlloc(corners);
                float length = 0f;
                for (int i = 0; i < count - 1; i++)
                    length += Vector3.Distance(corners[i], corners[i + 1]);
                return length;
            }

            return OwnerNavigation.FlatDistance(ownerPosition, point);
        }

        void End(GameState result, LoseReason reason)
        {
            State = result;
            Reason = reason;

            StopAllCoroutines();
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            ThirdPersonCamera camera = FindFirstObjectByType<ThirdPersonCamera>();
            if (camera != null) camera.enabled = false;
            CatController cat = FindFirstObjectByType<CatController>();
            if (cat != null) cat.enabled = false;

            Ended?.Invoke(result, reason);
        }

        public void Restart() => LoadScene(SceneManager.GetActiveScene().name);

        public void GoToMenu() => LoadScene(menuSceneName);

        void LoadScene(string sceneName)
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName)) return;

            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }
    }
}
