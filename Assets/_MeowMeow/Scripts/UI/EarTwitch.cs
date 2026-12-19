using UnityEngine;

namespace MeowMeow
{
    public class EarTwitch : MonoBehaviour
    {
        [SerializeField] RectTransform earLeft;
        [SerializeField] RectTransform earRight;
        [SerializeField] float restAngle = 14f;
        [SerializeField] float twitchAngle = 16f;
        [SerializeField] float twitchDuration = 0.35f;
        [SerializeField] Vector2 twitchEvery = new Vector2(2.5f, 6f);

        float wait;
        float timer;
        bool left;

        void Awake() => wait = Random.Range(twitchEvery.x, twitchEvery.y);

        void Update()
        {
            if (earLeft == null || earRight == null) return;

            float dt = Time.unscaledDeltaTime;

            wait -= dt;
            if (wait <= 0f)
            {
                wait = Random.Range(twitchEvery.x, twitchEvery.y);
                timer = twitchDuration;
                left = Random.value < 0.5f;
            }

            float flick = 0f;
            if (timer > 0f)
            {
                timer -= dt;
                float t = 1f - Mathf.Clamp01(timer / twitchDuration);
                flick = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)) * (1f - t);
            }

            earLeft.localRotation = Quaternion.Euler(0f, 0f, restAngle + (left ? flick * twitchAngle : 0f));
            earRight.localRotation = Quaternion.Euler(0f, 0f, -(restAngle + (left ? 0f : flick * twitchAngle)));
        }
    }
}
