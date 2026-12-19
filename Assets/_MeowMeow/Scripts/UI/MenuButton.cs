using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MeowMeow
{
    [RequireComponent(typeof(Button))]
    public class MenuButton : MonoBehaviour,
        IPointerEnterHandler, ISelectHandler, IDeselectHandler, IPointerDownHandler, IPointerUpHandler, ISubmitHandler
    {
        float enabledAt;

        void OnEnable() => enabledAt = Time.unscaledTime;

        [SerializeField] RectTransform face;
        [SerializeField] Image fill;

        [SerializeField] Color normalColor = Color.white;
        [SerializeField] Color hoverColor = Color.white;

        [SerializeField] Vector2 pressOffset = new Vector2(7f, -7f);
        [SerializeField] Vector2 liftOffset = new Vector2(-2f, 3f);
        [SerializeField] float hoverScale = 0.05f;
        [SerializeField] float wiggleAngle = 1.3f;
        [SerializeField] float wiggleSpeed = 11f;

        bool highlighted;
        bool pressed;
        float hoverT;
        float pressT;
        float baseAngle;

        void Awake()
        {
            baseAngle = transform.localEulerAngles.z;
            if (baseAngle > 180f) baseAngle -= 360f;
        }

        void OnDisable()
        {
            highlighted = false;
            pressed = false;
            hoverT = 0f;
            pressT = 0f;
            Apply();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (!highlighted && Time.unscaledTime - enabledAt > 0.15f) MeowAudio.Play("ui_hover");
            highlighted = true;
        }

        public void OnDeselect(BaseEventData eventData) => highlighted = false;

        public void OnPointerDown(PointerEventData eventData)
        {
            pressed = true;
            MeowAudio.Play("ui_click");
        }

        public void OnPointerUp(PointerEventData eventData) => pressed = false;

        public void OnSubmit(BaseEventData eventData) => MeowAudio.Play("ui_click");

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            hoverT = Mathf.Lerp(hoverT, highlighted ? 1f : 0f, 1f - Mathf.Exp(-16f * dt));
            pressT = Mathf.Lerp(pressT, pressed ? 1f : 0f, 1f - Mathf.Exp(-30f * dt));
            Apply();
        }

        void Apply()
        {
            if (face != null)
                face.anchoredPosition = Vector2.Lerp(liftOffset * hoverT, pressOffset, pressT);

            if (fill != null)
                fill.color = Color.Lerp(normalColor, hoverColor, hoverT);

            transform.localScale = Vector3.one * (1f + hoverScale * hoverT);
            float wiggle = hoverT * Mathf.Sin(Time.unscaledTime * wiggleSpeed) * wiggleAngle;
            transform.localRotation = Quaternion.Euler(0f, 0f, baseAngle + wiggle);
        }
    }
}
