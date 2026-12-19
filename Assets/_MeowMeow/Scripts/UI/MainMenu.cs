using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MeowMeow
{
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] Button playButton;
        [SerializeField] Button quitButton;
        [SerializeField] Button controlsButton;
        [SerializeField] KeybindMenu controls;
        [SerializeField] RectTransform title;

        [SerializeField] string sceneName = "Room01";

        [SerializeField] float swayAngle = 0.8f;
        [SerializeField] float swaySpeed = 0.9f;

        float titleBaseAngle;

        void Awake()
        {
            if (title != null)
            {
                titleBaseAngle = title.localEulerAngles.z;
                if (titleBaseAngle > 180f) titleBaseAngle -= 360f;
            }

            if (playButton != null) playButton.onClick.AddListener(Play);
            if (quitButton != null) quitButton.onClick.AddListener(Quit);
            if (controlsButton != null) controlsButton.onClick.AddListener(OpenControls);
        }

        void OnEnable() => MeowInput.Pause.Enable();
        void OnDisable() => MeowInput.Pause.Disable();

        void OpenControls()
        {
            if (controls == null) return;
            controls.Open(() =>
            {
                if (EventSystem.current != null && controlsButton != null)
                    EventSystem.current.SetSelectedGameObject(controlsButton.gameObject);
            });
        }

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1f;

            if (playButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(playButton.gameObject);
        }

        void Update()
        {
            if (controls != null && controls.IsOpen && !controls.IsBusy && MeowInput.Pause.WasPressedThisFrame())
                controls.Close();

            if (title != null)
                title.localRotation = Quaternion.Euler(0f, 0f, titleBaseAngle + Mathf.Sin(Time.unscaledTime * swaySpeed) * swayAngle);
        }

        public void Play()
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName)) return;
            SceneManager.LoadScene(sceneName);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
