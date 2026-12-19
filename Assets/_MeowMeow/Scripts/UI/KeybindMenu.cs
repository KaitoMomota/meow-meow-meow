using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MeowMeow
{
    [RequireComponent(typeof(CanvasGroup))]
    public class KeybindMenu : MonoBehaviour
    {
        const string IdleHint = "click a key, then hit the new one";
        const string ListeningHint = "go on, press something. esc backs out";

        [Serializable]
        class Row
        {
            public string label;
            public string action;
            public string part;
            public string gamepadText;
            public RectTransform labelRect;
            public Keycap keyboard;
            public Keycap gamepad;

            public InputAction Action => MeowInput.Map.FindAction(action);
            public string Part => string.IsNullOrEmpty(part) ? null : part;
            public bool GamepadLocked => !string.IsNullOrEmpty(gamepadText);
        }

        [SerializeField] RectTransform card;
        [SerializeField] RectTransform earLeft;
        [SerializeField] RectTransform earRight;
        [SerializeField] Text hint;
        [SerializeField] RectTransform sticker;
        [SerializeField] Text stickerText;
        [SerializeField] List<Row> rows = new List<Row>();

        public bool IsOpen => gameObject.activeSelf;
        public bool IsBusy => rebind != null || Time.frameCount <= quietUntilFrame;

        CanvasGroup group;
        CanvasGroup stickerGroup;
        float earRest;

        InputActionRebindingExtensions.RebindingOperation rebind;
        Keycap listeningCap;
        Action onClosed;
        float openTimer;
        float stickerTimer;
        float resetWave = -1f;
        int quietUntilFrame;
        InputSystemUIInputModule uiModule;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            stickerGroup = sticker.GetComponent<CanvasGroup>();
            earRest = earLeft.localEulerAngles.z;

            foreach (Row row in rows)
            {
                Row r = row;
                r.keyboard.GetComponent<Button>().onClick.AddListener(() => StartRebind(r, false));
                r.gamepad.GetComponent<Button>().onClick.AddListener(() => StartRebind(r, true));
            }
        }

        void OnEnable() => MeowInput.BindingsChanged += RefreshAll;

        void OnDisable()
        {
            MeowInput.BindingsChanged -= RefreshAll;
            if (rebind != null) rebind.Cancel();
        }

        public void Open(Action closed)
        {
            onClosed = closed;
            gameObject.SetActive(true);
            MeowAudio.Play("ui_open");
            openTimer = 0f;
            stickerTimer = 0f;
            sticker.gameObject.SetActive(false);
            hint.text = IdleHint;
            quietUntilFrame = Time.frameCount + 1;
            RefreshAll();
            Select(rows[0].keyboard.gameObject);
        }

        public void Close()
        {
            if (rebind != null || !IsOpen) return;
            gameObject.SetActive(false);
            MeowAudio.Play("ui_close");
            Action callback = onClosed;
            onClosed = null;
            callback?.Invoke();
        }

        public void ResetBindings()
        {
            if (rebind != null) return;
            MeowInput.ResetAll();
            MeowAudio.Play("ui_reset");
            hint.text = "back to how the cat found them";
            resetWave = 0f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            openTimer += dt;
            group.alpha = Mathf.Clamp01(openTimer / 0.15f);
            float settle = Mathf.Clamp01(openTimer / 0.25f);
            card.localScale = Vector3.one * Mathf.LerpUnclamped(0.88f, 1f, 1f - Mathf.Pow(1f - settle, 3f) + Mathf.Sin(settle * Mathf.PI) * 0.05f);

            float perk = rebind != null ? 1f : 0f;
            float earAngle = Mathf.Lerp(earRest, 2f, perk) + Mathf.Sin(Time.unscaledTime * 18f) * 2.5f * perk;
            float earBlend = 1f - Mathf.Exp(-14f * dt);
            earLeft.localRotation = Quaternion.Slerp(earLeft.localRotation, Quaternion.Euler(0f, 0f, earAngle), earBlend);
            earRight.localRotation = Quaternion.Slerp(earRight.localRotation, Quaternion.Euler(0f, 0f, -earAngle), earBlend);

            if (stickerTimer > 0f)
            {
                stickerTimer -= dt;
                float age = 1.6f - stickerTimer;
                sticker.localScale = Vector3.one * (age < 0.18f ? Mathf.Lerp(1.6f, 1f, age / 0.18f) : 1f);
                stickerGroup.alpha = Mathf.Clamp01(stickerTimer / 0.35f);
                if (stickerTimer <= 0f) sticker.gameObject.SetActive(false);
            }

            if (resetWave >= 0f)
            {
                int before = Mathf.FloorToInt(resetWave / 0.05f);
                resetWave += dt;
                int after = Mathf.FloorToInt(resetWave / 0.05f);
                for (int i = before; i < after && i < rows.Count * 2; i++)
                    (i % 2 == 0 ? rows[i / 2].keyboard : rows[i / 2].gamepad).Bounce();
                if (after >= rows.Count * 2) resetWave = -1f;
            }
        }

        void StartRebind(Row row, bool gamepad)
        {
            if (rebind != null) return;
            if (gamepad && row.GamepadLocked) return;

            InputAction action = row.Action;
            string groupName = gamepad ? MeowInput.GamepadGroup : MeowInput.KeyboardGroup;
            int index = MeowInput.FindBinding(action, groupName, gamepad ? null : row.Part);
            if (index < 0) return;

            string oldPath = action.bindings[index].effectivePath;
            bool wasEnabled = action.enabled;
            action.Disable();

            listeningCap = gamepad ? row.gamepad : row.keyboard;
            listeningCap.SetListening(true);
            hint.text = ListeningHint;
            SetUiInput(false);

            var op = action.PerformInteractiveRebinding(index)
                .WithExpectedControlType("Button")
                .WithCancelingThrough("<Keyboard>/escape")
                .WithControlsExcluding("<Mouse>/leftButton")
                .WithControlsExcluding("<Pointer>/press")
                .WithControlsExcluding("<Keyboard>/anyKey")
                .OnMatchWaitForAnother(0.08f);

            if (gamepad)
            {
                op.WithControlsHavingToMatchPath("<Gamepad>");
                foreach (string stick in new[] { "leftStick", "rightStick" })
                    foreach (string dir in new[] { "up", "down", "left", "right" })
                        op.WithControlsExcluding($"<Gamepad>/{stick}/{dir}");
            }
            else
            {
                op.WithControlsHavingToMatchPath("<Keyboard>");
                op.WithControlsHavingToMatchPath("<Mouse>");
            }

            rebind = op
                .OnComplete(_ => FinishRebind(row, action, index, groupName, oldPath, wasEnabled, false))
                .OnCancel(_ => FinishRebind(row, action, index, groupName, oldPath, wasEnabled, true))
                .Start();
        }

        void FinishRebind(Row row, InputAction action, int index, string groupName, string oldPath, bool wasEnabled, bool cancelled)
        {
            rebind?.Dispose();
            rebind = null;
            quietUntilFrame = Time.frameCount + 2;

            if (wasEnabled) action.Enable();

            Keycap cap = listeningCap;
            listeningCap = null;
            cap.SetListening(false);
            SetUiInput(true);
            Select(cap.gameObject);

            if (cancelled)
            {
                hint.text = IdleHint;
                return;
            }

            string newPath = action.bindings[index].effectivePath;
            Row swapped = SwapConflict(action, index, groupName, newPath, oldPath);

            MeowInput.Save();
            cap.Bounce();
            MeowAudio.Play("ui_key_down");

            if (swapped != null)
            {
                MeowAudio.Play("ui_swap");
                hint.text = $"{row.label.ToLower()} took that key, {swapped.label.ToLower()} got the old one";
                ShowSticker(swapped, "swapped!");
                (groupName == MeowInput.GamepadGroup ? swapped.gamepad : swapped.keyboard).Bounce();
            }
            else
            {
                hint.text = IdleHint;
            }
        }

        Row SwapConflict(InputAction action, int index, string groupName, string newPath, string oldPath)
        {
            bool gamepad = groupName == MeowInput.GamepadGroup;
            foreach (Row other in rows)
            {
                if (gamepad && other.GamepadLocked) continue;

                InputAction otherAction = other.Action;
                int i = MeowInput.FindBinding(otherAction, groupName, gamepad ? null : other.Part);
                if (i < 0 || (otherAction == action && i == index)) continue;

                if (string.Equals(otherAction.bindings[i].effectivePath, newPath, StringComparison.OrdinalIgnoreCase))
                {
                    otherAction.ApplyBindingOverride(i, oldPath);
                    return other;
                }
            }
            return null;
        }

        void RefreshAll()
        {
            foreach (Row row in rows)
            {
                row.keyboard.SetText(DisplayFor(row, false), false);
                row.gamepad.SetText(DisplayFor(row, true), false);
                row.gamepad.SetLocked(row.GamepadLocked);
            }
        }

        string DisplayFor(Row row, bool gamepad)
        {
            if (gamepad && row.GamepadLocked) return row.gamepadText;

            InputAction action = row.Action;
            int index = MeowInput.FindBinding(action, gamepad ? MeowInput.GamepadGroup : MeowInput.KeyboardGroup, gamepad ? null : row.Part);
            if (index < 0) return "?";

            string path = action.bindings[index].effectivePath;
            return gamepad ? GamepadName(path) : KeyName(action.GetBindingDisplayString(index), path);
        }

        static string KeyName(string display, string path)
        {
            if (path.StartsWith("<Mouse>"))
            {
                if (path.EndsWith("rightButton")) return "R click";
                if (path.EndsWith("middleButton")) return "M click";
                if (path.EndsWith("forwardButton")) return "Mouse 5";
                if (path.EndsWith("backButton")) return "Mouse 4";
            }

            switch (display)
            {
                case "Left Shift": return "L Shift";
                case "Right Shift": return "R Shift";
                case "Left Control": return "L Ctrl";
                case "Right Control": return "R Ctrl";
                case "Left Alt": return "L Alt";
                case "Right Alt": return "R Alt";
                case "Up Arrow": return "Up";
                case "Down Arrow": return "Down";
                case "Left Arrow": return "Left";
                case "Right Arrow": return "Right";
            }
            return display;
        }

        static string GamepadName(string path)
        {
            string p = path.ToLowerInvariant();
            if (p.Contains("dpad/up")) return "Pad up";
            if (p.Contains("dpad/down")) return "Pad down";
            if (p.Contains("dpad/left")) return "Pad left";
            if (p.Contains("dpad/right")) return "Pad right";
            if (p.EndsWith("buttonsouth")) return "A";
            if (p.EndsWith("buttoneast")) return "B";
            if (p.EndsWith("buttonwest")) return "X";
            if (p.EndsWith("buttonnorth")) return "Y";
            if (p.EndsWith("start")) return "Start";
            if (p.EndsWith("select")) return "Select";
            if (p.EndsWith("leftshoulder")) return "LB";
            if (p.EndsWith("rightshoulder")) return "RB";
            if (p.EndsWith("lefttrigger")) return "LT";
            if (p.EndsWith("righttrigger")) return "RT";
            if (p.EndsWith("leftstickpress")) return "L3";
            if (p.EndsWith("rightstickpress")) return "R3";
            int slash = path.LastIndexOf('/');
            return slash >= 0 ? path.Substring(slash + 1) : path;
        }

        void ShowSticker(Row row, string message)
        {
            stickerText.text = message;
            Vector2 at = row.labelRect.anchoredPosition;
            sticker.anchoredPosition = new Vector2(at.x + 250f, at.y + 6f);
            sticker.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-9f, -4f));
            stickerGroup.alpha = 1f;
            sticker.gameObject.SetActive(true);
            stickerTimer = 1.6f;
        }

        void SetUiInput(bool on)
        {
            if (uiModule == null && EventSystem.current != null)
                uiModule = EventSystem.current.GetComponent<InputSystemUIInputModule>();
            if (uiModule != null) uiModule.enabled = on;
        }

        static void Select(GameObject go)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(go);
        }
    }
}
