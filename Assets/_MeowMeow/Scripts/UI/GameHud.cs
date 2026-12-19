using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MeowMeow
{
    public class GameHud : MonoBehaviour
    {
        [SerializeField] GameLoop loop;
        [SerializeField] RectTransform timerCard;
        [SerializeField] Text timerText;
        [SerializeField] Image[] lifePaws;
        [SerializeField] RectTransform toast;
        [SerializeField] CanvasGroup toastGroup;
        [SerializeField] Text toastText;
        [SerializeField] CanvasGroup endGroup;
        [SerializeField] RectTransform endCard;
        [SerializeField] Text endTitle;
        [SerializeField] Text endSubtitle;
        [SerializeField] Button restartButton;
        [SerializeField] Button menuButton;

        [SerializeField] Color pawColor = new Color(0.96f, 0.60f, 0.24f);
        [SerializeField] Color lostPawColor = new Color(0.23f, 0.17f, 0.15f, 0.13f);
        [SerializeField] Color timerColor = new Color(0.23f, 0.17f, 0.15f);
        [SerializeField] Color warningColor = new Color(0.85f, 0.30f, 0.35f);
        [SerializeField] Color winColor = new Color(0.38f, 0.72f, 0.42f);
        [SerializeField] Color loseColor = new Color(0.85f, 0.30f, 0.35f);

        [SerializeField] float warningSeconds = 30f;
        [SerializeField] float pawPopScale = 1.5f;
        [SerializeField] float toastDuration = 2.2f;

        int shownSeconds = -1;
        int shownLives = -1;
        float pawPop;
        int poppingPaw = -1;
        float toastTimer;
        float endTimer = -1f;

        void Awake()
        {
            if (loop == null) loop = FindFirstObjectByType<GameLoop>();

            SetToastAlpha(0f);
            if (endGroup != null) endGroup.gameObject.SetActive(false);

            if (loop != null)
            {
                if (restartButton != null) restartButton.onClick.AddListener(loop.Restart);
                if (menuButton != null) menuButton.onClick.AddListener(loop.GoToMenu);
            }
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

        void Update()
        {
            if (loop == null) return;

            float dt = Time.unscaledDeltaTime;
            UpdateTimer();
            UpdateLives(dt);
            UpdateToast(dt);
            UpdateEndPanel(dt);
        }

        void UpdateTimer()
        {
            if (timerText == null) return;

            int seconds = Mathf.CeilToInt(loop.TimeLeft);
            if (seconds != shownSeconds)
            {
                shownSeconds = seconds;
                timerText.text = FormatTime(seconds);
            }

            bool warning = loop.State == GameState.Playing && loop.TimeLeft <= warningSeconds;
            timerText.color = warning ? warningColor : timerColor;

            if (timerCard != null)
            {
                float pulse = warning ? 1f + 0.04f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) : 1f;
                timerCard.localScale = Vector3.one * pulse;
            }
        }

        static string FormatTime(int totalSeconds) => $"{totalSeconds / 60}:{totalSeconds % 60:00}";

        void UpdateLives(float dt)
        {
            if (lifePaws == null) return;

            if (loop.Lives != shownLives)
            {
                shownLives = loop.Lives;
                for (int i = 0; i < lifePaws.Length; i++)
                    if (lifePaws[i] != null) lifePaws[i].color = i < shownLives ? pawColor : lostPawColor;
            }

            if (pawPop > 0f)
            {
                pawPop = Mathf.MoveTowards(pawPop, 0f, 3f * dt);
                if (poppingPaw >= 0 && poppingPaw < lifePaws.Length && lifePaws[poppingPaw] != null)
                    lifePaws[poppingPaw].rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, pawPopScale, pawPop);
            }
        }

        void OnLifeLost(int livesLeft)
        {
            poppingPaw = livesLeft;
            pawPop = 1f;

            if (toastText != null && livesLeft > 0)
            {
                toastText.text = $"Caught! {livesLeft} {(livesLeft == 1 ? "life" : "lives")} left";
                toastTimer = toastDuration;
            }
        }

        void UpdateToast(float dt)
        {
            if (toast == null || toastTimer <= 0f) return;

            toastTimer -= dt;
            float elapsed = toastDuration - toastTimer;
            float intro = Mathf.Clamp01(elapsed / 0.2f);
            float outro = Mathf.Clamp01(toastTimer / 0.4f);

            SetToastAlpha(Mathf.Min(intro, outro));
            toast.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, EaseOutBack(intro));
        }

        void SetToastAlpha(float alpha)
        {
            if (toastGroup != null) toastGroup.alpha = alpha;
        }

        void OnEnded(GameState state, LoseReason reason)
        {
            if (endGroup == null) return;

            if (state == GameState.Won)
            {
                endTitle.text = "Purrfect!";
                endTitle.color = winColor;
                endSubtitle.text = $"{loop.Score} points, {FormatTime(Mathf.CeilToInt(loop.TimeLeft))} to spare";
            }
            else if (reason == LoseReason.Caught)
            {
                endTitle.text = "Busted!";
                endTitle.color = loseColor;
                endSubtitle.text = $"No lives left. {loop.Score} / {loop.TargetScore} points";
            }
            else
            {
                endTitle.text = "Time's up!";
                endTitle.color = loseColor;
                endSubtitle.text = $"{loop.Score} / {loop.TargetScore} points";
            }

            toastTimer = 0f;
            SetToastAlpha(0f);

            endGroup.gameObject.SetActive(true);
            endGroup.alpha = 0f;
            endTimer = 0f;

            if (EventSystem.current != null && restartButton != null)
                EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
        }

        void UpdateEndPanel(float dt)
        {
            if (endTimer < 0f || endGroup == null) return;

            endTimer += dt;
            endGroup.alpha = Mathf.Clamp01(endTimer / 0.25f);
            if (endCard != null)
                endCard.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, EaseOutBack(Mathf.Clamp01(endTimer / 0.4f)));
        }

        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float t = x - 1f;
            return 1f + c3 * t * t * t + c1 * t * t;
        }
    }
}
