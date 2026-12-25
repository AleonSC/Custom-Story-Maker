using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace StoryMaker
{
    /// <summary>All keyboard, mouse and gamepad reading, in one place.</summary>
    public static class Keys
    {
        public static bool Down(Key k) => Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame;
        public static bool Held(Key k) => Keyboard.current != null && Keyboard.current[k].isPressed;
        public static bool Ctrl => Held(Key.LeftCtrl) || Held(Key.RightCtrl) || Held(Key.LeftMeta) || Held(Key.RightMeta);
        public static bool Shift => Held(Key.LeftShift) || Held(Key.RightShift);
        public static bool Alt => Held(Key.LeftAlt) || Held(Key.RightAlt);

        /// <summary>A letter by what is printed on the key, so Ctrl+Z is right on every keyboard layout.</summary>
        public static bool Letter(char c)
        {
            var k = Keyboard.current?.FindKeyOnCurrentKeyboardLayout(c.ToString());
            return k != null && k.wasPressedThisFrame;
        }

        /// <summary>Returns 0-8 when a number key 1-9 was pressed, otherwise -1.</summary>
        public static int Digit()
        {
            for (int i = 0; i < 9; i++) if (Down(Key.Digit1 + i) || Down(Key.Numpad1 + i)) return i;
            return -1;
        }

        // ---- Mouse ----

        static ButtonControl Button(int b) => Mouse.current == null ? null : b == 0 ? Mouse.current.leftButton : b == 1 ? Mouse.current.rightButton : Mouse.current.middleButton;
        public static bool MouseDown(int b) => Button(b) != null && Button(b).wasPressedThisFrame;
        public static bool MouseHeld(int b) => Button(b) != null && Button(b).isPressed;
        public static bool MouseUp(int b) => Button(b) != null && Button(b).wasReleasedThisFrame;
        public static Vector2 Pointer => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        public static Vector2 PointerDelta => Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
        public static float Scroll => Mouse.current != null ? Mathf.Clamp(Mouse.current.scroll.ReadValue().y, -1f, 1f) : 0f;

        // ---- Playing ----

        static Gamepad Pad => Gamepad.current;

        public static Vector2 Move
        {
            get
            {
                var v = new Vector2((Held(Key.D) || Held(Key.RightArrow) ? 1 : 0) - (Held(Key.A) || Held(Key.LeftArrow) ? 1 : 0), (Held(Key.W) || Held(Key.UpArrow) ? 1 : 0) - (Held(Key.S) || Held(Key.DownArrow) ? 1 : 0));
                if (Pad != null) v += Pad.leftStick.ReadValue();
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        /// <summary>Camera turning in degrees this frame.</summary>
        public static Vector2 Look(float dt)
        {
            var v = PointerDelta * 0.11f;
            if (Pad != null) v += Pad.rightStick.ReadValue() * (150f * dt);
            return v;
        }

        public static bool Run => Shift || Pad != null && (Pad.leftTrigger.isPressed || Pad.leftStickButton.isPressed);
        public static bool Jump => Down(Key.Space) || Pad != null && Pad.buttonSouth.wasPressedThisFrame;
        /// <summary>The wheel and the pedals of a car.</summary>
        public static Vector2 Drive { get { var v = Move; if (Pad != null) v.y = Mathf.Clamp(v.y + Pad.rightTrigger.ReadValue() - Pad.leftTrigger.ReadValue(), -1f, 1f); return v; } }
        public static bool Brake => Held(Key.Space) || Pad != null && Pad.buttonSouth.isPressed;
        public static bool Use => Down(Key.E) || Pad != null && Pad.buttonWest.wasPressedThisFrame;
        // ---- Fighting ----
        public static bool Attack => MouseDown(0) || Pad != null && Pad.rightTrigger.wasPressedThisFrame;
        public static bool Attacking => MouseHeld(0) || Pad != null && Pad.rightTrigger.isPressed;
        public static bool Aim => MouseHeld(1) || Pad != null && Pad.leftTrigger.isPressed;
        public static bool Reload => Down(Key.R) || Pad != null && Pad.buttonEast.wasPressedThisFrame;
        public static bool NextWeapon => Down(Key.Q) || Pad != null && Pad.buttonNorth.wasPressedThisFrame;

        public static bool Torch => Down(Key.F) || Pad != null && Pad.dpad.up.wasPressedThisFrame;
        public static bool SwapView => Down(Key.V) || Pad != null && Pad.rightStickButton.wasPressedThisFrame;
        public static bool Pause => Down(Key.Escape) || Pad != null && Pad.startButton.wasPressedThisFrame;

        // ---- Flying a camera, driving a prop ----

        /// <summary>Starts and stops a recording.</summary>
        public static bool Record => Down(Key.R) || Pad != null && Pad.rightShoulder.wasPressedThisFrame;
        public static bool Fast => Shift || Pad != null && Pad.leftStickButton.isPressed;
        public static bool Slow => Held(Key.C) || Pad != null && Pad.leftShoulder.isPressed;
        public static float Rise => (Held(Key.E) ? 1f : 0f) - (Held(Key.Q) ? 1f : 0f) + (Pad == null ? 0f : (Pad.rightTrigger.isPressed ? 1f : 0f) - (Pad.leftTrigger.isPressed ? 1f : 0f));
        /// <summary>The mouse turns the prop instead of the view.</summary>
        public static bool Grab => MouseHeld(1) || Pad != null && Pad.buttonEast.isPressed;
        /// <summary>How much to zoom in this frame; negative is out.</summary>
        public static float Zoom(float dt) => Scroll * 0.09f + (Pad == null ? 0f : ((Pad.dpad.up.isPressed ? 1f : 0f) - (Pad.dpad.down.isPressed ? 1f : 0f)) * dt);

        // ---- Conversations ----

        /// <summary>Moves a conversation on, or confirms the highlighted choice.</summary>
        public static bool Next => Down(Key.Space) || Down(Key.Enter) || Down(Key.NumpadEnter) || Down(Key.E) || Pad != null && Pad.buttonSouth.wasPressedThisFrame;
        /// <summary>The same while flying a camera, where E means up.</summary>
        public static bool NextWhileFilming => Down(Key.Space) || Down(Key.Enter) || Down(Key.NumpadEnter) || Pad != null && Pad.buttonSouth.wasPressedThisFrame;
        public static int UpDown => Down(Key.UpArrow) || Down(Key.W) || Pad != null && Pad.dpad.up.wasPressedThisFrame ? -1 : Down(Key.DownArrow) || Down(Key.S) || Pad != null && Pad.dpad.down.wasPressedThisFrame ? 1 : 0;
    }
}
