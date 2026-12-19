using UnityEngine;
using UnityEngine.UI;

namespace MeowMeow
{
    public class ScoreHud : MonoBehaviour
    {
        const string LabelNormal = "Chaos";
        const string LabelComplete = "Purrfect!";

        [SerializeField] ScoreManager scoreManager;
        [SerializeField] RectTransform card;
        [SerializeField] Text labelText;
        [SerializeField] Text scoreText;
        [SerializeField] Image[] paws;
        [SerializeField] RectTransform earLeft;
        [SerializeField] RectTransform earRight;
        [SerializeField] RectTransform toast;
        [SerializeField] CanvasGroup toastGroup;
        [SerializeField] Text toastText;

        [SerializeField] Color pawColor = new Color(0.96f, 0.60f, 0.24f);
        [SerializeField] Color emptyPawColor = new Color(0.23f, 0.17f, 0.15f, 0.13f);
        [SerializeField] Color completeColor = new Color(0.38f, 0.72f, 0.42f);

        [SerializeField] float catchUpSpeed = 9f;
        [SerializeField] float punchScale = 1.12f;
        [SerializeField] float punchRecovery = 5f;
        [SerializeField] float pawPopScale = 1.35f;

        [SerializeField] float earAngle = 14f;
        [SerializeField] float twitchAngle = 16f;
        [SerializeField] float twitchDuration = 0.35f;
        [SerializeField] Vector2 twitchEvery = new Vector2(2.5f, 6f);

        [SerializeField] string[] quips =
        {
            "Oops.",
            "Gravity works.",
            "Not sorry.",
            "It was asking for it.",
            "Mrrp!",
            "Totally on purpose.",
            "Was that important?",
            "Zero regrets.",
        };
        [SerializeField] float toastDuration = 2f;
        [SerializeField] float toastIntro = 0.22f;
        [SerializeField] float toastOutro = 0.35f;
        [SerializeField] float toastSlide = 36f;
        [SerializeField] float toastTilt = 2f;

        float displayedScore;
        float displayedFill;
        float punch;
        float toastTimer;
        Vector2 toastRestPosition;
        int lastQuip = -1;

        bool[] pawFull;
        float[] pawPop;

        float twitchWait;
        float twitchTimer;
        bool twitchLeft;

        int shownScore = -1;
        bool shownComplete;
        Color labelBaseColor = Color.white;

        void Awake()
        {
            if (scoreManager == null)
                scoreManager = FindFirstObjectByType<ScoreManager>();

            if (labelText != null) labelBaseColor = labelText.color;
            if (toast != null) toastRestPosition = toast.anchoredPosition;

            int pawCount = paws != null ? paws.Length : 0;
            pawFull = new bool[pawCount];
            pawPop = new float[pawCount];

            twitchWait = Random.Range(twitchEvery.x, twitchEvery.y);
            HideToast();
        }

        void OnEnable()
        {
            if (scoreManager != null) scoreManager.ScoreChanged += OnScoreChanged;
        }

        void OnDisable()
        {
            if (scoreManager != null) scoreManager.ScoreChanged -= OnScoreChanged;
        }

        void Start()
        {
            if (scoreManager == null) return;

            displayedScore = scoreManager.Score;
            displayedFill = TargetFill();

            for (int i = 0; i < pawFull.Length; i++)
                pawFull[i] = displayedFill * pawFull.Length - i >= 0.999f;
        }

        float TargetFill() => Mathf.Clamp01((float)scoreManager.Score / Mathf.Max(1, scoreManager.TargetScore));

        void OnScoreChanged(int total, int gain, ItemData item)
        {
            punch = 1f;

            if (toastText != null)
            {
                string itemName = item != null ? item.DisplayName : "";
                toastText.text = $"<size=36>+{gain}</size> <size=28>{itemName}</size>\n<size=21><color=#6B4326>{PickQuip()}</color></size>";
                toastTimer = toastDuration;
            }
        }

