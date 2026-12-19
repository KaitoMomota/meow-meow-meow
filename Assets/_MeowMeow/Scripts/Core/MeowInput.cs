using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MeowMeow
{
    public static class MeowInput
    {
        public const string KeyboardGroup = "Keyboard";
        public const string GamepadGroup = "Gamepad";
        const string FixedGroup = "Fixed";
        const string PrefsKey = "meow.keybinds";

        static InputActionMap map;
        static InputAction move, jump, sprint, dance, pause, lookMouse, lookStick;

        public static event Action BindingsChanged;

        public static InputActionMap Map { get { Ensure(); return map; } }
        public static InputAction Move { get { Ensure(); return move; } }
        public static InputAction Jump { get { Ensure(); return jump; } }
        public static InputAction Sprint { get { Ensure(); return sprint; } }
        public static InputAction Dance { get { Ensure(); return dance; } }
        public static InputAction Pause { get { Ensure(); return pause; } }
        public static InputAction LookMouse { get { Ensure(); return lookMouse; } }
        public static InputAction LookStick { get { Ensure(); return lookStick; } }

        static void Ensure()
        {
            if (map != null) return;

            map = new InputActionMap("Gameplay");

            move = map.AddAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w", KeyboardGroup)
                .With("Down", "<Keyboard>/s", KeyboardGroup)
                .With("Left", "<Keyboard>/a", KeyboardGroup)
                .With("Right", "<Keyboard>/d", KeyboardGroup);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow", FixedGroup)
                .With("Down", "<Keyboard>/downArrow", FixedGroup)
                .With("Left", "<Keyboard>/leftArrow", FixedGroup)
                .With("Right", "<Keyboard>/rightArrow", FixedGroup);
            move.AddBinding("<Gamepad>/leftStick").WithGroup(GamepadGroup);

            jump = AddButton("Jump", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            sprint = AddButton("Sprint", "<Keyboard>/leftShift", "<Gamepad>/leftStickPress");
            dance = AddButton("Dance", "<Keyboard>/e", "<Gamepad>/buttonNorth");
            pause = AddButton("Pause", "<Keyboard>/p", "<Gamepad>/start");
            pause.AddBinding("<Keyboard>/escape").WithGroup(FixedGroup);

            lookMouse = map.AddAction("LookMouse", InputActionType.Value, "<Mouse>/delta");
            lookStick = map.AddAction("LookStick", InputActionType.Value, "<Gamepad>/rightStick");

            Load();
        }

        static InputAction AddButton(string name, string keyboard, string gamepad)
        {
            InputAction action = map.AddAction(name, InputActionType.Button);
            action.AddBinding(keyboard).WithGroup(KeyboardGroup);
            action.AddBinding(gamepad).WithGroup(GamepadGroup);
            return action;
        }

        public static int FindBinding(InputAction action, string group, string compositePart = null)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding b = action.bindings[i];
                if (b.isComposite || string.IsNullOrEmpty(b.groups) || !b.groups.Contains(group)) continue;

                if (compositePart == null && !b.isPartOfComposite) return i;
                if (compositePart != null && b.isPartOfComposite &&
                    string.Equals(b.name, compositePart, StringComparison.OrdinalIgnoreCase)) return i;
            }
            return -1;
        }

        [Serializable]
        class SavedBindings
        {
            public List<SavedBinding> overrides = new List<SavedBinding>();
        }

        [Serializable]
        class SavedBinding
        {
            public string action;
            public int index;
            public string path;
        }

        public static void Save()
        {
            var saved = new SavedBindings();
            foreach (InputAction action in map.actions)
            {
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    string path = action.bindings[i].overridePath;
                    if (!string.IsNullOrEmpty(path))
                        saved.overrides.Add(new SavedBinding { action = action.name, index = i, path = path });
                }
            }

            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(saved));
            PlayerPrefs.Save();
            BindingsChanged?.Invoke();
        }

        public static void ResetAll()
        {
            Ensure();
            map.RemoveAllBindingOverrides();
            Save();
        }

        static void Load()
        {
            string json = PlayerPrefs.GetString(PrefsKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return;

            try
            {
                var saved = JsonUtility.FromJson<SavedBindings>(json);
                foreach (SavedBinding entry in saved.overrides)
                {
                    InputAction action = map.FindAction(entry.action);
                    if (action != null && entry.index >= 0 && entry.index < action.bindings.Count)
                        action.ApplyBindingOverride(entry.index, entry.path);
                }
            }
            catch (Exception)
            {
                map.RemoveAllBindingOverrides();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            map?.Dispose();
            map = null;
            BindingsChanged = null;
        }
    }
}
