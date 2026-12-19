using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MeowMeow
{
    [RequireComponent(typeof(Button))]
    public class Keycap : MonoBehaviour,
        IPointerEnterHandler, ISelectHandler, IDeselectHandler, IPointerDownHandler, IPointerUpHandler, ISubmitHandler
    {
        [SerializeField] RectTransform face;
        [SerializeField] Image fill;
        [SerializeField] Text label;
        [SerializeField] RectTransform paw;

        [SerializeField] Color normalColor;
        [SerializeField] Color hoverColor;
        [SerializeField] Color listeningColor;
        [SerializeField] Color lockedColor;

        [SerializeField] float travel = 7f;

        public Button Button { get; private set; }
        public bool Locked { get; private set; }

        float enabledAt;
        float pawRestY;
        bool highlighted;
        bool pressed;
        bool listening;
        float hoverT;
        float pressT;
        float pop;
        string text = "";

        void Awake()
        {
            Button = GetComponent<Button>();
            pawRestY = paw.anchoredPosition.y;
        }

        void OnEnable() => enabledAt = Time.unscaledTime;

        public void SetText(string value, bool bounce = true)
        {
            text = value;
            if (!listening && label != null) label.text = value;
            if (bounce) pop = 1f;
        }

        public void SetListening(bool on)
        {
            listening = on;
            if (paw != null) paw.gameObject.SetActive(on);
            if (!on && label != null) label.text = text;
            pop = 1f;
        }

        public void SetLocked(bool on)
        {
            Locked = on;
            if (Button != null) Button.interactable = !on;
        }

        public void Bounce() => pop = 1f;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!Locked && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (!highlighted && !Locked && Time.unscaledTime - enabledAt > 0.15f) MeowAudio.Play("ui_hover");
            highlighted = true;
        }

        public void OnDeselect(BaseEventData eventData) => highlighted = false;

        public void OnPointerDown(PointerEventData eventData)
        {
            pressed = !Locked;
            if (!Locked) MeowAudio.Play("ui_key_down");
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (pressed) MeowAudio.Play("ui_key_up");
            pressed = false;
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (!Locked) MeowAudio.Play("ui_key_down");
        }

        void OnDisable()
        {
            highlighted = false;
            pressed = false;
            hoverT = 0f;
            pressT = 0f;
            pop = 0f;
            Apply(0f);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            hoverT = Mathf.Lerp(hoverT, highlighted && !Locked ? 1f : 0f, 1f - Mathf.Exp(-16f * dt));
            pressT = Mathf.Lerp(pressT, pressed || listening ? 1f : 0f, 1f - Mathf.Exp(-30f * dt));
            pop = Mathf.Max(0f, pop - dt * 3.5f);

            if (listening && label != null)
                label.text = new string('.', 1 + (int)(Time.unscaledTime * 3f) % 3);

            Apply(dt);
        }

        void Apply(float dt)
        {
            if (face != null)
                face.anchoredPosition = new Vector2(0f, Mathf.Lerp(hoverT * 2f, -travel, pressT));

            if (fill != null)
            {
                Color baseColor = Locked ? lockedColor : Color.Lerp(normalColor, hoverColor, hoverT);
                fill.color = listening ? listeningColor : baseColor;
            }

            if (label != null)
                label.color = new Color(label.color.r, label.color.g, label.color.b, Locked ? 0.45f : 1f);

            float bounce = Mathf.Sin(pop * Mathf.PI) * 0.12f;
            transform.localScale = Vector3.one * (1f + bounce + hoverT * 0.03f);

            if (paw != null && listening)
            {
                float tap = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 7f));
                paw.anchoredPosition = new Vector2(paw.anchoredPosition.x, pawRestY + tap * 10f);
                paw.localRotation = Quaternion.Euler(0f, 0f, -18f + tap * 10f);
            }
        }
    }
}
