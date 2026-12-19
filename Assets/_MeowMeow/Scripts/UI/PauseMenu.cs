using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MeowMeow
{
    public class PauseMenu : MonoBehaviour
    {
        const string VolumeKey = "meow.volume";
        const string SensitivityKey = "meow.sensitivity";
        const string ShakeKey = "meow.shake";
        const string EffectsKey = "meow.effects";

        [SerializeField] GameObject panel;
        [SerializeField] CanvasGroup panelGroup;
        [SerializeField] RectTransform card;
        [SerializeField] Slider volumeSlider;
        [SerializeField] Text volumeValue;
        [SerializeField] Slider sensitivitySlider;
        [SerializeField] Text sensitivityValue;
        [SerializeField] Slider shakeSlider;
        [SerializeField] Text shakeValue;
        [SerializeField] Slider effectsSlider;
        [SerializeField] Text effectsValue;
        [SerializeField] Button resumeButton;
        [SerializeField] Button menuButton;
        [SerializeField] Button controlsButton;
        [SerializeField] KeybindMenu controls;

        [SerializeField] string menuSceneName = "MainMenu";

        InputAction pauseAction;
        GameLoop loop;
        ThirdPersonCamera followCamera;
        CameraShake cameraShake;
        CatController cat;
        UniversalAdditionalCameraData cameraData;

        bool paused;
        float openTimer;

        void Awake()
        {
            pauseAction = MeowInput.Pause;

            loop = FindFirstObjectByType<GameLoop>();

            if (panel != null) panel.SetActive(false);
            if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
            if (menuButton != null) menuButton.onClick.AddListener(GoToMenu);
            if (controlsButton != null) controlsButton.onClick.AddListener(OpenControls);

            volumeSlider.onValueChanged.AddListener(value => { ApplyVolume(value); PlayerPrefs.SetFloat(VolumeKey, value); SliderTick(value); });
            sensitivitySlider.onValueChanged.AddListener(value => { ApplySensitivity(value); PlayerPrefs.SetFloat(SensitivityKey, value); SliderTick(value / 3f); });
            shakeSlider.onValueChanged.AddListener(value => { ApplyShake(value); PlayerPrefs.SetFloat(ShakeKey, value); SliderTick(value); });
            effectsSlider.onValueChanged.AddListener(value => { ApplyEffects(value); PlayerPrefs.SetFloat(EffectsKey, value); MeowAudio.Play("ui_click"); });
        }

        void OnEnable() => pauseAction.Enable();
        void OnDisable() => pauseAction.Disable();

        void Start()
        {
            followCamera = FindFirstObjectByType<ThirdPersonCamera>();
            cameraShake = FindFirstObjectByType<CameraShake>();
            cat = FindFirstObjectByType<CatController>();
            if (Camera.main != null) cameraData = Camera.main.GetUniversalAdditionalCameraData();

            LoadSlider(volumeSlider, VolumeKey, 1f, ApplyVolume);
            LoadSlider(sensitivitySlider, SensitivityKey, 1f, ApplySensitivity);
            LoadSlider(shakeSlider, ShakeKey, 1f, ApplyShake);
            LoadSlider(effectsSlider, EffectsKey, 1f, ApplyEffects);
        }

        static void LoadSlider(Slider slider, string key, float defaultValue, System.Action<float> apply)
        {
            float value = Mathf.Clamp(PlayerPrefs.GetFloat(key, defaultValue), slider.minValue, slider.maxValue);
            slider.SetValueWithoutNotify(value);
            apply(value);
        }

        void Update()
        {
            if (controls != null && controls.IsOpen)
            {
                if (!controls.IsBusy && pauseAction.WasPressedThisFrame()) controls.Close();
                return;
            }

            if (pauseAction.WasPressedThisFrame())
            {
                if (paused) Resume();
                else Pause();
            }

            if (paused) AnimateOpening(Time.unscaledDeltaTime);
        }

        void Pause()
        {
            if (paused || (loop != null && loop.State != GameState.Playing)) return;

            paused = true;
            openTimer = 0f;
            MeowAudio.Play("ui_open");

            Time.timeScale = 0f;
            AudioListener.pause = true;
            SetGameplayInput(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            panel.SetActive(true);
            panelGroup.alpha = 0f;

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
        }

        void Resume()
        {
            if (!paused) return;
            paused = false;
            MeowAudio.Play("ui_close");

            Time.timeScale = 1f;
            AudioListener.pause = false;
            panel.SetActive(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            StartCoroutine(EnableInputNextFrame());

            PlayerPrefs.Save();
        }

        IEnumerator EnableInputNextFrame()
        {
            yield return null;
            if (!paused) SetGameplayInput(true);
        }

        static void SliderTick(float normalized) => MeowAudio.Play("ui_slider", 1f, Mathf.Lerp(0.8f, 1.5f, Mathf.Clamp01(normalized)));

        void OpenControls()
        {
            if (controls == null) return;
            card.gameObject.SetActive(false);
            controls.Open(() =>
            {
                card.gameObject.SetActive(true);
                openTimer = 0f;
                if (EventSystem.current != null && controlsButton != null)
                    EventSystem.current.SetSelectedGameObject(controlsButton.gameObject);
            });
        }

        void GoToMenu()
        {
            PlayerPrefs.Save();
            Time.timeScale = 1f;
            AudioListener.pause = false;

            if (!Application.CanStreamedLevelBeLoaded(menuSceneName)) return;
            SceneManager.LoadScene(menuSceneName);
        }

        void SetGameplayInput(bool on)
        {
            if (followCamera != null) followCamera.enabled = on;
            if (cat != null) cat.enabled = on;
        }

        void AnimateOpening(float dt)
        {
            openTimer += dt;
            panelGroup.alpha = Mathf.Clamp01(openTimer / 0.15f);
            card.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, Mathf.Clamp01(openTimer / 0.2f));
        }

        void ApplyVolume(float value)
        {
            AudioListener.volume = value;
            volumeValue.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }

        void ApplySensitivity(float value)
        {
            if (followCamera != null) followCamera.SensitivityScale = value;
            sensitivityValue.text = $"x{value:0.0}";
        }

        void ApplyShake(float value)
        {
            if (cameraShake != null) cameraShake.Intensity = value;
            shakeValue.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }

        void ApplyEffects(float value)
        {
            bool on = value >= 0.5f;
            if (cameraData != null) cameraData.renderPostProcessing = on;
            effectsValue.text = on ? "On" : "Off";
        }
    }
}
