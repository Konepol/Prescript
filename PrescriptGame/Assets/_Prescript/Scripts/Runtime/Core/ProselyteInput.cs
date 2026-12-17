using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Prescript
{
    /// <summary>
    /// The game's input actions (keyboard + mouse and gamepad), defined in code so there is one place to read them.
    /// </summary>
    public class ProselyteInput : MonoBehaviour
    {
        public InputAction Move { get; private set; }
        public InputAction LookMouse { get; private set; }
        public InputAction LookStick { get; private set; }
        public InputAction WalkSlow { get; private set; }
        public InputAction Interact { get; private set; }
        public InputAction Attack { get; private set; }
        public InputAction Wave { get; private set; }
        public InputAction Reread { get; private set; }
        public InputAction Tear { get; private set; }
        public InputAction AskCeline { get; private set; }
        public InputAction Pause { get; private set; }
        public InputAction Confirm { get; private set; }

        readonly List<InputAction> all = new List<InputAction>();

        void Awake()
        {
            Move = Track(new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2"));
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            Move.AddBinding("<Gamepad>/leftStick");

            LookMouse = Track(new InputAction("LookMouse", InputActionType.Value, "<Mouse>/delta", expectedControlType: "Vector2"));
            LookStick = Track(new InputAction("LookStick", InputActionType.Value, "<Gamepad>/rightStick", expectedControlType: "Vector2"));

            WalkSlow = Button("WalkSlow", "<Keyboard>/leftShift", "<Gamepad>/leftTrigger");
            Interact = Button("Interact", "<Keyboard>/e", "<Gamepad>/buttonSouth");
            Attack = Button("Attack", "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
            Wave = Button("Wave", "<Keyboard>/q", "<Gamepad>/buttonWest");
            Reread = Button("Reread", "<Keyboard>/tab", "<Gamepad>/buttonNorth");
            Tear = Button("Tear", "<Keyboard>/r", "<Gamepad>/rightShoulder");
            AskCeline = Button("AskCeline", "<Keyboard>/f", "<Gamepad>/leftShoulder");
            Pause = Button("Pause", "<Keyboard>/escape", "<Gamepad>/start");
            Confirm = Button("Confirm", "<Keyboard>/enter", "<Keyboard>/numpadEnter", "<Gamepad>/buttonSouth");
        }

        InputAction Track(InputAction a)
        {
            all.Add(a);
            return a;
        }

        InputAction Button(string name, params string[] bindings)
        {
            var a = Track(new InputAction(name, InputActionType.Button));
            foreach (var b in bindings) a.AddBinding(b);
            return a;
        }

        void OnEnable()
        {
            foreach (var a in all) a.Enable();
        }

        void OnDisable()
        {
            foreach (var a in all) a.Disable();
        }

        void OnDestroy()
        {
            foreach (var a in all) a.Dispose();
            all.Clear();
        }

        /// <summary>True on the frame any keyboard key, the left mouse button, or gamepad A/Start is pressed.</summary>
        public static bool AnyKeyPressed()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame) return true;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
            var pad = Gamepad.current;
            return pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame);
        }

        public static bool KeyPressed(Key key)
        {
            var kb = Keyboard.current;
            return kb != null && kb[key].wasPressedThisFrame;
        }
    }
}
