using UnityEngine;

namespace MeowMeow
{
    public class GameSounds : MonoBehaviour
    {
        [SerializeField] int tickSeconds = 10;

        [SerializeField] GameLoop loop;

        int lastTickSecond = -1;

        void Awake()
        {
            if (loop == null) loop = FindFirstObjectByType<GameLoop>();
        }

        void OnEnable()
        {
            if (loop == null) return;
            loop.LifeLost += OnLifeLost;
            loop.Ended += OnEnded;
        }

        void OnDisable()
        {
            if (loop == null) return;
            loop.LifeLost -= OnLifeLost;
            loop.Ended -= OnEnded;
        }

        void OnLifeLost(int livesLeft) => MeowAudio.Play("life_lost");

        void OnEnded(GameState state, LoseReason reason)
        {
            MeowAudio.Play(state == GameState.Won ? "win" : "lose");
        }

        void Update()
        {
            if (loop == null || loop.State != GameState.Playing) return;

            int second = Mathf.CeilToInt(loop.TimeLeft);
            if (second > tickSeconds || second <= 0 || second == lastTickSecond) return;

            lastTickSecond = second;
            MeowAudio.Play(second % 2 == 0 ? "tick" : "tock", Mathf.Lerp(1.2f, 0.7f, second / (float)tickSeconds), 1f);
        }
    }
}