        string PickQuip()
        {
            if (quips == null || quips.Length == 0) return "";

            int i = Random.Range(0, quips.Length);
            if (quips.Length > 1 && i == lastQuip)
                i = (i + 1 + Random.Range(0, quips.Length - 1)) % quips.Length;
            lastQuip = i;
            return quips[i];
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (scoreManager != null)
            {
                float k = 1f - Mathf.Exp(-catchUpSpeed * dt);

                float target = scoreManager.Score;
                displayedScore = Mathf.Lerp(displayedScore, target, k);
                if (Mathf.Abs(displayedScore - target) < 0.5f) displayedScore = target;

                float targetFill = TargetFill();
                displayedFill = Mathf.Lerp(displayedFill, targetFill, k);
                if (Mathf.Abs(displayedFill - targetFill) < 0.001f) displayedFill = targetFill;

                UpdateTexts();
                UpdatePaws(dt);
            }

            UpdatePunch(dt);
            UpdateEars(dt);
            UpdateToast(dt);
        }

        void UpdateTexts()
        {
            int score = Mathf.RoundToInt(displayedScore);
            if (score != shownScore && scoreText != null)
            {
                shownScore = score;
                scoreText.text = $"{score} <size=30><color=#9E806B>/ {scoreManager.TargetScore}</color></size>";
            }

            bool complete = scoreManager.TargetReached;
            if (complete != shownComplete)
            {
                shownComplete = complete;
                if (labelText != null)
                {
                    labelText.text = complete ? LabelComplete : LabelNormal;
                    labelText.color = complete ? completeColor : labelBaseColor;
                }
            }
        }

        void UpdatePaws(float dt)
        {
            if (paws == null || paws.Length == 0) return;

            int n = paws.Length;
            float filled = displayedFill * n;
            Color full = scoreManager.TargetReached ? completeColor : pawColor;

            for (int i = 0; i < n; i++)
            {
                if (paws[i] == null) continue;

                float f = Mathf.Clamp01(filled - i);
                paws[i].color = Color.Lerp(emptyPawColor, full, f);

                bool isFull = f >= 0.999f;
                if (isFull && !pawFull[i]) pawPop[i] = 1f;
                pawFull[i] = isFull;

                pawPop[i] = Mathf.MoveTowards(pawPop[i], 0f, 4f * dt);
                paws[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, pawPopScale, pawPop[i]);
            }
        }

        void UpdatePunch(float dt)
        {
            if (punch <= 0f) return;

            punch = Mathf.MoveTowards(punch, 0f, punchRecovery * dt);
            if (scoreText != null)
                scoreText.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, punchScale, punch);
            if (card != null)
                card.localScale = Vector3.one * (1f + 0.02f * punch);
        }

        void UpdateEars(float dt)
        {
            if (earLeft == null || earRight == null) return;

            twitchWait -= dt;
            if (twitchWait <= 0f)
            {
                twitchWait = Random.Range(twitchEvery.x, twitchEvery.y);
                twitchTimer = twitchDuration;
                twitchLeft = Random.value < 0.5f;
            }

            float flick = 0f;
            if (twitchTimer > 0f)
            {
                twitchTimer -= dt;
                float t = 1f - Mathf.Clamp01(twitchTimer / twitchDuration);
                flick = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)) * (1f - t);
            }

            float baseAngle = earAngle * (1f - 0.6f * punch);
            float left = baseAngle + (twitchLeft ? flick * twitchAngle : 0f);
            float right = baseAngle + (twitchLeft ? 0f : flick * twitchAngle);

            earLeft.localRotation = Quaternion.Euler(0f, 0f, left);
            earRight.localRotation = Quaternion.Euler(0f, 0f, -right);

            var perk = new Vector3(1f, 1f + 0.18f * punch, 1f);
            earLeft.localScale = perk;
            earRight.localScale = perk;
        }

        void UpdateToast(float dt)
        {
            if (toast == null || toastGroup == null || toastTimer <= 0f) return;

            toastTimer -= dt;
            if (toastTimer <= 0f)
            {
                HideToast();
                return;
            }

            float elapsed = toastDuration - toastTimer;
            float intro = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, toastIntro));
            float outro = Mathf.Clamp01(toastTimer / Mathf.Max(0.01f, toastOutro));
            float eased = EaseOutBack(intro);

            toastGroup.alpha = Mathf.Min(intro * 2f, outro);
            toast.anchoredPosition = toastRestPosition + new Vector2(0f, Mathf.Lerp(toastSlide, 0f, eased));
            toast.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-7f, toastTilt, eased));
            toast.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, eased);
        }

        void HideToast()
        {
            if (toast == null || toastGroup == null) return;
            toastGroup.alpha = 0f;
            toast.anchoredPosition = toastRestPosition;
            toast.localRotation = Quaternion.Euler(0f, 0f, toastTilt);
            toast.localScale = Vector3.one;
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
