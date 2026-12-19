using UnityEngine;

namespace MeowMeow
{
    public class OwnerStatusIndicator : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] OwnerController controller;
        [SerializeField] OwnerPerception perception;
        [SerializeField] Transform sticker;
        [SerializeField] TextMesh glyph;
        [SerializeField] Renderer fill;
        [SerializeField] Transform gaugeRoot;
        [SerializeField] Transform gaugeFill;

        [SerializeField] Color suspiciousColor = new Color(1.00f, 0.95f, 0.84f);
        [SerializeField] Color investigateColor = new Color(0.96f, 0.60f, 0.24f);
        [SerializeField] Color searchColor = new Color(0.96f, 0.68f, 0.71f);
        [SerializeField] Color chaseColor = new Color(0.93f, 0.36f, 0.45f);

        [SerializeField] float bobHeight = 0.04f;
        [SerializeField] float bobSpeed = 4f;
        [SerializeField] float popScale = 1.35f;
        [SerializeField] float popRecovery = 5f;
        [SerializeField] float showSpeed = 8f;

        MaterialPropertyBlock block;
        Vector3 stickerBasePosition;
        Vector3 gaugeBaseScale;
        string shownSymbol;
        Color shownColor;
        float visibility;
        float pop;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            if (sticker != null) stickerBasePosition = sticker.localPosition;
            if (gaugeFill != null) gaugeBaseScale = gaugeFill.localScale;
        }

        void Start()
        {
            if (sticker != null) sticker.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (controller == null || perception == null || sticker == null) return;

            ChooseLook(out string symbol, out Color color, out bool visible);

            if (visible && (symbol != shownSymbol || color != shownColor))
            {
                ApplyLook(symbol, color);
                pop = 1f;
            }

            float dt = Time.deltaTime;
            visibility = Mathf.MoveTowards(visibility, visible ? 1f : 0f, showSpeed * dt);
            pop = Mathf.MoveTowards(pop, 0f, popRecovery * dt);

            bool show = visibility > 0.001f;
            if (sticker.gameObject.activeSelf != show) sticker.gameObject.SetActive(show);
            if (!show) return;

            sticker.localScale = Vector3.one * (visibility * Mathf.Lerp(1f, popScale, pop));
            sticker.localPosition = stickerBasePosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);

            Camera cam = Camera.main;
            if (cam != null) sticker.rotation = cam.transform.rotation;

            UpdateGauge();
        }

        void ChooseLook(out string symbol, out Color color, out bool visible)
        {
            symbol = "?";
            visible = true;

            switch (controller.State)
            {
                case OwnerState.Chase:
                case OwnerState.Caught:
                    symbol = "!";
                    color = chaseColor;
                    break;
                case OwnerState.Search:
                    color = searchColor;
                    break;
                case OwnerState.Investigate:
                    color = investigateColor;
                    break;
                default:
                    color = suspiciousColor;
                    visible = perception.Vigilance > 0.02f;
                    break;
            }
        }

        void ApplyLook(string symbol, Color color)
        {
            shownSymbol = symbol;
            shownColor = color;

            if (glyph != null) glyph.text = symbol;
            if (fill != null)
            {
                fill.GetPropertyBlock(block);
                block.SetColor(BaseColorId, color);
                fill.SetPropertyBlock(block);
            }
        }

        void UpdateGauge()
        {
            if (gaugeRoot == null || gaugeFill == null) return;

            bool chasing = controller.State == OwnerState.Chase || controller.State == OwnerState.Caught;
            float v = perception.Vigilance;
            bool showGauge = !chasing && v > 0.02f;

            if (gaugeRoot.gameObject.activeSelf != showGauge) gaugeRoot.gameObject.SetActive(showGauge);
            if (!showGauge) return;

            gaugeFill.localScale = new Vector3(gaugeBaseScale.x * Mathf.Max(0.001f, v), gaugeBaseScale.y, gaugeBaseScale.z);
        }
    }
}
